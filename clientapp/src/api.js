/**
 * api.js — Tầng giao tiếp REST API chuẩn hóa cho Hyundai Service Workshop Pro.
 * Tự động gắn Bearer token và chuẩn hóa danh sách phân trang.
 */
import { tabletRoMutationRequest, canonicalRoIdentity } from './tabletRoSafety.js'

const BASE = '/api/v1'
const SESSION_KEY = 'miniservice_session_v1'

export function getSession() {
  try {
    const raw = localStorage.getItem(SESSION_KEY)
    return raw ? JSON.parse(raw) : null
  } catch { return null }
}

export function setSession(sess) {
  try {
    if (!sess) localStorage.removeItem(SESSION_KEY)
    else localStorage.setItem(SESSION_KEY, JSON.stringify(sess))
  } catch (e) { console.debug('Session storage warning:', e?.message) }
}

export function qs(params = {}) {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && String(v).trim() !== '') {
      sp.set(k, String(v).trim())
    }
  }
  const s = sp.toString()
  return s ? `?${s}` : ''
}

export let lastApi = { path: '—' }

// Mất mạng: trình duyệt ném lỗi tiếng Anh, đổi sang câu người dùng hiểu và biết làm gì tiếp.
const uncertainTabletError = () => Object.assign(new Error('Không nhận được xác nhận từ máy chủ. Chưa rõ thao tác đã thực hiện hay chưa; không gửi lại tự động.'), {uncertain:true})
const netFetch = (url, opts) => fetch(url, opts).catch(() => { if(opts?._tabletRoWrite)throw uncertainTabletError(); throw new Error('Mất kết nối tới máy chủ, thao tác chưa thực hiện. Kiểm tra mạng rồi bấm lại.') })

export async function apiFetch(path, opts = {}) {
  const url = path.startsWith('/api/') ? path : BASE + path
  lastApi.path = `${opts.method || 'GET'} ${url}`
  const sess = getSession()
  const headers = { 'Content-Type': 'application/json', ...(opts.headers || {}) }
  if (sess?.token) headers['Authorization'] = `Bearer ${sess.token}`
  const res = await netFetch(url, {
    credentials: 'same-origin',
    ...opts,
    headers,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  })
  const text = await res.text().catch(e=>{if(opts._tabletRoWrite)throw uncertainTabletError();throw e})
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  if (!res.ok || (data && typeof data === 'object' && data.ok === false)) {
    const vi = [data?.error, data?.message, data?.msg].find(x => x && !/^[A-Z][A-Z0-9_]+$/.test(x))   // bỏ mã như HQ_ONLY
    const msg = vi || data?.error || data?.message || data?.msg || data?.title || (typeof data === 'string' && data) || `Lỗi HTTP ${res.status}`
    throw Object.assign(new Error(msg), { code: data?.errorCode || '', status:res.status, uncertain:opts._tabletRoWrite===true&&(res.status===408||res.status>=500) })   // mã lỗi chỉ dành cho lập trình, không hiện cho người dùng
  }
  return data
}

function tabletRoPost(suffix, body) {
  try {
    const req = tabletRoMutationRequest(suffix, body)
    return apiFetch(req.path, { method: 'POST', body: req.body, _vcRefreshRetried: true, _tabletRoWrite:true, redirect: 'error' })
  } catch (e) { return Promise.reject(e) }
}

// Scoped detail reads can opt out of VinaSmooth SWR/in-flight sharing. Other callers retain the native default.
const detailReadOptions = options => options?.cache === 'no-store' ? { cache: 'no-store' } : undefined
// Opt-in for the appointment workspace only. Existing detail and other API callers retain their defaults.
const appointmentReadOptions = options => options?.signal
  ? { signal: options.signal, cache: 'no-store', redirect: 'error', _vcRefreshRetried: true }
  : detailReadOptions(options)

export function extractList(data) {
  if (!data) return { items: [], total: 0, page: 1, pageSize: 20 }
  if (Array.isArray(data)) return { items: data, total: data.length, page: 1, pageSize: data.length || 20 }
  const inner = (data.data && typeof data.data === 'object' && !Array.isArray(data.data)) ? data.data : data
  let items = null
  if (Array.isArray(data.data)) items = data.data
  else items = inner.items || inner.Items || inner.data || inner.Data || inner.rows || inner.Rows || inner.results || null

  if (!Array.isArray(items) && inner && typeof inner === 'object') {
    for (const k of Object.keys(inner)) {
      if (Array.isArray(inner[k])) { items = inner[k]; break }
    }
  }
  if (!Array.isArray(items)) items = []
  const total = inner?.itemCount ?? inner?.ItemCount ?? inner?.total ?? inner?.Total ?? inner?.totalCount ?? items.length
  const page = (inner?.pageIndex ?? inner?.PageIndex ?? 0) + 1
  const pageSize = inner?.pageSize ?? inner?.PageSize ?? 20
  return { items, total, page, pageSize, raw: data }
}

export function downloadCsv(path, params = {}) {
  const url = (path.startsWith('/api/') ? path : BASE + path) + qs(params)
  window.open(url, '_blank')
}

function buildExportHeaders(extra = {}) {
  const sess = getSession()
  const headers = { ...extra }
  if (sess?.token) headers['Authorization'] = `Bearer ${sess.token}`
  return headers
}

function triggerBlobDownload(blob, fileName, title = '') {
  const url = URL.createObjectURL(blob)
  const isPdf = /\.pdf(\?|$)/i.test(fileName || '') || blob.type === 'application/pdf'
  if (isPdf && typeof window !== 'undefined' && typeof window.__VINACORE_OPEN_PDF_PREVIEW__ === 'function') {
    window.__VINACORE_OPEN_PDF_PREVIEW__({ url, title: title || fileName, fileName, revokeOnClose: true })
    return
  }
  const a = document.createElement('a')
  a.href = url
  a.download = fileName
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

function parseFileNameFromDisposition(header, fallback) {
  if (!header) return fallback
  const utf8Match = /filename\*=UTF-8''([^;]+)/i.exec(header)
  if (utf8Match?.[1]) return decodeURIComponent(utf8Match[1].trim())
  const asciiMatch = /filename="?([^";]+)"?/i.exec(header)
  if (asciiMatch?.[1]) return asciiMatch[1].trim()
  return fallback
}

// Máy chủ trả lỗi dạng JSON: chỉ hiện câu tiếng Việt cho người dùng.
function exportError(text, fallback) {
  try { const j = JSON.parse(text); return new Error(j.error || j.message || fallback) } catch { return new Error(text || fallback) }
}

export async function fetchExportBlob(path, params = {}) {
  const query = params && typeof params === 'object' ? qs(params) : ''
  const url = (path.startsWith('/api/') ? path : BASE + path) + query
  lastApi.path = `GET ${url}`
  const res = await netFetch(url, { credentials: 'same-origin', headers: buildExportHeaders() })
  if (!res.ok) {
    const text = await res.text()
    throw exportError(text, `Lỗi tải file (${res.status})`)
  }
  const blob = await res.blob()
  const fileName = parseFileNameFromDisposition(res.headers.get('Content-Disposition'), 'document.pdf')
  return { blob, fileName }
}

export async function downloadExportFile(path, paramsOrFallback = 'export', fallbackName = 'export') {
  let query = ''
  let fallback = fallbackName
  if (typeof paramsOrFallback === 'string') {
    fallback = paramsOrFallback
  } else if (paramsOrFallback && typeof paramsOrFallback === 'object') {
    query = qs(paramsOrFallback)
  }
  const url = (path.startsWith('/api/') ? path : BASE + path) + query
  lastApi.path = `GET ${url}`
  const res = await netFetch(url, { credentials: 'same-origin', headers: buildExportHeaders() })
  if (!res.ok) {
    const text = await res.text()
    throw exportError(text, `Lỗi tải file (${res.status})`)
  }
  const blob = await res.blob()
  const fileName = parseFileNameFromDisposition(res.headers.get('Content-Disposition'), fallback)
  triggerBlobDownload(blob, fileName)
}

async function postTableExport(endpoint, payload, ext, options) {
  // Appointment page opts in; every existing one-argument caller keeps the native default.
  const boundary = options ?? null
  if (boundary !== null && (!boundary.signal || typeof boundary.beforeDownload !== 'function')) throw new Error('Chưa xác minh được yêu cầu xuất dữ liệu.')
  boundary?.beforeDownload()
  const url = BASE + endpoint
  lastApi.path = `POST ${url}`
  const body = {
    title: payload?.title || 'Báo cáo dữ liệu',
    sheetName: payload?.sheetName || payload?.title || 'Export',
    columns: payload?.columns || [],
    rows: payload?.rows || []
  }
  const res = await netFetch(url, {
    method: 'POST',
    credentials: 'same-origin',
    headers: buildExportHeaders({ 'Content-Type': 'application/json' }),
    body: JSON.stringify(body),
    ...(boundary ? { signal: boundary.signal, cache: 'no-store', redirect: 'error', _vcRefreshRetried: true } : {})
  })
  boundary?.beforeDownload()
  if (!res.ok) {
    if (boundary) throw new Error('Máy chủ chưa trả tệp xuất dữ liệu.')
    const text = await res.text()
    throw exportError(text, `Lỗi xuất file ${ext} (${res.status})`)
  }
  const blob = await res.blob()
  const fallback = `${String(payload?.fileName || body.sheetName || 'export').replace(/\s+/g, '_')}.${ext}`
  const fileName = parseFileNameFromDisposition(res.headers.get('Content-Disposition'), fallback)
  boundary?.beforeDownload()
  triggerBlobDownload(blob, fileName, body.title)
}

export function exportTableXlsx(payload, options) {
  return postTableExport('/export/table.xlsx', payload, 'xlsx', options)
}

export function exportTablePdf(payload, options) {
  return postTableExport('/export/table.pdf', payload, 'pdf', options)
}

/** Nhãn tiếng Việt cho mã trạng thái Lệnh sửa chữa (RO). */
export const RO_STATUS_LABELS = {
  CRE: 'Báo giá', PRT: 'Đã in báo giá', HRO: 'Đã lập lệnh', W4P: 'Chờ phụ tùng',
  INGA: 'Đang sửa chữa', RPR: 'Đang sửa chữa', RPRD: 'Hoàn tất sửa chữa', CEND: 'Đã kiểm tra chất lượng',
  PAID: 'Đã thanh toán', FNS: 'Hoàn tất', REJ: 'Đã hủy', RJCT: 'Đã hủy',
  HPA: 'Chờ duyệt phụ tùng', NORE: 'Chờ khách phản hồi'
}
export function roStatusLabel(code, fallback = '') {
  const k = String(code || '').toUpperCase()
  return RO_STATUS_LABELS[k] || fallback || String(code || '—')
}

/** Nhãn tiếng Việt cho trạng thái Báo cáo bảo hành. */
export const WAR_STATUS_LABELS = {
  PEND: 'Khởi tạo', SENT: 'Đã gửi nhà phân phối', CONF: 'Nhà phân phối đã xác nhận',
  ACCE: 'Đã chấp nhận', REVERT: 'Yêu cầu bổ sung', REJ: 'Đã từ chối', CANC: 'Đã hủy'
}
export function warStatusLabel(code) {
  const k = String(code || '').toUpperCase()
  return WAR_STATUS_LABELS[k] || String(code || '—')
}

export function fmtMoney(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN') + '\u00a0đ'
}

export function fmtNum(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN')
}

export function fmtDate(s) {
  if (!s) return '—'
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? String(s) : d.toLocaleDateString('vi-VN')
}

export function fmtDateTime(s) {
  if (!s) return '—'
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? String(s) : d.toLocaleString('vi-VN')
}

// Ngày theo giờ máy người dùng; toISOString() là giờ quốc tế nên trước 7 giờ sáng ra ngày hôm qua.
export function todayIso() { return addDaysIso(0) }
export function monthIso() { return todayIso().slice(0, 7) }
export function addDaysIso(days) {
  const d = new Date(); d.setDate(d.getDate() + days); return localDtInput(d).slice(0, 10)
}
export function localDtInput(date = new Date()) {
  const d = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return d.toISOString().slice(0, 16)
}

// Lookups cho Popup Picker toàn hệ thống MiniService
export const lookups = {
  dealers: (q = '') => apiFetch('/mst-dealer/search' + qs({ dealerName: q || undefined, ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  customers: (q = '') => apiFetch('/ser-customer/search-dl' + qs({ cusName: q || undefined, ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  customerCars: (q = '') => apiFetch('/ser-customer/customer-car/search-all-dl' + qs({ plateNo: undefined, cusName: q || undefined, ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  parts: (q = '') => apiFetch('/ser-mst-part/search-dl' + qs({ vieName: q || undefined, isActive: '1', ft_PageIndex: 0, ft_PageSize: 60 })).then(extractList),
  services: (q = '') => apiFetch('/ser-mst-service/search-dl' + qs({ serName: q || undefined, isActive: '1', ft_PageIndex: 0, ft_PageSize: 60 })).then(extractList),
  suppliers: (q = '') => apiFetch('/ser-mst-supplier/search-dl' + qs({ supplierName: q || undefined, isActive: '1', ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  cavities: (q = '') => apiFetch('/ser-cavity/search-dl' + qs({ cavityName: q || undefined, isActive: '1', ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  models: (q = '') => apiFetch('/mst-car-model-std/search' + qs({ modelName: q || undefined, ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  provinces: (q = '') => apiFetch('/mst-province/search' + qs({ provinceName: q || undefined, ft_PageIndex: 0, ft_PageSize: 80 })).then(extractList),
  ros: (q = '') => apiFetch('/ser-ro/search-stockout-dl' + qs({ cusName: q || undefined, ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  quotes: () => apiFetch('/ser-inv-quote/search-dl' + qs({ ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
  stockInLines: () => apiFetch('/ser-supplier-payment/more-info-part-dl').then(extractList)
    .then(r => ({ ...r, items: r.items.map(x => ({ ...x, lineKey: `${x.stockInID}-${x.partID}` })) })),
  stockOutOrders: (q = '') => apiFetch('/ser-inv-stock-out-order/search-dl' + qs({ stockOutOrderNo: q || undefined, ft_PageIndex: 0, ft_PageSize: 50 })).then(extractList),
}

/** Lấy hết các trang để xuất file. shortcut: tối đa 20.000 dòng, quá thì chuyển sang xuất từ máy chủ. */
export async function fetchAllPages(fetchPage) {
  const items = []
  for (let i = 0; ; i++) {
    const r = await fetchPage({ ft_PageIndex: i, ft_PageSize: 500 })
    items.push(...(r.items || []))
    if (!r.items?.length || items.length >= (r.total || 0)) return items
    if (items.length >= 20000) throw new Error('Kết quả quá 20.000 dòng, hãy lọc bớt trước khi xuất.')
  }
}

export const api = {
  // Dashboard
  dashboardSummary: () => apiFetch('/dashboard'),
  dashboardCanonical: (dealerCode = '') => apiFetch('/ser-dashboard/dl' + qs({ dealerCode })),
  dashboardWorkshop: (dealerCode = '') => apiFetch('/ser-dashboard/workshop' + qs({ dealerCode })),
  inventoryDashboard: () => apiFetch('/inventory/dashboard'),

  // Lệnh sửa chữa (Ser_RO)
  roSearch: (f) => apiFetch('/ser-ro/search-stockout-dl' + qs(f)).then(extractList),
  roGet: (id, options) => apiFetch(`/ser-ro/${id}`, detailReadOptions(options)).then(r => r.data),
  roCreate: (b) => apiFetch('/ser-ro/create', { method: 'POST', body: b }),
  roUpdate: (b) => apiFetch('/ser-ro/update', { method: 'PUT', body: b }),
  roDelete: (id) => apiFetch(`/ser-ro/${id}`, { method: 'DELETE' }),
  roCopy: (id) => apiFetch(`/ser-ro/${id}/copy`, { method: 'POST' }),
  roStockOutOrder: (id) => apiFetch(`/ser-ro/${id}/stockout-order`, { method: 'POST' }),
  roToResponding: (id) => apiFetch(`/ser-ro/${id}/status/not-responding`, { method: 'POST' }),
  roToWait4Part: (id) => apiFetch(`/ser-ro/${id}/status/wait4part`, { method: 'POST' }),
  roCreateRo: (id) => apiFetch(`/ser-ro/${id}/create-ro`, { method: 'POST' }),
  roCheckEnd: (id) => apiFetch(`/ser-ro/${id}/status/check-end`, { method: 'POST' }),
  roSaveQc: (id, items) => apiFetch(`/ser-ro/${id}/qc`, { method: 'POST', body: items }),
  roPaid: (b) => apiFetch('/ser-ro/status/paid', { method: 'POST', body: b }),
  roFinish: (id) => apiFetch(`/ser-ro/${id}/status/finished`, { method: 'POST' }),
  roReject: (id, b) => apiFetch(`/ser-ro/${id}/status/reject`, { method: 'POST', body: b }),
  roServiceItemsOk: (id, items) => apiFetch(`/ser-ro/${id}/service-items-status`, { method: 'POST', body: items }),
  roUpdateMaintance: (b) => apiFetch('/ser-ro/update-maintance', { method: 'POST', body: b }),
  roUpdatePlanedDelivery: (b) => apiFetch('/ser-ro/update-planed-delivery', { method: 'POST', body: b }),
  roUpdateRoMeta: (b) => apiFetch('/ser-ro/update-ro', { method: 'POST', body: b }),
  roTimeline: (id, options) => apiFetch(`/ser-ro/${id}/workflow-timeline`, detailReadOptions(options)).then(r => r.data),
  roIssueEInvoice: (id, confirmResend = false) => apiFetch(`/ros/${id}/einvoice${confirmResend ? '?confirmResend=true' : ''}`, { method: 'POST', body: {} }),
  roAttachments: (id, options) => apiFetch(`/ser-ro/${id}/attachments`, detailReadOptions(options)).then(r => r.data || []),
  roUploadAttachments: (b) => apiFetch('/ser-ro/attachments/upload', { method: 'POST', body: b }),
  roRemoveAttachment: (fileId) => apiFetch(`/ser-ro/attachments/${fileId}`, { method: 'DELETE' }),
  roInsuranceAttachments: (id, options) => apiFetch(`/ser-ro/${id}/insurance-attachments`, detailReadOptions(options)).then(r => r.data),
  roCreateInsuranceAttachments: (b) => apiFetch('/ser-ro/insurance-attachments/create', { method: 'POST', body: b }),
  roInvoice: (id) => apiFetch(`/ser-ro/${id}/invoice`).then(r => r.data),
  roDebit: (id, options) => apiFetch(`/ser-ro/${id}/debit`, detailReadOptions(options)).then(r => r.data),
  roDebitCreate: (b) => apiFetch('/ser-ro/debit/create', { method: 'POST', body: b }),
  roDebitUpdate: (b) => apiFetch('/ser-ro/debit/update', { method: 'PUT', body: b }),
  roDebitDelete: (cusDebitId) => apiFetch(`/ser-ro/debit/${cusDebitId}`, { method: 'DELETE' }),
  roMemberVoucher: (id, memberNo) => apiFetch(`/ser-ro/${id}/member-voucher` + qs({ memberNo })).then(r => r.data),
  roMemberVoucherSave: (b) => apiFetch('/ser-ro/member-voucher/save', { method: 'POST', body: b }),
  roForWarranty: (id) => apiFetch(`/ser-ro/${id}/warranty`).then(r => r.data),

  // Điều phối Khoang & Kỹ thuật viên (Ser_Cavity, Ser_Engineer, Ser_AssignmentWork)
  cavitiesAssignment: (dealerCode = '', options) => apiFetch('/ser-cavity/for-assignment-dl' + qs({ dealerCode }), detailReadOptions(options)).then(extractList),
  engineersAssignment: (dealerCode = '', options) => apiFetch('/ser-engineer/for-assignment-dl' + qs({ dealerCode }), detailReadOptions(options)).then(extractList),
  assignmentGetByRo: (roId) => apiFetch(`/ser-assignment-work/by-ro-dl/${roId}`).then(r => r.data),
  assignmentCreate: (b) => apiFetch('/ser-assignment-work/create-dl', { method: 'POST', body: b }),
  assignmentUpdate: (b) => apiFetch('/ser-assignment-work/update-dl', { method: 'PUT', body: b }),

  // Nhập kho phụ tùng (Ser_Inv_StockIn)
  stockInSearch: (f) => apiFetch('/ser-inv-stockin/search-dl' + qs(f)).then(extractList),
  stockInMaxNo: (dealerCode) => apiFetch('/ser-inv-stockin/max-stockin-no' + qs({ dealerCode })),
  stockInGet: (id) => apiFetch(`/ser-inv-stockin/${id}`).then(r => r.data),
  stockInCreate: (b) => apiFetch('/ser-inv-stockin/create', { method: 'POST', body: b }),
  stockInUpdate: (b) => apiFetch('/ser-inv-stockin/update', { method: 'PUT', body: b }),
  stockInExecuting: (id) => apiFetch(`/ser-inv-stockin/${id}/executing`, { method: 'POST', body: {} }),
  stockInPending: (id) => apiFetch(`/ser-inv-stockin/${id}/pending`, { method: 'POST', body: {} }),
  stockInFinished: (id) => apiFetch(`/ser-inv-stockin/${id}/finished`, { method: 'POST', body: {} }),
  stockInReject: (id, rejectDescription) => apiFetch(`/ser-inv-stockin/${id}/reject` + qs({ rejectDescription }), { method: 'POST', body: { rejectDescription } }),
  stockInDelete: (id) => apiFetch(`/ser-inv-stockin/${id}`, { method: 'DELETE' }),

  // Xuất kho phụ tùng (Ser_Inv_StockOut)
  stockOutSearch: (f) => apiFetch('/ser-inv-stockout/search-dl' + qs(f)).then(extractList),
  stockOutMaxNo: (dealerCode) => apiFetch('/ser-inv-stockout/max-stockout-no' + qs({ dealerCode })),
  stockOutGet: (id) => apiFetch(`/ser-inv-stockout/${id}`).then(r => r.data),
  stockOutForCreate: (kind, id) => apiFetch(`/ser-inv-stockout/for-create/${kind}/${id}`).then(r => r.data),
  stockOutCreate: (b) => apiFetch('/ser-inv-stockout/create', { method: 'POST', body: b }),
  stockOutUpdate: (isService, b) => apiFetch(`/ser-inv-stockout/${isService ? 'update-service' : 'update'}`, { method: 'PUT', body: b }),
  stockOutExecService: (b) => apiFetch('/ser-inv-stockout/executing-service', { method: 'POST', body: b }),
  stockOutFinish: (isService, b) => apiFetch(`/ser-inv-stockout/${isService ? 'finish-service' : 'finish'}`, { method: 'POST', body: b }),
  stockOutRevertService: (b) => apiFetch('/ser-inv-stockout/revert-service', { method: 'POST', body: b }),
  stockOutReject: (id, note) => apiFetch(`/ser-inv-stockout/${id}/reject`, { method: 'POST', body: { note } }),
  stockOutDelete: (id) => apiFetch(`/ser-inv-stockout/${id}`, { method: 'DELETE' }),

  // Phụ tùng (Ser_MST_Part) & Kho nhanh (/inventory)
  partsSearch: (f) => apiFetch('/ser-mst-part/search-dl' + qs(f)).then(extractList),
  partCreate: (b) => apiFetch('/ser-mst-part/create', { method: 'POST', body: b }),
  partUpdate: (b) => apiFetch('/ser-mst-part/update', { method: 'PUT', body: b }),
  partMeta: () => apiFetch('/ser-mst-part/meta'),
  invParts: () => apiFetch('/inventory/parts'),
  invPartCreate: (b) => apiFetch('/inventory/parts', { method: 'POST', body: b }),
  invReceive: (id, qty) => apiFetch(`/inventory/parts/${id}/receive`, { method: 'POST', body: { qty } }),
  invIssue: (b) => apiFetch('/inventory/issue', { method: 'POST', body: b }),

  // Khách hàng & Xe (Ser_CustomerCar)
  customerCarsSearch: (f, options) => apiFetch('/ser-customer/customer-car/search-all-dl' + qs(f), detailReadOptions(options)).then(extractList),
  customersSearch: (f) => apiFetch('/ser-customer/search-dl' + qs(f)).then(extractList),
  customerCreate: (b) => apiFetch('/ser-customer/create', { method: 'POST', body: b }),
  customerUpdate: (b) => apiFetch('/ser-customer/update', { method: 'PUT', body: b }),
  customerActive: (id, on) => apiFetch(`/ser-customer/${id}/${on ? 'active' : 'delete'}`, { method: 'POST' }),
  customerDebit: (id) => apiFetch(`/ser-customer/${id}/debit/dl`),
  customerRoHistory: (plateNo, frameNo) => apiFetch('/ser-customer/ro-claim/dl' + qs({ plateNo, frameNo })),
  carCreate: (b) => apiFetch('/ser-customer/cars/create', { method: 'POST', body: b }),
  carUpdate: (b) => apiFetch('/ser-customer/cars/update', { method: 'PUT', body: b }),
  carDelete: (carId, cusID) => apiFetch(`/ser-customer/cars/${carId}` + qs({ cusID }), { method: 'DELETE' }),

  // Lịch hẹn (Ser_App)
  appMeta: (options) => apiFetch('/ser-app/meta', appointmentReadOptions(options)).then(r => r.data),
  appSearch: (f, options) => apiFetch('/ser-app/search-dl' + qs(f), appointmentReadOptions(options)).then(extractList),
  appGet: (id, options) => apiFetch(`/ser-app/${id}`, appointmentReadOptions(options)).then(r => r.data),
  appCreate: (b) => apiFetch('/ser-app/create', { method: 'POST', body: b }),
  appUpdate: (b) => apiFetch('/ser-app/update', { method: 'PUT', body: b }),
  appConfirm: (id) => apiFetch(`/ser-app/${id}/confirm`, { method: 'POST' }),
  appCancel: (id) => apiFetch(`/ser-app/${id}/cancel`, { method: 'POST' }),

  // Bảo hành (Ser_ROWarrantyReport)
  warMeta: () => apiFetch('/ser-ro-warranty-report/meta').then(r => r.data),
  warSearch: (f, options) => apiFetch('/ser-ro-warranty-report/search-dl' + qs(f), detailReadOptions(options)).then(extractList),
  warGet: (id, options) => apiFetch(`/ser-ro-warranty-report/${id}`, detailReadOptions(options)).then(r => r.data),
  warGetByRo: (roId) => apiFetch(`/ser-ro-warranty-report/by-ro/${roId}`).then(r => r.data),
  warCreate: (b) => apiFetch('/ser-ro-warranty-report/create', { method: 'POST', body: b }),
  warUpdate: (b) => apiFetch('/ser-ro-warranty-report/update', { method: 'PUT', body: b }),
  warSentNpp: (b) => apiFetch('/ser-ro-warranty-report/sent-npp', { method: 'POST', body: b }),
  warNppConfirm: (id, b) => apiFetch(`/ser-ro-warranty-report/${id}/npp/confirm`, { method: 'POST', body: b || {} }),
  warNppAcceptRevert: (b) => apiFetch('/ser-ro-warranty-report/npp/accept-revert', { method: 'POST', body: b }),
  warNppReject: (id, b) => apiFetch(`/ser-ro-warranty-report/${id}/npp/reject`, { method: 'POST', body: b || {} }),
  warSendHmc: (id) => apiFetch(`/ser-ro-warranty-report/${id}/npp/send-hmc`, { method: 'POST', body: {} }),
  warUpdateAttachmentType: (b) => apiFetch('/ser-ro-warranty-report/update-attachment-type', { method: 'POST', body: b }),
  warUpdateAttachmentFlagHmc: (b) => apiFetch('/ser-ro-warranty-report/npp/update-attachment-flag-hmc', { method: 'POST', body: b }),
  warDelete: (id) => apiFetch(`/ser-ro-warranty-report/${id}`, { method: 'DELETE' }),

  // Báo cáo BI Công suất Xưởng & KTV
  workshopBi: (dealerCode = '') => apiFetch('/reports/workshop-bi' + qs({ dealerCode })).then(r => r.data),

  // Workshop Tablet & Tồn kho khả dụng (SerInvStockBalance + ServiceWsParity + Canonical /ws-parity & /tablet-ro)
  stockBalanceList: (f, options) => apiFetch('/ser-inv-stock-balance' + qs(f), detailReadOptions(options)).then(extractList),
  stockBalanceRecalculate: (b = {}) => apiFetch('/ser-inv-stock-balance/recalculate', { method: 'POST', body: b }),
  stockBalanceSearch: (f) => apiFetch('/ser-inv-stock-balance' + qs(f)).then(extractList),
  stockBalanceByPartId: (partId, dealerCode = '') => apiFetch('/ser-inv-stock-balance/by-part-id' + qs({ partId, dealerCode })).then(r => r.data),
  stockBalanceCreate: (b) => apiFetch('/ser-inv-stock-balance/create', { method: 'POST', body: b }),
  stockBalanceUpdate: (b) => apiFetch('/ser-inv-stock-balance/update', { method: 'PUT', body: b }),
  stockBalanceDelete: (partId, dealerCode = '') => apiFetch(`/ser-inv-stock-balance/${partId}` + qs({ dealerCode }), { method: 'DELETE' }),
  wsVehicleServiceFrequency: (f = {}) => apiFetch('/ws-parity/vehicle-service-frequency' + qs(f)),
  wsWarrantyAutoApprove: (b = {}) => apiFetch('/ws-parity/warranty-report-htc-auto-approve', { method: 'POST', body: b }),
  wsCleanExpiredSessions: () => apiFetch('/ws-parity/clean-expired-sessions', { method: 'POST', body: {} }),
  tabRoQueue: (f) => apiFetch('/tablet-ro/queue' + qs(f), { cache: 'no-store' }).then(extractList),
  tabUpdateFlagPause: (b) => tabletRoPost('pause-flag', b),
  tabUpdateStatus: (b) => tabletRoPost('status', b),
  tabReport: (slug, f) => apiFetch(`/service-ws-parity/tab/${slug}` + qs(f)),
  tabRequisitionCreate: (b) => tabletRoPost('stock-requisition', b),
  tabRoRequisitions: row => {
    const id=canonicalRoIdentity(row)
    if(!id)return Promise.reject(new Error('Thiếu định danh RO để kiểm tra lệnh xuất kho.'))
    return apiFetch('/service-ws-parity/ser-stock-out-order-get-01'+qs({roId:id.roID,dealerCode:id.dealerCode}), {cache:'no-store'})
  },
  tabRequisitionFinish: (roNoOrId, b = {}) => apiFetch(`/tablet-ro/${encodeURIComponent(roNoOrId)}/stock-requisition/finish`, { method: 'POST', body: b }),
  tabWarrantyReportV2: (b) => apiFetch('/tablet-ro/warranty-report-v2', { method: 'POST', body: b }),
  tabExchangeUnits: (f = {}) => apiFetch('/tablet-ro/exchange-units' + qs(f)),
  tabPdiWarehouse: (f = {}) => apiFetch('/tablet-ro/pdi-warehouse' + qs(f)),

  // Chiến dịch Triệu hồi Hãng (OEM Recall) & Báo cáo Cục Đăng kiểm (TT 25/2019/TT-BGTVT)
  recallSummary: () => apiFetch('/recalls/summary'),
  recallCampaigns: (f = {}) => apiFetch('/recalls/campaigns' + qs(f)),
  recallCampaignCreate: (b) => apiFetch('/recalls/campaigns', { method: 'POST', body: b }),
  recallCheckVin: (vin) => apiFetch(`/recalls/check-vin/${encodeURIComponent(vin)}`),
  recallLockVin: (vin, roNo) => apiFetch(`/recalls/check-vin/${encodeURIComponent(vin)}/lock`, { method: 'POST', body: { roNo } }),
  recallVins: (f = {}) => apiFetch('/recalls/vins' + qs(f)),
  recallVinLockRo: (id, b = {}) => apiFetch(`/recalls/vins/${id}/lock-ro`, { method: 'POST', body: b }),
  recallVinComplete: (id, b = {}) => apiFetch(`/recalls/vins/${id}/complete`, { method: 'POST', body: b }),
  recallVinsBatchReportVr: (b) => apiFetch('/recalls/vins/batch-report-vr', { method: 'POST', body: b }),

  // Điều độ Khoang Gantt (FRT Clock-In/Out) & Vòng kín Bảo hành Hãng (OEM Warranty)
  bayWarrantySummary: () => apiFetch('/bay-warranty/summary'),
  bayWarrantyBays: (f = {}) => apiFetch('/bay-warranty/bays' + qs(f)),
  bayWarrantyClockAction: (id, b) => apiFetch(`/bay-warranty/bays/${id}/clock-action`, { method: 'POST', body: b }),
  bayWarrantyClaims: (f = {}) => apiFetch('/bay-warranty/warranty-claims' + qs(f)),
  bayWarrantyClaimCreate: (b) => apiFetch('/bay-warranty/warranty-claims', { method: 'POST', body: b }),
  bayWarrantyClaimTransition: (id, b) => apiFetch(`/bay-warranty/warranty-claims/${id}/transition`, { method: 'POST', body: b }),
  bayWarrantyClaimsBatchSubmit: (b) => apiFetch('/bay-warranty/warranty-claims/batch-submit', { method: 'POST', body: b }),
  bayWarrantyAudit: (f = {}) => apiFetch('/bay-warranty/audit' + qs(f)),

  // Generic & Reports
  listUrl: (listPath, f) => apiFetch(listPath + qs(f)).then(extractList),
  createUrl: (createPath, b) => apiFetch(createPath, { method: 'POST', body: b }),
  getUrl: (path) => apiFetch(path).then(r => r.data ?? r),
  updateUrl: (updatePath, method, b) => apiFetch(updatePath, { method: method || 'PUT', body: b }),
  deleteUrl: (deletePath) => apiFetch(deletePath, { method: 'DELETE' }),
  postUrl: (path, b = {}) => apiFetch(path, { method: 'POST', body: b }),
  report: (path, f) => apiFetch(path + qs(f)),
}
