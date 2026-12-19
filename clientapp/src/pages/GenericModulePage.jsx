/**
 * GenericModulePage.jsx — Trang quản trị động chuẩn hóa cho 110 phân hệ danh mục & nghiệp vụ mở rộng.
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'
import {
  buildCatalogMediaSvgDataUrl,
  classifyMediaUrl,
  loadLocalMediaBundle,
  resolveSafeMediaThumb,
  saveLocalMediaBundle,
  splitMediaUrls,
  uploadMediaFileToVault,
} from '../utils/attachmentPreview'

function detectMediaModule(mod) {
  if (!mod) return false
  if (mod.mediaEnabled) return true
  const id = String(mod.id || '').toLowerCase()
  if (/part|model|video|file|bulletin|library|image|car/.test(id)) return true
  return (mod.fields || []).some(f => /filepath|fileurl|avatar|image|video|attachment/i.test(f.name))
}

function getRowMediaScope(mod, row, rowKey = '') {
  const k = rowKey || getPropCI(row, mod?.keyParam) || getPropCI(row, 'partCode') || getPropCI(row, 'modelCode') || getPropCI(row, 'fileId') || ''
  return k ? `${mod?.id || 'mod'}:${String(k)}` : ''
}

function extractRowMedia(mod, row, rowKey = '') {
  const scope = getRowMediaScope(mod, row, rowKey)
  const saved = loadLocalMediaBundle(scope)
  const rawImgCandidates = [
    getPropCI(row, 'fileFullPathAvatar'),
    getPropCI(row, 'filePathAvatar'),
    getPropCI(row, 'imageUrl'),
    getPropCI(row, 'filePath'),
    getPropCI(row, 'fileUrlLocal'),
    getPropCI(row, 'fileUrlFS'),
    getPropCI(row, 'fileAttachmentBase64'),
  ].filter(Boolean)
  const rawVideoCandidates = [
    getPropCI(row, 'filePathVideo'),
    getPropCI(row, 'videoUrl'),
  ].filter(Boolean)

  const imgs = [...splitMediaUrls(saved.images)]
  const vids = [...splitMediaUrls(saved.videos)]
  const pdfs = [...splitMediaUrls(saved.pdfs)]

  for (const cand of [...rawImgCandidates, ...rawVideoCandidates]) {
    for (const u of splitMediaUrls(cand)) {
      const kind = classifyMediaUrl(u)
      if (kind === 'video' && !vids.includes(u)) vids.push(u)
      else if (kind === 'pdf' && !pdfs.includes(u)) pdfs.push(u)
      else if (kind === 'image' && !imgs.includes(u)) imgs.push(u)
    }
  }
  const title = getPropCI(row, 'vieName') || getPropCI(row, 'modelName') || getPropCI(row, 'fileFullName') || getPropCI(row, 'filePathVideoName') || getPropCI(row, 'productName') || mod?.title || 'MiniService'
  const code = rowKey || getPropCI(row, 'partCode') || getPropCI(row, 'modelCode') || getPropCI(row, 'fileId') || mod?.code || ''
  const thumbSrc = resolveSafeMediaThumb(imgs[0] || '', {
    title,
    code,
    subtitle: mod?.title || '',
    kind: mod?.mediaKind || (vids.length ? 'video' : pdfs.length ? 'file' : 'part')
  })
  return { scope, imgs, vids, pdfs, thumbSrc, title, code }
}

function detectPickerType(fieldName = '') {
  const n = fieldName.toLowerCase()
  if (n === 'dealercode' || n.endsWith('dealercode')) return 'dealer'
  if (n === 'cusid' || n === 'cuscode') return 'customer'
  if (n === 'carid') return 'customerCar'
  if (n === 'partcode' || n === 'partid') return 'part'
  if (n === 'sercode' || n === 'serid') return 'service'
  if (n === 'supplierid' || n === 'suppliercode') return 'supplier'
  if (n === 'cavityid' || n === 'cavityno') return 'cavity'
  if (n === 'modelcode' || n === 'modelid') return 'model'
  if (n === 'provincecode') return 'province'
  if (n === 'roid') return 'ro'
  if (n === 'stockoutorderid') return 'stockOutOrder'
  return null
}

export default function GenericModulePage() {
  const { moduleId } = useParams()
  const mod = useMemo(() => CATALOG_REGISTRY.find(x => x.id === moduleId) || CATALOG_REGISTRY[0], [moduleId])

  const defaultFiltersFor = (m) => {
    const out = {}
    if (m?.id === 'ser-payment') out.paymentDate = new Date().toISOString().slice(0, 10)
    return out
  }

  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [filters, setFilters] = useState(() => defaultFiltersFor(mod))
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [editModal, setEditModal] = useState(null)
  const [detailRow, setDetailRow] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }
  const prevModIdRef = useRef(null)
  const mountedPagerRef = useRef(false)
  const skipNextPageLoadRef = useRef(false)

  const load = async (p = page, f = filters, ps = pageSize) => {
    if (!mod || !mod.listPath) return
    setLoading(true)
    try {
      const merged = { ...defaultFiltersFor(mod), ...f }
      const r = await api.listUrl(mod.listPath, { ...merged, ft_PageIndex: p - 1, ft_PageSize: ps })
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message); setRows([]); setTotal(0) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    const isInitial = prevModIdRef.current === null
    prevModIdRef.current = mod?.id
    const initF = defaultFiltersFor(mod)
    if (!isInitial) {
      if (page !== 1) skipNextPageLoadRef.current = true
      setPage(1); setFilters(initF); setMsg(null); setEditModal(null); setDetailRow(null)
    }
    load(1, initF, pageSize)
  }, [mod?.id])

  useEffect(() => {
    if (!mountedPagerRef.current) {
      mountedPagerRef.current = true
      return
    }
    if (skipNextPageLoadRef.current) {
      skipNextPageLoadRef.current = false
      return
    }
    load(page, filters, pageSize)
  }, [page, pageSize])

  const isMediaModule = useMemo(() => detectMediaModule(mod), [mod])
  const [mediaVersion, setMediaVersion] = useState(0)

  const cols = useMemo(() => {
    if (rows.length > 0) {
      return Object.keys(rows[0]).filter(k => {
        const v = rows[0][k]
        if (v !== null && typeof v === 'object') return false
        return !['orgId', 'logLUDateTime', 'logLUBy', 'networkID'].includes(k)
      })
    }
    return mod ? mod.fields.map(f => f.name) : []
  }, [rows, mod])

  const getColLabel = (c) => {
    const fMeta = mod?.fields?.find(f => f.name.toLowerCase() === c.toLowerCase() || (f.csName && f.csName.toLowerCase() === c.toLowerCase()))
    return fMeta?.label || c
  }

  const displayCols = useMemo(() => cols.slice(0, 6), [cols])

  const modExport = useMemo(() => ({
    title: mod ? `${mod.title} (${mod.code})` : 'Danh mục Master',
    fileNameBase: mod?.code || 'MiniService-DanhMuc',
    onExportExcel: () => exportTableXlsx({
      title: mod?.title || 'Danh mục',
      sheetName: mod?.code || 'DanhMuc',
      fileName: mod?.code || 'DanhMuc',
      columns: cols.map(getColLabel),
      rows: rows.map(r => cols.map(c => r[c]))
    }),
    onExportPdf: () => exportTablePdf({
      title: mod?.title || 'Danh mục',
      sheetName: mod?.code || 'DanhMuc',
      fileName: mod?.code || 'DanhMuc',
      columns: cols.map(getColLabel),
      rows: rows.map(r => cols.map(c => r[c]))
    })
  }), [mod, cols, rows])
  useVinaPageExport(modExport, [modExport])

  if (!mod) return <div className="card">Không tìm thấy phân hệ.</div>

  const getRowKey = (row) => {
    const val = getPropCI(row, mod.keyParam)
    if (val !== undefined && val !== null && val !== '') return String(val)
    const firstKey = Object.keys(row).find(k => k.toLowerCase().endsWith('id') || k.toLowerCase().endsWith('code') || k.toLowerCase().endsWith('no'))
    return firstKey ? String(row[firstKey]) : ''
  }

  const doDelete = async (row) => {
    const k = getRowKey(row)
    if (!k || !mod.deletePath) return flash(false, 'Không xác định được khóa bản ghi để xóa.')
    try {
      const url = mod.deletePath.replace(/\{[^}]+\}/, encodeURIComponent(k))
      await api.deleteUrl(url)
      flash(true, `Đã xóa bản ghi ${k}!`)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const doAction = async (row, act) => {
    const k = getRowKey(row)
    try {
      const url = mod.path + '/' + act.sub.replace(/\{[^}]+\}/, encodeURIComponent(k))
      await api.postUrl(url, {})
      flash(true, `Đã thực hiện ${act.label} cho ${k}!`)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const canCreate = Boolean(mod.createPath && mod.fields.length > 0)
  const canEdit = Boolean(mod.updatePath && mod.fields.length > 0)
  const canDelete = Boolean(mod.deletePath)

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">{mod.title} <span className="pill">{mod.code}</span></h2>
          <div className="muted">Phân hệ: {mod.group} · Bấm vào dòng bất kỳ để xem chi tiết đầy đủ</div>
        </div>
        <div className="row">
          {canCreate && (
            <button className="btn sm" onClick={() => {
              const init = {}
              mod.fields.forEach(f => { init[f.name] = f.name.toLowerCase().includes('active') ? '1' : '' })
              setEditModal({ mode: 'create', row: init })
            }}>+ Thêm mới</button>
          )}
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        {(mod.filters.length > 0 ? mod.filters : [{ name: 'keyword', label: 'Từ khóa', type: 'text' }]).map(fl => {
          const ptype = detectPickerType(fl.name)
          if (ptype) {
            return (
              <div className="f-item" key={fl.name} style={{ minWidth: 190 }}>
                <PickerField label={fl.label} type={ptype} value={filters[fl.name] || ''}
                  onChange={v => setFilters(prev => ({ ...prev, [fl.name]: v }))} />
              </div>
            )
          }
          return (
            <div className="f-item" key={fl.name}>
              <label>{fl.label}</label>
              <input
                type={fl.type === 'date' ? 'date' : fl.type === 'month' ? 'month' : fl.type === 'number' ? 'number' : 'text'}
                value={filters[fl.name] || ''}
                onChange={e => setFilters(prev => ({ ...prev, [fl.name]: e.target.value }))}
                onKeyDown={e => e.key === 'Enter' && (setPage(1), load(1, filters))}
              />
            </div>
          )
        })}
        <button className="btn sm" onClick={() => { setPage(1); load(1, filters) }}>Tìm kiếm</button>
        <button className="btn gray sm" onClick={() => { setFilters({}); setPage(1); load(1, {}) }}>Làm mới</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              {isMediaModule && <th style={{ width: 62 }}>Ảnh</th>}
              {displayCols.map(c => <th key={c}>{getColLabel(c)}</th>)}
              {(canEdit || canDelete || mod.actions.length > 0) && <th>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={displayCols.length + (isMediaModule ? 2 : 1)} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={displayCols.length + (isMediaModule ? 2 : 1)} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu.</td></tr>}
            {!loading && rows.map((row, idx) => {
              const rKey = getRowKey(row)
              const mediaInfo = isMediaModule ? extractRowMedia(mod, row, rKey) : null
              return (
              <tr key={rKey + '_' + idx} className="clickable" onDoubleClick={() => setDetailRow(row)} title="Nhấp đúp để xem chi tiết">
                {isMediaModule && (
                  <td>
                    <img
                      src={mediaInfo.thumbSrc}
                      alt={mediaInfo.title}
                      style={{ width: 48, height: 34, objectFit: 'cover', borderRadius: 6, border: '1px solid var(--border)', display: 'block', background: '#f8fafc' }}
                      onError={(e) => {
                        e.currentTarget.onerror = null
                        e.currentTarget.src = buildCatalogMediaSvgDataUrl({ title: mediaInfo.title, code: mediaInfo.code, kind: mod?.mediaKind || 'part' })
                      }}
                    />
                  </td>
                )}
                {displayCols.map(c => {
                  const val = row[c]
                  if (c.toLowerCase().includes('status') || c.toLowerCase() === 'flagactive' || c.toLowerCase() === 'isactive') {
                    return <td key={c}><StatusBadge value={val} /></td>
                  }
                  return <td key={c} className={c.toLowerCase().endsWith('code') || c.toLowerCase().endsWith('no') ? 'mono' : ''}>{val === null || val === undefined || val === '' ? '—' : String(val)}</td>
                })}
                {(canEdit || canDelete || mod.actions.length > 0) && (
                  <td>
                    <div className="row" style={{ flexWrap: 'wrap', gap: 4 }} onClick={e => e.stopPropagation()}>
                      {canEdit && (
                        <button className="btn ghost xs" onClick={() => setEditModal({ mode: 'edit', row, key: rKey })}>Sửa</button>
                      )}
                      {mod.actions.map(act => (
                        <button key={act.sub} className="btn success xs" onClick={() => doAction(row, act)}>{act.label}</button>
                      ))}
                      {canDelete && (
                        <button className="btn danger xs" onClick={() => doDelete(row)}>Xóa</button>
                      )}
                    </div>
                  </td>
                )}
              </tr>
            )})}
          </tbody>
        </table>
      </div>
      <Pager
        page={page}
        pageSize={pageSize}
        total={total}
        onPage={setPage}
        onPageSize={s => { setPageSize(s); setPage(1) }}
      />

      {detailRow && (
        <Modal
          title={`Chi tiết — ${mod.title} (${getRowKey(detailRow) || 'Bản ghi'})`}
          size="wide"
          onClose={() => setDetailRow(null)}
          footer={
            <>
              {canEdit && (
                <button className="btn sm" onClick={() => { const r = detailRow; setDetailRow(null); setEditModal({ mode: 'edit', row: r, key: getRowKey(r) }) }}>
                  ✎ Chỉnh sửa
                </button>
              )}
              {mod.actions.map(act => (
                <button key={act.sub} className="btn success sm" onClick={() => { const r = detailRow; setDetailRow(null); doAction(r, act) }}>{act.label}</button>
              ))}
              {canDelete && (
                <button className="btn danger sm" onClick={() => { const r = detailRow; setDetailRow(null); doDelete(r) }}>× Xóa</button>
              )}
            </>
          }
        >
          <div className="dl">
            {Object.entries(detailRow)
              .filter(([_, v]) => v === null || typeof v !== 'object')
              .map(([k, v]) => {
                const fMeta = mod.fields.find(f => f.name.toLowerCase() === k.toLowerCase() || (f.csName && f.csName.toLowerCase() === k.toLowerCase()))
                const label = fMeta?.label || k
                const isStatus = k.toLowerCase().includes('status') || k.toLowerCase() === 'flagactive' || k.toLowerCase() === 'isactive'
                return (
                  <div className="dl-item" key={k}>
                    <span className="k">{label}</span>
                    <span className="v">{isStatus ? <StatusBadge value={v} /> : (v === null || v === undefined || v === '' ? '—' : String(v))}</span>
                  </div>
                )
              })}
          </div>
          <InlineMediaPanel
            mod={mod}
            row={detailRow}
            rowKey={getRowKey(detailRow)}
            onUpdated={() => setMediaVersion(v => v + 1)}
          />
        </Modal>
      )}

      {editModal && (
        <GenericEditModal
          mod={mod}
          mode={editModal.mode}
          initialRow={editModal.row}
          editKey={editModal.key}
          onClose={() => setEditModal(null)}
          onSaved={(text) => { setEditModal(null); flash(true, text); load(page, filters) }}
        />
      )}
    </div>
  )
}

function GenericEditModal({ mod, mode, initialRow, editKey, onClose, onSaved }) {
  const [form, setForm] = useState(() => {
    const obj = {}
    mod.fields.forEach(f => {
      const existing = getPropCI(initialRow, f.name) ?? getPropCI(initialRow, f.csName)
      obj[f.name] = existing !== undefined && existing !== null ? String(existing) : ''
    })
    return obj
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const initialMedia = useMemo(() => extractRowMedia(mod, initialRow, editKey), [mod, initialRow, editKey])
  const [mediaBundle, setMediaBundle] = useState(() => ({
    images: initialMedia.imgs.join('\n'),
    videos: initialMedia.vids.join('\n'),
    pdfs: initialMedia.pdfs.join('\n'),
  }))
  const [uploadBusy, setUploadBusy] = useState(false)

  const handleUploadMedia = async (file) => {
    if (!file) return
    setUploadBusy(true); setErr('')
    try {
      const up = await uploadMediaFileToVault(file, `${mod.code || 'catalog'}-${editKey || 'new'}`)
      setMediaBundle(prev => {
        const next = { ...prev }
        if (up.mediaType === 'video') next.videos = [...splitMediaUrls(prev.videos), up.url].join('\n')
        else if (up.mediaType === 'pdf') next.pdfs = [...splitMediaUrls(prev.pdfs), up.url].join('\n')
        else next.images = [...splitMediaUrls(prev.images), up.url].join('\n')
        return next
      })
      if (up.mediaType === 'video' && form.filePathVideo !== undefined) setForm(p => ({ ...p, filePathVideo: up.url }))
      else if (up.mediaType === 'image') {
        if (form.filePathAvatar !== undefined) setForm(p => ({ ...p, filePathAvatar: up.url }))
        else if (form.filePath !== undefined) setForm(p => ({ ...p, filePath: up.url }))
        else if (form.fileUrlLocal !== undefined) setForm(p => ({ ...p, fileUrlLocal: up.url }))
      } else if (up.mediaType === 'pdf' && form.fileUrlLocal !== undefined) {
        setForm(p => ({ ...p, fileUrlLocal: up.url }))
      }
    } catch (ex) {
      setErr(ex?.message || 'Tải tệp media thất bại.')
    } finally {
      setUploadBusy(false)
    }
  }

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const inner = {}
      mod.fields.forEach(f => {
        if (f.readOnly) return
        const raw = form[f.name]
        if (f.type === 'number') {
          if (raw !== '' && raw !== undefined) inner[f.csName || f.name] = Number(raw)
        } else if (f.type === 'checkbox') {
          inner[f.csName || f.name] = raw === 'true' || raw === true
        } else {
          if (raw !== '') inner[f.csName || f.name] = raw
        }
      })
      let payload = inner
      const shouldWrapKey = mod.wrapKey && (!mod.wrapCreateOnly || mode === 'create')
      if (mod.wrapArrayKey) {
        payload = { [mod.wrapArrayKey]: [inner] }
        if (Array.isArray(mod.wrapParentKeys)) {
          mod.wrapParentKeys.forEach(pk => { if (inner[pk] !== undefined) payload[pk] = inner[pk] })
        }
      } else if (shouldWrapKey) {
        payload = { [mod.wrapKey]: inner }
        if (mod.wrapFixed) Object.assign(payload, mod.wrapFixed)
      }
      if (mode === 'create') {
        await api.createUrl(mod.createPath, payload)
        saveLocalMediaBundle(getRowMediaScope(mod, inner, editKey), mediaBundle)
        onSaved(`Đã thêm mới ${mod.code} thành công!`)
      } else {
        await api.updateUrl(mod.updatePath, mod.updateMethod, payload)
        saveLocalMediaBundle(getRowMediaScope(mod, inner, editKey), mediaBundle)
        onSaved(`Đã cập nhật ${mod.code} (${editKey}) thành công!`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${mode === 'create' ? 'Thêm mới' : 'Cập nhật'} — ${mod.title} (${mod.code})`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="gen-edit-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu dữ liệu'}
          </button>
        </>
      }
    >
      <form id="gen-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          {mod.fields.filter(f => !f.readOnly || mode === 'edit').map(f => {
            const ptype = detectPickerType(f.name)
            const isKeyEdit = mode === 'edit' && f.name.toLowerCase() === mod.keyParam.toLowerCase()
            const isLocked = isKeyEdit || Boolean(f.readOnly)
            if (ptype && !isLocked) {
              return (
                <PickerField
                  key={f.name}
                  label={f.label}
                  type={ptype}
                  value={form[f.name]}
                  onChange={v => setForm(prev => ({ ...prev, [f.name]: v }))}
                />
              )
            }
            if (f.name.toLowerCase() === 'flagactive' || f.name.toLowerCase() === 'isactive') {
              return (
                <div key={f.name}>
                  <label>{f.label}</label>
                  <select disabled={Boolean(f.readOnly)} value={form[f.name] || '1'} onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}>
                    <option value="1">Hoạt động (1)</option>
                    <option value="0">Ngưng (0)</option>
                  </select>
                </div>
              )
            }
            return (
              <div key={f.name}>
                <label>{f.label}</label>
                <input
                  type={f.type === 'date' ? 'date' : f.type === 'month' ? 'month' : f.type === 'number' ? 'number' : 'text'}
                  step={f.type === 'number' ? 'any' : undefined}
                  readOnly={isLocked}
                  value={form[f.name] ?? ''}
                  onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
                />
              </div>
            )
          })}
        </div>
        <InlineMediaFieldsBlock
          title={initialMedia.title}
          code={editKey || initialMedia.code}
          mediaKind={mod?.mediaKind || 'part'}
          bundle={mediaBundle}
          onChange={setMediaBundle}
          onUploadFile={handleUploadMedia}
          uploadBusy={uploadBusy}
        />
      </form>
    </Modal>
  )
}

function InlineMediaFieldsBlock({ title, code, mediaKind, bundle, onChange, onUploadFile, uploadBusy }) {
  const imgs = splitMediaUrls(bundle.images)
  const vids = splitMediaUrls(bundle.videos)
  const pdfs = splitMediaUrls(bundle.pdfs)
  const thumb = resolveSafeMediaThumb(imgs[0] || '', { title, code, kind: mediaKind })

  return (
    <div style={{ marginTop: 14, padding: 12, border: '1px solid var(--border)', borderRadius: 10, background: 'var(--surface-subtle, #f8fafc)' }}>
      <div className="row" style={{ justifyContent: 'space-between', marginBottom: 8, flexWrap: 'wrap', gap: 8 }}>
        <strong style={{ fontSize: 13 }}>Tư liệu Ảnh / Video / PDF đính kèm</strong>
        <label className="btn ghost xs" style={{ cursor: 'pointer', margin: 0 }}>
          {uploadBusy ? 'Đang tải...' : '+ Tải tệp Ảnh / Video / PDF'}
          <input
            type="file"
            accept="image/*,video/mp4,video/webm,application/pdf"
            style={{ display: 'none' }}
            disabled={uploadBusy}
            onChange={e => { const f = e.target.files?.[0]; e.target.value = ''; if (f) onUploadFile?.(f) }}
          />
        </label>
      </div>
      <div className="form-grid" style={{ marginBottom: 10 }}>
        <div>
          <label>URL Ảnh (mỗi dòng 1 URL)</label>
          <textarea rows={2} value={bundle.images} onChange={e => onChange({ ...bundle, images: e.target.value })} placeholder="https://... hoặc data:image/..." />
        </div>
        <div>
          <label>URL Video (MP4 / WebM)</label>
          <textarea rows={2} value={bundle.videos} onChange={e => onChange({ ...bundle, videos: e.target.value })} placeholder="https://...mp4 hoặc /api/v1/vina-media/file/..." />
        </div>
        <div>
          <label>URL Tài liệu PDF</label>
          <textarea rows={2} value={bundle.pdfs} onChange={e => onChange({ ...bundle, pdfs: e.target.value })} placeholder="https://...pdf hoặc /api/v1/vina-media/file/..." />
        </div>
      </div>
      <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10, alignItems: 'flex-start' }}>
        <img
          src={thumb}
          alt={title || 'Ảnh đại diện'}
          style={{ width: 96, height: 64, objectFit: 'cover', borderRadius: 8, border: '1px solid var(--border)', background: '#fff' }}
          onError={(e) => {
            e.currentTarget.onerror = null
            e.currentTarget.src = buildCatalogMediaSvgDataUrl({ title, code, kind: mediaKind })
          }}
        />
        {imgs.slice(1, 5).map((u, idx) => (
          <img
            key={idx}
            src={resolveSafeMediaThumb(u, { title, code, kind: mediaKind })}
            alt={`${title || 'Ảnh'} ${idx + 2}`}
            style={{ width: 96, height: 64, objectFit: 'cover', borderRadius: 8, border: '1px solid var(--border)', background: '#fff' }}
          />
        ))}
        {vids.map((v, idx) => (
          <video key={idx} src={v} controls preload="metadata" style={{ width: 220, maxHeight: 130, borderRadius: 8, border: '1px solid var(--border)', background: '#0f172a' }} />
        ))}
        {pdfs.map((p, idx) => (
          <a key={idx} href={p} target="_blank" rel="noreferrer" className="btn ghost xs">
            📄 PDF #{idx + 1}
          </a>
        ))}
      </div>
    </div>
  )
}

function InlineMediaPanel({ mod, row, rowKey, onUpdated }) {
  const initial = useMemo(() => extractRowMedia(mod, row, rowKey), [mod, row, rowKey])
  const [bundle, setBundle] = useState(() => ({
    images: initial.imgs.join('\n'),
    videos: initial.vids.join('\n'),
    pdfs: initial.pdfs.join('\n'),
  }))
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    setBundle({
      images: initial.imgs.join('\n'),
      videos: initial.vids.join('\n'),
      pdfs: initial.pdfs.join('\n'),
    })
  }, [initial.scope])

  const persist = (next) => {
    setBundle(next)
    saveLocalMediaBundle(initial.scope, next)
    onUpdated?.()
  }

  const handleUpload = async (file) => {
    setBusy(true); setErr('')
    try {
      const up = await uploadMediaFileToVault(file, `${mod?.code || 'mod'}-${rowKey}`)
      const next = { ...bundle }
      if (up.mediaType === 'video') next.videos = [...splitMediaUrls(bundle.videos), up.url].join('\n')
      else if (up.mediaType === 'pdf') next.pdfs = [...splitMediaUrls(bundle.pdfs), up.url].join('\n')
      else next.images = [...splitMediaUrls(bundle.images), up.url].join('\n')
      persist(next)
    } catch (ex) {
      setErr(ex?.message || 'Không tải được tệp.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div>
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
      <InlineMediaFieldsBlock
        title={initial.title}
        code={initial.code}
        mediaKind={mod?.mediaKind || 'part'}
        bundle={bundle}
        onChange={persist}
        onUploadFile={handleUpload}
        uploadBusy={busy}
      />
    </div>
  )
}
