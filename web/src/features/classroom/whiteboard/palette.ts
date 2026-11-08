/**
 * Bảng 6 màu nét vẽ cố định (thiết kế §4.16). Đây là **dữ liệu nét vẽ** gửi qua hub (`"#RRGGBB"`),
 * không phải màu giao diện, nên được phép mã hex (kế hoạch W10). Bảng trắng luôn nền giấy sáng ở
 * cả hai chế độ để nét đọc được như nhau ở hai phía.
 */
export const PALETTE = [
  { id: 'ink', hex: '#1B1F23' },
  { id: 'moss', hex: '#0F5C4D' },
  { id: 'clay', hex: '#C2612C' },
  { id: 'red', hex: '#B42318' },
  { id: 'blue', hex: '#1F5FA8' },
  { id: 'yellow', hex: '#D9A21B' },
] as const

export type PaletteId = (typeof PALETTE)[number]['id']

/** Màu giấy của bảng (vẽ nền canvas và nét tẩy). */
export const BOARD_PAPER = '#FFFFFF'
