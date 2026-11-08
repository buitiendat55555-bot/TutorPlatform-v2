import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs'

/** Tab trạng thái dùng chung cho các trang admin (gạch dưới `primary`). */
export function StatusTabs<K extends string>({
  label,
  value,
  options,
  onChange,
}: {
  label: string
  value: K
  options: readonly { value: K; label: string }[]
  onChange: (value: K) => void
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
    </Tabs>
  )
}
