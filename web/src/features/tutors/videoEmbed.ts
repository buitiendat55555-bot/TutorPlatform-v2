/**
 * Video giới thiệu (W13): chỉ nhúng YouTube/Vimeo khi URL khớp whitelist; URL nhúng được **dựng
 * lại từ ID** (không chèn nguyên văn URL người dùng nhập vào `src` của iframe).
 */
const YOUTUBE_HOSTS = new Set(['youtube.com', 'www.youtube.com', 'm.youtube.com'])
const VIMEO_HOSTS = new Set(['vimeo.com', 'www.vimeo.com', 'player.vimeo.com'])
const YOUTUBE_ID = /^[A-Za-z0-9_-]{6,64}$/
const VIMEO_ID = /^\d{3,15}$/

export interface VideoEmbed {
  provider: 'youtube' | 'vimeo'
  embedUrl: string
}

export function toVideoEmbed(raw: string | null | undefined): VideoEmbed | null {
  if (!raw) return null
  let url: URL
  try {
    url = new URL(raw.trim())
  } catch {
    return null
  }
  if (url.protocol !== 'https:' || url.username || url.password || url.port) return null
  const host = url.hostname.toLowerCase()
  const parts = url.pathname.split('/').filter(Boolean)

  let youtubeId: string | null = null
  if (host === 'youtu.be') youtubeId = parts[0] ?? null
  else if (YOUTUBE_HOSTS.has(host)) {
    if (parts[0] === 'watch') youtubeId = url.searchParams.get('v')
    else if (parts[0] === 'embed' || parts[0] === 'shorts' || parts[0] === 'live')
      youtubeId = parts[1] ?? null
  }
  if (youtubeId !== null) {
    return YOUTUBE_ID.test(youtubeId)
      ? { provider: 'youtube', embedUrl: `https://www.youtube-nocookie.com/embed/${youtubeId}` }
      : null
  }

  if (VIMEO_HOSTS.has(host)) {
    const id =
      host === 'player.vimeo.com' ? (parts[0] === 'video' ? parts[1] : undefined) : parts[0]
    return id && VIMEO_ID.test(id)
      ? { provider: 'vimeo', embedUrl: `https://player.vimeo.com/video/${id}` }
      : null
  }
  return null
}
