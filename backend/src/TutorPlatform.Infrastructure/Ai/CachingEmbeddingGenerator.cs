using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.AI;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Bộ nhớ đệm LRU nhỏ (trong tiến trình, không ghi đĩa) cho embedding của CÂU HỎI: khoá = SHA-256 của (model + văn bản), nên
/// đổi model hay đổi chữ đều không dính kết quả cũ. Chỉ áp cho lời gọi một chuỗi duy nhất (câu hỏi RAG, một hồ sơ gia sư); lô
/// nhiều chuỗi của worker nạp tài liệu đi thẳng xuống model để không làm đầy bộ nhớ đệm bằng đoạn tài liệu.
/// Embedding là hàm tất định của (model, văn bản) nên đệm không bao giờ cũ; không có dữ liệu người dùng nào rời máy.
/// </summary>
public sealed class CachingEmbeddingGenerator(
    IEmbeddingGenerator<string, Embedding<float>> inner,
    string modelId,
    int capacity
) : DelegatingEmbeddingGenerator<string, Embedding<float>>(inner)
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, LinkedListNode<Entry>> _map = new(StringComparer.Ordinal);
    private readonly LinkedList<Entry> _order = new();

    /// <summary>Số lần trúng đệm (cho test và log số liệu).</summary>
    public long Hits { get; private set; }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _map.Count;
            }
        }
    }

    public override async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(values);
        var list = values as IList<string> ?? values.ToList();
        if (capacity <= 0 || list.Count != 1 || options is not null)
        {
            return await base.GenerateAsync(list, options, cancellationToken);
        }

        var key = KeyOf(list[0]);
        if (TryGet(key, out var cached))
        {
            return new GeneratedEmbeddings<Embedding<float>>([new Embedding<float>(cached)]);
        }

        var result = await base.GenerateAsync(list, options, cancellationToken);
        if (result.Count == 1)
        {
            Put(key, result[0].Vector.ToArray());
        }

        return result;
    }

    private string KeyOf(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(modelId + "\n" + text)));

    private bool TryGet(string key, out float[] vector)
    {
        lock (_gate)
        {
            if (_map.TryGetValue(key, out var node))
            {
                _order.Remove(node);
                _order.AddFirst(node);
                Hits++;
                // Bản sao: bên gọi có thể sửa mảng (chuẩn hoá L2...) mà không làm hỏng đệm.
                vector = node.Value.Vector.ToArray();
                return true;
            }
        }

        vector = [];
        return false;
    }

    private void Put(string key, float[] vector)
    {
        lock (_gate)
        {
            if (_map.TryGetValue(key, out var existing))
            {
                _order.Remove(existing);
                _map.Remove(key);
            }

            var node = new LinkedListNode<Entry>(new Entry(key, vector));
            _order.AddFirst(node);
            _map[key] = node;
            while (_map.Count > capacity && _order.Last is { } last)
            {
                _order.RemoveLast();
                _map.Remove(last.Value.Key);
            }
        }
    }

    private sealed record Entry(string Key, float[] Vector);
}
