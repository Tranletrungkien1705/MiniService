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
