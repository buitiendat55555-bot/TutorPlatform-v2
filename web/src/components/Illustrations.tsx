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

/**
 * Minh hoạ hero trang chủ: góc học tập cạnh cửa sổ — khung cửa, rèm, chậu cây, bàn với đèn,
 * laptop mở, chồng sách, cốc và ghế. Nét đơn sắc `primary`, mảng tô mờ 10–14 %, không gradient.
 */
export function StudyCornerIllustration({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 520 400"
      className={cn('h-auto w-full text-primary', className)}
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      {/* cửa sổ */}
      <rect x="150" y="28" width="236" height="188" rx="6" fill="currentColor" fillOpacity=".08" />
      <rect x="150" y="28" width="236" height="188" rx="6" />
      <path d="M268 28v188M150 122h236" />
      {/* nắng xiên qua cửa */}
      <path d="M176 48l62 62M214 48l40 40M176 86l24 24" opacity=".35" />
      {/* rèm bên phải */}
      <path d="M386 28c-18 36-18 120 0 188" />
      <path d="M404 28c14 40 14 136 0 188" />
      <path d="M386 28h18M386 216h18" />
      <path d="M392 90c6 20 6 40 0 60" opacity=".4" />
      {/* bệ cửa + cây */}
      <path d="M140 216h276" />
      <path d="M316 216v-26h30v26" />
      <path
        d="M331 190c-14-10-26-30-20-52 12 6 20 22 20 52z"
        fill="currentColor"
        fillOpacity=".14"
      />
      <path d="M331 190c12-8 26-24 20-46-12 6-18 20-20 46z" fill="currentColor" fillOpacity=".14" />
      <path d="M331 190v-40" opacity=".6" />
      {/* bàn */}
      <path d="M40 300h440" />
      <path d="M64 300v72M456 300v72M64 340h392" opacity=".7" />
      {/* đèn bàn */}
      <path d="M96 300v-98l30-36" />
      <path d="M112 156l54 24-22 42-54-24z" fill="currentColor" fillOpacity=".12" />
      <path d="M112 156l54 24-22 42-54-24z" />
      <path d="M150 220c14 20 10 46-6 64" opacity=".3" strokeDasharray="4 8" />
      <path d="M80 300h32" />
      {/* laptop mở */}
      <path d="M204 300l16-78h128l-10 78" fill="currentColor" fillOpacity=".06" />
      <path d="M204 300l16-78h128l-10 78z" />
      <path d="M190 300h164l-6 10H196z" />
      <path d="M236 240h74M232 256h48" opacity=".45" />
      <circle cx="270" cy="232" r="2" fill="currentColor" />
      {/* vở mở + bút */}
      <path d="M352 298c20-8 40-10 58-4 18-6 36-4 54 4" />
      <path d="M352 298l6-38c18-6 36-6 52 2 16-8 34-8 52-2l6 38" />
      <path d="M410 262v34" />
      <path
        d="M368 274c10-3 20-3 30 0M370 286c8-2 16-2 24 0M424 274c10-3 20-3 30 0M426 286c8-2 16-2 24 0"
        opacity=".5"
      />
      <path d="M452 236l30-30 8 8-30 30-12 4z" />
      <path d="M476 212l8 8" />
      {/* chồng sách bên trái laptop */}
      <rect x="130" y="276" width="56" height="24" rx="3" />
      <rect x="136" y="254" width="52" height="22" rx="3" fill="currentColor" fillOpacity=".12" />
      <path d="M142 288h30M146 265h28" opacity=".45" />
      {/* cốc */}
      <path d="M118 236h22v24c0 6-5 11-11 11s-11-5-11-11z" />
      <path d="M140 242c7 0 10 3 10 7s-3 7-10 7" />
      <path d="M124 224c0-4 4-6 4-10M132 224c0-4 4-6 4-10" opacity=".4" />
      {/* ghế */}
      <path d="M248 372v-40h40v40" />
      <path d="M248 332c0-14 8-22 20-22s20 8 20 22" />
      <path d="M254 316h28" opacity=".5" />
    </svg>
  )
}

/**
 * Minh hoạ nét đơn sắc: hai mảnh giấy ghi chú trao qua lại trên bàn (một tờ của học viên, một tờ
 * của gia sư) — dùng cho trạng thái "chưa chọn hội thoại" của tin nhắn. Không phải bong bóng chat.
 */
export function NotesExchangeIllustration({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 280 180"
      className={cn('h-auto w-full max-w-[15rem] text-primary', className)}
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      {/* mặt bàn */}
      <path d="M12 164h256" opacity=".5" />
      {/* tờ trái, hơi nghiêng */}
      <path d="M34 54l104-14 14 98-104 14z" />
      <path d="M54 72l62-8M57 92l62-8M60 112l40-5" opacity=".5" />
      {/* tờ phải chồng lên, góc gập */}
      <path d="M132 30h96l20 20v96H132z" fill="var(--surface)" />
      <path d="M228 30v20h20" />
      <path d="M150 62h68M150 82h76M150 102h52" opacity=".5" />
      <rect x="150" y="118" width="22" height="14" rx="3" fill="currentColor" fillOpacity=".14" />
      {/* bút */}
      <path d="M210 160l46-46 8 8-46 46-12 4z" />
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
