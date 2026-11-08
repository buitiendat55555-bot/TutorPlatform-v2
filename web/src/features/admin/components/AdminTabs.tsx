import type { ReactNode } from 'react'

import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'

/**
 * Tab trạng thái dùng chung cho các trang admin (gạch dưới `primary`). Nội dung của tab đang chọn
 * nằm trong `TabsContent` để `aria-controls` của tab trỏ tới panel có thật (axe `aria-valid-attr-value`).
 */
export function StatusTabs<K extends string>({
  label,
  value,
  options,
  onChange,
  children,
}: {
  label: string
  value: K
  options: readonly { value: K; label: string }[]
  onChange: (value: K) => void
  children: ReactNode
}) {
  return (
    <Tabs value={value} onValueChange={(v) => onChange(v as K)}>
      <TabsList aria-label={label}>
        {options.map((o) => (
          <TabsTrigger key={o.value} value={o.value}>
            {o.label}
          </TabsTrigger>
        ))}
      </TabsList>
      <TabsContent value={value}>{children}</TabsContent>
    </Tabs>
  )
}
