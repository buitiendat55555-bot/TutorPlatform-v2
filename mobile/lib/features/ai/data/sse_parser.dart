import 'dart:async';
import 'dart:convert';

/// Một sự kiện SSE đã ghép đủ (`id`, `event`, `data` nhiều dòng nối bằng `\n`).
class SseEvent {
  const new({required this.event, required this.data, this.id});

  /// Tên sự kiện; mặc định `message` khi server không gửi dòng `event:`.
  final String event;
  final String data;
  final String? id;

  @override
  String toString() => 'SseEvent($event, $data)';
}

/// Tách luồng byte `text/event-stream` thành [SseEvent].
///
/// Xử lý đúng: UTF-8 bị cắt giữa ký tự giữa hai gói mạng (decoder dạng
/// stream), dòng bị cắt giữa chừng, `\n` / `\r\n` / `\r`, dòng comment bắt
/// đầu bằng `:` (ví dụ `: ping`), nhiều dòng `data:`, một khoảng trắng đầu
/// giá trị. Sự kiện cuối chưa có dòng trống kết thúc bị bỏ (đúng chuẩn).
Stream<SseEvent> parseSse(Stream<List<int>> bytes) async* {
  var event = '';
  String? id;
  final data = <String>[];

  SseEvent? flush() {
    if (data.isEmpty) {
      event = '';
      return null;
    }
    final out = SseEvent(
      event: event.isEmpty ? 'message' : event,
      data: data.join('\n'),
      id: id,
    );
    event = '';
    data.clear();
    return out;
  }

  // `LineSplitter` ghép đúng dòng bị cắt giữa gói, chịu được cả `\r\n`.
  // `cast`: dio trả `Stream<Uint8List>`, `Utf8Decoder` cần đúng `List<int>`.
  final lines = bytes
      .cast<List<int>>()
      .transform(utf8.decoder)
      .transform(const LineSplitter());
  await for (final line in lines) {
    if (line.isEmpty) {
      final out = flush();
      if (out != null) yield out;
      continue;
    }
    if (line.startsWith(':')) continue;
    final colon = line.indexOf(':');
    final field = colon < 0 ? line : line.substring(0, colon);
    var value = colon < 0 ? '' : line.substring(colon + 1);
    if (value.startsWith(' ')) value = value.substring(1);
    switch (field) {
      case 'event':
        event = value;
      case 'data':
        data.add(value);
      case 'id':
        id = value;
    }
  }
}
