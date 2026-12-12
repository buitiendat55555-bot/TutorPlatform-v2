/// Kiểm URL thanh toán và các điều hướng trong WebView (quyết định M7).
///
/// - Chỉ mở URL thanh toán `https` tới cổng VNPay (hoặc tên miền con của nó),
///   hoặc cùng origin với API (cổng giả lập `Simulated` chạy trên chính API,
///   có thể là `http://10.0.2.2:5080` khi dev). URL có thông tin đăng nhập bị
///   chặn.
/// - Điều hướng có path `/payments/result` (bất kể host: backend redirect về
///   `App:WebBaseUrl/payments/result?txnRef=&status=`) ⇒ [PaymentNavKind.finish]:
///   WebView bị chặn tải trang đó, app tự đi tới màn kết quả và **không tin
///   `status` trên URL**.
const List<String> paymentGatewayHosts = [
  'sandbox.vnpayment.vn',
  'pay.vnpay.vn',
];

const List<String> _gatewayDomainSuffixes = ['.vnpayment.vn', '.vnpay.vn'];

/// Các tên chỉ về cùng máy chủ khi dev: emulator gọi máy host qua `10.0.2.2`
/// nhưng backend có thể phát URL bằng `localhost`.
const Set<String> _loopbackAliases = {'localhost', '127.0.0.1', '10.0.2.2'};

/// Trang trống dùng để chặn điều hướng ra ngoài allowlist.
const String aboutBlank = 'about:blank';

const String paymentResultPath = '/payments/result';

enum PaymentNavKind { allow, finish, block }

class PaymentNavDecision {
  const new(this.kind, {this.txnRef});

  final PaymentNavKind kind;

  /// Mã giao dịch lấy từ URL kết quả (nếu có); chỉ dùng để tra API.
  final String? txnRef;
}

bool _sameOrigin(Uri url, Uri api) {
  if (url.scheme != api.scheme) return false;
  if (url.port != api.port) return false;
  if (url.host == api.host) return true;
  return _loopbackAliases.contains(url.host) &&
      _loopbackAliases.contains(api.host);
}

bool _isGatewayHost(Uri url) {
  if (url.scheme != 'https' || url.hasPort && url.port != 443) return false;
  final host = url.host.toLowerCase();
  return paymentGatewayHosts.contains(host) ||
      _gatewayDomainSuffixes.any(host.endsWith);
}

Uri? _parse(String raw) {
  try {
    final uri = Uri.parse(raw.trim());
    return uri.hasScheme ? uri : null;
  } on FormatException {
    return null;
  }
}

/// URL thanh toán do backend trả có an toàn để mở trong WebView không.
bool isSafePaymentUrl(String raw, {required Uri apiBase}) {
  final url = _parse(raw);
  if (url == null || url.userInfo.isNotEmpty) return false;
  if (url.scheme != 'https' && url.scheme != 'http') return false;
  return _isGatewayHost(url) || _sameOrigin(url, apiBase);
}

/// Quyết định cho một yêu cầu điều hướng trong WebView.
PaymentNavDecision decidePaymentNavigation(String raw, {required Uri apiBase}) {
  if (raw.trim() == aboutBlank) {
    return const PaymentNavDecision(PaymentNavKind.allow);
  }
  final url = _parse(raw);
  if (url == null) return const PaymentNavDecision(PaymentNavKind.block);
  if (url.scheme != 'https' && url.scheme != 'http') {
    return const PaymentNavDecision(PaymentNavKind.block);
  }
  if (url.userInfo.isNotEmpty) {
    return const PaymentNavDecision(PaymentNavKind.block);
  }
  final path = url.path.endsWith('/') && url.path.length > 1
      ? url.path.substring(0, url.path.length - 1)
      : url.path;
  if (path == paymentResultPath) {
    final txn = url.queryParameters['txnRef']?.trim();
    return PaymentNavDecision(
      PaymentNavKind.finish,
      txnRef: txn == null || txn.isEmpty ? null : txn,
    );
  }
  return isSafePaymentUrl(raw, apiBase: apiBase)
      ? const PaymentNavDecision(PaymentNavKind.allow)
      : const PaymentNavDecision(PaymentNavKind.block);
}

/// URL để WebView thực sự mở (Đợt 13). Cổng giả lập dev phát URL theo tên
/// máy chủ của backend (`localhost`), nhưng trên máy ảo `localhost` là chính
/// máy ảo — WebView báo "Không tải được trang thanh toán". Khi URL là cùng
/// origin với API qua bí danh loopback, đổi host sang host của API (cùng máy
/// chủ, cùng cổng). URL khác (VNPay thật) giữ nguyên.
Uri paymentLoadUri(String raw, {required Uri apiBase}) {
  final url = Uri.parse(raw.trim());
  if (url.host == apiBase.host) return url;
  return _sameOrigin(url, apiBase) ? url.replace(host: apiBase.host) : url;
}
