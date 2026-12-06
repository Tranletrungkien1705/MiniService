/**
 * CustomersCarsPage.jsx — Quản lý hồ sơ Khách hàng & Xe dịch vụ (Ser_Customer / Ser_Car).
 */
import React, { useEffect, useState } from 'react'
import { api, downloadCsv, fmtDate, fmtMoney, getSession } from '../api'
import { Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'

export default function CustomersCarsPage() {
  const sess = getSession()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ cusName: '', phone: '', plateNo: '', frameNo: '', dealerCode: '', isActive: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [cusModal, setCusModal] = useState(null) // null | { mode: 'create'|'edit', data }
  const [carModal, setCarModal] = useState(null) // null | { mode: 'create'|'edit', data }
  const [extraModal, setExtraModal] = useState(null) // { title, kind, data }

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.customerCarsSearch(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.ft_PageIndex])

  const toggleActive = async (row) => {
    try {
      const turnOn = row.isActive !== '1'
      await api.customerActive(row.cusID, turnOn)
      flash(true, `Đã ${turnOn ? 'mở khóa' : 'khóa'} khách hàng ${row.cusName}`)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  const openDebit = async (row) => {
    try {
      const r = await api.customerDebit(row.cusID)
      setExtraModal({ title: `Công nợ KH: ${row.cusName} (#${row.cusID})`, kind: 'debit', data: r.data })
    } catch (e) { flash(false, e.message) }
  }

  const openHistory = async (row) => {
    try {
      const r = await api.customerRoHistory(row.plateNo || '', row.frameNo || '')
      setExtraModal({ title: `Lịch sử RO xe: ${row.plateNo || row.cusName}`, kind: 'history', data: r.items || r.data || [] })
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Khách hàng &amp; Xe dịch vụ (Ser_CustomerCar)</h2>
            <div className="muted">Quản lý hồ sơ Khách hàng, Xe, Biển số / VIN, Công nợ &amp; Lịch sử sửa chữa</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => downloadCsv('/ser-customer/customer-car/export-dl', filter)}>Xuất CSV</button>
            <button className="btn ghost sm" onClick={() => setCarModal({
              mode: 'create',
              data: { cusID: '', dealerCode: sess?.dealerCode || 'VNN054', plateNo: '', frameNo: '', engineNo: '', modelID: 'ACCENT', modelName: 'Hyundai Accent', tradeMarkCode: 'HYUNDAI', tradeMarkName: 'Hyundai', productYear: 2024, currentKm: 10000, colorCode: 'TRANG', flagPlateNo: '1', isActive: '1' }
            })}>+ Thêm Xe (Popup chọn KH)</button>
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
                <th>CusID</th><th>Khách hàng</th><th>SĐT</th><th>Biển số</th><th>Số khung (VIN)</th><th>Model</th><th>Đại lý</th><th>TT</th><th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu khách hàng / xe.</td></tr>}
              {!loading && rows.map((r, idx) => (
                <tr key={`${r.cusID}_${r.carID || 'noc'}_${idx}`}>
                  <td className="mono">{r.cusID}</td>
                  <td><b>{r.cusName}</b><div className="muted" style={{ fontSize: 11.5 }}>{r.address || ''}</div></td>
                  <td className="mono">{r.mobile || r.tel || '—'}</td>
                  <td className="mono"><b>{r.plateNo || '—'}</b></td>
                  <td className="mono">{r.frameNo || '—'}</td>
                  <td>{r.modelName || r.modelID || '—'}</td>
                  <td className="mono">{r.dealerCode}</td>
                  <td><StatusBadge value={r.isActive} /></td>
                  <td>
                    <div className="row" style={{ flexWrap: 'wrap', gap: 4 }}>
                      <button className="btn ghost xs" onClick={() => setCusModal({ mode: 'edit', data: { ...r } })}>Sửa KH</button>
                      {r.carID ? (
                        <button className="btn ghost xs" onClick={() => setCarModal({ mode: 'edit', data: { ...r } })}>Sửa Xe</button>
                      ) : (
                        <button className="btn xs" onClick={() => setCarModal({ mode: 'create', data: { cusID: String(r.cusID), dealerCode: r.dealerCode || 'VNN054', plateNo: '', frameNo: '', engineNo: '', modelID: 'ACCENT', modelName: 'Hyundai Accent', tradeMarkCode: 'HYUNDAI', tradeMarkName: 'Hyundai', productYear: 2024, currentKm: 0, flagPlateNo: '1', isActive: '1' } })}>+ Thêm Xe</button>
                      )}
                      <button className="btn gray xs" onClick={() => openDebit(r)}>Công nợ</button>
                      <button className="btn gray xs" onClick={() => openHistory(r)}>Lịch sử RO</button>
                      <button className={`btn xs ${r.isActive === '1' ? 'danger' : 'success'}`} onClick={() => toggleActive(r)}>
                        {r.isActive === '1' ? 'Khóa' : 'Mở'}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={filter.ft_PageIndex + 1} pageSize={filter.ft_PageSize} total={total} onPage={p => setFilter({ ...filter, ft_PageIndex: p - 1 })} />
      </div>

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
        <Modal title={extraModal.title} size="wide" onClose={() => setExtraModal(null)}>
          {extraModal.kind === 'debit' && (
            <div className="dl">
              <div className="dl-item"><span className="k">Tổng phát sinh nợ</span><span className="v">{fmtMoney(extraModal.data?.totalDebitAmount ?? 0)}</span></div>
              <div className="dl-item"><span className="k">Đã thanh toán</span><span className="v">{fmtMoney(extraModal.data?.totalPaidAmount ?? 0)}</span></div>
              <div className="dl-item"><span className="k">Còn lại</span><span className="v">{fmtMoney(extraModal.data?.remainAmount ?? 0)}</span></div>
            </div>
          )}
          <pre style={{ background: '#0f172a', color: '#e2e8f0', padding: 12, borderRadius: 8, overflow: 'auto', maxHeight: 360, fontSize: 12 }}>
            {JSON.stringify(extraModal.data, null, 2)}
          </pre>
        </Modal>
      )}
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
        onSaved(`Đã tạo Khách hàng "${payload.cusName}" (CusID=${res?.data?.cusID ?? ''})`)
      } else {
        await api.customerUpdate(payload)
        onSaved(`Đã cập nhật Khách hàng #${payload.cusID}`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title={mode === 'create' ? 'Tạo mới Khách hàng (Ser_Customer)' : `Cập nhật Khách hàng #${f.cusID}`} size="wide" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="cus-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Khách hàng'}</button></>}>
      <form id="cus-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField label="Đại lý" type="dealer" required value={f.dealerCode} onChange={v => setF({ ...f, dealerCode: v })} />
          <div><label>Tên khách hàng *</label><input required value={f.cusName || ''} onChange={e => setF({ ...f, cusName: e.target.value })} placeholder="Nguyễn Văn A" /></div>
          <div><label>SĐT di động *</label><input required value={f.mobile || ''} onChange={e => setF({ ...f, mobile: e.target.value })} placeholder="0912345678" /></div>
          <div><label>Địa chỉ *</label><input required value={f.address || ''} onChange={e => setF({ ...f, address: e.target.value })} placeholder="123 Cầu Giấy, Hà Nội" /></div>
          <PickerField label="Tỉnh / Thành phố *" type="province" required value={f.provinceCode || '01'} onChange={v => setF({ ...f, provinceCode: v })} />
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
    if (!f.cusID) return setErr('Vui lòng chọn Chủ xe (CusID).')
    if (!f.plateNo?.trim() && !f.frameNo?.trim()) return setErr('Vui lòng nhập Biển số hoặc Số khung VIN.')
    setSaving(true)
    try {
      const payload = {
        carID: f.carID ? Number(f.carID) : undefined,
        cusID: Number(f.cusID),
        dealerCode: f.dealerCode || 'VNN054',
        plateNo: f.plateNo?.trim() || '',
        frameNo: f.frameNo?.trim() || '',
        engineNo: f.engineNo?.trim() || '',
        modelID: f.modelID || f.modelName || 'ACCENT',
        modelName: f.modelName || f.modelID || 'Hyundai Accent',
        tradeMarkCode: f.tradeMarkCode || 'HYUNDAI',
        tradeMarkName: f.tradeMarkName || 'Hyundai',
        productYear: Number(f.productYear) || 2024,
        currentKm: Number(f.currentKm) || 0,
        colorCode: f.colorCode || '',
        flagPlateNo: f.plateNo?.trim() ? '1' : '0',
        isActive: f.isActive || '1',
      }
      if (mode === 'create') {
        const res = await api.carCreate(payload)
        onSaved(`Đã thêm Xe "${payload.plateNo || payload.frameNo}" (CarID=${res?.data?.carID ?? ''})`)
      } else {
        await api.carUpdate(payload)
        onSaved(`Đã cập nhật Xe #${payload.carID}`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title={mode === 'create' ? 'Thêm Xe mới cho Khách hàng (Ser_Car)' : `Cập nhật Xe #${f.carID}`} size="wide" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="car-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu thông tin Xe'}</button></>}>
      <form id="car-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField label="Chủ xe (CusID)" type="customer" required value={f.cusID}
            onChange={v => setF({ ...f, cusID: v })}
            onPickRow={row => setF(p => ({ ...p, cusID: String(getPropCI(row, 'cusID') ?? p.cusID), dealerCode: getPropCI(row, 'dealerCode') || p.dealerCode }))} />
          <PickerField label="Đại lý" type="dealer" value={f.dealerCode} onChange={v => setF({ ...f, dealerCode: v })} />
          <div><label>Biển số xe *</label><input required value={f.plateNo || ''} onChange={e => setF({ ...f, plateNo: e.target.value })} placeholder="30K-888.99" /></div>
          <div><label>Số khung (VIN)</label><input value={f.frameNo || ''} onChange={e => setF({ ...f, frameNo: e.target.value })} placeholder="KMH..." /></div>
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
