import React, { useEffect, useState } from 'react'
import { Flash } from './UiKit'
import { MEDIA_ACCEPT } from '../vinacore-ui'
import { addMedia, emptyBundle, isImageUrl, removeMedia, splitMediaUrls, uploadMediaFile } from '../utils/attachmentPreview'

/** Ảnh thật của bản ghi; chưa có hoặc hỏng thì nói rõ, không vẽ ảnh giả. */
export function MediaThumb({ src, alt = '', width = 48, height = 34, fill = false, ...rest }) {
  const [broken, setBroken] = useState(false)
  useEffect(() => setBroken(false), [src])
  const size = fill ? { width: '100%', height: '100%' } : { width, height }
  if (!src || broken) {
    const text = broken ? 'Ảnh hỏng' : 'Chưa có ảnh'
    const small = !fill && width < 80
    return (
      <span className="msv-noimg" style={size} title={text} role="img" aria-label={`${alt ? `${alt}: ` : ''}${text}`}>
        <svg width={small ? 16 : 24} height={small ? 16 : 24} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <rect x="3" y="4" width="18" height="16" rx="2" /><circle cx="9" cy="10" r="1.8" /><path d="m4 18 5-5 4 4 3-3 4 4" />{broken && <path d="M3 3l18 18" />}
        </svg>
        {!small && text}
      </span>
    )
  }
  return <img src={src} alt={alt} loading="lazy" className="msv-img" style={size} onError={() => setBroken(true)} {...rest} />
}

/** Ảnh, video, PDF gắn với một bản ghi. onChange nhận bộ mới; ném lỗi thì hiện lỗi và giữ bộ cũ. */
export function MediaFields({ title = 'Ảnh, video và PDF', name = '', bundle = emptyBundle, onChange, onUploaded }) {
  const [status, setStatus] = useState('')
  const [err, setErr] = useState('')
  const [link, setLink] = useState('')
  const busy = status !== ''

  const run = async (label, fn) => {
    setErr(''); setStatus(label)
    try { await fn() } catch (ex) { setErr(ex.message) } finally { setStatus('') }
  }
  const upload = (files) => run('Đang tải...', async () => {
    let next = bundle
    const failed = []
    for (const file of files) {
      try {
        const saved = await uploadMediaFile(file, name || file.name, (p) => setStatus(`${file.name}: ${p}%`))
        next = addMedia(next, saved.url, saved.mediaType)
        onUploaded?.(saved)
      } catch (ex) { failed.push(`${file.name}: ${ex.message}`) }
    }
    if (next !== bundle) await onChange(next)
    if (failed.length) throw new Error(failed.join(' '))
  })
  const addLink = () => run('Đang lưu...', async () => {
    const url = link.trim()
    if (!/^https:\/\/\S+$/i.test(url)) throw new Error('Liên kết phải bắt đầu bằng https://')
    await onChange(addMedia(bundle, url))
    setLink('')
  })
  const remove = (url) => run('Đang lưu...', () => onChange(removeMedia(bundle, url)))

  const RemoveButton = ({ url, label }) => (
    <button type="button" className="msv-media-x" disabled={busy} onClick={() => remove(url)} aria-label={`Bỏ ${label}`} title={`Bỏ ${label}`}>×</button>
  )
  const images = splitMediaUrls(bundle.images)
  return (
    <div className="msv-media">
      <div className="row" style={{ justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
        <strong>{title}</strong>
        <label className={`btn ghost xs${busy ? ' is-busy' : ''}`} style={{ cursor: 'pointer', margin: 0 }}>
          {status || 'Tải tệp lên'}
          <input
            type="file" multiple accept={MEDIA_ACCEPT} disabled={busy} className="msv-file"
            onChange={(e) => { const files = [...e.target.files]; e.target.value = ''; if (files.length) upload(files) }}
          />
        </label>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
      <div className="msv-media-list">
        {images.length === 0 && <MediaThumb alt={name} width={112} height={76} />}
        {images.map((url, i) => (
          <div key={url} className="msv-media-item">
            <MediaThumb src={isImageUrl(url) ? url : ''} alt={`${name || 'Ảnh'} ${i + 1}`} width={112} height={76} data-zoomable="1" data-zoom-title={name} />
            <RemoveButton url={url} label={`ảnh ${i + 1}`} />
          </div>
        ))}
        {splitMediaUrls(bundle.videos).map((url, i) => (
          <div key={url} className="msv-media-item">
            <video src={url} controls preload="metadata" />
            <RemoveButton url={url} label={`video ${i + 1}`} />
          </div>
        ))}
        {splitMediaUrls(bundle.pdfs).map((url, i) => (
          <div key={url} className="msv-media-item">
            <a href={url} target="_blank" rel="noreferrer" className="btn ghost xs">PDF {i + 1}</a>
            <RemoveButton url={url} label={`PDF ${i + 1}`} />
          </div>
        ))}
      </div>
      <div className="row" style={{ gap: 8 }}>
        <input
          type="url" value={link} aria-label="Liên kết ảnh, video hoặc PDF" placeholder="Hoặc dán liên kết https://"
          onChange={(e) => setLink(e.target.value)}
          onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); addLink() } }}
        />
        <button type="button" className="btn ghost xs" disabled={busy || !link.trim()} onClick={addLink}>Thêm</button>
      </div>
    </div>
  )
}
