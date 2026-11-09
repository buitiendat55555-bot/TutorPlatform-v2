/** Minh hoạ nét đơn sắc `primary` cho trạng thái rỗng của trợ giảng (≤ 160px, skill mục 6). */
export function NotebookIllustration() {
  return (
    <svg
      viewBox="0 0 160 120"
      className="h-auto w-36 text-primary"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <rect x="34" y="16" width="70" height="90" rx="6" />
      <path d="M46 16v90" />
      <path d="M56 36h36M56 48h36M56 60h26" opacity=".55" />
      <path d="M116 30l16 16-40 40-20 4 4-20z" />
      <path d="M110 36l16 16" />
    </svg>
  )
}

/** Chồng sách (trang tài liệu rỗng). */
export function BooksIllustration() {
  return (
    <svg
      viewBox="0 0 160 120"
      className="h-auto w-36 text-primary"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <rect x="30" y="80" width="100" height="16" rx="3" />
      <rect x="38" y="62" width="88" height="18" rx="3" />
      <rect x="34" y="44" width="80" height="18" rx="3" />
      <path d="M46 44v18M56 62v18M44 80v16" opacity=".55" />
      <path d="M120 20v24M108 32h24" opacity=".7" />
    </svg>
  )
}
