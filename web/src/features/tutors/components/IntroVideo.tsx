import { format, strings } from '@/lib/i18n/vi'

import { toVideoEmbed } from '../videoEmbed'

/**
 * Video giới thiệu (W13): chỉ nhúng khi URL là YouTube/Vimeo hợp lệ; `src` dựng lại từ ID, iframe
 * có `sandbox` và `referrerpolicy` chặt. URL không hợp lệ ⇒ không hiển thị gì.
 */
export function IntroVideo({ url, tutorName }: { url: string | null; tutorName: string }) {
  const embed = toVideoEmbed(url)
  if (!embed) return null
  return (
    <section aria-labelledby="intro-video-title" className="flex flex-col gap-4">
      <h2 id="intro-video-title" className="text-xl font-semibold text-foreground">
        {strings.public.profile.video}
      </h2>
      <div className="aspect-video w-full overflow-hidden rounded-card border border-border bg-muted">
        <iframe
          src={embed.embedUrl}
          title={format(strings.public.profile.videoTitle, { name: tutorName })}
          loading="lazy"
          className="size-full"
          sandbox="allow-scripts allow-same-origin allow-presentation"
          referrerPolicy="strict-origin-when-cross-origin"
          allow="fullscreen; picture-in-picture"
        />
      </div>
    </section>
  )
}
