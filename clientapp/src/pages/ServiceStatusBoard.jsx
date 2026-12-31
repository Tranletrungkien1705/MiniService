import React from 'react'
import './service-status-board.css'

export const SERVICE_STATUS_PATH = '/catalog/status-service-admin'
export const SERVICE_STATUS_VIEW = '?view=board'
export const statusBoardView = (pathname, search, hash = '') => pathname === SERVICE_STATUS_PATH && search === SERVICE_STATUS_VIEW && !hash
export const statusListOwner = (pathname, search, hash = '') => pathname === SERVICE_STATUS_PATH && (search === '' || search === SERVICE_STATUS_VIEW) && !hash
export const statusListCurrent = () => statusListOwner(window.location.pathname, window.location.search, window.location.hash)
export const statusBoardCurrent = () => statusBoardView(window.location.pathname, window.location.search, window.location.hash)

export function statusLocalMarker() {
  try { return { valid: true, value: window.localStorage.getItem('miniservice_session_v1') } }
  catch { return { valid: false, value: null } }
}
export function sameStatusMarker(before, after) {
  return Boolean(before?.valid && after?.valid && before.value === after.value)
}

const labels = [
  ['repair', 'Đang sửa chữa'],
  ['waiting', 'Chờ giao xe'],
  ['paused', 'Tạm dừng'],
  ['unknown', 'Chưa xác định']
]
const entry = (obj, name) => {
  if (!obj || typeof obj !== 'object' || Array.isArray(obj)) return undefined
  const keys = Object.keys(obj).filter(k => k.toLowerCase() === name.toLowerCase())
  return keys.length === 1 ? obj[keys[0]] : undefined
}
const dealerFilter = v => typeof v === 'string' ? v.trim().toUpperCase() : null
export const statusSafeDealer = v => typeof v === 'string' && (v === '' || /^[A-Za-z0-9][A-Za-z0-9_.-]{0,39}$/.test(v)) ? v : null
const positive = v => Number.isSafeInteger(v) && v > 0

export function recordedPlan(value) {
  if (typeof value !== 'string') return null
  const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2})(?:\.\d{1,7})?(Z|[+-]\d{2}:\d{2})?$/.exec(value)
  if (!match) return null
  const [,y,m,d,hh,mm,ss,zone=''] = match
  const year = Number(y), month = Number(m), day = Number(d)
  const leap = year % 4 === 0 && (year % 100 !== 0 || year % 400 === 0)
  const days = [31,leap ? 29 : 28,31,30,31,30,31,31,30,31,30,31]
  if (year < 1 || month < 1 || month > 12 || day < 1 || day > days[month - 1] ||
      Number(hh) > 23 || Number(mm) > 59 || Number(ss) > 59) return null
  if (zone && zone !== 'Z' && (Number(zone.slice(1,3)) > 14 || Number(zone.slice(4)) > 59 ||
      (zone.slice(1,3) === '14' && zone.slice(4) !== '00'))) return null
  return d + '/' + m + '/' + y + ' · ' + hh + ':' + mm + (zone ? ' ' + (zone === 'Z' ? 'UTC' : zone) : '')
}
function nativeLane(row) {
  const state = entry(row, 'statusNew'), pause = entry(row, 'flagPause')
  if (pause === '1' && state === 'Tạm dừng') return 'paused'
  if (pause === '0' && state === 'Đang sửa chữa') return 'repair'
  if (pause === '0' && state === 'Chờ giao xe') return 'waiting'
  return 'unknown'
}

// Validate the actual SerPagedData contract, not the generic fallback which can turn malformed data into an empty page.
// The ROID is checked only to reject ambiguous duplicate rows. The returned presentation contains no customer/RO identifier.
export function statusBoardSnapshot(raw, request) {
  const { page, size, dealer } = request || {}
  const filter = statusSafeDealer(dealer) === null ? null : dealerFilter(dealer)
  if (!positive(page) || !positive(size) || filter === null) return null
  const items = entry(raw, 'items'), total = entry(raw, 'itemCount'), pageCount = entry(raw, 'pageCount')
  if (!Array.isArray(items) || !Number.isSafeInteger(total) || total < 0 ||
      entry(raw, 'pageIndex') !== page - 1 || entry(raw, 'pageSize') !== size ||
      pageCount !== Math.ceil(total / size) || items.length !== Math.min(size, Math.max(0, total - (page - 1) * size))) return null
  const seen = new Set()
  const lanes = labels.map(([key, label]) => ({ key, label, entries: [] }))
  for (const row of items) {
    const id = entry(row, 'roid')
    if (!positive(id) || seen.has(id)) return null
    seen.add(id)
    // Non-HQ may receive a server-overridden dealer scope. Do not claim requested-filter data if rows contradict it.
    if (filter && dealerFilter(entry(row, 'dealerCode')) !== filter) return null
    const text = entry(row, 'trademarkNameModel')
    const model = typeof text === 'string' && text.trim() && text.length <= 120 && !/[\u0000-\u001f\u007f]/.test(text) ? text.trim() : null
    lanes.find(lane => lane.key === nativeLane(row)).entries.push({ model, planned: recordedPlan(entry(row, 'planedDeliveryDate')) })
  }
  return { page, size, count: items.length, lanes }
}

export default function ServiceStatusBoard({ state, current, busy, onBack, onReload }) {
  const snapshot = current && state?.phase === 'ready' ? state.snapshot : null
  const waiting = busy && state?.phase === 'loading'
  const request = state?.request
  return <section className="msv-status-board" aria-label="Tiến độ xưởng" data-no-row-detail="true" data-no-translate="true">
    <header className="msv-status-board__head">
      <div>
        <p className="msv-status-board__eyebrow">Xưởng dịch vụ / Nhân viên</p>
        <h2>Tiến độ xưởng</h2>
        <p>Bản xem trạng thái ghi nhận từ trang danh sách đã tải. Không phải bảng theo dõi thời gian thực hoặc cam kết giờ giao xe.</p>
      </div>
      <div className="msv-status-board__actions">
        <button type="button" className="btn gray" onClick={onBack}>Về danh sách</button>
        <button type="button" className="btn" disabled={busy || !request || statusSafeDealer(request.dealer) === null} onClick={onReload}>Đọc lại trang</button>
      </div>
    </header>
    <div className="msv-status-board__scope" aria-live="polite">
      <span>{request ? 'Trang ' + request.page : 'Chưa nhận trang'}</span>
      <span>{request && statusSafeDealer(request.dealer) === null ? 'Mã lọc chưa phù hợp để hiển thị' : request?.dealer ? 'Mã lọc đại lý đã gửi: ' + request.dealer : 'Theo phạm vi danh sách máy chủ trả về'}</span>
      <strong>{snapshot ? snapshot.count + ' dòng trên trang này' : waiting ? 'Đang đọc danh sách' : 'Chưa có ảnh chụp để xem'}</strong>
    </div>
    <p className="msv-status-board__note">Chỉ hiển thị dòng xe, trạng thái và thời gian hẹn trả xe đã được ghi nhận; không hiện biển số hay số lệnh. Số lượng chỉ thuộc trang này, không phải tổng số xe trong xưởng.</p>
    {!snapshot ? <div className="msv-status-board__message" role="status">
      <b>{waiting ? 'Đang đọc trang…' : state?.phase === 'error' ? 'Không đọc được trang' : 'Chưa thể dùng trang dữ liệu này'}</b>
      <span>{waiting ? 'Đợi kết quả danh sách hiện tại.' : 'Hãy đọc lại trang hoặc quay về danh sách để kiểm tra bộ lọc. Không dùng dữ liệu cũ.'}</span>
    </div> : <>
      {snapshot.count === 0 && <p className="msv-status-board__empty" role="status">Trang phản hồi không có dòng nào.</p>}
      <div className="msv-status-board__lanes" aria-label="Các trạng thái trên trang hiện tại">
        {snapshot.lanes.map(lane => <section className={'msv-status-board__lane msv-status-board__lane--' + lane.key} key={lane.key} aria-label={lane.label}>
          <div className="msv-status-board__lane-head"><span>{lane.label}</span><b aria-label={lane.entries.length + ' dòng'}>{lane.entries.length}</b></div>
          {lane.entries.length ? <ul>{lane.entries.map((item, index) => <li key={index}>
            <strong>{item.model || 'Chưa ghi rõ dòng xe'}</strong>
            <span>Hẹn trả ghi nhận</span>
            <time>{item.planned || 'Chưa có thời gian hợp lệ'}</time>
          </li>)}</ul> : <p className="msv-status-board__lane-empty">Không có dòng ở trạng thái này trên trang.</p>}
        </section>)}
      </div>
    </>}
  </section>
}
