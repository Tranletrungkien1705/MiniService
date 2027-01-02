/**
 * AppointmentsPage.jsx — Quản lý Lịch hẹn Dịch vụ & Phân bổ Khoang sửa chữa.
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx, fmtDate, getSession, addDaysIso } from '../api'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'
import { ConfirmModal } from './GenericModulePage'
import { SuitePendingStage } from '../components/suiteMotion'
import { appointmentFilters, appointmentQuery, appointmentSessionIdentity, appointmentStorageInvalidates, appointmentId, appointmentDetailMatches, appointmentPageResult } from './appointmentReadModel.mjs'
import './appointments-desk.css'

const APP_STATUS_META = {
  '1': { css: 'warning', label: 'Chờ xác nhận' },
  '2': { css: 'primary', label: 'Đã xác nhận' },
  '3': { css: 'success', label: 'Đã tiếp nhận RO' },
  '4': { css: 'danger', label: 'Đã hủy' },
  '5': { css: 'info', label: 'Đã liên hệ' },
}

function AppStatusBadge({ value }) {
  const key = String(value ?? '')
  const m = Object.hasOwn(APP_STATUS_META, key) ? APP_STATUS_META[key] : null
  if (!m) return <span className="badge secondary" data-private data-no-translate>{value || '—'}</span>
  return <span className={`badge ${m.css}`}>{m.label}</span>
}

export default function AppointmentsPage() {
  const sess = getSession()
  const navigate = useNavigate()
  const [meta, setMeta] = useState({ appTypes: [], cavities: [], services: [] })
  const [draft, setDraft] = useState(appointmentFilters)
  const applied = useRef(appointmentQuery(draft))
  const [list, setList] = useState({ phase: 'loading', query: applied.current })
  const listRead = useRef(null)
  const detailRead = useRef(null)
  const exportRead = useRef(null)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [detailState, setDetailState] = useState(null)
  const [cancelId, setCancelId] = useState(null)
  const alive = useRef(false)
  const owner = useRef(appointmentSessionIdentity(sess))
  const ownerInvalid = useRef(false)
  const [ownerChanged, setOwnerChanged] = useState(false)

  const sameOwner = () => !ownerInvalid.current && owner.current !== null && owner.current === appointmentSessionIdentity(getSession())
  const usable = () => alive.current && sameOwner() && window.location.pathname.replace(/\/+$/, '') === '/appointments'
  const ownerStale = ownerChanged || !sameOwner()
  const ownsList = snapshot => usable() && listRead.current === snapshot && snapshot.phase === 'ready'
  const abortExport = () => { exportRead.current?.abort(); exportRead.current = null }
  const exportCurrent = async (snapshot, run) => {
    const stale = () => new Error('Danh sách hoặc phiên đã thay đổi; chưa tải tệp xuất dữ liệu.')
    if (!ownsList(snapshot)) throw stale()
    abortExport()
    const controller = new AbortController()
    exportRead.current = controller
    const beforeDownload = () => {
      if (!ownsList(snapshot) || exportRead.current !== controller || controller.signal.aborted) throw stale()
    }
    try {
      return await run({ signal: controller.signal, beforeDownload })
    } catch (e) {
      beforeDownload()
      throw new Error('Chưa tải được tệp xuất dữ liệu.')
    } finally {
      if (exportRead.current === controller) exportRead.current = null
    }
  }

  const flash = (ok, text) => { if (!usable()) return; const m = { ok, text }; setMsg(m); if (ok) setTimeout(() => { if (usable()) setMsg(cur => (cur === m ? null : cur)) }, 4000) }
  const publishList = value => { abortExport(); listRead.current = value; setList(value) }
  const publishDetail = value => { detailRead.current = value; setDetailState(value) }

  const closeDetail = () => {
    detailRead.current?.controller?.abort()
    publishDetail(null)
    setCancelId(null)
  }

  const startList = async (query) => {
    if (!usable()) return
    listRead.current?.controller?.abort()
    const controller = new AbortController()
    const pending = { phase: 'loading', query, controller }
    applied.current = query
    publishList(pending)
    const current = () => usable() && listRead.current === pending && !controller.signal.aborted
    try {
      const r = await api.appSearch(query, { signal: controller.signal })
      if (!current()) return
      const result = appointmentPageResult(r, query)
      publishList({ phase: 'ready', query, ...result })
    } catch (e) {
      if (current()) publishList({ phase: 'error', query, message: e?.message || 'Không tải được lịch hẹn.' })
    }
  }

  const editFilter = (key, value) => {
    if (!usable()) return
    setDraft(prev => ({ ...prev, [key]: value }))
    listRead.current?.controller?.abort()
    publishList({ phase: 'dirty', query: applied.current })
    closeDetail()
  }
  const search = e => { e.preventDefault(); if (usable()) startList(appointmentQuery(draft, 0, applied.current.ft_PageSize)) }
  const changePage = (page, size = applied.current.ft_PageSize) => {
    if (ownsList(list)) startList(appointmentQuery(draft, page, size))
  }
  const refreshApplied = () => { if (usable() && listRead.current?.phase !== 'dirty') startList(applied.current) }

  const openDetail = async (value) => {
    const id = appointmentId(value)
    if (!usable() || id === null) return
    detailRead.current?.controller?.abort()
    setCancelId(null)
    const controller = new AbortController()
    const pending = { phase: 'loading', id, controller }
    publishDetail(pending)
    const current = () => usable() && detailRead.current === pending && !controller.signal.aborted
    try {
      const data = await api.appGet(id, { signal: controller.signal })
      if (!current()) return
      if (!appointmentDetailMatches(data, id)) throw new Error('Chi tiết lịch hẹn chưa đủ hoặc không khớp dữ liệu đã chọn.')
      publishDetail({ phase: 'ready', id, data })
    } catch (e) {
      if (current()) publishDetail({ phase: 'error', id, message: e?.message || 'Không tải được chi tiết lịch hẹn.' })
    }
  }
  const openRow = (row, snapshot) => { if (ownsList(snapshot)) openDetail(row.appId) }
  const readyDetail = (id, data) => {
    const current = detailRead.current
    return usable() && current?.phase === 'ready' && current.id === appointmentId(id) &&
      (data === undefined || current.data === data) && appointmentDetailMatches(current.data, current.id)
      ? current : null
  }

  useEffect(() => {
    alive.current = true
    const controller = new AbortController()
    const invalidateOwner = () => {
      if (ownerInvalid.current) return
      ownerInvalid.current = true
      controller.abort()
      listRead.current?.controller?.abort()
      detailRead.current?.controller?.abort()
      abortExport()
      listRead.current = null
      detailRead.current = null
      setOwnerChanged(true)
    }
    const detectOwner = () => { if (!sameOwner()) invalidateOwner() }
    const storageChange = e => {
      if (e.key === null || (e.key === 'miniservice_session_v1' && appointmentStorageInvalidates(owner.current, e.newValue))) invalidateOwner()
      else if (e.key === 'miniservice_session_v1') detectOwner()
    }
    const restoredPage = e => { if (e.persisted) invalidateOwner() }
    window.addEventListener('storage', storageChange)
    window.addEventListener('focus', detectOwner)
    window.addEventListener('vina:auth-changed', invalidateOwner)
    window.addEventListener('pagehide', invalidateOwner)
    window.addEventListener('pageshow', restoredPage)
    if (sameOwner()) {
      startList(applied.current)
      api.appMeta({ signal: controller.signal }).then(d => {
        if (usable() && !controller.signal.aborted && d) setMeta(d)
      }).catch(e => { if (!controller.signal.aborted) flash(false, e?.message || 'Không tải được metadata lịch hẹn') })
    } else detectOwner()
    return () => {
      alive.current = false
      controller.abort()
      listRead.current?.controller?.abort()
      detailRead.current?.controller?.abort()
      abortExport()
      listRead.current = null
      detailRead.current = null
      window.removeEventListener('storage', storageChange)
      window.removeEventListener('focus', detectOwner)
      window.removeEventListener('vina:auth-changed', invalidateOwner)
      window.removeEventListener('pagehide', invalidateOwner)
      window.removeEventListener('pageshow', restoredPage)
    }
  }, [])

  const doAction = async (id, fn, okMsg, expectedDetail) => {
    const selected = readyDetail(id, expectedDetail)
    if (!selected) return
    try {
      await fn(id)
      if (!usable()) return
      flash(true, okMsg)
      refreshApplied()
      if (detailRead.current === selected) openDetail(id)
    } catch (e) { flash(false, e.message) }
  }

  const convertToRo = (appDetail) => {
    const s = appDetail?.ser_App
    if (!s || !readyDetail(s.appId, appDetail)) return
    closeDetail()
    navigate(`/repair-orders?fromApp=${s.appId}`, {
      state: {
        fromAppointment: {
          ...s,
          serviceItems: appDetail.lst_Ser_AppServiceItems,
          partItems: appDetail.lst_Ser_AppPartItems,
        }
      }
    })
  }

  const rows = list.phase === 'ready' && !ownerStale ? list.rows : []
  const total = list.phase === 'ready' && !ownerStale ? list.total : 0
  const detail = detailState?.phase === 'ready' && !ownerStale ? detailState.data : null
  const st = String(detail?.ser_App?.appStatus ?? '')



  const appExport = useMemo(() => list.phase === 'ready' && !ownerStale && rows.length > 0 ? ({
    title: 'Đặt hẹn Dịch vụ & Phân bổ Khoang',
    fileNameBase: 'MiniService-LichHenDichVu',
    onExportExcel: () => exportCurrent(list, options => exportTableXlsx({
      title: 'Danh sách Lịch hẹn Dịch vụ',
      sheetName: 'LichHenDichVu',
      fileName: 'MiniService-LichHenDichVu',
      columns: ['ID', 'Số hẹn', 'Biển số', 'Khách hàng', 'Ngày hẹn', 'Giờ hẹn', 'Khoang', 'Loại hẹn', 'Trạng thái'],
      rows: rows.map(r => [r.appId, r.appNo || '', r.plateNo || '', r.cusName || '', fmtDate(r.appDateTimeFrom), r.appTimeFrom || '', r.cavityName || r.cavityID || '', r.appTypeName || r.appTypeCode || '', APP_STATUS_META[String(r.appStatus ?? '')]?.label || r.appStatus || ''])
    }, options)),
    onExportPdf: () => exportCurrent(list, options => exportTablePdf({
      title: 'Danh sách Đặt hẹn Dịch vụ & Phân bổ Khoang',
      sheetName: 'LichHenDichVu',
      fileName: 'MiniService-LichHenDichVu',
      columns: ['Số hẹn', 'Biển số', 'Khách hàng', 'Thời gian hẹn', 'Khoang', 'Loại', 'Trạng thái'],
      rows: rows.map(r => [r.appNo || '', r.plateNo || '', r.cusName || '', `${fmtDate(r.appDateTimeFrom)} ${r.appTimeFrom || ''}`, r.cavityName || r.cavityID || '—', r.appTypeName || r.appTypeCode || '—', APP_STATUS_META[String(r.appStatus ?? '')]?.label || r.appStatus || ''])
    }, options))
  }) : null, [list, ownerStale])
  useVinaPageExport(appExport)

  if (ownerStale) return (
    <section className="msv-appointments card" role="alert">
      <h2>{owner.current === null ? 'Chưa xác minh được phiên làm việc' : 'Phiên làm việc đã thay đổi'}</h2><p>Hãy tải lại trang trước khi xem hoặc thao tác lịch hẹn.</p>
    </section>
  )

  return (
    <div className="msv-appointments">
      <div className="card msv-appointment-panel">
        <div className="card-header">
          <div>
            <h2 className="card-title">Đặt hẹn Dịch vụ &amp; Phân bổ Khoang</h2>
            <div className="muted">Tiếp nhận lịch hẹn · Chọn Khách hàng, Xe, Khoang sửa chữa, Công việc &amp; Phụ tùng dự kiến · Chuyển thẳng sang Lệnh RO</div>
          </div>
          <div className="row">
            <button className="btn sm" onClick={() => { if (usable()) setShowCreate(true) }}>+ Tạo lịch hẹn mới</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <form className="filter-bar msv-appointment-filters" onSubmit={search} aria-label="Tìm kiếm lịch hẹn">
          <label className="f-item" htmlFor="ap-no"><span>Số hẹn</span><input id="ap-no" value={draft.appNo} onChange={e => editFilter('appNo', e.target.value)} placeholder="HEN-..." /></label>
          <label className="f-item" htmlFor="ap-plate"><span>Biển số</span><input id="ap-plate" value={draft.plateNo} onChange={e => editFilter('plateNo', e.target.value)} placeholder="30A-..." /></label>
          <label className="f-item" htmlFor="ap-customer"><span>Khách hàng</span><input id="ap-customer" value={draft.cusName} onChange={e => editFilter('cusName', e.target.value)} /></label>
          <label className="f-item" htmlFor="ap-status"><span>Trạng thái</span>
            <select id="ap-status" value={draft.appStatus} onChange={e => editFilter('appStatus', e.target.value)}>
              <option value="">Tất cả</option>
              <option value="1">Chờ xác nhận</option>
              <option value="2">Đã xác nhận</option>
              <option value="3">Đã tiếp nhận RO</option>
              <option value="5">Đã liên hệ</option>
              <option value="4">Đã hủy</option>
            </select>
          </label>
          <button type="submit" className="btn sm">Tìm kiếm</button>
        </form>

        <section className="msv-appointment-results" aria-busy={list.phase === 'loading'} aria-label="Kết quả lịch hẹn">
          {list.phase !== 'ready' ? (
            <div className="msv-appointment-state" role={list.phase === 'error' ? 'alert' : 'status'}>
              {list.phase === 'loading' && <><SuitePendingStage label="Đang tải lịch hẹn…" compact announce={false} /><span>Chờ phản hồi từ máy chủ.</span></>}
              {list.phase === 'dirty' && <><strong>Bộ lọc đã đổi</strong><span>Nhấn Tìm kiếm để xem kết quả mới.</span></>}
              {list.phase === 'error' && <><strong>Chưa tải được lịch hẹn</strong><span data-private>{list.message}</span><button type="button" className="btn ghost" onClick={refreshApplied}>Thử lại</button></>}
            </div>
          ) : (
            <>
              <div className="msv-appointment-result-head"><strong><span data-private>{total}</span> lịch hẹn theo bộ lọc</strong><span><span data-private>{rows.length}</span> trên trang này · thứ tự từ máy chủ</span></div>
              {rows.length === 0 ? <div className="msv-appointment-state" role="status">
                {total > 0 ? <><strong>Trang này không còn lịch hẹn</strong><span>Máy chủ báo tổng vẫn lớn hơn 0; trang hiện tại không có dòng trả về.</span><button type="button" className="btn ghost" onClick={() => changePage(0)}>Về trang đầu</button></> : <><strong>Không có lịch hẹn phù hợp</strong><span>Thử thay đổi bộ lọc hoặc tìm kiếm khác.</span></>}
              </div> : (
                <>
                  <div className="table-wrap msv-appointment-desktop">
                    <table>
                      <thead><tr><th>ID</th><th>Số hẹn</th><th>Biển số</th><th>Khách hàng</th><th>Ngày giờ hẹn</th><th>Khoang</th><th>Loại</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
                      <tbody>{rows.map(r => (
                        <tr key={r.appId} className="clickable" data-no-row-detail="true" onDoubleClick={e => { if (!e.target.closest('button')) openRow(r, list) }} title="Nhấp đúp để xem chi tiết">
                          <td className="mono">{r.appId}</td><td className="mono"><b>{r.appNo}</b></td><td className="mono">{r.plateNo}</td><td>{r.cusName}</td>
                          <td className="mono">{fmtDate(r.appDateTimeFrom)} {r.appTimeFrom}</td><td>{r.cavityName || r.cavityID || '—'}</td><td>{r.appTypeName || r.appTypeCode || '—'}</td>
                          <td><AppStatusBadge value={r.appStatus} /></td>
                          <td><button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); openRow(r, list) }}>Chi tiết</button></td>
                        </tr>
                      ))}</tbody>
                    </table>
                  </div>
                  <ul className="msv-appointment-agenda" aria-label="Danh sách lịch hẹn">
                    {rows.map(r => (
                      <li key={r.appId} className="msv-appointment-entry">
                        <div className="msv-appointment-time" data-private><strong>{r.appTimeFrom || '—'}</strong><span>{fmtDate(r.appDateTimeFrom) || '—'}</span></div>
                        <div className="msv-appointment-entry-body">
                          <div className="msv-appointment-entry-heading"><strong data-private>{r.appNo || '—'}</strong><AppStatusBadge value={r.appStatus} /></div>
                          <p data-private>{r.plateNo || '—'} · {r.cusName || '—'}</p>
                          <dl><div><dt>Khoang</dt><dd data-private>{r.cavityName || r.cavityID || '—'}</dd></div><div><dt>Loại hẹn</dt><dd data-private>{r.appTypeName || r.appTypeCode || '—'}</dd></div></dl>
                          <div className="msv-appointment-entry-foot"><span data-private>#{r.appId}</span><button type="button" className="btn ghost" onClick={() => openRow(r, list)}>Chi tiết <span aria-hidden="true">→</span></button></div>
                        </div>
                      </li>
                    ))}
                  </ul>
                </>
              )}
              <Pager page={list.query.ft_PageIndex + 1} pageSize={list.query.ft_PageSize} total={total}
                onPage={p => changePage(p - 1)} onPageSize={size => changePage(0, size)} />
            </>
          )}
        </section>
      </div>



      {showCreate && (
        <AppointmentCreateModal
          meta={meta}
          defaultDealer={sess?.dealerCode || 'VNN054'}
          onClose={() => setShowCreate(false)}
          onSaved={(r) => { if (!usable()) return; setShowCreate(false); flash(true, 'Đã tạo lịch hẹn thành công!'); refreshApplied(); const id = r?.ser_App?.appId ?? r?.appId; if (id) openDetail(id) }}
        />
      )}

      {detailState && (
        <div className="msv-appointment-detail">
        <Modal title={detail ? `Lịch hẹn ${detail.ser_App?.appNo || ''} (#${detail.ser_App?.appId})` : `Chi tiết lịch hẹn (#${detailState.id})`} size="wide" onClose={closeDetail}
          footer={detail ? (
            <>
              {(st === '1' || st === '5') && (
                <>
                  <button className="btn success sm" onClick={() => doAction(detail.ser_App.appId, api.appConfirm, 'Đã xác nhận lịch hẹn!', detail)}>✓ Xác nhận hẹn</button>
                  <button className="btn danger sm" onClick={() => setCancelId({ id: detail.ser_App.appId, data: detail })}>× Hủy hẹn</button>
                </>
              )}
              {st === '2' && (
                <>
                  <button className="btn danger sm" onClick={() => setCancelId({ id: detail.ser_App.appId, data: detail })}>× Hủy hẹn</button>
                  <button className="btn success sm" onClick={() => convertToRo(detail)}>Tiếp nhận &amp; Lập Lệnh RO →</button>
                </>
              )}
              {st === '3' && detail.ser_App?.roID && (
                <button className="btn sm" onClick={() => { if (!readyDetail(detail.ser_App.appId, detail)) return; closeDetail(); navigate(`/repair-orders?roId=${detail.ser_App.roID}`) }}>
                  Xem Lệnh RO {detail.ser_App.roNo || `#${detail.ser_App.roID}`} →
                </button>
              )}
              {st === '4' && <span className="muted">Lịch hẹn đã bị hủy</span>}
            </>
          ) : null}>
          {detail ? <>
          <div className="dl">
            <div className="dl-item"><span className="k">Số hẹn</span><span className="v mono">{detail.ser_App?.appNo}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><AppStatusBadge value={detail.ser_App?.appStatus} /></span></div>
            <div className="dl-item"><span className="k">Khách hàng</span><span className="v">{detail.ser_App?.cusName} ({detail.ser_App?.cusTel || detail.ser_App?.cusMobile || '—'})</span></div>
            <div className="dl-item"><span className="k">Xe / Biển số / VIN</span><span className="v mono">{detail.ser_App?.plateNo} · {detail.ser_App?.modelName || '—'} · {detail.ser_App?.frameNo || '—'}</span></div>
            <div className="dl-item"><span className="k">Thời gian hẹn</span><span className="v">{fmtDate(detail.ser_App?.appDateTimeFrom)} {detail.ser_App?.appTimeFrom}</span></div>
            <div className="dl-item"><span className="k">Khoang / CVDV</span><span className="v">{detail.ser_App?.cavityName || '—'} · {detail.ser_App?.cvdvCode || '—'}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Yêu cầu khách hàng</span><span className="v">{detail.ser_App?.cusRequest || '—'}</span></div>
          </div>
          <div className="section-h">Công việc dự kiến ({detail.lst_Ser_AppServiceItems.length})</div>
          <div className="table-wrap" style={{ marginBottom: 10 }}>
            <table><thead><tr><th>Mã CV</th><th>Tên công việc</th><th className="right">Giờ TC</th></tr></thead>
              <tbody>
                {detail.lst_Ser_AppServiceItems.length === 0 && <tr><td colSpan={3} className="center muted">Chưa có công việc dự kiến.</td></tr>}
                {detail.lst_Ser_AppServiceItems.map((s, i) => <tr key={i}><td className="mono">{s.serCode}</td><td>{s.serName}</td><td className="right">{s.stdManHour}</td></tr>)}
              </tbody>
            </table>
          </div>
          <div className="section-h">Phụ tùng dự kiến ({detail.lst_Ser_AppPartItems.length})</div>
          <div className="table-wrap">
            <table><thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th className="right">SL</th></tr></thead>
              <tbody>
                {detail.lst_Ser_AppPartItems.length === 0 && <tr><td colSpan={3} className="center muted">Chưa có phụ tùng dự kiến.</td></tr>}
                {detail.lst_Ser_AppPartItems.map((p, i) => <tr key={i}><td className="mono">{p.partCode}</td><td>{p.vieName}</td><td className="right">{p.quantity}</td></tr>)}
              </tbody>
            </table>
          </div>
          </> : (
            <div className="msv-appointment-state" role={detailState.phase === 'error' ? 'alert' : 'status'}>
              {detailState.phase === 'loading' ? <SuitePendingStage label="Đang tải chi tiết lịch hẹn…" compact announce={false} /> : <>
                <strong>Chưa mở được lịch hẹn</strong><span data-private>{detailState.message}</span>
                <button type="button" className="btn ghost" onClick={() => { if (detailRead.current === detailState) openDetail(detailState.id) }}>Thử lại</button>
              </>}
            </div>
          )}
        </Modal>
        </div>
      )}
      {cancelId && <ConfirmModal title="Hủy lịch hẹn" danger okLabel="Hủy hẹn" target="Lịch đã hủy không mở lại được." onClose={() => setCancelId(null)} onOk={() => { doAction(cancelId.id, api.appCancel, 'Đã hủy lịch hẹn!', cancelId.data); setCancelId(null) }} />}
    </div>
  )
}

function AppointmentCreateModal({ meta, defaultDealer, onClose, onSaved }) {
  const [f, setF] = useState({
    carID: '', cusID: '', plateNo: '', cusName: '', dealerCode: defaultDealer,
    cavityID: meta.cavities?.[0]?.id || '', appTypeCode: meta.appTypes?.[0]?.appTypeCode || 'BD',
    appDateTimeFrom: addDaysIso(1), appTimeFrom: '08:30',
    appDateTime: addDaysIso(1), appTime: '11:30',
    cusRequest: 'Bảo dưỡng định kỳ', cvdvCode: 'CVDV01'
  })
  const [svcs, setSvcs] = useState([])
  const [parts, setParts] = useState([])
  const [picker, setPicker] = useState(null) // 'svc' | 'part'
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!f.carID || !f.cusID) return setErr('Vui lòng chọn Xe & Khách hàng qua nút Chọn.')
    setSaving(true)
    try {
      const payload = {
        Ser_App: {
          DealerCode: f.dealerCode || defaultDealer,
          CarID: Number(f.carID),
          CusID: Number(f.cusID),
          CavityID: String(f.cavityID || meta.cavities?.[0]?.id || '1'),
          AppTypeCode: f.appTypeCode || 'BD',
          AppDateTimeFrom: f.appDateTimeFrom,
          AppTimeFrom: f.appTimeFrom,
          AppDateTime: f.appDateTime,
          AppTime: f.appTime,
          CusRequest: f.cusRequest,
          CVDVCode: f.cvdvCode,
        },
        Lst_Ser_AppServiceItems: svcs.map(s => ({ SerID: String(s.serID || s.serCode), SerCode: s.serCode, SerName: s.serName, StdManHour: Number(s.stdManHour) || 1 })),
        Lst_Ser_AppPartItems: parts.map(p => ({ PartID: Number(p.partID), PartCode: p.partCode, Quantity: Number(p.quantity) || 1 }))
      }
      const res = await api.appCreate(payload)
      onSaved(res?.data)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Tạo lịch hẹn dịch vụ mới" size="xl" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="app-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Lịch hẹn'}</button></>}>
      <form id="app-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField label="Xe & Khách hàng" type="customerCar" required value={f.carID}
            onChange={v => setF({ ...f, carID: v })}
            onPickRow={row => setF(p => ({
              ...p,
              carID: String(getPropCI(row, 'carID') ?? p.carID),
              cusID: String(getPropCI(row, 'cusID') ?? p.cusID),
              plateNo: getPropCI(row, 'plateNo') || '',
              cusName: getPropCI(row, 'cusName') || '',
              dealerCode: getPropCI(row, 'dealerCode') || p.dealerCode,
            }))} />
          <div><label>Thông tin Xe / Khách</label><input readOnly value={f.plateNo ? `${f.plateNo} — ${f.cusName}` : 'Chưa chọn xe'} /></div>
          <PickerField label="Khoang sửa chữa" type="cavity" value={f.cavityID} onChange={v => setF({ ...f, cavityID: v })} />
          <div>
            <label>Loại cuộc hẹn</label>
            <select value={f.appTypeCode} onChange={e => setF({ ...f, appTypeCode: e.target.value })}>
              {(meta.appTypes || []).map(t => <option key={t.appTypeCode} value={t.appTypeCode}>{t.appTypeName}</option>)}
              {(!meta.appTypes || meta.appTypes.length === 0) && <option value="BD">Bảo dưỡng</option>}
              {meta.appTypes && meta.appTypes.length > 0 && f.appTypeCode && !meta.appTypes.some(t => t.appTypeCode === f.appTypeCode) && (
                <option value={f.appTypeCode}>{f.appTypeCode}</option>
              )}
            </select>
          </div>
          <div><label>Ngày hẹn *</label><input type="date" required value={f.appDateTimeFrom} onChange={e => setF({ ...f, appDateTimeFrom: e.target.value })} /></div>
          <div><label>Giờ hẹn</label><input value={f.appTimeFrom} onChange={e => setF({ ...f, appTimeFrom: e.target.value })} /></div>
          <div><label>Ngày dự kiến giao</label><input type="date" value={f.appDateTime} onChange={e => setF({ ...f, appDateTime: e.target.value })} /></div>
          <div><label>Giờ dự kiến giao</label><input value={f.appTime} onChange={e => setF({ ...f, appTime: e.target.value })} /></div>
          <div style={{ gridColumn: '1 / -1' }}><label>Yêu cầu khách hàng</label><input value={f.cusRequest} onChange={e => setF({ ...f, cusRequest: e.target.value })} /></div>
        </div>

        <div className="section-h">
          <span>Công việc dự kiến ({svcs.length} dòng)</span>
          <button type="button" className="btn ghost sm" onClick={() => setPicker('svc')}>+ Chọn Công việc</button>
        </div>
        <div className="table-wrap" style={{ marginBottom: 10 }}>
          <table><thead><tr><th>Mã CV</th><th>Tên công việc</th><th style={{ width: 90 }}>Giờ TC</th><th style={{ width: 42 }}></th></tr></thead>
            <tbody>
              {svcs.length === 0 && <tr><td colSpan={4} className="center muted">Chưa chọn công việc dự kiến.</td></tr>}
              {svcs.map((s, i) => (
                <tr key={i}><td className="mono">{s.serCode}</td><td>{s.serName}</td>
                  <td><input type="number" step="0.1" style={{ width: 75 }} value={s.stdManHour} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, stdManHour: e.target.value } : x))} /></td>
                  <td><button type="button" className="btn danger xs" onClick={() => setSvcs(p => p.filter((_, j) => j !== i))}>×</button></td></tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="section-h">
          <span>Phụ tùng dự kiến ({parts.length} dòng)</span>
          <button type="button" className="btn ghost sm" onClick={() => setPicker('part')}>+ Chọn Phụ tùng</button>
        </div>
        <div className="table-wrap">
          <table><thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th style={{ width: 90 }}>SL</th><th style={{ width: 42 }}></th></tr></thead>
            <tbody>
              {parts.length === 0 && <tr><td colSpan={4} className="center muted">Chưa chọn phụ tùng dự kiến.</td></tr>}
              {parts.map((p, i) => (
                <tr key={i}><td className="mono">{p.partCode}</td><td>{p.vieName}</td>
                  <td><input type="number" min="1" style={{ width: 75 }} value={p.quantity} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, quantity: e.target.value } : x))} /></td>
                  <td><button type="button" className="btn danger xs" onClick={() => setParts(prev => prev.filter((_, j) => j !== i))}>×</button></td></tr>
              ))}
            </tbody>
          </table>
        </div>
      </form>

      {picker === 'svc' && (
        <PopupPickerModal type="service" multi onClose={() => setPicker(null)} onSelect={arr => {
          setSvcs(prev => [...prev, ...arr.map(x => ({ serID: getPropCI(x, 'serID'), serCode: getPropCI(x, 'serCode'), serName: getPropCI(x, 'serName'), stdManHour: getPropCI(x, 'stdManHour') || 1 }))])
        }} />
      )}
      {picker === 'part' && (
        <PopupPickerModal type="part" multi onClose={() => setPicker(null)} onSelect={arr => {
          setParts(prev => [...prev, ...arr.map(x => ({ partID: getPropCI(x, 'partID'), partCode: getPropCI(x, 'partCode'), vieName: getPropCI(x, 'vieName'), quantity: 1 }))])
        }} />
      )}
    </Modal>
  )
}
