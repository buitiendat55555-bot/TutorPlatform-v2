import '@tanstack/react-query'

declare module '@tanstack/react-query' {
  interface Register {
    mutationMeta: {
      /** Không hiện toast lỗi mặc định (mutation tự hiển thị lỗi trong form). */
      silent?: boolean
    }
  }
}
