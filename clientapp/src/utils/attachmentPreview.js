/**
 * attachmentPreview.js — Ảnh, video, PDF của MiniService. Mọi tệp nằm trong kho ảnh của máy chủ.
 */
import { useCallback, useEffect, useState } from 'react'
import { apiFetch, getSession } from '../api'
import { uploadVinaMedia } from '../vinacore-ui/media/vinaMedia.js'

export const ATTACHMENT_TYPE_LABELS = {
  RECEPTION: 'Ảnh tiếp nhận xe',
  BEFORE_REPAIR: 'Trước sửa chữa',
  INSURANCE: 'Giám định bảo hiểm',
  WARRANTY_PART: 'Phụ tùng lỗi (BH)',
  VIN_ODO: 'Số khung (VIN) & ODO',
  AFTER_REPAIR: 'Sau sửa chữa',
  RO: 'Chứng từ RO'
}

const MEDIA_URL_SPLIT_RE = /(?:\r?\n|;\s*(?=https?:|data:|\/)|,\s*(?=https?:|data:|\/))/i

export function splitMediaUrls(raw) {
  return String(raw || '').split(MEDIA_URL_SPLIT_RE).map(x => x.trim()).filter(Boolean)
}

export const isImageUrl = (url) => /^(data:image\/|https?:\/\/|\/api\/v1\/(vina-)?media\/)/i.test(String(url || ''))

/** Địa chỉ ảnh thật của hồ sơ; hồ sơ cũ chỉ có tên tệp thì trả chuỗi rỗng. */
export function resolveAttachmentImageSrc(att = {}) {
  const path = String(att.imagePath || '').trim()
  return isImageUrl(path) ? path : ''
}

export function classifyMediaUrl(url = '') {
  const u = String(url).trim()
  if (/^data:video\//i.test(u) || /\.(mp4|webm|ogg|mov)(\?|$)/i.test(u)) return 'video'
  if (/^data:application\/pdf/i.test(u) || /\.pdf(\?|$)/i.test(u)) return 'pdf'
  return isImageUrl(u) ? 'image' : 'other'
}

export function uploadMediaFile(file, title, onProgress) {
  const token = getSession()?.token
  return uploadVinaMedia(file, { title, onProgress, headers: token ? { Authorization: `Bearer ${token}` } : null })
}

export const emptyBundle = Object.freeze({ images: '', videos: '', pdfs: '' })
const FIELD = { video: 'videos', pdf: 'pdfs' }

export function addMedia(bundle, url, mediaType = classifyMediaUrl(url)) {
  const field = FIELD[mediaType] || 'images'
  return { ...bundle, [field]: [...new Set([...splitMediaUrls(bundle[field]), url])].join('\n') }
}

export function removeMedia(bundle, url) {
  const drop = (raw) => splitMediaUrls(raw).filter(u => u !== url).join('\n')
  return { images: drop(bundle.images), videos: drop(bundle.videos), pdfs: drop(bundle.pdfs) }
}

/* ── Ảnh gắn với bản ghi danh mục, khóa "phân hệ:mã" (ảnh chung) hoặc "phân hệ:đại lý:mã" ── */
const cache = new Map()
const loaded = new Set()

export const mediaScope = (moduleId, dealerCode, code) => code ? [moduleId, dealerCode, code].filter(Boolean).join(':') : ''

export function getMediaBundle(scope) {
  const [moduleId, , ...code] = scope.split(':')
  return cache.get(scope) || (code.length ? cache.get(`${moduleId}:${code.join(':')}`) : null) || emptyBundle
}

export async function saveMediaBundle(scope, bundle) {
  if (!scope) throw new Error('Bản ghi chưa có mã nên chưa gắn được ảnh.')
  // Chưa biết bản ghi đang có ảnh gì mà ghi thì mất ảnh cũ.
  if (!loaded.has(scope.split(':')[0])) throw new Error('danh sách ảnh chưa tải xong, hãy thử lại sau ít giây.')
  await apiFetch(`/vina-media/bundles?key=${encodeURIComponent(scope)}`, { method: 'PUT', body: bundle })
  cache.set(scope, bundle)
}

async function fetchBundles(moduleId) {
  const res = await apiFetch(`/vina-media/bundles?prefix=${encodeURIComponent(`${moduleId}:`)}`)
  for (const key of [...cache.keys()]) if (key.startsWith(`${moduleId}:`)) cache.delete(key)
  for (const [key, value] of Object.entries(res?.items || {})) {
    cache.set(key, { images: value.images || '', videos: value.videos || '', pdfs: value.pdfs || '' })
  }
  loaded.add(moduleId)
}

// Bản cũ giữ ảnh trong trình duyệt: chuyển lên kho một lần, lưu xong mới xóa bản trong máy.
const LEGACY_PREFIX = 'msv_mod_media_v1:'

async function moveLegacyBundles(moduleId) {
  const keys = Object.keys(window.localStorage).filter(k => k.startsWith(`${LEGACY_PREFIX}${moduleId}:`))
  const dealer = getSession()?.dealerCode?.toUpperCase()
  for (const key of keys) {
    const code = key.slice(LEGACY_PREFIX.length + moduleId.length + 1)
    const scope = mediaScope(moduleId, dealer && dealer !== 'HTC' ? dealer : '', code)
    const old = JSON.parse(window.localStorage.getItem(key) || '{}')
    let next = getMediaBundle(scope)
    for (const [field, type] of [['images', 'image'], ['videos', 'video'], ['pdfs', 'pdf']]) {
      for (const url of splitMediaUrls(old[field])) {
        if (/^data:/i.test(url)) {
          const blob = await (await fetch(url)).blob()
          const ext = (blob.type.split('/')[1] || 'bin').replace('svg+xml', 'svg').replace('jpeg', 'jpg')
          const saved = await uploadMediaFile(new File([blob], `${code}.${ext}`, { type: blob.type }), code)
          next = addMedia(next, saved.url, saved.mediaType)
        } else if (/^(https:|\/api\/)/i.test(url)) {
          next = addMedia(next, url, type)
        }
      }
    }
    if (next !== emptyBundle) await saveMediaBundle(scope, next)
    window.localStorage.removeItem(key)
  }
}

/** Nạp ảnh của một phân hệ; version đổi mỗi khi có ảnh mới để bảng vẽ lại. */
export function useMediaBundles(moduleId) {
  const [state, setState] = useState({ version: 0, error: '' })
  const refresh = useCallback(() => setState(s => ({ version: s.version + 1, error: s.error })), [])
  useEffect(() => {
    if (!moduleId) return undefined
    let alive = true
    const done = (error) => { if (alive) setState(s => ({ version: s.version + 1, error })) }
    fetchBundles(moduleId)
      .then(() => { done(''); return moveLegacyBundles(moduleId).then(() => done(''), (e) => done(`Ảnh cũ trong máy chưa chuyển lên kho được: ${e.message}`)) })
      .catch((e) => done(`Chưa tải được ảnh: ${e.message}`))
    return () => { alive = false }
  }, [moduleId])
  const clearError = useCallback(() => setState(s => ({ ...s, error: '' })), [])
  return { ...state, refresh, clearError }
}
