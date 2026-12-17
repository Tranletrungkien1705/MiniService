/**
 * attachmentPreview.js — Tiện ích hiển thị & tải ảnh giám định / chứng từ bảo hành với Click-to-Zoom an toàn.
 */

export const ATTACHMENT_TYPE_LABELS = {
  RECEPTION: 'Ảnh tiếp nhận xe',
  BEFORE_REPAIR: 'Trước sửa chữa',
  INSURANCE: 'Giám định bảo hiểm',
  WARRANTY_PART: 'Phụ tùng lỗi (BH)',
  VIN_ODO: 'Số khung (VIN) & ODO',
  AFTER_REPAIR: 'Sau sửa chữa',
  RO: 'Chứng từ RO'
}

function escapeXml(str = '') {
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&apos;')
}

/**
 * Tạo ảnh minh họa SVG data URI rõ nét cho các bản ghi tệp ảnh chưa có binary file trên disk
 * để hiển thị sắc nét trong gallery & phóng to (Click-to-Zoom) mà không phát sinh lỗi 404.
 */
export function buildAttachmentSvgDataUrl(att = {}) {
  const typeCode = String(att.attachmentType || 'RO').toUpperCase()
  const typeLabel = ATTACHMENT_TYPE_LABELS[typeCode] || typeCode
  const fileName = String(att.imageName || 'chung-tu-xuong.jpg').slice(0, 44)
  const roNo = String(att.roNo || (att.roID ? `RO #${att.roID}` : 'MiniService 3S'))
  const remark = String(att.remark || 'Hồ sơ giám định kỹ thuật xưởng dịch vụ 3S').slice(0, 56)
  const palette = typeCode === 'INSURANCE'
    ? ['#0369a1', '#e0f2fe', '#0c4a6e']
    : typeCode === 'WARRANTY_PART'
      ? ['#b45309', '#fef3c7', '#78350f']
      : typeCode === 'AFTER_REPAIR'
        ? ['#047857', '#d1fae5', '#064e3b']
        : ['#00703c', '#ecfdf5', '#064e3b']

  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="640" height="400" viewBox="0 0 640 400">
  <defs>
    <linearGradient id="bg" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0%" stop-color="${palette[1]}"/>
      <stop offset="100%" stop-color="#f8fafc"/>
    </linearGradient>
  </defs>
  <rect width="640" height="400" fill="url(#bg)"/>
  <rect x="20" y="20" width="600" height="360" rx="16" fill="#ffffff" stroke="${palette[0]}" stroke-opacity="0.28" stroke-width="2"/>
  <rect x="20" y="20" width="600" height="58" rx="16" fill="${palette[0]}"/>
  <rect x="20" y="60" width="600" height="18" fill="${palette[0]}"/>
  <text x="42" y="55" fill="#ffffff" font-family="Segoe UI, Arial, sans-serif" font-size="18" font-weight="700">${escapeXml(typeLabel)}</text>
  <text x="598" y="55" text-anchor="end" fill="#e2e8f0" font-family="Consolas, monospace" font-size="14" font-weight="700">${escapeXml(roNo)}</text>
  <g transform="translate(260, 116)">
    <rect x="0" y="16" width="120" height="84" rx="12" fill="${palette[1]}" stroke="${palette[0]}" stroke-width="2.5"/>
    <circle cx="60" cy="58" r="22" fill="none" stroke="${palette[0]}" stroke-width="3"/>
    <circle cx="60" cy="58" r="8" fill="${palette[0]}"/>
    <rect x="38" y="4" width="44" height="14" rx="5" fill="${palette[0]}"/>
    <circle cx="98" cy="34" r="5" fill="${palette[0]}"/>
  </g>
  <text x="320" y="256" text-anchor="middle" fill="#0f172a" font-family="Consolas, monospace" font-size="17" font-weight="700">${escapeXml(fileName)}</text>
  <text x="320" y="286" text-anchor="middle" fill="#475569" font-family="Segoe UI, Arial, sans-serif" font-size="13.5">${escapeXml(remark)}</text>
  <rect x="190" y="314" width="260" height="32" rx="16" fill="${palette[1]}" stroke="${palette[0]}" stroke-opacity="0.35"/>
  <text x="320" y="335" text-anchor="middle" fill="${palette[2]}" font-family="Segoe UI, Arial, sans-serif" font-size="12.5" font-weight="700">Nhấp để phóng to hồ sơ giám định</text>
</svg>`
  return `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`
}

export function resolveAttachmentImageSrc(att = {}) {
  const path = String(att.imagePath || '').trim()
  if (/^data:image\//i.test(path) || /^https?:\/\//i.test(path)) {
    return path
  }
  return buildAttachmentSvgDataUrl(att)
}

/**
 * Đọc tệp ảnh người dùng chọn và nén nhẹ về JPEG data URL (<= 1080px) để lưu trực tiếp qua SerROAttachment API.
 */
export function readImageFileAsDataUrl(file, maxDim = 1080) {
  return new Promise((resolve, reject) => {
    if (!file) return reject(new Error('Chưa chọn tệp ảnh.'))
    const reader = new FileReader()
    reader.onerror = () => reject(new Error('Không đọc được tệp ảnh.'))
    reader.onload = () => {
      const rawUrl = String(reader.result || '')
      if (!file.type.startsWith('image/') || file.type === 'image/svg+xml') {
        return resolve(rawUrl)
      }
      const img = new Image()
      img.onload = () => {
        const scale = Math.min(1, maxDim / Math.max(img.width || 1, img.height || 1))
        const w = Math.max(1, Math.round((img.width || 1) * scale))
        const h = Math.max(1, Math.round((img.height || 1) * scale))
        const canvas = document.createElement('canvas')
        canvas.width = w
        canvas.height = h
        const ctx = canvas.getContext('2d')
        if (!ctx) return resolve(rawUrl)
        ctx.drawImage(img, 0, 0, w, h)
        try {
          resolve(canvas.toDataURL('image/jpeg', 0.82))
        } catch {
          resolve(rawUrl)
        }
      }
      img.onerror = () => resolve(rawUrl)
      img.src = rawUrl
    }
    reader.readAsDataURL(file)
  })
}

export const MEDIA_URL_SPLIT_RE = /(?:\r?\n|;\s*(?=https?:|data:|\/)|,\s*(?=https?:|data:|\/))/i

export function splitMediaUrls(raw) {
  if (!raw) return []
  if (Array.isArray(raw)) return raw.map(x => String(x || '').trim()).filter(Boolean)
  const s = String(raw).trim()
  if (!s) return []
  return s.split(MEDIA_URL_SPLIT_RE).map(x => x.trim()).filter(Boolean)
}

export function classifyMediaUrl(url = '') {
  const u = String(url || '').trim()
  if (!u) return 'other'
  if (/^data:video\//i.test(u) || /\.(mp4|webm|ogg|mov)(\?|$)/i.test(u)) return 'video'
  if (/^data:application\/pdf/i.test(u) || /\.pdf(\?|$)/i.test(u)) return 'pdf'
  if (/^data:image\//i.test(u) || /^blob:/i.test(u) || /\.(png|jpe?g|gif|webp|svg|bmp)(\?|$)/i.test(u) || /^\/api\/v1\/(media|vina-media)\//i.test(u)) return 'image'
  return 'other'
}

export function buildCatalogMediaSvgDataUrl({ title = 'MiniService', code = '', subtitle = '', kind = 'part' } = {}) {
  const badge = kind === 'model' ? 'MODEL 3S' : kind === 'video' ? 'VIDEO KTV' : kind === 'file' ? 'TÀI LIỆU' : 'PHỤ TÙNG'
  const palette = kind === 'model'
    ? ['#0369a1', '#e0f2fe', '#0c4a6e']
    : kind === 'video'
      ? ['#7c3aed', '#f5f3ff', '#4c1d95']
      : kind === 'file'
        ? ['#b45309', '#fef3c7', '#78350f']
        : ['#00703c', '#ecfdf5', '#064e3b']
  const shortTitle = String(title || 'Hồ sơ kỹ thuật').slice(0, 26)
  const shortCode = String(code || '3S').slice(0, 18)
  const shortSub = String(subtitle || 'VinaCore Service Pro').slice(0, 32)
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="320" height="200" viewBox="0 0 320 200">
  <defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0%" stop-color="${palette[1]}"/><stop offset="100%" stop-color="#ffffff"/></linearGradient></defs>
  <rect width="320" height="200" rx="14" fill="url(#g)" stroke="${palette[0]}" stroke-opacity="0.28" stroke-width="2"/>
  <rect x="0" y="0" width="320" height="38" rx="14" fill="${palette[0]}"/>
  <rect x="0" y="24" width="320" height="14" fill="${palette[0]}"/>
  <text x="14" y="24" fill="#ffffff" font-family="Segoe UI, Arial, sans-serif" font-size="12" font-weight="700">${escapeXml(badge)}</text>
  <text x="306" y="24" text-anchor="end" fill="#e2e8f0" font-family="Consolas, monospace" font-size="11" font-weight="700">${escapeXml(shortCode)}</text>
  <circle cx="48" cy="100" r="24" fill="${palette[1]}" stroke="${palette[0]}" stroke-width="2.2"/>
  <path d="M36 100h24M48 88v24" stroke="${palette[0]}" stroke-width="2.5" stroke-linecap="round"/>
  <text x="86" y="94" fill="#0f172a" font-family="Segoe UI, Arial, sans-serif" font-size="14" font-weight="700">${escapeXml(shortTitle)}</text>
  <text x="86" y="116" fill="#475569" font-family="Segoe UI, Arial, sans-serif" font-size="11.5">${escapeXml(shortSub)}</text>
  <rect x="14" y="154" width="292" height="28" rx="8" fill="${palette[1]}"/>
  <text x="160" y="172" text-anchor="middle" fill="${palette[2]}" font-family="Segoe UI, Arial, sans-serif" font-size="11" font-weight="700">MiniService 3S · Ảnh/Video/PDF đính kèm</text>
</svg>`
  return `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`
}

export function resolveSafeMediaThumb(candidateUrl, fallbackMeta = {}) {
  const urls = splitMediaUrls(candidateUrl)
  const validImg = urls.find(u => /^data:image\//i.test(u) || /^blob:/i.test(u) || /^https?:\/\//i.test(u) || /^\/api\/v1\/(media|vina-media)\//i.test(u))
  return validImg || buildCatalogMediaSvgDataUrl(fallbackMeta)
}

export async function uploadMediaFileToVault(file, fallbackTitle = 'media') {
  if (!file) throw new Error('Chưa chọn tệp.')
  const fd = new FormData()
  fd.append('file', file)
  fd.append('title', fallbackTitle || file.name)
  try {
    const res = await fetch('/api/v1/vina-media/upload', {
      method: 'POST',
      credentials: 'include',
      body: fd
    })
    if (res.ok) {
      const json = await res.json().catch(() => ({}))
      if (json?.url) return { url: json.url, mediaType: json.mediaType || classifyMediaUrl(file.name), name: file.name }
    }
  } catch (err) {
    console.warn('[attachmentPreview] Server upload unavailable, falling back to inline preview:', err)
  }
  if (file.type.startsWith('image/')) {
    const dataUrl = await readImageFileAsDataUrl(file, 1080)
    return { url: dataUrl, mediaType: 'image', name: file.name }
  }
  const dataUrl = await new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onerror = () => reject(new Error('Không đọc được tệp đã chọn.'))
    reader.onload = () => resolve(String(reader.result || ''))
    reader.readAsDataURL(file)
  })
  return { url: dataUrl, mediaType: classifyMediaUrl(file.type.includes('pdf') ? '.pdf' : file.name), name: file.name }
}

const LOCAL_MEDIA_PREFIX = 'msv_mod_media_v1:'

export function loadLocalMediaBundle(scopeKey) {
  if (!scopeKey) return { images: '', videos: '', pdfs: '' }
  try {
    const raw = window.localStorage.getItem(LOCAL_MEDIA_PREFIX + scopeKey)
    if (!raw) return { images: '', videos: '', pdfs: '' }
    const parsed = JSON.parse(raw)
    return {
      images: String(parsed?.images || ''),
      videos: String(parsed?.videos || ''),
      pdfs: String(parsed?.pdfs || ''),
    }
  } catch {
    return { images: '', videos: '', pdfs: '' }
  }
}

export function saveLocalMediaBundle(scopeKey, bundle) {
  if (!scopeKey) return
  try {
    window.localStorage.setItem(LOCAL_MEDIA_PREFIX + scopeKey, JSON.stringify({
      images: String(bundle?.images || ''),
      videos: String(bundle?.videos || ''),
      pdfs: String(bundle?.pdfs || ''),
    }))
  } catch (err) {
    console.warn('[attachmentPreview] Failed to persist local media bundle:', err)
  }
}
