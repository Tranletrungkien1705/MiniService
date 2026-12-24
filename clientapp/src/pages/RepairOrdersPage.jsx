/**
 * RepairOrdersPage.jsx — Danh sách Lệnh sửa chữa & Báo giá xưởng (Ser_RO).
 * Mọi thao tác Tạo mới / Xem chi tiết / Xử lý điều hướng thẳng sang không gian Toàn trang 6-Tab (/repair-orders/new & /repair-orders/:roId).
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import {
  api,
  downloadExportFile,
  exportTablePdf,
  fetchAllPages,
  fetchExportBlob,
  fmtMoney,
  roStatusLabel
} from '../api'
import { Flash, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui'

const EMPTY = { plateNo: '', roNo: '', cusName: '', dealerCode: '', status: '', checkInDateFrom: '', checkInDateTo: '' }
const STATUSES = ['CRE', 'PRT', 'NORE', 'W4P', 'HPA', 'HRO', 'INGA', 'RPRD', 'CEND', 'PAID', 'FNS', 'REJ']

export default function RepairOrdersPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()

  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ ...EMPTY, status: searchParams.get('status') || '', ft_PageIndex: 0, ft_PageSize: 15 }) // đang áp dụng; ?status= mở từ bảng điều hành
  const [draft, setDraft] = useState({ ...EMPTY, status: searchParams.get('status') || '' }) // đang gõ, chỉ áp dụng khi bấm Tìm kiếm
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => {
    const m = { ok, text }
    setMsg(m)
    if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 5000)
  }

  // Giữ tương thích ngược 100% cho các deep-link cũ (?roId=, ?fromApp=, location.state) -> chuyển thẳng sang Full-Page
  useEffect(() => {
    const st = location.state
    const qRoId = searchParams.get('roId')
    const qFromApp = searchParams.get('fromApp')

    if (qRoId && Number(qRoId) > 0) {
      navigate(`/repair-orders/${Number(qRoId)}`, { replace: true })
      return
    }
    if (st?.fromAppointment || st?.fromCustomerCar) {
      navigate('/repair-orders/new', { replace: true, state: st })
      return
    }
    if (qFromApp) {
      navigate(`/repair-orders/new?fromApp=${encodeURIComponent(qFromApp)}`, { replace: true })
    }
  }, [location.state, searchParams, navigate])

  const reqRef = useRef(0)
  const load = async (f = filter) => {
    const id = ++reqRef.current
    setLoading(true)
    try {
      const r = await api.roSearch(f)
      if (id !== reqRef.current) return
      setRows(r.items || [])
      setTotal(r.total || 0)
    } catch (e) {
      if (id === reqRef.current) flash(false, e.message)
    } finally {
      if (id === reqRef.current) setLoading(false)
    }
  }

  useEffect(() => {
    load(filter)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter])

  const roExport = useMemo(() => ({
    title: 'Danh sách Lệnh sửa chữa & Báo giá xưởng',
    fileNameBase: 'MiniService-LenhSuaChua-RO',
    onExportExcel: () => downloadExportFile('/export/ro.xlsx', {
      dealerCode: filter.dealerCode,
      plateNo: filter.plateNo,
      roNo: filter.roNo,
      cusName: filter.cusName,
      checkInDateFrom: filter.checkInDateFrom,
      checkInDateTo: filter.checkInDateTo,
      status: filter.status
    }, 'LenhSuaChua_RO.xlsx'),
    onExportPdf: async () => {
      const all = await fetchAllPages(p => api.roSearch({ ...filter, ...p }))
      return exportTablePdf({
        title: 'Danh sách Lệnh Sửa Chữa & Báo Giá Xưởng',
        sheetName: 'LenhSuaChua_RO',
        fileName: 'MiniService-LenhSuaChua-RO',
        columns: ['ID', 'Số RO', 'Biển số', 'Khách hàng', 'Model', 'Đại lý', 'Tổng sau VAT', 'Trạng thái'],
        rows: all.map(r => [
          r.roID,
          r.roNo || '',
          r.plateNo || '',
          r.cusName || '',
          r.modelName || '—',
          r.dealerCode || '',
          fmtMoney(r.totalAfterVat),
          roStatusLabel(r.status, r.statusName)
        ])
      })
    }
  }), [filter])
  useVinaPageExport(roExport, [roExport])

  const openSlipPdf = async (r) => {
    try {
      const { blob, fileName } = await fetchExportBlob(`/export/ro/${r.roID}/slip.pdf`)
      openVinaPdfPreview(blob, `Phiếu Lệnh Sửa Chữa ${r.roNo || `#${r.roID}`} (A4)`, fileName || `Phieu_RO_${r.roNo || r.roID}.pdf`)
    } catch (e) {
      flash(false, e.message)
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Lệnh sửa chữa &amp; Báo giá xưởng</h2>
            <div className="muted">Nhấp mã RO, nút Xem chi tiết hoặc nhấp đúp dòng để mở Không gian Lệnh SC Toàn trang 6-Tab</div>
          </div>
          <div className="row">
            <button type="button" className="btn sm" onClick={() => navigate('/repair-orders/new')}>
              + Tạo Lệnh SC mới
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <form className="filter-bar" onSubmit={e => { e.preventDefault(); setFilter({ ...draft, ft_PageIndex: 0, ft_PageSize: filter.ft_PageSize }) }}>
          <div className="f-item"><label>Biển số</label><input value={draft.plateNo} onChange={e => setDraft({ ...draft, plateNo: e.target.value })} placeholder="30A-..." /></div>
          <div className="f-item"><label>Số RO</label><input value={draft.roNo} onChange={e => setDraft({ ...draft, roNo: e.target.value })} placeholder="RO-..." /></div>
          <div className="f-item"><label>Tên khách hàng</label><input value={draft.cusName} onChange={e => setDraft({ ...draft, cusName: e.target.value })} /></div>
          <div className="f-item" style={{ minWidth: 185 }}><PickerField label="Đại lý" type="dealer" value={draft.dealerCode} onChange={v => setDraft({ ...draft, dealerCode: v })} /></div>
          <div className="f-item"><label>Từ ngày</label><input type="date" value={draft.checkInDateFrom} onChange={e => setDraft({ ...draft, checkInDateFrom: e.target.value })} /></div>
          <div className="f-item"><label>Đến ngày</label><input type="date" value={draft.checkInDateTo} onChange={e => setDraft({ ...draft, checkInDateTo: e.target.value })} /></div>
          <div className="f-item"><label htmlFor="ro-status">Trạng thái</label><select id="ro-status" value={draft.status} onChange={e => setDraft({ ...draft, status: e.target.value })}><option value="">Tất cả</option>{draft.status.includes(',') && <option value={draft.status}>{draft.status.split(',').map(s => roStatusLabel(s)).join(', ')}</option>}{STATUSES.map(s => <option key={s} value={s}>{roStatusLabel(s)}</option>)}</select></div>
          <button type="submit" className="btn sm">Tìm kiếm</button>
          <button type="button" className="btn gray sm" onClick={() => { setDraft(EMPTY); setFilter({ ...EMPTY, ft_PageIndex: 0, ft_PageSize: 15 }) }}>Làm mới</button>
        </form>

        <div className="table-wrap" data-no-row-detail="true">
          <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Số RO</th>
                <th>Biển số</th>
                <th>Khách hàng</th>
                <th>Model</th>
                <th>Đại lý</th>
                <th className="right">Tổng sau VAT</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có Lệnh sửa chữa nào.</td></tr>}
              {!loading && rows.map(r => (
                <tr
                  key={r.roID}
                  className="clickable"
                  data-no-row-detail="true"
                  onDoubleClick={() => navigate(`/repair-orders/${r.roID}`)}
                  title="Nhấp đúp để mở hồ sơ Lệnh SC toàn trang"
                >
                  <td className="mono">{r.roID}</td>
                  <td className="mono">
                    <Link
                      to={`/repair-orders/${r.roID}`}
                      className="msv-code-link"
                      onClick={e => e.stopPropagation()}
                    >
                      <b>{r.roNo}</b>
                    </Link>
                  </td>
                  <td className="mono"><b>{r.plateNo}</b></td>
                  <td>{r.cusName}</td>
                  <td>{r.modelName || '—'}</td>
                  <td className="mono">{r.dealerCode}</td>
                  <td className="right mono"><b>{fmtMoney(r.totalAfterVat)}</b></td>
                  <td><StatusBadge value={r.status} text={roStatusLabel(r.status, r.statusName)} /></td>
                  <td>
                    <div className="row" style={{ gap: 4, flexWrap: 'nowrap' }} onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn ghost xs" onClick={() => navigate(`/repair-orders/${r.roID}`)}>
                        Xem chi tiết
                      </button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="Xem trước & In Phiếu Lệnh sửa chữa A4 (.pdf)"
                        onClick={() => openSlipPdf(r)}
                      >
                        In Phiếu A4
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager
          page={filter.ft_PageIndex + 1}
          pageSize={filter.ft_PageSize}
          total={total}
          onPage={p => setFilter({ ...filter, ft_PageIndex: p - 1 })}
          onPageSize={s => setFilter({ ...filter, ft_PageIndex: 0, ft_PageSize: s })}
        />
      </div>
    </div>
  )
}
