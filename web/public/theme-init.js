// Áp chế độ sáng/tối đã lưu trước khi React render (tránh nháy màu). File tĩnh, không inline,
// để khớp CSP `script-src 'self'`. Giữ đồng bộ với src/lib/theme.ts.
;(function () {
  try {
    var mode = localStorage.getItem('tp.theme')
    if (mode === 'light' || mode === 'dark') {
      document.documentElement.setAttribute('data-theme', mode)
    }
  } catch (e) {
    // Bỏ qua khi trình duyệt chặn localStorage.
  }
})()
