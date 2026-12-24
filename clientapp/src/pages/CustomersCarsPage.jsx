/**
 * CustomersCarsPage.jsx — Quản lý hồ sơ Khách hàng & Xe dịch vụ.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, fetchAllPages, exportTablePdf, exportTableXlsx, fmtDate, fmtMoney, fmtNum, getSession } from '../api'
import { Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'
import { ConfirmModal } from './GenericModulePage'

export default function CustomersCarsPage() {
  const sess = getSession()
  const navigate = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ cusName: '', phone: '', plateNo: '', frameNo: '', dealerCode: '', isActive: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [applied, setApplied] = useState({})
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [cusModal, setCusModal] = useState(null) // null | { mode: 'create'|'edit', data }
  const [carModal, setCarModal] = useState(null) // null | { mode: 'create'|'edit', data }
  const [extraModal, setExtraModal] = useState(null) // { title, kind, data, row }

  const flash = (ok, text) => { const m = { ok, text }; setMsg(m); if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.customerCarsSearch(f)
      setRows(r.items); setTotal(r.total); setApplied(f)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.ft_PageIndex, filter.ft_PageSize])

  const toggleActive = async (row) => {
    try {
      const turnOn = row.isActive !== '1'
      await api.customerActive(row.cusID, turnOn)
      flash(true, `Đã ${turnOn ? 'mở khóa' : 'khóa'} khách hàng ${row.cusName}`)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  const [lockRow, setLockRow] = useState(null)

  const openDebit = async (row) => {
    try {
      const r = await api.customerDebit(row.cusID)
      setExtraModal({ title: `Công nợ Khách hàng: ${row.cusName} (#${row.cusID})`, kind: 'debit', data: r.data, row })
    } catch (e) { flash(false, e.message) }
  }

  const openHistory = async (row) => {
    try {
      const r = await api.customerRoHistory(row.plateNo || '', row.frameNo || '')
      setExtraModal({ title: `Lịch sử sửa chữa xe: ${row.plateNo || row.cusName}`, kind: 'history', data: r.items || r.data || [], row })
    } catch (e) { flash(false, e.message) }
  }

  const startRoFromCar = (row) => {
    setDetailRow(null)
    navigate('/repair-orders', { state: { fromCustomerCar: row } })
  }

  const allRows = () => fetchAllPages(p => api.customerCarsSearch({ ...applied, ...p }))
  const cusCarExport = useMemo(() => ({
    title: 'Hồ sơ Khách hàng & Xe dịch vụ',
    fileNameBase: 'MiniService-KhachHang-Xe',
    onExportExcel: async () => exportTableXlsx({
      title: 'Danh bạ Khách hàng & Xe dịch vụ',
      sheetName: 'KhachHangXe',
      fileName: 'MiniService-KhachHang-Xe',
      columns: ['Mã KH', 'Khách hàng', 'SĐT', 'Biển số', 'Số khung (VIN)', 'Model', 'Đại lý', 'Địa chỉ', 'Trạng thái'],
      rows: (await allRows()).map(r => [r.cusID, r.cusName || '', r.mobile || r.tel || '', r.plateNo || '', r.frameNo || '', r.modelName || r.modelID || '', r.dealerCode || '', r.address || '', r.isActive === '1' ? 'Hoạt động' : 'Khóa'])
    }),
    onExportPdf: async () => exportTablePdf({
      title: 'Danh bạ Khách hàng & Xe dịch vụ',
      sheetName: 'KhachHangXe',
      fileName: 'MiniService-KhachHang-Xe',
      columns: ['Mã KH', 'Khách hàng', 'SĐT', 'Biển số', 'Số khung (VIN)', 'Model', 'Đại lý'],
      rows: (await allRows()).map(r => [r.cusID, r.cusName || '', r.mobile || r.tel || '—', r.plateNo || '—', r.frameNo || '—', r.modelName || r.modelID || '—', r.dealerCode || ''])
    })
  }), [applied])
  useVinaPageExport(cusCarExport, [cusCarExport])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Khách hàng &amp; Xe dịch vụ</h2>
            <div className="muted">Quản lý hồ sơ Khách hàng, Xe, Biển số / VIN, Công nợ &amp; Lịch sử sửa chữa</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => setCarModal({
              mode: 'create',
              data: { cusID: '', dealerCode: sess?.dealerCode || 'VNN054', plateNo: '', frameNo: '', engineNo: '', modelID: '', modelName: '', tradeMarkCode: 'HYUNDAI', tradeMarkName: 'Hyundai', productYear: new Date().getFullYear(), currentKm: 0, colorCode: '', flagPlateNo: '1', isActive: '1' }
            })}>+ Thêm Xe mới</button>
            <button className="btn sm" onClick={() => setCusModal({
              mode: 'create',
              data: { dealerCode: sess?.dealerCode || 'VNN054', cusName: '', mobile: '', tel: '', address: '', provinceCode: '01', districtCode: '001', email: '', taxCode: '', idCardNo: '', sex: '1', cusTypeID: 'CANHAN', cusPersonType: '1', isActive: '1' }
            })}>+ Tạo Khách hàng</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Tên khách hàng</label>
            <input value={filter.cusName} onChange={e => setFilter({ ...filter, cusName: e.target.value })} placeholder="Nguyễn Văn..." />
          </div>
          <div className="f-item">
            <label>Số điện thoại</label>
            <input value={filter.phone} onChange={e => setFilter({ ...filter, phone: e.target.value })} placeholder="09..." />
          </div>
          <div className="f-item">
            <label>Biển số xe</label>
            <input value={filter.plateNo} onChange={e => setFilter({ ...filter, plateNo: e.target.value })} placeholder="30A-..." />
          </div>
          <div className="f-item">
            <label>Số khung (VIN)</label>
            <input value={filter.frameNo} onChange={e => setFilter({ ...filter, frameNo: e.target.value })} />
          </div>
          <div className="f-item" style={{ minWidth: 190 }}>
            <PickerField label="Đại lý" type="dealer" value={filter.dealerCode} onChange={v => setFilter({ ...filter, dealerCode: v })} />
          </div>
          <button className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
          <button className="btn gray sm" onClick={() => { const nf = { cusName: '', phone: '', plateNo: '', frameNo: '', dealerCode: '', isActive: '', ft_PageIndex: 0, ft_PageSize: 15 }; setFilter(nf); load(nf) }}>Làm mới</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã KH</th><th>Khách hàng</th><th>SĐT</th><th>Biển số</th><th>Số khung (VIN)</th><th>Model</th><th>Đại lý</th><th>TT</th><th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu khách hàng / xe.</td></tr>}
              {!loading && rows.map((r, idx) => (
                <tr key={`${r.cusID}_${r.carID || 'noc'}_${idx}`} className="clickable" data-no-row-detail="true" onDoubleClick={() => setDetailRow(r)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono">{r.cusID}</td>
                  <td><b>{r.cusName}</b><div className="muted" style={{ fontSize: 11.5 }}>{r.address || ''}</div></td>
                  <td className="mono" style={{ whiteSpace: 'nowrap' }}>{r.mobile || r.tel || '—'}</td>
                  <td className="mono" style={{ whiteSpace: 'nowrap' }}><b>{r.plateNo || '—'}</b></td>
                  <td className="mono" style={{ whiteSpace: 'nowrap' }}>{r.frameNo || '—'}</td>
                  <td>{r.modelName || r.modelID || '—'}</td>
                  <td className="mono" style={{ whiteSpace: 'nowrap' }}>{r.dealerCode}</td>
                  <td>{r.isActive === '1' ? <span className="badge success">Hoạt động</span> : <span className="badge danger">Đã khóa</span>}</td>
                  <td>
                    <div className="row" style={{ flexWrap: 'wrap', gap: 4 }} onClick={e => e.stopPropagation()}>
                      <button className="btn ghost xs" onClick={() => setCusModal({ mode: 'edit', data: { ...r } })}>Sửa KH</button>
                      {r.carID ? (
                        <button className="btn ghost xs" onClick={() => setCarModal({ mode: 'edit', data: { ...r } })}>Sửa Xe</button>
                      ) : (
                        <button className="btn xs" onClick={() => setCarModal({ mode: 'create', data: { cusID: String(r.cusID), dealerCode: r.dealerCode || 'VNN054', plateNo: '', frameNo: '', engineNo: '', modelID: '', modelName: '', tradeMarkCode: 'HYUNDAI', tradeMarkName: 'Hyundai', productYear: new Date().getFullYear(), currentKm: 0, flagPlateNo: '1', isActive: '1' } })}>+ Thêm Xe</button>
                      )}
                      <button className="btn gray xs" onClick={() => openDebit(r)}>Công nợ</button>
                      <button className="btn gray xs" onClick={() => openHistory(r)}>Lịch sử RO</button>
                      <button className={`btn xs ${r.isActive === '1' ? 'danger' : 'success'}`} onClick={() => r.isActive === '1' ? setLockRow(r) : toggleActive(r)}>
                        {r.isActive === '1' ? 'Khóa' : 'Mở'}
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

      {detailRow && (
        <Modal
          title={`Hồ sơ Khách hàng & Xe — ${detailRow.cusName}${detailRow.plateNo ? ` (${detailRow.plateNo})` : ''}`}
          size="wide"
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button className="btn ghost sm" onClick={() => { const r = detailRow; setDetailRow(null); setCusModal({ mode: 'edit', data: { ...r } }) }}>✎ Sửa Khách hàng</button>
              {detailRow.carID ? (
                <button className="btn ghost sm" onClick={() => { const r = detailRow; setDetailRow(null); setCarModal({ mode: 'edit', data: { ...r } }) }}>✎ Sửa thông tin Xe</button>
              ) : (
                <button className="btn ghost sm" onClick={() => { const r = detailRow; setDetailRow(null); setCarModal({ mode: 'create', data: { cusID: String(r.cusID), dealerCode: r.dealerCode || 'VNN054', plateNo: '', frameNo: '', engineNo: '', modelID: '', modelName: '', tradeMarkCode: 'HYUNDAI', tradeMarkName: 'Hyundai', productYear: new Date().getFullYear(), currentKm: 0, flagPlateNo: '1', isActive: '1' } }) }}>+ Thêm Xe</button>
              )}
              <button className="btn gray sm" onClick={() => { const r = detailRow; setDetailRow(null); openDebit(r) }}>Công nợ</button>
              <button className="btn gray sm" onClick={() => { const r = detailRow; setDetailRow(null); openHistory(r) }}>Lịch sử RO</button>
              {detailRow.carID && (
                <button className="btn sm" onClick={() => startRoFromCar(detailRow)}>Lập Lệnh RO mới →</button>
              )}
            </>
          }
        >
          <div className="section-h" style={{ marginTop: 0 }}>Thông tin Khách hàng</div>
          <div className="dl">
            <div className="dl-item"><span className="k">Mã KH / Trạng thái</span><span className="v"><span className="mono">#{detailRow.cusID}</span> <StatusBadge value={detailRow.isActive} /></span></div>
            <div className="dl-item"><span className="k">Họ và tên</span><span className="v">{detailRow.cusName}</span></div>
            <div className="dl-item"><span className="k">Số điện thoại</span><span className="v mono">{detailRow.mobile || detailRow.tel || '—'}</span></div>
            <div className="dl-item"><span className="k">Email</span><span className="v">{detailRow.email || '—'}</span></div>
            <div className="dl-item"><span className="k">CCCD / Mã số thuế</span><span className="v mono">{detailRow.idCardNo || '—'} / {detailRow.taxCode || '—'}</span></div>
            <div className="dl-item"><span className="k">Đại lý quản lý</span><span className="v mono">{detailRow.dealerCode || '—'}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Địa chỉ</span><span className="v">{detailRow.address || '—'}</span></div>
          </div>

          <div className="section-h">Thông tin Xe dịch vụ</div>
          {!detailRow.carID ? (
            <div className="muted" style={{ padding: '10px 0' }}>Khách hàng này chưa gắn xe dịch vụ.</div>
          ) : (
            <div className="dl">
              <div className="dl-item"><span className="k">Biển số xe</span><span className="v mono">{detailRow.plateNo || '—'}</span></div>
              <div className="dl-item"><span className="k">Số khung (VIN)</span><span className="v mono">{detailRow.frameNo || '—'}</span></div>
              <div className="dl-item"><span className="k">Số máy</span><span className="v mono">{detailRow.engineNo || '—'}</span></div>
              <div className="dl-item"><span className="k">Hãng / Model</span><span className="v">{detailRow.tradeMarkName || detailRow.tradeMarkCode || 'Hyundai'} · {detailRow.modelName || detailRow.modelID || '—'}</span></div>
              <div className="dl-item"><span className="k">Năm SX / Màu</span><span className="v">{detailRow.productYear || '—'} · {detailRow.colorCode || '—'}</span></div>
              <div className="dl-item"><span className="k">Số Km gần nhất</span><span className="v mono">{fmtNum(detailRow.currentKm ?? 0)} km</span></div>
            </div>
          )}
        </Modal>
      )}

      {cusModal && (
        <CustomerFormModal
          mode={cusModal.mode}
          initial={cusModal.data}
          onClose={() => setCusModal(null)}
          onSaved={(text) => { setCusModal(null); flash(true, text); load(filter) }}
        />
      )}

      {carModal && (
        <CarFormModal
          mode={carModal.mode}
          initial={carModal.data}
          onClose={() => setCarModal(null)}
          onSaved={(text) => { setCarModal(null); flash(true, text); load(filter) }}
        />
      )}

      {extraModal && (
        <Modal title={extraModal.title} size="xl" onClose={() => setExtraModal(null)}>
          {extraModal.kind === 'debit' && (
            <CustomerDebitView
              data={extraModal.data}
              onOpenRo={(roId) => { setExtraModal(null); navigate(`/repair-orders?roId=${roId}`) }}
            />
          )}
          {extraModal.kind === 'history' && (
            <CustomerHistoryView
              items={extraModal.data}
              onOpenRo={(roId) => { setExtraModal(null); navigate(`/repair-orders?roId=${roId}`) }}
            />
          )}
        </Modal>
      )}
      {lockRow && <ConfirmModal title="Khóa khách hàng" danger okLabel="Khóa" target={`Khóa ${lockRow.cusName}? Khách bị khóa sẽ không đặt được lịch hẹn.`} onClose={() => setLockRow(null)} onOk={() => { toggleActive(lockRow); setLockRow(null) }} />}
    </div>
  )
}

function CustomerDebitView({ data, onOpenRo }) {
  const summary = data?.summary || {}
  const debits = data?.debits || []
  const payments = data?.payments || []
  const cus = data?.customer || {}

  const totalDebit = summary.debitAmount ?? data?.totalDebitAmount ?? 0
  const totalPaid = summary.paymentAmount ?? data?.totalPaidAmount ?? 0
  const balance = summary.balance ?? data?.remainAmount ?? (totalDebit - totalPaid)

  const debitTypeLabel = (t) => {
    if (String(t) === '1') return 'Khách hàng'
    if (String(t) === '2') return 'Bảo hiểm'
    if (String(t) === '3') return 'Nhà cung cấp'
    return t || 'Khác'
  }

  return (
    <div>
      {cus.cusName && (
        <div className="dl" style={{ marginBottom: 12 }}>
          <div className="dl-item"><span className="k">Khách hàng</span><span className="v">{cus.cusName} (#{cus.cusID})</span></div>
          <div className="dl-item"><span className="k">Biển số mặc định</span><span className="v mono">{cus.plateNo || '—'}</span></div>
          <div className="dl-item"><span className="k">Địa chỉ</span><span className="v">{cus.address || '—'}</span></div>
        </div>
      )}

      <div className="kpi-mini-grid">
        <div className="kpi-mini">
          <span className="k">Tổng phát sinh nợ</span>
          <span className="v">{fmtMoney(totalDebit)}</span>
        </div>
        <div className="kpi-mini">
          <span className="k">Đã thanh toán</span>
          <span className="v" style={{ color: 'var(--ok)' }}>{fmtMoney(totalPaid)}</span>
        </div>
        <div className="kpi-mini">
          <span className="k">Số dư còn phải thu</span>
          <span className="v" style={{ color: balance > 0 ? 'var(--err)' : 'var(--ok)' }}>{fmtMoney(balance)}</span>
        </div>
      </div>

      <div className="section-h">Chi tiết Phát sinh Công nợ ({debits.length} khoản)</div>
      <div className="table-wrap" style={{ marginBottom: 14 }}>
        <table>
          <thead>
            <tr>
              <th>Mã CN</th><th>Số RO</th><th>Biển số</th><th>Phân loại</th><th>Ngày phát sinh</th><th className="right">Số tiền</th><th>Ghi chú</th>
            </tr>
          </thead>
          <tbody>
            {debits.length === 0 && (
              <tr><td colSpan={7} className="center muted" style={{ padding: 16 }}>Khách hàng chưa có phát sinh công nợ.</td></tr>
            )}
            {debits.map((d, i) => (
              <tr key={d.cusDebitID || i} className={d.roID ? 'clickable' : ''} onClick={() => d.roID && onOpenRo(d.roID)}>
                <td className="mono">#{d.cusDebitID}</td>
                <td>
                  {d.roID ? (
                    <button type="button" className="link-chip" onClick={e => { e.stopPropagation(); onOpenRo(d.roID) }}>
                      {d.roNo || `RO #${d.roID}`} →
                    </button>
                  ) : (d.stockInNo || '—')}
                </td>
                <td className="mono">{d.plateNo || '—'}</td>
                <td><span className="badge info">{debitTypeLabel(d.debitType)}</span></td>
                <td className="mono">{fmtDate(d.debitDate)}</td>
                <td className="right mono"><b>{fmtMoney(d.debitAmount)}</b></td>
                <td>{d.note || '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="section-h">Lịch sử Thanh toán ({payments.length} giao dịch)</div>
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Số phiếu thu</th><th>Ngày thanh toán</th><th className="right">Số tiền thanh toán</th><th>Ghi chú</th>
            </tr>
          </thead>
          <tbody>
            {payments.length === 0 && (
              <tr><td colSpan={4} className="center muted" style={{ padding: 16 }}>Chưa có lịch sử thanh toán.</td></tr>
            )}
            {payments.map((p, i) => (
              <tr key={p.paymentID || i}>
                <td className="mono">{p.paymentNo || `#${p.paymentID}`}</td>
                <td className="mono">{fmtDate(p.payDate)}</td>
                <td className="right mono" style={{ color: 'var(--ok)' }}><b>{fmtMoney(p.paymentAmount)}</b></td>
                <td>{p.note || '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}

function CustomerHistoryView({ items = [], onOpenRo }) {
  const list = Array.isArray(items) ? items : []
  const doneCount = list.filter(x => ['PAID', 'FNS'].includes(String(x.status || '').toUpperCase())).length
  const totalValue = list.reduce((sum, x) => sum + (Number(x.totalAfterVat ?? x.total) || 0), 0)

  return (
    <div>
      <div className="kpi-mini-grid">
        <div className="kpi-mini">
          <span className="k">Tổng lượt vào xưởng</span>
          <span className="v">{fmtNum(list.length)} lượt</span>
        </div>
        <div className="kpi-mini">
          <span className="k">Đã quyết toán / Hoàn tất</span>
          <span className="v" style={{ color: 'var(--ok)' }}>{fmtNum(doneCount)} lượt</span>
        </div>
        <div className="kpi-mini">
          <span className="k">Tổng giá trị dịch vụ</span>
          <span className="v" style={{ color: 'var(--brand)' }}>{fmtMoney(totalValue)}</span>
        </div>
      </div>

      <div className="section-h">Danh sách Lệnh sửa chữa (RO) của xe ({list.length})</div>
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Số RO</th><th>Biển số</th><th>Đại lý</th><th>Ngày vào xưởng</th><th>Yêu cầu dịch vụ</th>
              <th className="right">Tổng sau VAT</th><th>Trạng thái</th><th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {list.length === 0 && (
              <tr><td colSpan={8} className="center muted" style={{ padding: 18 }}>Xe chưa có lịch sử sửa chữa tại xưởng.</td></tr>
            )}
            {list.map((r, i) => (
              <tr key={r.roID || i} className="clickable" onClick={() => r.roID && onOpenRo(r.roID)}>
                <td>
                  <button type="button" className="link-chip" onClick={e => { e.stopPropagation(); r.roID && onOpenRo(r.roID) }}>
                    {r.roNo || `#${r.roID}`}
                  </button>
                </td>
                <td className="mono">{r.plateNo || '—'}</td>
                <td className="mono">{r.dealerCode || '—'}</td>
                <td className="mono">{fmtDate(r.checkInDate)}</td>
                <td style={{ maxWidth: 260, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{r.cusRequest || '—'}</td>
                <td className="right mono"><b>{fmtMoney(r.totalAfterVat ?? r.total)}</b></td>
                <td><StatusBadge value={r.status} text={r.statusName ? `${r.status} · ${r.statusName}` : r.status} /></td>
                <td>
                  <button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); r.roID && onOpenRo(r.roID) }}>
                    Mở RO →
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}

function CustomerFormModal({ mode, initial, onClose, onSaved }) {
  const [f, setF] = useState(initial)
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!f.cusName?.trim()) return setErr('Vui lòng nhập Tên khách hàng.')
    if (!f.mobile?.trim() && !f.tel?.trim()) return setErr('Vui lòng nhập Số điện thoại.')
    setSaving(true)
    try {
      const payload = {
        cusID: f.cusID ? Number(f.cusID) : undefined,
        dealerCode: f.dealerCode || 'VNN054',
        cusName: f.cusName.trim(),
        mobile: f.mobile?.trim() || f.tel?.trim() || '',
        tel: f.tel?.trim() || f.mobile?.trim() || '',
        address: f.address || '',
        provinceCode: f.provinceCode || '01',
        districtCode: f.districtCode || '001',
        email: f.email || '',
        taxCode: f.taxCode || '',
        idCardNo: f.idCardNo || '',
        sex: f.sex || '1',
        cusTypeID: f.cusTypeID || 'CANHAN',
        cusPersonType: f.cusPersonType || '1',
        isActive: f.isActive || '1',
      }
      if (mode === 'create') {
        const res = await api.customerCreate(payload)
        onSaved(`Đã tạo Khách hàng "${payload.cusName}" (#${res?.data?.cusID ?? ''})`)
      } else {
        await api.customerUpdate(payload)
        onSaved(`Đã cập nhật Khách hàng #${payload.cusID}`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title={mode === 'create' ? 'Tạo mới Khách hàng' : `Cập nhật Khách hàng #${f.cusID}`} size="wide" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="cus-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Khách hàng'}</button></>}>
      <form id="cus-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField label="Đại lý" type="dealer" required value={f.dealerCode} onChange={v => setF({ ...f, dealerCode: v })} />
          <div><label>Tên khách hàng *</label><input required value={f.cusName || ''} onChange={e => setF({ ...f, cusName: e.target.value })} placeholder="Nguyễn Văn A" /></div>
          <div><label>SĐT di động *</label><input required value={f.mobile || ''} onChange={e => setF({ ...f, mobile: e.target.value })} placeholder="0912345678" /></div>
          <div><label>Địa chỉ *</label><input required value={f.address || ''} onChange={e => setF({ ...f, address: e.target.value })} placeholder="123 Cầu Giấy, Hà Nội" /></div>
          <PickerField label="Tỉnh / Thành phố" type="province" required value={f.provinceCode || '01'} onChange={v => setF({ ...f, provinceCode: v })} />
          <div><label>Quận / Huyện *</label><input required value={f.districtCode || '001'} onChange={e => setF({ ...f, districtCode: e.target.value })} /></div>
          <div><label>Email</label><input value={f.email || ''} onChange={e => setF({ ...f, email: e.target.value })} /></div>
          <div><label>CCCD / CMND</label><input value={f.idCardNo || ''} onChange={e => setF({ ...f, idCardNo: e.target.value })} /></div>
          <div><label>Mã số thuế</label><input value={f.taxCode || ''} onChange={e => setF({ ...f, taxCode: e.target.value })} /></div>
          <div><label>Giới tính</label><select value={f.sex || '1'} onChange={e => setF({ ...f, sex: e.target.value })}><option value="1">Nam</option><option value="0">Nữ</option></select></div>
        </div>
      </form>
    </Modal>
  )
}

function CarFormModal({ mode, initial, onClose, onSaved }) {
  const [f, setF] = useState(initial)
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!f.cusID) return setErr('Vui lòng chọn Chủ xe.')
    if (!f.frameNo?.trim()) return setErr('Vui lòng nhập Số khung VIN.')
    if (!f.modelID && !f.modelName) return setErr('Vui lòng chọn Dòng xe.')
    setSaving(true)
    try {
      const payload = {
        carID: f.carID ? Number(f.carID) : undefined,
        cusID: Number(f.cusID),
        dealerCode: f.dealerCode || 'VNN054',
        plateNo: f.plateNo?.trim() || '',
        frameNo: f.frameNo?.trim() || '',
        engineNo: f.engineNo?.trim() || '',
        modelID: f.modelID || f.modelName,
        modelName: f.modelName || f.modelID,
        tradeMarkCode: f.tradeMarkCode || 'HYUNDAI',
        tradeMarkName: f.tradeMarkName || 'Hyundai',
        productYear: Number(f.productYear) || new Date().getFullYear(),
        currentKm: Number(f.currentKm) || 0,
        colorCode: f.colorCode || '',
        flagPlateNo: f.plateNo?.trim() ? '1' : '0',
        isActive: f.isActive || '1',
      }
      if (mode === 'create') {
        const res = await api.carCreate(payload)
        onSaved(`Đã thêm Xe "${payload.plateNo || payload.frameNo}" (#${res?.data?.carID ?? ''})`)
      } else {
        await api.carUpdate(payload)
        onSaved(`Đã cập nhật Xe #${payload.carID}`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title={mode === 'create' ? 'Thêm Xe mới cho Khách hàng' : `Cập nhật Xe #${f.carID}`} size="wide" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="car-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu thông tin Xe'}</button></>}>
      <form id="car-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField label="Chủ xe" type="customer" required value={f.cusID}
            onChange={v => setF({ ...f, cusID: v })}
            onPickRow={row => setF(p => ({ ...p, cusID: String(getPropCI(row, 'cusID') ?? p.cusID), dealerCode: getPropCI(row, 'dealerCode') || p.dealerCode }))} />
          <PickerField label="Đại lý" type="dealer" value={f.dealerCode} onChange={v => setF({ ...f, dealerCode: v })} />
          <div><label>Biển số xe *</label><input required value={f.plateNo || ''} onChange={e => setF({ ...f, plateNo: e.target.value })} placeholder="30K-888.99" /></div>
          <div><label>Số khung (VIN) *</label><input required value={f.frameNo || ''} onChange={e => setF({ ...f, frameNo: e.target.value })} placeholder="KMH..." /></div>
          <div><label>Số máy</label><input value={f.engineNo || ''} onChange={e => setF({ ...f, engineNo: e.target.value })} /></div>
          <PickerField label="Model xe" type="model" value={f.modelID}
            onChange={v => setF({ ...f, modelID: v })}
            onPickRow={row => setF(p => ({ ...p, modelID: getPropCI(row, 'modelCode') || p.modelID, modelName: getPropCI(row, 'modelName') || p.modelName }))} />
          <div><label>Tên Model</label><input value={f.modelName || ''} onChange={e => setF({ ...f, modelName: e.target.value })} /></div>
          <div><label>Hãng xe</label><input value={f.tradeMarkCode || 'HYUNDAI'} onChange={e => setF({ ...f, tradeMarkCode: e.target.value })} /></div>
          <div><label>Năm SX</label><input type="number" value={f.productYear || 2024} onChange={e => setF({ ...f, productYear: e.target.value })} /></div>
          <div><label>Số Km hiện tại</label><input type="number" value={f.currentKm || 0} onChange={e => setF({ ...f, currentKm: e.target.value })} /></div>
          <div><label>Màu xe</label><input value={f.colorCode || ''} onChange={e => setF({ ...f, colorCode: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}
