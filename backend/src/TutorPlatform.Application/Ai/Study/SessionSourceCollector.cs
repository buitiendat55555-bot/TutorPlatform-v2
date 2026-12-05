using System.Text;
using System.Text.Json;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Application.Ai.Text;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>Một khối nguồn đánh số để đưa cho model (<c>&lt;tai_lieu so="n"&gt;</c>) và để kiểm <c>citation</c>.</summary>
public sealed record StudySourceBlock(
    int Index,
    Guid? DocumentId,
    string Title,
    int? Page,
    string Text,
    bool Suspicious
);

/// <summary>Nguồn đã gom cho một lần sinh nội dung học tập.</summary>
public sealed record StudySources(IReadOnlyList<StudySourceBlock> Blocks)
{
    public static StudySources Empty { get; } = new([]);

    public int Count => Blocks.Count;

    public IReadOnlyList<Guid> DocumentIds =>
        [
            .. Blocks
                .Where(b => b.DocumentId is not null)
                .Select(b => b.DocumentId!.Value)
                .Distinct(),
        ];

    /// <summary>Các khối trong thẻ <c>tai_lieu</c> (đã escape — nội dung tài liệu là dữ liệu, không phải chỉ dẫn).</summary>
    public string Render() =>
        RagContextBuilder.Build([
            .. Blocks.Select(b => new RetrievedChunk(
                Guid.Empty,
                b.DocumentId ?? Guid.Empty,
                b.Title,
                b.Page,
                null,
                b.Text,
                b.Suspicious,
                0
            )),
        ]);
}

/// <summary>
/// Gom nguồn cho quiz/flashcard/tóm tắt: đoạn của tài liệu và ghi chú đã xử lý xong (<c>Ready</c>) mà người gọi đọc được, và chữ
/// trên ảnh chụp bảng trắng mới nhất của buổi học. KHÔNG bao giờ đọc chat 1-1 (riêng tư, không gắn buổi học). Lọc quyền ngay
/// trong SQL; tài liệu được chỉ định mà không đọc được ⇒ 404 (không tiết lộ có tồn tại), booking không phải của mình ⇒ 404.
/// </summary>
public sealed class SessionSourceCollector(
    IAppDbContext db,
    IQueryExecutor executor,
    DocumentAccess access,
    AiSettings settings
)
{
    /// <summary>Số tài liệu tối đa chỉ định mỗi lần.</summary>
    public const int MaxDocuments = 10;

    private const int MaxWhiteboardChars = 1200;

    /// <summary>Trần chữ lời giảng đưa vào tóm tắt (vừa ngân sách ngữ cảnh model cục bộ cùng tài liệu).</summary>
    public const int MaxLectureChars = 3000;
    private const int MaxChunksRead = 400;

    public async Task<Result<StudySources>> CollectAsync(
        Guid userId,
        Guid? bookingId,
        IReadOnlyCollection<Guid>? documentIds,
        Guid? sessionId,
        bool includeWhiteboard,
        string? topic,
        CancellationToken cancellationToken
    )
    {
        if (bookingId is { } bid)
        {
            if (!await access.IsActiveBookingMemberAsync(userId, bid, cancellationToken))
            {
                return BookingErrors.NotFound;
            }

            if (
                sessionId is { } sid
                && !await executor.AnyAsync(
                    db.BookingSessions.Where(s => s.Id == sid && s.BookingId == bid),
                    cancellationToken
                )
            )
            {
                return BookingErrors.NotFound;
            }
        }

        // Có bookingId: tài liệu chỉ định phải thuộc booking đó hoặc là của chính mình không gắn booking (không trộn nguồn buổi học khác).
        var allowedByScope = access.Readable(userId);
        if (bookingId is { } limitBooking)
        {
            allowedByScope = allowedByScope.Where(d =>
                d.BookingId == limitBooking || (d.BookingId == null && d.OwnerId == userId)
            );
        }

        var readable = allowedByScope.Where(d =>
            d.Status == DocumentStatus.Ready && d.ChunkCount > 0
        );
        var requested = documentIds?.Distinct().Take(MaxDocuments + 1).ToList();
        IQueryable<LearningDocument>? scope = null;
        if (requested is { Count: > 0 })
        {
            if (requested.Count > MaxDocuments)
            {
                return AiErrors.DocumentNotFound;
            }

            var visible = await executor.CountAsync(
                allowedByScope.Where(d => requested.Contains(d.Id)),
                cancellationToken
            );
            if (visible != requested.Count)
            {
                return AiErrors.DocumentNotFound;
            }

            scope = readable.Where(d => requested.Contains(d.Id));
        }
        else if (bookingId is { } scopeBooking)
        {
            scope = readable.Where(d => d.BookingId == scopeBooking);
        }

        var blocks = new List<StudySourceBlock>();
        if (scope is not null)
        {
            blocks.AddRange(await LoadDocumentBlocksAsync(scope, topic, cancellationToken));
        }

        if (includeWhiteboard && bookingId is { } wbBooking)
        {
            var text = await WhiteboardTextAsync(wbBooking, sessionId, cancellationToken);
            if (text.Length > 0)
            {
                blocks.Add(
                    new StudySourceBlock(
                        0,
                        null,
                        Messages.AiWhiteboardSourceTitle,
                        null,
                        text,
                        InjectionHeuristics.IsSuspicious(text)
                    )
                );
            }
        }

        if (includeWhiteboard && bookingId is { } lectureBooking)
        {
            var lecture = await LectureTextAsync(lectureBooking, sessionId, cancellationToken);
            if (lecture.Length > 0)
            {
                blocks.Add(
                    new StudySourceBlock(
                        0,
                        null,
                        Messages.AiLectureSourceTitle,
                        null,
                        lecture,
                        InjectionHeuristics.IsSuspicious(lecture)
                    )
                );
            }
        }

        return new StudySources([.. blocks.Select((b, i) => b with { Index = i + 1 })]);
    }

    /// <summary>
    /// Nguồn của buổi học nhóm (Đợt 3): chữ trên bảng trắng mới nhất + lời giảng đã chép. Lớp nhóm chưa có tài liệu buổi
    /// học. Người gọi đã kiểm quyền thành viên.
    /// </summary>
    public async Task<StudySources> CollectGroupClassAsync(
        Guid groupClassId,
        CancellationToken cancellationToken
    )
    {
        var blocks = new List<StudySourceBlock>();
        var board = await executor.FirstOrDefaultAsync(
            db.WhiteboardSnapshots.Where(s => s.GroupClassId == groupClassId)
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(s => s.Data),
            cancellationToken
        );
        var text = board is null ? string.Empty : ExtractText(board);
        if (text.Length > 0)
        {
            blocks.Add(
                new StudySourceBlock(
                    0,
                    null,
                    Messages.AiWhiteboardSourceTitle,
                    null,
                    text,
                    InjectionHeuristics.IsSuspicious(text)
                )
            );
        }

        var lecture = SampleLecture(
            await executor.ToListAsync(
                db.LectureSegments.Where(l => l.GroupClassId == groupClassId)
                    .OrderBy(l => l.StartedAt)
                    .ThenBy(l => l.Id)
                    .Select(l => l.Text),
                cancellationToken
            )
        );
        if (lecture.Length > 0)
        {
            blocks.Add(
                new StudySourceBlock(
                    0,
                    null,
                    Messages.AiLectureSourceTitle,
                    null,
                    lecture,
                    InjectionHeuristics.IsSuspicious(lecture)
                )
            );
        }

        return new StudySources([.. blocks.Select((b, i) => b with { Index = i + 1 })]);
    }

    private async Task<List<StudySourceBlock>> LoadDocumentBlocksAsync(
        IQueryable<LearningDocument> scope,
        string? topic,
        CancellationToken cancellationToken
    )
    {
        var documents = await executor.ToListAsync(
            scope.OrderBy(d => d.CreatedAt).ThenBy(d => d.Id).Select(d => new { d.Id, d.Title }),
            cancellationToken
        );
        if (documents.Count == 0)
        {
            return [];
        }

        var ids = documents.Select(d => d.Id).ToList();
        var titles = documents.ToDictionary(d => d.Id, d => d.Title);
        var order = ids.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
        var chunks = (
            await executor.ToListAsync(
                db.DocumentChunks.Where(c => ids.Contains(c.DocumentId))
                    .OrderBy(c => c.DocumentId)
                    .ThenBy(c => c.Ordinal)
                    .Select(c => new
                    {
                        c.DocumentId,
                        c.Ordinal,
                        c.Page,
                        c.Content,
                        c.Suspicious,
                    })
                    .Take(MaxChunksRead),
                cancellationToken
            )
        ).OrderBy(c => order[c.DocumentId]).ThenBy(c => c.Ordinal).ToList();

        var chosen = Select(
            chunks,
            c => c.Content.Length,
            c => !string.IsNullOrWhiteSpace(topic) && LexicalGate.Overlaps(topic, c.Content),
            !string.IsNullOrWhiteSpace(topic),
            settings.StudySourceChars
        );
        return
        [
            .. chosen.Select(c => new StudySourceBlock(
                0,
                c.DocumentId,
                titles[c.DocumentId],
                c.Page,
                c.Content,
                c.Suspicious
            )),
        ];
    }

    /// <summary>
    /// Chọn đoạn vừa ngân sách ký tự, giữ thứ tự đọc. Vừa hết ⇒ lấy hết. Có chủ đề ⇒ ưu tiên đoạn khớp từ khoá; không có ⇒ lấy
    /// đều cách quãng để phủ cả tài liệu thay vì chỉ phần đầu.
    /// </summary>
    public static List<T> Select<T>(
        IReadOnlyList<T> items,
        Func<T, int> size,
        Func<T, bool> matchesTopic,
        bool hasTopic,
        int budget
    )
    {
        if (items.Sum(size) <= budget)
        {
            return [.. items];
        }

        var picked = new HashSet<int>();
        var used = 0;
        bool TryTake(int index)
        {
            var s = size(items[index]);
            if (picked.Contains(index) || (used + s > budget && picked.Count > 0))
            {
                return false;
            }

            picked.Add(index);
            used += s;
            return true;
        }

        if (hasTopic)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (matchesTopic(items[i]))
                {
                    TryTake(i);
                }
            }
        }

        if (picked.Count == 0)
        {
            var average = Math.Max(1, items.Sum(size) / items.Count);
            var want = Math.Max(1, budget / average);
            for (var k = 0; k < want; k++)
            {
                TryTake((int)((long)k * items.Count / want));
            }
        }

        return [.. picked.Order().Select(i => items[i])];
    }

    /// <summary>
    /// Lời giảng đã chép (Đợt 2) của buổi (hoặc mọi buổi của booking), theo thứ tự nói. Dài hơn <see cref="MaxLectureChars"/>
    /// ⇒ lấy mẫu đều các đoạn trên cả buổi (giữ đầu, giữa, cuối) thay vì chỉ cắt đầu.
    /// </summary>
    private async Task<string> LectureTextAsync(
        Guid bookingId,
        Guid? sessionId,
        CancellationToken cancellationToken
    )
    {
        var segments =
            from l in db.LectureSegments
            join bs in db.BookingSessions on l.BookingSessionId equals bs.Id
            where bs.BookingId == bookingId && (sessionId == null || bs.Id == sessionId)
            orderby l.StartedAt, l.Id
            select l.Text;
        return SampleLecture(await executor.ToListAsync(segments, cancellationToken));
    }

    /// <summary>Ghép các đoạn; vượt trần thì lấy mẫu đều theo bước (luôn giữ đoạn cuối).</summary>
    public static string SampleLecture(IReadOnlyList<string> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);
        // Đoạn cũ (lưu trước Đợt 8) chưa chuẩn hoá thuật ngữ toán ⇒ chuẩn hoá lúc đọc (idempotent).
        segments = [.. segments.Select(MathTerms.Normalize)];
        var joined = string.Join(' ', segments);
        if (joined.Length <= MaxLectureChars || segments.Count == 0)
        {
            return joined;
        }

        var average = Math.Max(1, joined.Length / segments.Count);
        const string separator = " … ";
        var keep = Math.Max(2, MaxLectureChars / (average + separator.Length + 1));
        var picked = new List<string>(keep);
        for (var i = 0; i < keep; i++)
        {
            var index = (int)((long)i * (segments.Count - 1) / Math.Max(1, keep - 1));
            picked.Add(segments[index]);
        }

        var sampled = string.Join(separator, picked.Distinct());
        return sampled.Length <= MaxLectureChars ? sampled : sampled[..MaxLectureChars];
    }

    /// <summary>Chữ (nét <c>text</c>) trên ảnh chụp bảng trắng mới nhất của buổi (hoặc của booking nếu không chỉ định buổi).</summary>
    private async Task<string> WhiteboardTextAsync(
        Guid bookingId,
        Guid? sessionId,
        CancellationToken cancellationToken
    )
    {
        var snapshots =
            from s in db.WhiteboardSnapshots
            join bs in db.BookingSessions on s.BookingSessionId equals bs.Id
            where bs.BookingId == bookingId && (sessionId == null || bs.Id == sessionId)
            orderby s.CreatedAt descending, s.Id descending
            select s.Data;
        var data = await executor.FirstOrDefaultAsync(snapshots, cancellationToken);
        return data is null ? string.Empty : ExtractText(data);
    }

    /// <summary>Gộp chữ của các nét <c>tool = "text"</c>; bỏ qua mọi nét khác và JSON hỏng.</summary>
    public static string ExtractText(string snapshotJson)
    {
        ArgumentNullException.ThrowIfNull(snapshotJson);
        try
        {
            using var document = JsonDocument.Parse(snapshotJson);
            var root = document.RootElement;
            JsonElement strokes;
            if (root.ValueKind == JsonValueKind.Array)
            {
                strokes = root;
            }
            else if (
                root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("strokes", out strokes)
                || strokes.ValueKind != JsonValueKind.Array
            )
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            foreach (var stroke in strokes.EnumerateArray())
            {
                if (
                    stroke.ValueKind == JsonValueKind.Object
                    && stroke.TryGetProperty("tool", out var tool)
                    && tool.ValueKind == JsonValueKind.String
                    && tool.GetString() == "text"
                    && stroke.TryGetProperty("text", out var text)
                    && text.ValueKind == JsonValueKind.String
                    && text.GetString() is { } value
                    && !string.IsNullOrWhiteSpace(value)
                )
                {
                    if (sb.Length > 0)
                    {
                        sb.Append('\n');
                    }

                    sb.Append(value.Trim());
                    if (sb.Length >= MaxWhiteboardChars)
                    {
                        break;
                    }
                }
            }

            return sb.Length <= MaxWhiteboardChars
                ? sb.ToString()
                : sb.ToString(0, MaxWhiteboardChars);
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }
}
