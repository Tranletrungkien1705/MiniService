/**
 * GenericModulePage.jsx — Trang quản trị động chuẩn hóa cho 110 phân hệ danh mục & nghiệp vụ mở rộng.
 */
import React, { useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import ServiceStatusBoard, { SERVICE_STATUS_PATH, SERVICE_STATUS_VIEW, statusBoardView, statusListOwner, statusListCurrent, statusBoardCurrent, statusBoardSnapshot, statusLocalMarker, sameStatusMarker, statusSafeDealer } from './ServiceStatusBoard'
import { api, exportTablePdf, exportTableXlsx, todayIso } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'
import { exportCell, fieldLabel, formatCell } from '../utils/reportFields'
import { useVinaPageExport } from '../vinacore-ui'
import { MediaFields, MediaThumb } from '../components/MediaThumb'
import { addMedia, classifyMediaUrl, emptyBundle, getMediaBundle, isImageUrl, mediaScope, saveMediaBundle, splitMediaUrls, useMediaBundles } from '../utils/attachmentPreview'

// Nhãn và mức nguy hiểm của nút nghiệp vụ, tra theo phần đường dẫn đã bỏ tham số.
const ACTION_INFO = {
  'send-dl': { label: 'Gửi đề nghị' }, confirm: { label: 'Xác nhận' }, cancel: { label: 'Hủy', danger: true },
  'approve-hq': { label: 'Hãng duyệt' }, active: { label: 'Kích hoạt' }, delete: { label: 'Xóa', danger: true },
  'create-soo': { label: 'Tạo lệnh xuất' }, 'convert-ro': { label: 'Chuyển thành RO' }, reject: { label: 'Hủy phiếu', danger: true },
  'reject-dl': { label: 'Hủy lệnh', danger: true }, executing: { label: 'Bắt đầu thực hiện' }, pending: { label: 'Về chờ xử lý' },
  finished: { label: 'Hoàn tất' }, 'send-tst': { label: 'Gửi TST' }, copy: { label: 'Nhân bản' }, 'create-ro': { label: 'Tạo RO' },
  'service-items-status': { label: 'Cập nhật hạng mục' }, 'stockout-order': { label: 'Tạo lệnh xuất kho' }, 'approve-dl': { label: 'Duyệt' },
}
const actionInfo = (act) => {
  const key = act.sub.replace(/\{[^}]*\}/g, '').replace(/^\/|\/$/g, '')
  const known = ACTION_INFO[key]
  return { danger: known?.danger, label: known && (act.label === key || act.label.startsWith('{')) ? known.label : act.label }
}

// Phân hệ có dòng phụ tùng: khóa danh sách khi gửi và các cột nhập trên từng dòng.
const LINE_CONFIG = {
  'ser-inv-stock-adj': { key: 'Details', cols: [{ k: 'Quantity', l: 'SL chuyển' }, { k: 'InStockLocationId', l: 'Chuyển tới vị trí', location: true }] },
  'ser-order-part': { key: 'Lst_Ser_Order_PartDtl', cols: [{ k: 'QtyOrd', l: 'SL đặt' }, { k: 'QtyAppr', l: 'SL duyệt', approveOnly: true, from: 'QtyOrd' }, { k: 'Price', l: 'Giá mua', from: 'cost' }, { k: 'VAT', l: 'VAT%', from: 'vat' }] },
  'ser-inv-stock-out-order': { key: 'Details', cols: [{ k: 'OrderQuantity', l: 'SL yêu cầu' }, { k: 'Price', l: 'Đơn giá', from: 'price' }, { k: 'VAT', l: 'VAT%', from: 'vat' }] },
  'ser-inv-quote': { key: 'Lst_Ser_Inv_QuotePartItems', cols: [{ k: 'Quantity', l: 'Số lượng' }, { k: 'Price', l: 'Đơn giá', from: 'price' }, { k: 'DiscountRate', l: 'Giảm %' }, { k: 'VAT', l: 'VAT%', from: 'vat' }] },
  'ser-supplier-payment': { key: 'Lst_Ser_SupplierPaymentDtl', picker: 'stockInLine', keep: ['StockInID', 'StockInNo', 'LocationID'], cols: [{ k: 'QtyPay', l: 'SL trả' }] },
}
const lineFrom = (cfg, r) => {
  const line = { PartID: getPropCI(r, 'partID'), partCode: getPropCI(r, 'partCode') ?? getPropCI(r, 'part_PartCode'), vieName: getPropCI(r, 'vieName') ?? getPropCI(r, 'part_VieName') }
  ;(cfg.keep || []).forEach(k => { line[k] = getPropCI(r, k) })
  return line
}
const STATUS_TEXT = /^(status|orderPartStatus|supplierPaymentStatus)(Text|Name)$/i
// Chứng từ có màn lập riêng: nút Thêm mới dẫn sang đó.
const CREATE_AT = { 'ser-inv-stockin': '/inventory-stock?tab=stockin', 'ser-inv-stockout': '/inventory-stock?tab=stockout', 'ser-ro-warranty-report': '/warranty/new' }
// requiredFilter có thể ghi nhiều ô cách nhau bằng dấu |, chỉ cần nhập một ô.
const missingFilter = (m, f) => Boolean(m?.requiredFilter) && !m.requiredFilter.split('|').some(k => f[k])

function detectMediaModule(mod) {
  if (!mod) return false
  if (mod.mediaEnabled) return true
  const id = String(mod.id || '').toLowerCase()
  if (/part|model|video|file|bulletin|library|image|car/.test(id)) return true
  return (mod.fields || []).some(f => /filepath|fileurl|avatar|image|video|attachment/i.test(f.name))
}

function getRowMediaScope(mod, row, rowKey = '') {
  // Phụ tùng khóa theo mã để màn này và màn Tồn kho dùng chung một ảnh.
  const partCode = mod?.id === 'ser-mst-part' ? getPropCI(row, 'partCode') : ''
  const code = partCode || rowKey || getPropCI(row, mod?.keyParam) || getPropCI(row, 'partCode') || getPropCI(row, 'modelCode') || getPropCI(row, 'fileId')
  return mediaScope(mod?.id || 'mod', String(getPropCI(row, 'dealerCode') || '').toUpperCase(), code ? String(code) : '')
}

const MEDIA_FIELDS = ['fileFullPathAvatar', 'filePathAvatar', 'imageUrl', 'filePath', 'fileUrlLocal', 'fileUrlFS', 'fileAttachmentBase64', 'filePathVideo', 'videoUrl']

function extractRowMedia(mod, row, rowKey = '') {
  const scope = getRowMediaScope(mod, row, rowKey)
  const saved = scope ? getMediaBundle(scope) : emptyBundle
  let bundle = saved
  for (const url of MEDIA_FIELDS.flatMap(f => splitMediaUrls(getPropCI(row, f)))) {
    const kind = classifyMediaUrl(url)
    const known = [saved.images, saved.videos, saved.pdfs].some(x => splitMediaUrls(x).includes(url))
    if (kind !== 'other' && !known) bundle = addMedia(bundle, url, kind)
  }
  const title = getPropCI(row, 'vieName') || getPropCI(row, 'modelName') || getPropCI(row, 'fileFullName') || getPropCI(row, 'filePathVideoName') || getPropCI(row, 'productName') || mod?.title || ''
  return { scope, bundle, thumb: splitMediaUrls(bundle.images).find(isImageUrl) || '', title }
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
  const loc = useLocation()
  const navigate = useNavigate()
  const statusOwner = moduleId === 'status-service-admin' && statusListOwner(loc.pathname, loc.search, loc.hash)
  const boardView = statusOwner && statusBoardView(loc.pathname, loc.search, loc.hash)
  const [pickFor, setPickFor] = useState(null)
  const mod = useMemo(() => CATALOG_REGISTRY.find(x => x.id === moduleId) || CATALOG_REGISTRY[0], [moduleId])

  const defaultFiltersFor = (m) => {
    const out = {}
    if (m?.id === 'ser-payment') out.paymentDate = todayIso()
    // Báo cáo bảo hành Hãng bắt buộc khoảng ngày: mặc định từ đầu tháng đến nay.
    if (/^ser-ro-warranty-report-(htc|htmv)/.test(m?.id || '')) { out.fromDate = `${todayIso().slice(0, 8)}01`; out.toDate = todayIso() }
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
  const [confirm, setConfirm] = useState(null)

  const flash = (ok, text) => { const m = { ok, text }; setMsg(m); if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 4000) }
  const reqRef = useRef(0)
  const [applied, setApplied] = useState({})
  const prevModIdRef = useRef(null)
  const mountedPagerRef = useRef(false)
  const skipNextPageLoadRef = useRef(false)
  const boardEpoch = useRef(0)
  const boardReceipt = useRef(null)
  const boardRequest = useRef(null)
  const [boardState, setBoardState] = useState(null)
  const statusExport = useRef(false)
  const [statusExportBusy, setStatusExportBusy] = useState(false)
  const invalidateBoard = () => {
    boardEpoch.current += 1
    boardReceipt.current = null
    setBoardState(prev => prev ? { request: prev.request, phase: 'held' } : null)
  }
  useLayoutEffect(() => {
    boardEpoch.current += 1
    boardReceipt.current = null
    boardRequest.current = null
    setBoardState(null)
    if (loc.pathname !== SERVICE_STATUS_PATH) return
    const storage = event => { if (event.key === 'miniservice_session_v1' || event.key === null) invalidateBoard() }
    const visibility = () => { if (document.hidden) invalidateBoard() }
    window.addEventListener('storage', storage)
    window.addEventListener('vina:auth-changed', invalidateBoard)
    window.addEventListener('pagehide', invalidateBoard)
    document.addEventListener('visibilitychange', visibility)
    return () => {
      boardEpoch.current += 1
      boardReceipt.current = null
      boardRequest.current = null
      window.removeEventListener('storage', storage)
      window.removeEventListener('vina:auth-changed', invalidateBoard)
      window.removeEventListener('pagehide', invalidateBoard)
      document.removeEventListener('visibilitychange', visibility)
    }
  }, [loc.pathname])
  useLayoutEffect(() => {
    if (!boardView) return
    setDetailRow(null); setEditModal(null); setConfirm(null); setPickFor(null)
  }, [boardView])
  useLayoutEffect(() => {
    if (loc.pathname === SERVICE_STATUS_PATH && !statusOwner) invalidateBoard()
  }, [statusOwner])
  const boardCurrent = () => {
    const receipt = boardReceipt.current
    return Boolean(receipt && receipt.epoch === boardEpoch.current && receipt.id === reqRef.current &&
      boardState?.request?.page === page && boardState.request.size === pageSize &&
      boardState.request.dealer === String(applied.dealerCode ?? '').trim() &&
      statusListCurrent() && !document.hidden && sameStatusMarker(receipt.marker, statusLocalMarker()))
  }
  useEffect(() => {
    if (!boardView) return
    const tick = () => { if (boardReceipt.current && !boardCurrent()) invalidateBoard() }
    tick()
    const timer = window.setInterval(tick, 500)
    return () => window.clearInterval(timer)
  }, [boardView, boardState, page, pageSize, applied])

  const load = async (p = page, f = filters, ps = pageSize) => {
    if (!mod || !mod.listPath) return
    if (missingFilter(mod, f)) { setRows([]); setTotal(0); return }
    const id = ++reqRef.current
    setLoading(true)
    const merged = { ...defaultFiltersFor(mod), ...f }
    // Board is a local projection of the same list request, never an extra native call or a new authority.
    const dealer = merged.dealerCode ?? ''
    const statusRequest = statusOwner && statusListCurrent() ? { page: p, size: ps, dealer: typeof dealer === 'string' ? dealer.trim() : null } : null
    const localOwner = statusRequest ? { id, epoch: boardEpoch.current, marker: statusLocalMarker() } : null
    if (statusRequest) {
      boardRequest.current = statusRequest
      boardReceipt.current = null
      setBoardState({ request: statusRequest, phase: 'loading' })
    }
    const currentStatusRead = () => localOwner && localOwner.id === reqRef.current && localOwner.epoch === boardEpoch.current &&
      statusListCurrent() && !document.hidden && sameStatusMarker(localOwner.marker, statusLocalMarker())
    try {
      const r = await api.listUrl(mod.listPath, { ...merged, ft_PageIndex: p - 1, ft_PageSize: ps })
      if (id !== reqRef.current) return
      setRows(r.items); setTotal(r.total); setApplied(merged)
      if (statusRequest && currentStatusRead()) {
        const snapshot = statusBoardSnapshot(r.raw, statusRequest)
        if (snapshot) boardReceipt.current = localOwner
        setBoardState(snapshot ? { request: statusRequest, phase: 'ready', snapshot } : { request: statusRequest, phase: 'held' })
      } else if (statusRequest && localOwner.epoch === boardEpoch.current) setBoardState({ request: statusRequest, phase: 'held' })
    } catch (e) {
      if (id === reqRef.current) {
        flash(false, e.message); setRows([]); setTotal(0)
        if (statusRequest && localOwner.epoch === boardEpoch.current) setBoardState({ request: statusRequest, phase: 'error' })
      }
    } finally { if (id === reqRef.current) setLoading(false) }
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
  const media = useMediaBundles(isMediaModule ? mod?.id : '')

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
    return fMeta?.label || (STATUS_TEXT.test(c) ? 'Trạng thái' : fieldLabel(c) || c)
  }

  const displayCols = useMemo(() => {
    // Phân hệ khai báo columns thì hiện đúng các cột đó (vd. công nợ phải thấy số còn nợ).
    if (mod?.columns) return mod.columns
    const first = cols.slice(0, 6)
    // Chứng từ kho luôn hiện trạng thái, kể cả khi cột đó nằm ngoài 6 cột đầu.
    const st = (LINE_CONFIG[mod?.id] || CREATE_AT[mod?.id]) && cols.find(c => STATUS_TEXT.test(c))
    return st && !first.includes(st) ? [...first.slice(0, 5), st] : first
  }, [cols, mod])

  // Xuất đúng bộ lọc đang xem nhưng lấy mọi trang, không chỉ trang hiện tại.
  const exportAll = async (send, cell) => {
    const statusExportCall = mod?.id === 'status-service-admin'
    const blockedByBoard = () => statusExportCall && statusBoardCurrent()
    if (blockedByBoard() || (statusExportCall && statusExport.current)) return false
    if (statusExportCall) { statusExport.current = true; setStatusExportBusy(true) }
    const MAX = 10000
    try {
      const f = { ...defaultFiltersFor(mod), ...applied }   // bộ lọc đã bấm Tìm, đúng với bảng đang xem
      let size = 500, all = [], want = Infinity
      for (let p = 0; all.length < Math.min(want, MAX); p++) {
        if (blockedByBoard()) return false
        const r = await api.listUrl(mod.listPath, { ...f, ft_PageIndex: p, ft_PageSize: size })
        if (!r.items.length) break
        if (p === 0) { want = r.total; size = Math.min(size, r.items.length) }   // máy chủ có thể giới hạn cỡ trang nhỏ hơn
        all = all.concat(r.items)
      }
      if (want > MAX) flash(false, `Danh sách có ${want.toLocaleString('vi-VN')} dòng, tệp chỉ gồm ${MAX.toLocaleString('vi-VN')} dòng đầu. Lọc bớt rồi xuất tiếp.`)
      if (blockedByBoard()) return false
      await send({
        title: mod?.title || 'Danh mục', sheetName: mod?.code || 'DanhMuc', fileName: mod?.code || 'DanhMuc',
        columns: cols.map(getColLabel), rows: all.slice(0, MAX).map(r => cols.map(c => cell(c, r[c])))
      })
    } catch (e) { flash(false, e.message || 'Không xuất được tệp.') }
    finally { if (statusExportCall) { statusExport.current = false; setStatusExportBusy(false) } }
  }

  const modExport = useMemo(() => ({
    title: mod ? mod.title : 'Danh mục Master',
    fileNameBase: mod?.code || 'MiniService-DanhMuc',
    onExportExcel: () => exportAll(exportTableXlsx, exportCell),
    onExportPdf: () => exportAll(exportTablePdf, formatCell)
  }), [mod, cols, rows, applied])
  useVinaPageExport(boardView ? null : modExport, [modExport, boardView])

  if (!mod) return <div className="card">Không tìm thấy phân hệ.</div>

  const getRowKey = (row) => {
    const val = getPropCI(row, mod.keyParam)
    if (val !== undefined && val !== null && val !== '') return String(val)
    const firstKey = Object.keys(row).find(k => k.toLowerCase().endsWith('id') || k.toLowerCase().endsWith('code') || k.toLowerCase().endsWith('no'))
    return firstKey ? String(row[firstKey]) : ''
  }

  // Tên để người dùng nhận ra bản ghi: số chứng từ, hoặc mã kèm tên; không chỉ hiện ID.
  const getRowName = (row) => {
    const no = Object.keys(row).find(k => /^(stock|ro|quote|order|app|cam|claim|row|reqPart|bulletin|supplierPay|servicePackage|receptionF|inContract).*No$/i.test(k) && row[k])
    if (no) return row[no]
    const nm = Object.keys(row).find(k => /name$/i.test(k) && !/dealer|user/i.test(k) && row[k])
    return [getRowKey(row), nm && row[nm]].filter((v, i, a) => v && a.indexOf(v) === i).join(' · ')
  }

  // Khóa để ghi/xóa phải đúng tên trong đường dẫn (hoặc keyParam); không đoán theo cột có đuôi "id".
  const fillKey = (template, row) => {
    const name = /\{(\w+)/.exec(template)?.[1]
    const val = getPropCI(row, name) ?? getPropCI(row, mod.keyParam)
    if (val === undefined || val === null || val === '') throw new Error(`Bản ghi không có mã ${name}, không thực hiện được thao tác này.`)
    return template.replace(/\{[^}]+\}/, encodeURIComponent(String(val)))
  }

  const actionsOf = (row) => mod.actions.filter(a => !a.when || Object.entries(a.when).every(([f, vals]) => vals.includes(String(getPropCI(row, f) ?? ''))))

  const doDelete = async (row) => {
    const k = getRowKey(row)
    try {
      const url = fillKey(mod.deletePath, row)
      await api.deleteUrl(url)
      flash(true, `Đã xóa ${getRowName(row) || k}.`)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const startAction = (row, act) => { setMsg(null); return act.form ? setEditModal({ mode: 'edit', row, key: getRowKey(row), act })
    : act.pick ? setPickFor({ row, act }) : setConfirm({ row, act }) }

  const doAction = async (row, act, body = {}) => {
    const k = getRowKey(row)
    try {
      const url = mod.path + '/' + (act.sub.includes('{') ? fillKey(act.sub, row) : act.sub)
      const own = act.bodyKey && !act.pick ? { [act.bodyKey]: act.bodyNumber ? Number(k) : getPropCI(row, mod.keyParam) ?? k } : {}
      const r = await api.postUrl(url, { ...own, ...body })
      flash(true, r?.message && r.message !== 'OK' ? r.message : `${actionInfo(act).label} ${getRowName(row) || k}: đã xong.`)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const canCreate = Boolean(mod.createPath && mod.fields.length > 0)
  const canEdit = Boolean(mod.updatePath && mod.fields.length > 0)
  const canDelete = Boolean(mod.deletePath)

  if (boardView) return <ServiceStatusBoard state={boardState} current={boardCurrent()} busy={loading || statusExportBusy}
    onBack={() => navigate(SERVICE_STATUS_PATH)}
    onReload={() => {
      const target = boardRequest.current
      if (!statusBoardCurrent() || loading || statusExport.current || !target || statusSafeDealer(target.dealer) === null) return
      load(target.page, { dealerCode: target.dealer }, target.size)
    }} />

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">{mod.title} <span className="pill">{mod.code}</span></h2>
          <div className="muted">Phân hệ: {mod.group} · Nhấp đúp vào dòng để xem đầy đủ</div>
        </div>
        <div className="row">
          {statusOwner && loc.search === '' && <button type="button" className="msv-status-board-entry btn gray sm"
            disabled={statusExportBusy || String(filters.dealerCode ?? '').trim() !== String(applied.dealerCode ?? '').trim()}
            onClick={() => { if (statusListCurrent() && !statusExport.current) navigate(SERVICE_STATUS_PATH + SERVICE_STATUS_VIEW) }}>Xem tiến độ xưởng</button>}
          {canCreate && (
            <button className="btn sm" onClick={() => {
              if (CREATE_AT[mod.id]) return navigate(CREATE_AT[mod.id])
              const init = {}
              mod.fields.forEach(f => { init[f.name] = f.name.toLowerCase().includes('active') ? '1' : '' })
              setEditModal({ mode: 'create', row: init })
            }}>+ Thêm mới</button>
          )}
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />
      <Flash msg={media.error ? { ok: false, text: media.error } : null} onClose={media.clearError} />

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
        <button className="btn gray sm" onClick={() => { const f0 = defaultFiltersFor(mod); setFilters(f0); setPage(1); load(1, f0) }}>Làm mới</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              {isMediaModule && <th style={{ width: 62 }}>Ảnh</th>}
              {displayCols.map(c => <th key={c} className={typeof rows[0]?.[c] === 'number' ? 'right' : ''}>{getColLabel(c)}</th>)}
              {(canEdit || canDelete || mod.actions.length > 0) && <th>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={displayCols.length + (isMediaModule ? 2 : 1)} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={displayCols.length + (isMediaModule ? 2 : 1)} className="center muted" style={{ padding: 20 }}>{missingFilter(mod, filters) ? `Nhập ${mod.requiredFilter.split('|').map(k => mod.filters.find(x => x.name === k)?.label || k).join(' hoặc ')} rồi bấm Tìm kiếm.` : 'Chưa có dữ liệu.'}</td></tr>}
            {!loading && rows.map((row, idx) => {
              const rKey = getRowKey(row)
              const mediaInfo = isMediaModule ? extractRowMedia(mod, row, rKey) : null
              return (
              <tr key={rKey + '_' + idx} className="clickable" data-no-row-detail="true" onDoubleClick={() => setDetailRow(row)} title="Nhấp đúp để xem chi tiết">
                {isMediaModule && (
                  <td>
                    <MediaThumb src={mediaInfo.thumb} alt={mediaInfo.title} data-zoomable="1" data-zoom-title={mediaInfo.title} />
                  </td>
                )}
                {displayCols.map(c => {
                  const val = row[c]
                  if (c.toLowerCase().includes('status') || c.toLowerCase() === 'flagactive' || c.toLowerCase() === 'isactive') {
                    return <td key={c}><StatusBadge value={val} /></td>
                  }
                  return <td key={c} className={typeof val === 'number' ? 'right tnum' : c.toLowerCase().endsWith('code') || c.toLowerCase().endsWith('no') ? 'mono' : ''}>{formatCell(c, val)}</td>
                })}
                {(canEdit || canDelete || mod.actions.length > 0) && (
                  <td>
                    <div className="row" style={{ flexWrap: 'wrap', gap: 4 }} onClick={e => e.stopPropagation()}>
                      {canEdit && (
                        <button className="btn ghost xs" onClick={() => setEditModal({ mode: 'edit', row, key: rKey })}>Sửa</button>
                      )}
                      {actionsOf(row).map(act => (
                        <button key={act.sub} className={`btn ${actionInfo(act).danger ? 'danger' : 'success'} xs`} onClick={() => startAction(row, act)}>{actionInfo(act).label}</button>
                      ))}
                      {canDelete && (
                        <button className="btn danger xs" onClick={() => setConfirm({ row })}>Xóa</button>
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
              {actionsOf(detailRow).map(act => (
                <button key={act.sub} className={`btn ${actionInfo(act).danger ? 'danger' : 'success'} sm`} onClick={() => { const r = detailRow; setDetailRow(null); startAction(r, act) }}>{actionInfo(act).label}</button>
              ))}
              {canDelete && (
                <button className="btn danger sm" onClick={() => { const r = detailRow; setDetailRow(null); setConfirm({ row: r }) }}>× Xóa</button>
              )}
            </>
          }
        >
          <div className="dl">
            {Object.entries(detailRow)
              .filter(([_, v]) => v === null || typeof v !== 'object')
              .map(([k, v]) => {
                const fMeta = mod.fields.find(f => f.name.toLowerCase() === k.toLowerCase() || (f.csName && f.csName.toLowerCase() === k.toLowerCase()))
                const label = fMeta?.label || fieldLabel(k) || k
                const isStatus = k.toLowerCase().includes('status') || k.toLowerCase() === 'flagactive' || k.toLowerCase() === 'isactive'
                return (
                  <div className="dl-item" key={k}>
                    <span className="k">{label}</span>
                    <span className="v">{isStatus ? <StatusBadge value={v} /> : formatCell(k, v)}</span>
                  </div>
                )
              })}
          </div>
          <InlineMediaPanel
            mod={mod}
            row={detailRow}
            rowKey={getRowKey(detailRow)}
            onUpdated={media.refresh}
          />
        </Modal>
      )}

      {confirm && (
        <ConfirmModal
          title={confirm.act ? actionInfo(confirm.act).label : 'Xóa bản ghi'}
          target={`${mod.title}: ${getRowName(confirm.row) || 'bản ghi này'}${confirm.act ? '' : '. Không lấy lại được sau khi xóa.'}`}
          danger={confirm.act ? actionInfo(confirm.act).danger : true}
          okLabel={confirm.act && actionInfo(confirm.act).label}
          inputs={confirm.act?.inputs}
          onClose={() => setConfirm(null)}
          onOk={body => { const c = confirm; setConfirm(null); return c.act ? doAction(c.row, c.act, body) : doDelete(c.row) }}
        />
      )}
      {pickFor && (
        <PopupPickerModal type={pickFor.act.pick} title={pickFor.act.pickTitle} onClose={() => setPickFor(null)}
          onSelect={r => { setPickFor(null); doAction(pickFor.row, pickFor.act, { [pickFor.act.bodyKey]: Number(getPropCI(r, pickFor.act.pickField)) }) }} />
      )}
      {editModal && (
        <GenericEditModal
          mod={mod}
          act={editModal.act}
          mode={editModal.mode}
          initialRow={editModal.row}
          editKey={editModal.key}
          onClose={() => setEditModal(null)}
          onSaved={(text, ok = true) => { setEditModal(null); flash(ok, text); load(page, filters) }}
        />
      )}
    </div>
  )
}

export function ConfirmModal({ title, target, danger, okLabel, inputs = [], onClose, onOk }) {
  const [body, setBody] = useState({})
  return (
    <Modal title={title} size="sm" onClose={onClose} footer={
      <>
        <button type="button" className="btn gray" onClick={onClose}>Không</button>
        <button type="submit" form="msv-confirm" className={`btn ${danger ? 'danger' : ''}`}>{okLabel || (danger ? 'Xóa' : 'Thực hiện')}</button>
      </>
    }>
      <form id="msv-confirm" onSubmit={e => { e.preventDefault(); onOk(body) }}>
        <p>{target}</p>
        {inputs.map(f => (
          <div key={f.name} style={{ marginBottom: 10 }}>
            <label>{f.label}{f.required ? ' *' : ''}</label>
            {f.type === 'number'
              ? <input type="number" min="0.1" step="any" required={f.required} value={body[f.name] || ''} onChange={e => setBody({ ...body, [f.name]: e.target.value })} />
              : <textarea rows={2} required={f.required} value={body[f.name] || ''} onChange={e => setBody({ ...body, [f.name]: e.target.value })} />}
          </div>
        ))}
      </form>
    </Modal>
  )
}

function GenericEditModal({ mod, act, mode, initialRow, editKey, onClose, onSaved }) {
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
  const lineCfg = LINE_CONFIG[mod.id]
  const lineCols = (lineCfg?.cols || []).filter(c => act || !c.approveOnly)
  const [lines, setLines] = useState([])
  const [linePicker, setLinePicker] = useState(false)
  const [locations, setLocations] = useState([])
  // Khối dòng nhập bằng chữ: khi sửa phải nạp dòng đang có, nếu không sẽ lưu thiếu.
  useEffect(() => {
    const f = mode === 'edit' && mod.fields.find(x => x.loadPath !== undefined)
    if (!f) return
    api.getUrl([mod.path, f.loadPath, encodeURIComponent(editKey)].filter(Boolean).join('/')).then(d => {
      const rows = getPropCI(d, f.csName) || []
      setForm(p => p[f.name] ? p : { ...p, [f.name]: rows.map(r => f.cols.map(c => getPropCI(r, c) ?? '').join('; ')).join('\n') })
    }).catch(e => setErr(e.message))
  }, [])
  useEffect(() => {
    if (!lineCfg) return
    if (lineCols.some(c => c.location)) api.listUrl('/ser-mst-location/search-dl', { isActive: '1', ft_PageIndex: 0, ft_PageSize: 500 }).then(r => setLocations(r.items)).catch(e => setErr(e.message))
    if (mode === 'edit') {
      api.getUrl(`${mod.path}/${encodeURIComponent(editKey)}`).then(d => setLines((getPropCI(d, lineCfg.key) || []).map(r => {
        const line = lineFrom(lineCfg, r)
        lineCols.forEach(c => { line[c.k] = (c.approveOnly && !(Number(getPropCI(r, c.k)) > 0) ? getPropCI(r, c.from) : getPropCI(r, c.k)) ?? '' })
        return line
      }))).catch(e => setErr(e.message))
    }
  }, [])
  const setLine = (i, patch) => setLines(p => p.map((x, j) => j === i ? { ...x, ...patch } : x))
  const initialMedia = useMemo(() => extractRowMedia(mod, initialRow, editKey), [mod, initialRow, editKey])
  const [mediaBundle, setMediaBundle] = useState(initialMedia.bundle)

  // Trường đường dẫn có sẵn của phân hệ giữ địa chỉ tệp vừa tải.
  const fillPathField = (saved) => {
    const names = saved.mediaType === 'video' ? ['filePathVideo'] : saved.mediaType === 'pdf' ? ['fileUrlLocal'] : ['filePathAvatar', 'filePath', 'fileUrlLocal']
    const target = names.find(n => form[n] !== undefined)
    if (target) setForm(p => ({ ...p, [target]: saved.url }))
  }

  // Bản ghi đã lưu xong; ảnh hỏng thì nói rõ phần ảnh, không báo hỏng cả bản ghi.
  const finish = async (inner, text) => {
    try {
      if (mediaBundle !== initialMedia.bundle) await saveMediaBundle(getRowMediaScope(mod, { ...initialRow, ...inner }, editKey), mediaBundle)
      onSaved(text)
    } catch (ex) { onSaved(`Đã lưu ${mod.code}, nhưng ảnh chưa gắn được: ${ex.message}`, false) }
  }

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (lineCfg && lines.length === 0) return setErr('Chọn ít nhất 1 phụ tùng.')
    const bad = lineCfg && lines.find(l => !(Number(l[lineCols[0].k]) > 0))
    if (bad) return setErr(`${lineCols[0].l} của ${bad.partCode} phải lớn hơn 0.`)
    setSaving(true)
    try {
      const inner = {}
      const lists = {}
      mod.fields.forEach(f => {
        if (f.readOnly) return
        if (f.type === 'lines') { // mỗi dòng một phần tử, các cột cách nhau bằng dấu ;
          const lines = (form[f.name] || '').split('\n').map(x => x.trim()).filter(Boolean)
          if (lines.length) lists[f.csName] = lines.map(l => Object.fromEntries(l.split(';').map((v, i) => [f.cols[i], v.trim()]).filter(([k]) => k)))
          return
        }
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
      Object.assign(payload, lists)
      if (lineCfg) payload = {
        ...payload,
        [lineCfg.key]: lines.map(({ partCode, vieName, ...l }) => Object.fromEntries(Object.entries(l)
          .filter(([, v]) => v !== '' && v !== null && v !== undefined)
          .map(([k, v]) => [k, lineCfg.keep?.includes(k) && k !== 'StockInID' ? v : Number(v)])))
      }
      if (act) {
        const r = await api.postUrl(`${mod.path}/${act.sub}`, payload)
        onSaved(r?.message || `${act.label}: đã xong.`)
      } else if (mode === 'create') {
        await api.createUrl(mod.createPath, payload)
        await finish(inner, `Đã thêm mới: ${mod.title}.`)
      } else {
        await api.updateUrl(mod.updatePath, mod.updateMethod, payload)
        await finish(inner, `Đã cập nhật ${mod.title}: ${editKey}.`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${act ? act.label : mode === 'create' ? 'Thêm mới' : 'Cập nhật'} — ${mod.title} (${mod.code})`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="gen-edit-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : act ? act.label : 'Lưu dữ liệu'}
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
            if (f.type === 'lines') {
              return (
                <div key={f.name} style={{ gridColumn: '1 / -1' }}>
                  <label htmlFor={`gm-${f.name}`}>{f.label}{f.required && mode === 'create' ? ' *' : ''}</label>
                  <textarea id={`gm-${f.name}`} rows={3} required={f.required && mode === 'create'} value={form[f.name]}
                    onChange={e => setForm({ ...form, [f.name]: e.target.value })} />
                </div>
              )
            }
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
            const opts = mod.options?.[f.name]
            if (opts) {
              return (
                <div key={f.name}>
                  <label>{f.label}</label>
                  <select disabled={isLocked} value={form[f.name] ?? ''} onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}>
                    <option value="">Chọn...</option>
                    {Object.entries(opts).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
                    {form[f.name] && !opts[form[f.name]] && <option value={form[f.name]}>{form[f.name]}</option>}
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
        {lineCfg && (
          <>
            <div className="section-h">
              <span>Phụ tùng ({lines.length} dòng)</span>
              {!act && <button type="button" className="btn ghost sm" onClick={() => setLinePicker(true)}>+ Chọn phụ tùng</button>}
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th>{lineCfg.keep && <th>Phiếu nhập</th>}{lineCols.map(c => <th key={c.k}>{c.l}</th>)}<th></th></tr></thead>
                <tbody>
                  {lines.length === 0 && <tr><td colSpan={lineCols.length + 4} className="center muted" style={{ padding: 16 }}>Chưa có phụ tùng nào.</td></tr>}
                  {lines.map((l, i) => (
                    <tr key={i}>
                      <td className="mono">{l.partCode}</td><td>{l.vieName}</td>
                      {lineCfg.keep && <td className="mono">{l.StockInNo}</td>}
                      {lineCols.map(c => (
                        <td key={c.k}>
                          {c.location ? (
                            <select aria-label={`${c.l} ${l.partCode}`} required value={l[c.k] ?? ''} onChange={e => setLine(i, { [c.k]: e.target.value })}>
                              <option value="">Chọn vị trí...</option>
                              {locations.map(o => <option key={o.locationID} value={o.locationID}>{o.locationCode} {o.locationName || ''}</option>)}
                            </select>
                          ) : (
                            <input type="number" min="0" step="any" aria-label={`${c.l} ${l.partCode}`} style={{ width: 110 }} value={l[c.k] ?? ''} onChange={e => setLine(i, { [c.k]: e.target.value })} />
                          )}
                        </td>
                      ))}
                      <td>{!act && <button type="button" className="btn danger xs" aria-label={`Bỏ dòng ${l.partCode}`} onClick={() => setLines(p => p.filter((_, j) => j !== i))}>×</button>}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
        {!lineCfg && <MediaFields name={initialMedia.title} bundle={mediaBundle} onChange={setMediaBundle} onUploaded={fillPathField} />}
      </form>
      {linePicker && (
        <PopupPickerModal type={lineCfg.picker || 'part'} multi onClose={() => setLinePicker(false)} onSelect={arr => setLines(p => [
          ...p,
          ...arr.filter(r => !p.some(l => l.PartID === getPropCI(r, 'partID') && l.StockInID === (lineCfg.keep ? getPropCI(r, 'stockInID') : undefined)))
            .map(r => ({ ...lineFrom(lineCfg, r), ...Object.fromEntries(lineCols.map(c => [c.k, c.from ? getPropCI(r, c.from) ?? '' : ''])) }))
        ])} />
      )}
    </Modal>
  )
}

function InlineMediaPanel({ mod, row, rowKey, onUpdated }) {
  const { scope, bundle, title } = extractRowMedia(mod, row, rowKey)
  const save = async (next) => { await saveMediaBundle(scope, next); onUpdated() }
  return <MediaFields name={title} bundle={bundle} onChange={save} />
}
