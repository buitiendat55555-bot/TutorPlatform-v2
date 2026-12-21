/** 1 250 000 → "1,3 tr"; 45 000 → "45 N". Nhãn trục gọn, giá trị đầy đủ nằm ở tooltip và bảng. */
export function compactVnd(n: number): string {
  if (n >= 1_000_000_000)
    return `${(n / 1_000_000_000).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tỷ`
  if (n >= 1_000_000)
    return `${(n / 1_000_000).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tr`
  if (n >= 1_000) return `${Math.round(n / 1_000).toLocaleString('vi-VN')} N`
  return n.toLocaleString('vi-VN')
}

/** Mức trục "đẹp" (1–2–5 × 10ⁿ) để 4 vạch chia phủ giá trị lớn nhất. */
export function niceMax(max: number): number {
  if (max <= 0) return 1
  const step = max / 4
  const pow = 10 ** Math.floor(Math.log10(step))
  const nice = [1, 2, 2.5, 5, 10].find((m) => m * pow >= step) ?? 10
  return nice * pow * 4
}
