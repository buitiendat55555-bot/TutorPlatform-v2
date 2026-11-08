using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Persistence;

/// <summary>Lưu/đọc hội thoại, tin nhắn, đính kèm, thông báo (GD4) và ràng buộc ở CSDL.</summary>
public class Phase4PersistenceTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Conversation_RoundTrips_WithParticipantsMessagesAndAttachment()
    {
        var (student, tutor) = await CreatePairAsync();
        var now = Factory.Time.GetUtcNow();
        var conversation = Conversation.Start(student, tutor, now);
        var attachment = ChatAttachment.Upload(
            conversation,
            tutor,
            "chat/" + Guid.NewGuid().ToString("N"),
            "de-bai.pdf",
            "application/pdf",
            2048,
            now
        );
        var text = conversation.PostMessage(student, MessageType.Text, "Chào thầy", null, now);
        var file = conversation.PostMessage(
            tutor,
            MessageType.File,
            null,
            attachment,
            now.AddSeconds(1)
        );
        conversation.MarkRead(tutor, now);

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(conversation);
            db.Add(attachment);
            db.Add(text);
            db.Add(file);
            await db.SaveChangesAsync(Ct);
        }

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var loaded = await db
                .Conversations.Include(c => c.Participants)
                .SingleAsync(c => c.Id == conversation.Id, Ct);
            loaded.Participants.Count.ShouldBe(2);
            loaded
                .Participants.Single(p => p.UserId == tutor)
                .LastReadAt!.Value.ShouldBe(now, TimeSpan.FromMilliseconds(1));
            loaded.LastMessageAt!.Value.ShouldBe(now.AddSeconds(1), TimeSpan.FromMilliseconds(1));

            var messages = await db
                .Messages.Where(m => m.ConversationId == conversation.Id)
                .OrderByDescending(m => m.SentAt)
                .ThenByDescending(m => m.Id)
                .ToListAsync(Ct);
            messages.Select(m => m.Type).ShouldBe([MessageType.File, MessageType.Text]);
            messages[0].AttachmentId.ShouldBe(attachment.Id);
            messages[1].Content.ShouldBe("Chào thầy");

            var storedAttachment = await db.ChatAttachments.SingleAsync(Ct);
            storedAttachment.AttachedAt.ShouldNotBeNull();
            storedAttachment.FileName.ShouldBe("de-bai.pdf");

            // Đánh dấu đã đọc trên entity đã nạp được lưu.
            loaded.MarkRead(student, now.AddMinutes(1)).ShouldBeTrue();
            await db.SaveChangesAsync(Ct);
        }

        (
            await ScalarAsync(
                $"SELECT count(*) FROM conversation_participants WHERE last_read_at IS NOT NULL"
            )
        ).ShouldBe(2L);
        (await ScalarAsync("SELECT string_agg(type, ',' ORDER BY sent_at) FROM messages")).ShouldBe(
            "Text,File"
        );
    }

    [Fact]
    public async Task SecondConversation_ForSamePair_IsRejectedByUniqueIndex()
    {
        var (student, tutor) = await CreatePairAsync();
        await SaveAsync(Conversation.Start(student, tutor, Factory.Time.GetUtcNow()));

        await using var scope = Factory.CreateScope();
        IAppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(Conversation.Start(student, tutor, Factory.Time.GetUtcNow()));

        var ex = await Should.ThrowAsync<UniqueConstraintViolationException>(() =>
            db.SaveChangesAsync(Ct)
        );
        ex.ConstraintName.ShouldBe("ix_conversations_student_id_tutor_id");
    }

    [Fact]
    public async Task Message_TextWithoutContent_IsRejectedByCheckConstraint()
    {
        var (student, tutor) = await CreatePairAsync();
        var conversation = Conversation.Start(student, tutor, Factory.Time.GetUtcNow());
        await SaveAsync(conversation);

        var ex = await Should.ThrowAsync<PostgresException>(() =>
            ExecuteAsync(
                $"""
                INSERT INTO messages (id, conversation_id, sender_id, type, content, sent_at)
                VALUES ('{Guid.CreateVersion7()}', '{conversation.Id}', '{student}', 'Text', NULL, now())
                """
            )
        );
        ex.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        ex.ConstraintName.ShouldBe("ck_messages_type_payload");
    }

    [Fact]
    public async Task Notification_RoundTrips_DataAsJsonb_AndEnumAsText()
    {
        var user = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        var notification = Notification.Create(
            user,
            NotificationType.BookingPaid,
            "Lịch đặt mới",
            "Học viên đã thanh toán.",
            """{"bookingId":"0195"}""",
            Factory.Time.GetUtcNow()
        );
        await SaveAsync(notification);

        (
            await ScalarAsync("SELECT type || ':' || (data ->> 'bookingId') FROM notifications")
        ).ShouldBe("BookingPaid:0195");
        (await ScalarAsync("SELECT jsonb_typeof(data) FROM notifications")).ShouldBe("object");

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var loaded = await db.Notifications.SingleAsync(Ct);
        loaded.IsRead.ShouldBeFalse();
        loaded.Title.ShouldBe("Lịch đặt mới");
    }

    private async Task<(Guid Student, Guid Tutor)> CreatePairAsync()
    {
        var student = await Factory.CreateUserAsync("hocvien@example.com", "Student");
        var tutor = await Factory.CreateUserAsync("giasu@example.com", "Tutor");
        return (student, tutor);
    }

    private async Task SaveAsync(object entity)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(entity);
        await db.SaveChangesAsync(Ct);
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(Ct);
    }
}
