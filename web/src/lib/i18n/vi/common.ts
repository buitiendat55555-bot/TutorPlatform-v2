/** Chuỗi dùng chung toàn ứng dụng: tên app, nút chung, trạng thái, phân trang, giao diện. */
export const common = {
  app: {
    name: 'Gia Sư Việt',
    skipToContent: 'Bỏ qua, tới nội dung chính',
    previewBadge: 'Bản xem trước',
    footer: 'Gia Sư Việt · Kết nối gia sư trực tuyến',
  },
  actions: {
    close: 'Đóng',
    cancel: 'Huỷ',
    confirm: 'Xác nhận',
    retry: 'Thử lại',
    save: 'Lưu',
    back: 'Quay lại',
    continue: 'Tiếp tục',
    goHome: 'Về trang chủ',
    reload: 'Tải lại trang',
    openMenu: 'Mở menu',
    more: 'Thêm',
  },
  states: {
    loading: 'Đang tải…',
    errorTitle: 'Chưa tải được dữ liệu',
    toastRegion: 'Thông báo nhanh',
  },
  pagination: {
    label: 'Phân trang',
    previous: 'Trước',
    next: 'Sau',
    page: 'Trang {page}',
    summary: 'Hiển thị {from}–{to} trên {total}',
    empty: 'Không có mục nào',
  },
  table: {
    actions: 'Thao tác',
    filters: 'Bộ lọc',
    clearFilters: 'Xoá bộ lọc',
    noMatch: 'Không có kết quả khớp bộ lọc',
    noMatchBody: 'Thử bỏ bớt điều kiện lọc.',
  },
  theme: {
    label: 'Giao diện',
    system: 'Theo hệ thống',
    light: 'Sáng',
    dark: 'Tối',
    current: 'Giao diện: {mode}. Bấm để đổi sang {next}',
  },
  notFound: {
    eyebrow: 'Lỗi 404',
    title: 'Không tìm thấy trang',
    body: 'Đường dẫn có thể đã thay đổi hoặc không còn tồn tại. Kiểm tra lại địa chỉ hoặc quay về trang chủ.',
  },
  forbidden: {
    eyebrow: 'Lỗi 403',
    title: 'Bạn không có quyền xem trang này',
    body: 'Trang này dành cho vai trò khác. Nếu bạn có nhiều vai trò, hãy đổi vai trò trong menu tài khoản.',
  },
  routeError: {
    eyebrow: 'Đã có lỗi',
    title: 'Trang gặp sự cố khi hiển thị',
    body: 'Lỗi đã được ghi nhận. Bạn thử tải lại trang; nếu vẫn lỗi, quay về trang chủ.',
  },
} as const
