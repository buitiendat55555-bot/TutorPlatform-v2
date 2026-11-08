import { cn } from '@/lib/cn'

/** Minh hoạ nét đơn sắc: bàn học với đèn, chồng sách và vở mở (thay ảnh chụp tới GĐ8). */
export function DeskIllustration({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 480 320"
      className={cn('h-auto w-full max-w-md text-primary', className)}
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      {/* mặt bàn */}
      <path d="M24 250h432M60 250v52M420 250v52" />
      {/* đèn bàn */}
      <path d="M96 250h56M124 250V158l38-46" />
      <path d="M140 92l46 22-22 42-46-22z" fill="currentColor" fillOpacity=".12" />
      <path d="M170 152c10 18 6 40-6 54" opacity=".35" strokeDasharray="4 8" />
      {/* chồng sách */}
      <rect x="300" y="222" width="120" height="28" rx="3" />
      <rect x="310" y="196" width="104" height="26" rx="3" fill="currentColor" fillOpacity=".12" />
      <rect x="296" y="172" width="112" height="24" rx="3" />
      <path d="M320 230h70M326 205h50M312 180h60" opacity=".45" />
      {/* vở mở */}
      <path d="M186 248c22-10 46-12 66-4 20-8 44-6 66 4" />
      <path d="M186 248l8-46c20-8 40-8 58 2 18-10 38-10 58-2l8 46" />
      <path d="M252 204v40" />
      <path
        d="M204 216c12-4 24-4 36 0M206 228c10-3 20-3 30 0M266 216c12-4 24-4 36 0"
        opacity=".5"
      />
      {/* cốc */}
      <path d="M410 150h28v30c0 8-6 14-14 14s-14-6-14-14z" />
      <path d="M438 158c8 0 12 4 12 9s-4 9-12 9" />
    </svg>
  )
}

/** Minh hoạ nét đơn sắc: sổ ghi chép mở có trích dẫn đánh số — gợi trợ giảng AI dạng "sổ tay". */
export function NotebookIllustration({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 320 220"
      className={cn('h-auto w-full max-w-xs text-primary', className)}
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      {/* hai trang sổ */}
      <path d="M20 40c40-14 84-14 140 6v150c-56-20-100-20-140-6z" />
      <path d="M160 46c56-20 100-20 140-6v150c-40-14-84-14-140 6" />
      <path d="M160 46v150" />
      {/* gáy lò xo */}
      <path d="M156 64h8M156 92h8M156 120h8M156 148h8M156 176h8" opacity=".6" />
      {/* dòng chữ trang trái */}
      <path d="M40 72c28-6 64-6 100 2M40 94c28-6 64-6 100 2M40 116c22-4 50-4 76 0" opacity=".5" />
      {/* trích dẫn đánh số */}
      <rect x="40" y="136" width="22" height="18" rx="4" fill="currentColor" fillOpacity=".14" />
      <path d="M48 142v6" />
      <path d="M72 146c20-3 44-3 66 1" opacity=".5" />
      {/* trang phải: các bước giải */}
      <circle cx="190" cy="80" r="8" />
      <path d="M206 80h70" opacity=".5" />
      <circle cx="190" cy="112" r="8" />
      <path d="M206 112h58" opacity=".5" />
      <circle cx="190" cy="144" r="8" fill="currentColor" fillOpacity=".14" />
      <path d="M206 144h46" opacity=".5" />
      {/* bút chì */}
      <path d="M262 168l34-34 10 10-34 34-14 4z" />
      <path d="M290 140l10 10" />
    </svg>
  )
}
