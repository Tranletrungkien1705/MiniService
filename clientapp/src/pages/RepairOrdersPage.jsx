/**
 * RepairOrdersPage.jsx — Quản lý Lệnh sửa chữa & Báo giá xưởng.
 * Hỗ trợ tiếp nhận từ Lịch hẹn/Khách hàng, lưới Công việc & Phụ tùng đa dòng tự tính VAT,
 * WorkflowStepper 7 bước theo đúng máy trạng thái, liên kết trực tiếp Xuất kho phụ tùng và In phiếu RO.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { api, downloadCsv, downloadExportFile, exportTablePdf, fmtDateTime, fmtMoney, getSession, localDtInput, roStatusLabel } from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

const RO_WORKFLOW_STEPS = [
  'Tiếp nhận / BG',
  'Lập Lệnh SC',
  'Khoang / Đang sửa',
  'Cấp phát PT',
  'Xong công việc',
  'Kiểm tra cuối',
  'Thanh toán & HĐĐT',
  'Bàn giao Xe'
]

/**
 * Ánh xạ mã trạng thái RO + cấp phát phụ tùng về chỉ số 8 bước WorkflowStepper.
 * @param {string} statusCode
 * @param {boolean} hasPartsIssued
 * @returns {number}
 */
function roStepIndex(statusCode = '', hasPartsIssued = false) {
  const s = String(statusCode).toUpperCase()
  if (s === 'FNS') return 7
  if (s === 'PAID') return 6
  if (s === 'CEND') return 5
  if (s === 'RPRD') return 4
  if (s === 'INGA' || s === 'RPR') return hasPartsIssued ? 3 : 2
  if (s === 'HRO') return 1
  return 0
}

const EXPENSE_LABELS = { ROREPAIR: 'Khách hàng', ROINSURANCE: 'Bảo hiểm', ROWARRANTY: 'Bảo hành', LOCAL: 'Nội bộ' }

const emptySvcLine = () => ({
  itemID: null, serCode: 'BD20K', serName: 'Bảo dưỡng định kỳ', price: 500000, vat: 10,
  factor: 1, roType: 'BDD', expenseType: 'ROREPAIR', status: '0'
})

const emptyPartLine = () => ({
  itemID: null, partID: '', partCode: '', vieName: '', quantity: 1, price: 0, vat: 10,
  factor: 1, expenseType: 'ROREPAIR', flagPTC: '0'
})

export default function RepairOrdersPage() {
  const sess = getSession()
  const location = useLocation()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()

  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ plateNo: '', roNo: '', cusName: '', dealerCode: '', checkInDateFrom: '', checkInDateTo: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [editModal, setEditModal] = useState(null) // null | { mode: 'create'|'edit', roData, prefill }
  const [detailId, setDetailId] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.roSearch(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.ft_PageIndex, filter.ft_PageSize])

  const roExport = useMemo(() => ({
    title: 'Danh sách Lệnh sửa chữa & Báo giá xưởng (RO)',
    fileNameBase: 'MiniService-LenhSuaChua-RO',
    onExportExcel: () => downloadExportFile('/export/ro.xlsx', {
      dealerCode: filter.dealerCode,
      plateNo: filter.plateNo,
      roNo: filter.roNo,
      cusName: filter.cusName,
      checkInDateFrom: filter.checkInDateFrom,
      checkInDateTo: filter.checkInDateTo
    }, 'LenhSuaChua_RO.xlsx'),
    // Xuất PDF theo đúng bộ lọc như Excel: tải toàn bộ kết quả khớp (không chỉ trang hiện tại)
    onExportPdf: async () => {
      const all = await api.roSearch({ ...filter, ft_PageIndex: 0, ft_PageSize: 5000 })
      return exportTablePdf({
        title: 'Danh sách Lệnh Sửa Chữa & Báo Giá Xưởng (RO)',
        sheetName: 'LenhSuaChua_RO',
        fileName: 'MiniService-LenhSuaChua-RO',
        columns: ['ID', 'Số RO', 'Biển số', 'Khách hàng', 'Model', 'Đại lý', 'Tổng sau VAT', 'Trạng thái'],
        rows: (all.items || []).map(r => [r.roID, r.roNo || '', r.plateNo || '', r.cusName || '', r.modelName || '—', r.dealerCode || '', fmtMoney(r.totalAfterVat), roStatusLabel(r.status, r.statusName)])
      })
    }
  }), [filter.dealerCode, filter.plateNo, filter.roNo, filter.cusName, filter.checkInDateFrom, filter.checkInDateTo])
  useVinaPageExport(roExport, [roExport])

  // Nhận chuyển bước 1-click từ Lịch hẹn (fromAppointment), Khách hàng/Xe (fromCustomerCar) hoặc deep-link ?roId=
  useEffect(() => {
    const st = location.state
    const qRoId = searchParams.get('roId')
    const qFromApp = searchParams.get('fromApp')

    if (st?.fromAppointment) {
      setEditModal({ mode: 'create', roData: null, prefill: buildPrefillFromApp(st.fromAppointment, sess?.dealerCode) })
      navigate(location.pathname, { replace: true, state: null })
      return
    }
    if (st?.fromCustomerCar) {
      setEditModal({ mode: 'create', roData: null, prefill: buildPrefillFromCar(st.fromCustomerCar, sess?.dealerCode) })
      navigate(location.pathname, { replace: true, state: null })
      return
    }
    if (qFromApp) {
      api.appGet(Number(qFromApp)).then(d => {
        if (d?.ser_App) {
          setEditModal({
            mode: 'create',
            roData: null,
            prefill: buildPrefillFromApp({
              ...d.ser_App,
              serviceItems: d.lst_Ser_AppServiceItems || [],
              partItems: d.lst_Ser_AppPartItems || []
            }, sess?.dealerCode)
          })
        }
      }).catch(e => flash(false, e.message))
      const next = new URLSearchParams(searchParams)
      next.delete('fromApp')
      setSearchParams(next, { replace: true })
    }
    if (qRoId && Number(qRoId) > 0) {
      setDetailId(Number(qRoId))
      const next = new URLSearchParams(searchParams)
      next.delete('roId')
      setSearchParams(next, { replace: true })
    }
  }, [location.state, searchParams])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Lệnh sửa chữa &amp; Báo giá xưởng</h2>
            <div className="muted">Tiếp nhận xe · Lưới Công việc &amp; Phụ tùng đa dòng tự tính VAT · Điều phối trạng thái · Tạo YC Xuất kho</div>
          </div>
          <div className="row">
            <button className="btn sm" onClick={() => setEditModal({ mode: 'create', roData: null, prefill: null })}>+ Tiếp nhận &amp; Lập Báo giá / RO</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item"><label>Biển số</label><input value={filter.plateNo} onChange={e => setFilter({ ...filter, plateNo: e.target.value })} placeholder="30A-..." /></div>
          <div className="f-item"><label>Số RO</label><input value={filter.roNo} onChange={e => setFilter({ ...filter, roNo: e.target.value })} placeholder="RO-..." /></div>
          <div className="f-item"><label>Tên khách hàng</label><input value={filter.cusName} onChange={e => setFilter({ ...filter, cusName: e.target.value })} /></div>
          <div className="f-item" style={{ minWidth: 185 }}><PickerField label="Đại lý" type="dealer" value={filter.dealerCode} onChange={v => setFilter({ ...filter, dealerCode: v })} /></div>
          <div className="f-item"><label>Từ ngày</label><input type="date" value={filter.checkInDateFrom} onChange={e => setFilter({ ...filter, checkInDateFrom: e.target.value })} /></div>
          <div className="f-item"><label>Đến ngày</label><input type="date" value={filter.checkInDateTo} onChange={e => setFilter({ ...filter, checkInDateTo: e.target.value })} /></div>
          <button className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
          <button className="btn gray sm" onClick={() => { const nf = { plateNo: '', roNo: '', cusName: '', dealerCode: '', checkInDateFrom: '', checkInDateTo: '', ft_PageIndex: 0, ft_PageSize: 15 }; setFilter(nf); load(nf) }}>Làm mới</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>ID</th><th>Số RO</th><th>Biển số</th><th>Khách hàng</th><th>Model</th><th>Đại lý</th>
                <th className="right">Tổng sau VAT</th><th>Trạng thái</th><th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có Lệnh sửa chữa nào.</td></tr>}
              {!loading && rows.map(r => (
                <tr key={r.roID} className="clickable" onDoubleClick={() => setDetailId(r.roID)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono">{r.roID}</td>
                  <td className="mono"><b>{r.roNo}</b></td>
                  <td className="mono"><b>{r.plateNo}</b></td>
                  <td>{r.cusName}</td>
                  <td>{r.modelName || '—'}</td>
                  <td className="mono">{r.dealerCode}</td>
                  <td className="right mono"><b>{fmtMoney(r.totalAfterVat)}</b></td>
                  <td><StatusBadge value={r.status} text={roStatusLabel(r.status, r.statusName)} /></td>
                  <td>
                    <div className="row" style={{ gap: 4, flexWrap: 'nowrap' }} onClick={e => e.stopPropagation()}>
                      <button className="btn ghost xs" onClick={() => setDetailId(r.roID)}>Chi tiết / Xử lý</button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="In / Tải Phiếu Lệnh sửa chữa (.pdf)"
                        onClick={() => downloadExportFile(`/export/ro/${r.roID}/slip.pdf`, `Phieu_RO_${r.roNo || r.roID}.pdf`).catch(e => flash(false, e.message))}
                      >
                        In Phiếu RO (.pdf)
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

      {editModal && (
        <ROEditModal
          mode={editModal.mode}
          roData={editModal.roData}
          prefill={editModal.prefill}
          defaultDealer={sess?.dealerCode || 'VNN054'}
          onClose={() => setEditModal(null)}
          onSaved={(savedId, message) => {
            setEditModal(null)
            flash(true, message)
            load(filter)
            if (savedId) setDetailId(savedId)
          }}
        />
      )}

      {detailId && (
        <RODetailModal
          roId={detailId}
          onClose={() => setDetailId(null)}
          onEdit={(roData) => { setDetailId(null); setEditModal({ mode: 'edit', roData, prefill: null }) }}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

function buildPrefillFromApp(app, defaultDealer = 'VNN054') {
  const svcList = (app.serviceItems || []).map(s => ({
    itemID: null,
    serCode: s.serCode || 'BD20K',
    serName: s.serName || 'Công việc bảo dưỡng',
    price: Number(s.price ?? 500000),
    vat: Number(s.vat ?? 10),
    factor: 1,
    roType: app.appTypeCode || 'BDD',
    expenseType: 'ROREPAIR',
    status: '0'
  }))
  const partList = (app.partItems || []).map(p => ({
    itemID: null,
    partID: p.partID || '',
    partCode: p.partCode || '',
    vieName: p.vieName || '',
    quantity: Number(p.quantity || 1),
    price: Number(p.price ?? 0),
    vat: Number(p.vat ?? 10),
    factor: 1,
    expenseType: 'ROREPAIR',
    flagPTC: '0'
  }))
  return {
    appId: app.appId ? String(app.appId) : '',
    appNo: app.appNo || '',
    carID: app.carID ? String(app.carID) : '',
    cusID: app.cusID ? String(app.cusID) : '',
    cusName: app.cusName || '',
    dealerCode: app.dealerCode || defaultDealer,
    plateNo: app.plateNo || '',
    frameNo: app.frameNo || '',
    modelID: app.modelID || app.modelName || 'ACCENT',
    modelName: app.modelName || '',
    km: app.currentKm || 20000,
    cusRequest: app.cusRequest || 'Bảo dưỡng định kỳ theo lịch hẹn',
    svcs: svcList.length > 0 ? svcList : [emptySvcLine()],
    parts: partList
  }
}

function buildPrefillFromCar(row, defaultDealer = 'VNN054') {
  return {
    appId: '',
    appNo: '',
    carID: row.carID ? String(row.carID) : '',
    cusID: row.cusID ? String(row.cusID) : '',
    cusName: row.cusName || '',
    dealerCode: row.dealerCode || defaultDealer,
    plateNo: row.plateNo || '',
    frameNo: row.frameNo || '',
    modelID: row.modelID || row.modelName || 'ACCENT',
    modelName: row.modelName || '',
    km: row.currentKm || 20000,
    cusRequest: 'Kiểm tra và bảo dưỡng định kỳ',
    svcs: [emptySvcLine()],
    parts: []
  }
}

function ROEditModal({ mode, roData, prefill, defaultDealer, onClose, onSaved }) {
  const h = roData?.ser_RO
  const [form, setForm] = useState(() => {
    if (h) {
      return {
        roID: h.roID,
        appId: h.appId || '',
        carID: String(h.carID || ''),
        cusID: String(h.cusID || ''),
        cusName: h.cusName || '',
        dealerCode: h.dealerCode || defaultDealer,
        plateNo: h.plateNo || '',
        frameNo: h.frameNo || '',
        modelID: h.modelID || h.modelName || 'ACCENT',
        modelName: h.modelName || '',
        km: h.km || 20000,
        checkInDate: h.checkInDate ? localDtInput(new Date(h.checkInDate)) : localDtInput(),
        planedDeliveryDate: h.planedDeliveryDate ? localDtInput(new Date(h.planedDeliveryDate)) : localDtInput(new Date(Date.now() + 4 * 3600000)),
        cusRequest: h.cusRequest || '',
        carStatus: h.carStatus || '',
        roType: h.roType || '',
        receptionFNo: h.receptionFNo || '',
        insuranceMienThuong: h.insuranceMienThuong || 0,
        insuranceCheTai: h.insuranceCheTai || 0,
      }
    }
    if (prefill) {
      return {
        roID: null,
        appId: prefill.appId || '',
        carID: prefill.carID || '',
        cusID: prefill.cusID || '',
        cusName: prefill.cusName || '',
        dealerCode: prefill.dealerCode || defaultDealer,
        plateNo: prefill.plateNo || '',
        frameNo: prefill.frameNo || '',
        modelID: prefill.modelID || 'ACCENT',
        modelName: prefill.modelName || '',
        km: prefill.km || 20000,
        checkInDate: localDtInput(),
        planedDeliveryDate: localDtInput(new Date(Date.now() + 4 * 3600000)),
        cusRequest: prefill.cusRequest || 'Bảo dưỡng định kỳ',
        carStatus: 'Tiếp nhận từ lịch hẹn — Tình trạng bình thường',
        roType: '',
        receptionFNo: '',
        insuranceMienThuong: 0,
        insuranceCheTai: 0,
      }
    }
    return {
      roID: null, appId: '', carID: '', cusID: '', cusName: '', dealerCode: defaultDealer,
      plateNo: '', frameNo: '', modelID: 'ACCENT', modelName: '',
      km: 25000,
      checkInDate: localDtInput(),
      planedDeliveryDate: localDtInput(new Date(Date.now() + 4 * 3600000)),
      cusRequest: 'Bảo dưỡng định kỳ + kiểm tra phanh gầm',
      carStatus: 'Bình thường, đầy đủ phụ kiện',
      roType: '', receptionFNo: '', insuranceMienThuong: 0, insuranceCheTai: 0,
    }
  })

  const [svcs, setSvcs] = useState(() => h ? (roData.lst_Ser_ROServiceItems || []).map(s => ({
    itemID: s.itemID, serCode: s.serCode || '', serName: s.serName || '', price: Number(s.price || 0),
    vat: Number(s.vat ?? 10), factor: Number(s.factor ?? 1), roType: s.roType || 'BDD',
    expenseType: s.expenseType || 'ROREPAIR', status: s.status || '0'
  })) : (prefill?.svcs || [emptySvcLine()]))

  const [parts, setParts] = useState(() => h ? (roData.lst_Ser_ROPartItems || []).map(p => ({
    itemID: p.itemID, partID: p.partID || '', partCode: p.partCode || '', vieName: p.vieName || '',
    quantity: Number(p.quantity || 1), price: Number(p.price || 0), vat: Number(p.vat ?? 10),
    factor: Number(p.factor ?? 1), expenseType: p.expenseType || 'ROREPAIR', flagPTC: p.flagPTC || '0'
  })) : (prefill?.parts || []))

  const [picker, setPicker] = useState(null)
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  // Nếu tạo mới từ lịch hẹn/xe mà thiếu VIN hoặc giá công việc/phụ tùng, tự động tra cứu từ danh mục thực
  useEffect(() => {
    if (mode !== 'create') return
    if (form.carID && !form.frameNo?.trim()) {
      api.customerCarsSearch({ plateNo: form.plateNo, ft_PageIndex: 0, ft_PageSize: 20 })
        .then(r => {
          const match = (r.items || []).find(c => String(c.carID) === String(form.carID)) || r.items?.[0]
          if (match) {
            setForm(f => ({
              ...f,
              frameNo: f.frameNo || match.frameNo || '',
              modelID: f.modelID || match.modelID || match.modelName || 'ACCENT',
              modelName: f.modelName || match.modelName || '',
              km: match.currentKm || f.km,
            }))
          }
        }).catch(e => setErr(e?.message || 'Không thể tự điền thông tin xe'))
    }
  }, [mode, form.carID])

  // Tự động tính tổng tiền Công + Phụ tùng + VAT
  const calc = (() => {
    let laborBefore = 0, laborVat = 0, partBefore = 0, partVat = 0
    svcs.forEach(s => {
      if (!s.serName?.trim()) return
      const b = (Number(s.price) || 0) * (Number(s.factor) || 1)
      laborBefore += b
      laborVat += b * ((Number(s.vat) || 0) / 100)
    })
    parts.forEach(p => {
      if (!p.vieName?.trim() && !p.partCode?.trim()) return
      const b = (Number(p.quantity) || 0) * (Number(p.price) || 0) * (Number(p.factor) || 1)
      partBefore += b
      partVat += b * ((Number(p.vat) || 0) / 100)
    })
    return {
      laborBefore, laborVat, laborAfter: laborBefore + laborVat,
      partBefore, partVat, partAfter: partBefore + partVat,
      totalBefore: laborBefore + partBefore,
      totalVat: laborVat + partVat,
      totalAfter: laborBefore + laborVat + partBefore + partVat,
    }
  })()

  const handleSubmit = async (e) => {
    e.preventDefault(); setErr('')
    if (!form.carID || !form.cusID) return setErr('Vui lòng chọn Khách hàng & Xe qua nút Chọn.')
    if (!form.frameNo?.trim()) return setErr('Vui lòng chọn xe có Số khung (VIN) hoặc nhập Số khung (VIN) thực tế.')
    const validSvcs = svcs.filter(s => s.serName?.trim())
    const validParts = parts.filter(p => p.vieName?.trim() || p.partID)
    if (validSvcs.length === 0 && validParts.length === 0) return setErr('Cần ít nhất 1 dòng Công việc hoặc Phụ tùng.')

    setSaving(true)
    try {
      const payload = {
        ser_RO: {
          roID: form.roID ? Number(form.roID) : null,
          appId: form.appId ? String(form.appId) : null,
          carID: Number(form.carID),
          cusID: Number(form.cusID),
          cusName: form.cusName || 'Khách hàng',
          dealerCode: form.dealerCode || defaultDealer,
          plateNo: form.plateNo,
          frameNo: form.frameNo.trim(),
          modelID: form.modelID || form.modelName || 'MODEL',
          modelName: form.modelName || form.modelID,
          km: Number(form.km) || 0,
          checkInDate: form.checkInDate,
          planedDeliveryDate: form.planedDeliveryDate,
          cusRequest: form.cusRequest,
          carStatus: form.carStatus,
          roType: form.roType || null,
          receptionFNo: form.receptionFNo?.trim() || null,
          insuranceMienThuong: Number(form.insuranceMienThuong) || 0,
          insuranceCheTai: Number(form.insuranceCheTai) || 0,
        },
        lst_Ser_ROServiceItems: validSvcs.map(s => ({
          itemID: s.itemID || null,
          serCode: s.serCode?.trim() || 'CV01',
          serName: s.serName.trim(),
          price: Number(s.price) || 0,
          factor: Number(s.factor) || 1,
          vat: Number(s.vat) || 0,
          roType: s.roType || 'BDD',
          expenseType: s.expenseType || 'ROREPAIR',
          status: s.status || '0',
        })),
        lst_Ser_ROPartItems: validParts.map(p => ({
          itemID: p.itemID || null,
          partID: p.partID ? Number(p.partID) : null,
          partCode: p.partCode?.trim() || 'PT-CUSTOM',
          vieName: p.vieName.trim(),
          quantity: Number(p.quantity) || 1,
          price: Number(p.price) || 0,
          factor: Number(p.factor) || 1,
          vat: Number(p.vat) || 0,
          expenseType: p.expenseType || 'ROREPAIR',
          flagPTC: p.flagPTC === '1' ? '1' : '0',
        })),
      }
      const res = mode === 'edit' ? await api.roUpdate(payload) : await api.roCreate(payload)
      const savedRo = res?.data?.ser_RO
      onSaved(savedRo?.roID, res?.message || `Đã lưu RO ${savedRo?.roNo || ''} thành công!`)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={mode === 'edit' ? `Cập nhật Lệnh sửa chữa #${form.roID} (${h?.roNo})` : (prefill?.appNo ? `Tiếp nhận từ Lịch hẹn ${prefill.appNo} & Lập Lệnh RO` : 'Tiếp nhận xe & Lập Báo giá / Lệnh sửa chữa')}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>
            Công: <b>{fmtMoney(calc.laborAfter)}</b> · PT: <b>{fmtMoney(calc.partAfter)}</b> · VAT: <b>{fmtMoney(calc.totalVat)}</b> · <span style={{ color: 'var(--primary)', fontSize: 14 }}>Tổng sau VAT: <b>{fmtMoney(calc.totalAfter)}</b></span>
          </span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="ro-edit-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Lệnh sửa chữa'}</button>
        </>
      }
    >
      <form id="ro-edit-form" onSubmit={handleSubmit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        {prefill?.appNo && (
          <div className="flash ok" style={{ marginBottom: 12 }}>
            <span>Đang tiếp nhận xe <b>{form.plateNo}</b> của khách <b>{form.cusName}</b> từ lịch hẹn <b className="mono">{prefill.appNo}</b>.</span>
          </div>
        )}

        <div className="form-grid">
          <PickerField label="Khách hàng & Xe" type="customerCar" required value={form.carID}
            onChange={v => setForm({ ...form, carID: v })}
            onPickRow={row => setForm(f => ({
              ...f,
              carID: String(getPropCI(row, 'carID') ?? f.carID),
              cusID: String(getPropCI(row, 'cusID') ?? f.cusID),
              cusName: getPropCI(row, 'cusName') || f.cusName,
              plateNo: getPropCI(row, 'plateNo') || f.plateNo,
              frameNo: getPropCI(row, 'frameNo') || f.frameNo,
              modelID: getPropCI(row, 'modelID') || getPropCI(row, 'modelName') || f.modelID,
              modelName: getPropCI(row, 'modelName') || f.modelName,
              dealerCode: getPropCI(row, 'dealerCode') || f.dealerCode,
              km: getPropCI(row, 'currentKm') || f.km,
            }))}
          />
          <div><label>Biển số / Khách hàng</label><input readOnly value={form.plateNo ? `${form.plateNo} · ${form.cusName} (${form.modelName || form.modelID})` : 'Chưa chọn xe'} /></div>
          <div><label>Số khung (VIN) *</label><input required value={form.frameNo} onChange={e => setForm({ ...form, frameNo: e.target.value })} placeholder="VD: RLHXXAC001" /></div>
          <PickerField label="Đại lý" type="dealer" value={form.dealerCode} onChange={v => setForm({ ...form, dealerCode: v })} />
          <div><label>Số KM hiện tại *</label><input type="number" required value={form.km} onChange={e => setForm({ ...form, km: e.target.value })} /></div>
          <div><label>Ngày vào xưởng *</label><input type="datetime-local" required value={form.checkInDate} onChange={e => setForm({ ...form, checkInDate: e.target.value })} /></div>
          <div><label>Dự kiến giao xe *</label><input type="datetime-local" required value={form.planedDeliveryDate} onChange={e => setForm({ ...form, planedDeliveryDate: e.target.value })} /></div>
          <div><label>Yêu cầu của khách hàng</label><input value={form.cusRequest} onChange={e => setForm({ ...form, cusRequest: e.target.value })} /></div>
          <div><label>Tình trạng xe khi nhận</label><input value={form.carStatus} onChange={e => setForm({ ...form, carStatus: e.target.value })} /></div>
          <div>
            <label>Loại RO</label>
            <select value={form.roType} onChange={e => setForm({ ...form, roType: e.target.value })}>
              <option value="">Thường</option>
              <option value="PDI">PDI</option>
            </select>
          </div>
          <div><label>Miễn thường BH</label><input type="number" value={form.insuranceMienThuong} onChange={e => setForm({ ...form, insuranceMienThuong: e.target.value })} /></div>
          <div><label>Chế tài BH</label><input type="number" value={form.insuranceCheTai} onChange={e => setForm({ ...form, insuranceCheTai: e.target.value })} /></div>
          <div><label>Số phiếu tiếp nhận</label><input value={form.receptionFNo} onChange={e => setForm({ ...form, receptionFNo: e.target.value })} /></div>
        </div>

        <div className="section-h">
          <span>1. Hạng mục Công việc sửa chữa ({svcs.length} dòng)</span>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => setPicker({ kind: 'svc', multi: true })}>+ Chọn Công việc</button>
            <button type="button" className="btn gray sm" onClick={() => setSvcs([...svcs, emptySvcLine()])}>+ Thêm dòng trống</button>
          </div>
        </div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead>
              <tr>
                <th style={{ width: 130 }}>Mã CV</th>
                <th>Tên công việc *</th>
                <th style={{ width: 120 }}>Đơn giá</th>
                <th style={{ width: 70 }}>VAT%</th>
                <th style={{ width: 90 }}>Loại SC</th>
                <th style={{ width: 125 }}>Đối tượng</th>
                <th className="right" style={{ width: 125 }}>Sau VAT</th>
                <th style={{ width: 38 }}></th>
              </tr>
            </thead>
            <tbody>
              {svcs.map((s, i) => {
                const after = (Number(s.price) || 0) * (Number(s.factor) || 1) * (1 + (Number(s.vat) || 0) / 100)
                return (
                  <tr key={i}>
                    <td>
                      <div className="picker-box">
                        <input value={s.serCode} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, serCode: e.target.value } : x))} />
                        <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'svc', multi: false, rowIdx: i })}>…</button>
                      </div>
                    </td>
                    <td><input style={{ width: '100%' }} value={s.serName} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, serName: e.target.value } : x))} /></td>
                    <td><input type="number" style={{ width: 110 }} value={s.price} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} /></td>
                    <td><input type="number" style={{ width: 62 }} value={s.vat} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, vat: e.target.value } : x))} /></td>
                    <td>
                      <select value={s.roType} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, roType: e.target.value } : x))}>
                        <option value="BDD">BDD</option><option value="SCC">SCC</option><option value="SCD">SCD</option><option value="SCS">SCS</option><option value="SPK">SPK</option><option value="PDI">PDI</option>
                      </select>
                    </td>
                    <td>
                      <select value={s.expenseType} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, expenseType: e.target.value } : x))}>
                        <option value="ROREPAIR">Khách hàng</option><option value="ROINSURANCE">Bảo hiểm</option><option value="ROWARRANTY">Bảo hành</option><option value="LOCAL">Nội bộ</option>
                      </select>
                    </td>
                    <td className="right mono"><b>{fmtMoney(after)}</b></td>
                    <td><button type="button" className="btn danger xs" onClick={() => setSvcs(p => p.filter((_, j) => j !== i))}>×</button></td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>

        <div className="section-h">
          <span>2. Hạng mục Phụ tùng xuất xưởng ({parts.length} dòng)</span>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => setPicker({ kind: 'part', multi: true })}>+ Chọn nhiều Phụ tùng</button>
            <button type="button" className="btn gray sm" onClick={() => setParts([...parts, emptyPartLine()])}>+ Thêm dòng PT</button>
          </div>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th style={{ width: 150 }}>Mã PT</th>
                <th>Tên phụ tùng *</th>
                <th style={{ width: 75 }}>SL</th>
                <th style={{ width: 120 }}>Đơn giá</th>
                <th style={{ width: 70 }}>VAT%</th>
                <th style={{ width: 125 }}>Đối tượng</th>
                <th className="center" style={{ width: 45 }}>PTC</th>
                <th className="right" style={{ width: 125 }}>Sau VAT</th>
                <th style={{ width: 38 }}></th>
              </tr>
            </thead>
            <tbody>
              {parts.length === 0 && <tr><td colSpan={9} className="center muted">Chưa chọn phụ tùng — bấm "+ Chọn nhiều Phụ tùng" để thêm nhanh.</td></tr>}
              {parts.map((p, i) => {
                const after = (Number(p.quantity) || 0) * (Number(p.price) || 0) * (1 + (Number(p.vat) || 0) / 100)
                return (
                  <tr key={i}>
                    <td>
                      <div className="picker-box">
                        <input value={p.partCode} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, partCode: e.target.value } : x))} placeholder="Mã PT" />
                        <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'part', multi: false, rowIdx: i })}>…</button>
                      </div>
                    </td>
                    <td><input style={{ width: '100%' }} value={p.vieName} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, vieName: e.target.value } : x))} placeholder="Tên phụ tùng" /></td>
                    <td><input type="number" step="0.01" min="0.01" style={{ width: 68 }} value={p.quantity} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, quantity: e.target.value } : x))} /></td>
                    <td><input type="number" style={{ width: 110 }} value={p.price} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} /></td>
                    <td><input type="number" style={{ width: 62 }} value={p.vat} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, vat: e.target.value } : x))} /></td>
                    <td>
                      <select value={p.expenseType} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, expenseType: e.target.value } : x))}>
                        <option value="ROREPAIR">Khách hàng</option><option value="ROINSURANCE">Bảo hiểm</option><option value="ROWARRANTY">Bảo hành</option><option value="LOCAL">Nội bộ</option>
                      </select>
                    </td>
                    <td className="center"><input type="checkbox" checked={p.flagPTC === '1'} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, flagPTC: e.target.checked ? '1' : '0' } : x))} /></td>
                    <td className="right mono"><b>{fmtMoney(after)}</b></td>
                    <td><button type="button" className="btn danger xs" onClick={() => setParts(prev => prev.filter((_, j) => j !== i))}>×</button></td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>

        <div className="summary-bar">
          <div className="sb-item"><span className="sb-k">Tiền công trước VAT</span><span className="sb-v">{fmtMoney(calc.laborBefore)}</span></div>
          <div className="sb-item"><span className="sb-k">Tiền phụ tùng trước VAT</span><span className="sb-v">{fmtMoney(calc.partBefore)}</span></div>
          <div className="sb-item"><span className="sb-k">Tổng VAT</span><span className="sb-v">{fmtMoney(calc.totalVat)}</span></div>
          <div className="sb-item"><span className="sb-k">TỔNG CỘNG SAU VAT</span><span className="sb-v" style={{ color: 'var(--primary)' }}>{fmtMoney(calc.totalAfter)}</span></div>
        </div>
      </form>

      {picker && (
        <PopupPickerModal
          type={picker.kind === 'svc' ? 'service' : 'part'}
          multi={picker.multi}
          onClose={() => setPicker(null)}
          onSelect={(sel) => {
            const arr = Array.isArray(sel) ? sel : [sel]
            if (picker.kind === 'svc') {
              const mapped = arr.map(r => ({
                itemID: null,
                serCode: getPropCI(r, 'serCode') || '',
                serName: getPropCI(r, 'serName') || '',
                price: Number(getPropCI(r, 'price') ?? 500000),
                vat: Number(getPropCI(r, 'vat') ?? 10),
                factor: 1,
                roType: getPropCI(r, 'roType') || 'BDD',
                expenseType: 'ROREPAIR',
                status: '0'
              }))
              if (picker.multi) setSvcs(prev => [...prev, ...mapped])
              else setSvcs(prev => prev.map((x, j) => j === picker.rowIdx ? { ...x, ...mapped[0], itemID: x.itemID } : x))
            } else {
              const mapped = arr.map(r => ({
                itemID: null,
                partID: getPropCI(r, 'partID') || '',
                partCode: getPropCI(r, 'partCode') || '',
                vieName: getPropCI(r, 'vieName') || '',
                quantity: 1,
                price: Number(getPropCI(r, 'price') ?? 0),
                vat: Number(getPropCI(r, 'vat') ?? 10),
                factor: 1,
                expenseType: 'ROREPAIR',
                flagPTC: '0'
              }))
              if (picker.multi) setParts(prev => [...prev, ...mapped])
              else setParts(prev => prev.map((x, j) => j === picker.rowIdx ? { ...x, ...mapped[0], itemID: x.itemID } : x))
            }
          }}
        />
      )}
    </Modal>
  )
}

function RODetailModal({ roId, onClose, onEdit, onChanged }) {
  const navigate = useNavigate()
  const [ro, setRo] = useState(null)
  const [timeline, setTimeline] = useState(null)
  const [cavities, setCavities] = useState([])
  const [engineers, setEngineers] = useState([])
  const [selCavityId, setSelCavityId] = useState('')
  const [selEngineerId, setSelEngineerId] = useState('')
  const [discOther, setDiscOther] = useState('0')
  const [amtFromMc, setAmtFromMc] = useState('0')
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [remDate, setRemDate] = useState('')
  const [remKm, setRemKm] = useState('')
  const [remNote, setRemNote] = useState('')
  const [cancelDlg, setCancelDlg] = useState(false)
  const [cancelReason, setCancelReason] = useState('')
  const [qcChecked, setQcChecked] = useState({})

  const load = async () => {
    try {
      const [d, tl] = await Promise.all([
        api.roGet(roId),
        api.roTimeline(roId).catch(() => null),
      ])
      setRo(d)
      setTimeline(tl)
      const hh = d?.ser_RO
      if (hh?.reminderMaintanceDate) setRemDate(String(hh.reminderMaintanceDate).slice(0, 10))
      if (hh?.reminderMaintanceKm) setRemKm(String(hh.reminderMaintanceKm))
      if (hh?.workDoneSoon) setRemNote(hh.workDoneSoon)
      const dc = d?.ser_RO?.dealerCode || ''
      const [cavRes, engRes] = await Promise.all([
        api.cavitiesAssignment(dc).catch(() => ({ items: [] })),
        api.engineersAssignment(dc).catch(() => ({ items: [] })),
      ])
      setCavities(cavRes.items || [])
      setEngineers(engRes.items || [])
      const assignedCav = tl?.assignment?.sccCavityID || cavRes.items?.[0]?.cavityID || cavRes.items?.[0]?.id || ''
      const assignedEng = tl?.assignment?.engineers?.[0]?.engineerID || engRes.items?.[0]?.engineerID || engRes.items?.[0]?.id || ''
      if (assignedCav) setSelCavityId(String(assignedCav))
      if (assignedEng) setSelEngineerId(String(assignedEng))
    }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { load() }, [roId])

  const runAct = async (fn, okText) => {
    setBusy(true); setMsg(null)
    try {
      const r = await fn()
      const text = r?.message || r?.msg || okText
      setMsg({ ok: true, text })
      await load()
      onChanged(text)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const startWorkshopRepair = async () => {
    const selectedEng = engineers.find(e => String(e.engineerID || e.id) === String(selEngineerId))
    const engLabel = selectedEng ? (selectedEng.engineerName || selectedEng.engineerNo) : (h?.engineer || '')
    const engIdNum = Number(selEngineerId)
    const cavIdNum = Number(selCavityId)
    if (engIdNum > 0) {
      const assignPayload = {
        ROID: roId,
        DealerCode: h?.dealerCode,
        SCCCavityID: cavIdNum > 0 ? cavIdNum : undefined,
        SCCPlanStartDTime: new Date().toISOString(),
        SCCPlanFinishDTime: new Date(Date.now() + 2 * 3600000).toISOString(),
        Engineers: [{ EngineerID: engIdNum, WorkType: 'SCC' }]
      }
      if (timeline?.assignment?.id) await api.assignmentUpdate(assignPayload)
      else await api.assignmentCreate(assignPayload)
    }
    return api.roUpdateRoMeta({
      roID: roId,
      levelOfInspection: h.levelOfInspection || '1',
      startDate: new Date().toISOString(),
      targetStatus: 'INGA',
      engineer: engLabel || undefined
    })
  }

  const h = ro?.ser_RO
  const s = ro?.summary
  const st = (h?.status || '').toUpperCase()

  const isQuotePhase = ['CRE', 'PRT', 'W4P', 'HPA', 'NORE'].includes(st)
  const isRejected = st === 'REJ' || st === 'RJCT'
  const isFinished = st === 'FNS'
  const canEdit = !['PAID', 'FNS', 'REJ', 'RJCT'].includes(st)
  const canCancel = ['CRE', 'PRT', 'W4P', 'HPA', 'NORE', 'HRO', 'INGA', 'RPR'].includes(st)
  const hasParts = (ro?.lst_Ser_ROPartItems || []).length > 0
  const hasPartsIssued = Boolean(h?.stockOutOrderID) || !hasParts
  const hasReminder = Boolean(h?.reminderMaintanceDate && h?.reminderMaintanceKm && h?.workDoneSoon)

  const confirmItem = (l) => runAct(
    () => api.roServiceItemsOk(roId, [{ itemID: l.itemID, status: '1', result: 'OK' }]),
    `Đã xác nhận hoàn thành công việc "${l.serName}"`
  )

  const saveReminder = () => {
    if (!remDate) { setMsg({ ok: false, text: 'Vui lòng nhập ngày nhắc bảo dưỡng tiếp theo.' }); return }
    const km = Number(remKm)
    if (!(km > 0)) { setMsg({ ok: false, text: 'Vui lòng nhập số km nhắc bảo dưỡng tiếp theo.' }); return }
    if (!remNote.trim()) { setMsg({ ok: false, text: 'Vui lòng nhập nội dung nhắc bảo dưỡng.' }); return }
    return runAct(() => api.roUpdateMaintance({
      roID: roId,
      reminderMaintanceDate: new Date(remDate).toISOString(),
      reminderMaintanceKm: km,
      workDoneSoon: remNote.trim()
    }), 'Đã cập nhật thông tin nhắc bảo dưỡng')
  }

  const submitCancel = async () => {
    const reason = cancelReason.trim()
    if (!reason) return
    await runAct(() => api.roReject(roId, { rejectDate: new Date().toISOString(), rejectNote: reason }), 'Đã hủy phiếu sửa chữa')
    setCancelDlg(false); setCancelReason('')
  }

  const canConfirmItems = ['HRO', 'INGA', 'RPR'].includes(st)
  const allQcChecked = (ro?.lst_Ser_ROServiceItems || []).every(l => qcChecked[l.itemID])

  const openStockOut = () => {
    if (!h?.stockOutOrderID) return
    onClose()
    navigate(`/inventory-stock?tab=stockout&stockOutOrderId=${encodeURIComponent(h.stockOutOrderID)}`)
  }

  return (
    <Modal title={h ? `Chi tiết Lệnh sửa chữa #${h.roID} — ${h.roNo}` : `Chi tiết RO #${roId}`} size="xl" onClose={onClose}>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      {!ro ? <div className="muted">Đang tải chi tiết Lệnh sửa chữa...</div> : (
        <>
          <div className="print-only" style={{ borderBottom: '2px solid #0f172a', paddingBottom: 10, marginBottom: 14 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' }}>
              <div>
                <div style={{ fontSize: 16, fontWeight: 800 }}>HYUNDAI SERVICE WORKSHOP PRO — PHIẾU LỆNH SỬA CHỮA</div>
                <div style={{ fontSize: 12 }}>Đại lý: {h.dealerCode} · Số RO: <b>{h.roNo}</b></div>
              </div>
              <div style={{ textAlign: 'right', fontSize: 12 }}>
                <div>Ngày vào xưởng: {fmtDateTime(h.checkInDate)}</div>
                <div>Dự kiến giao xe: {fmtDateTime(h.planedDeliveryDate)}</div>
              </div>
            </div>
          </div>

          <div className="no-print">
            {isRejected ? (
              <div className="flash err" style={{ marginBottom: 14 }}>
                <span>Lệnh sửa chữa này đã bị hủy ({h.rejectNote || 'Không có ghi chú'}).</span>
              </div>
            ) : (
              <WorkflowStepper steps={RO_WORKFLOW_STEPS} currentIdx={roStepIndex(st, hasPartsIssued)} />
            )}
          </div>

          <div className="dl">
            <div className="dl-item"><span className="k">Số RO / Trạng thái</span><span className="v"><span className="mono">{h.roNo}</span> <StatusBadge value={h.status} text={roStatusLabel(h.status, h.statusName)} /></span></div>
            <div className="dl-item"><span className="k">Biển số / Model / VIN</span><span className="v mono">{h.plateNo} · {h.modelName || h.modelID} · {h.frameNo}</span></div>
            <div className="dl-item"><span className="k">Khách hàng / KM</span><span className="v">{h.cusName} · {h.km} km</span></div>
            <div className="dl-item"><span className="k">Tổng sau VAT</span><span className="v" style={{ color: 'var(--primary)' }}>{fmtMoney(s?.totalAfterVat)}</span></div>
            <div className="dl-item"><span className="k">Khách hàng trả</span><span className="v">{fmtMoney(s?.customerPayment)}</span></div>
            <div className="dl-item">
              <span className="k">Phiếu YC Xuất kho</span>
              <span className="v">
                {h.stockOutOrderID ? (
                  <button
                    type="button"
                    className="link-chip"
                    onClick={openStockOut}
                    title="Chuyển thẳng sang Kho phụ tùng để xuất kho theo lệnh này"
                  >
                    Lệnh XK #{h.stockOutOrderID} → Mở Xuất kho
                  </button>
                ) : (
                  <span className="muted">Chưa tạo</span>
                )}
              </span>
            </div>
            <div className="dl-item">
              <span className="k">Khoang &amp; KTV Phân công</span>
              <span className="v">
                {timeline?.assignment?.engineers?.length > 0
                  ? timeline.assignment.engineers.map(e => `${e.engineerName} (${e.workType})`).join(', ')
                  : (timeline?.technician || h.engineer || 'Chưa phân công')}
              </span>
            </div>
            <div className="dl-item">
              <span className="k">Hóa đơn điện tử (MiniTVAN)</span>
              <span className="v">
                {timeline?.eInvoice?.code
                  ? <><span className="mono">{timeline.eInvoice.code}</span> <StatusBadge value={timeline.eInvoice.status} /></>
                  : <span className="muted">{timeline?.eInvoice?.status || 'Chưa phát hành'}</span>}
              </span>
            </div>
          </div>

          {st === 'HRO' && (
            <div className="filter-bar no-print" style={{ marginBottom: 12 }}>
              <div className="f-item">
                <label>Chọn Khoang SC (`SerCavity`)</label>
                <select value={selCavityId} onChange={e => setSelCavityId(e.target.value)}>
                  <option value="">-- Chọn khoang xưởng --</option>
                  {cavities.map(c => (
                    <option key={c.cavityID || c.id} value={c.cavityID || c.id}>
                      {c.cavityNo} — {c.cavityName} ({c.cavityType})
                    </option>
                  ))}
                </select>
              </div>
              <div className="f-item">
                <label>Phân công KTV (`SerEngineer`)</label>
                <select value={selEngineerId} onChange={e => setSelEngineerId(e.target.value)}>
                  <option value="">-- Chọn kỹ thuật viên --</option>
                  {engineers.map(en => (
                    <option key={en.engineerID || en.id} value={en.engineerID || en.id}>
                      {en.engineerNo} — {en.engineerName} ({en.typeEngineer || 'KTV'})
                    </option>
                  ))}
                </select>
              </div>
            </div>
          )}

          {st === 'CEND' && (
            <div className="filter-bar no-print" style={{ marginBottom: 12 }}>
              <div className="f-item">
                <label>Giảm giá khác (đ)</label>
                <input type="number" min="0" value={discOther} onChange={e => setDiscOther(e.target.value)} />
              </div>
              <div className="f-item">
                <label>Thanh toán thẻ hội viên (đ)</label>
                <input type="number" min="0" value={amtFromMc} onChange={e => setAmtFromMc(e.target.value)} />
              </div>
              <div className="f-item">
                <label>Ngày nhắc bảo dưỡng tiếp theo *</label>
                <input type="date" value={remDate} onChange={e => setRemDate(e.target.value)} />
              </div>
              <div className="f-item">
                <label>Số km nhắc bảo dưỡng *</label>
                <input type="number" min="0" value={remKm} onChange={e => setRemKm(e.target.value)} placeholder={`Hiện tại: ${h.km || 0} km`} />
              </div>
              <div className="f-item" style={{ minWidth: 240 }}>
                <label>Nội dung nhắc bảo dưỡng *</label>
                <input value={remNote} onChange={e => setRemNote(e.target.value)} placeholder="VD: Bảo dưỡng định kỳ 40.000 km" />
              </div>
            </div>
          )}

          {/* Thanh điều phối trạng thái — chỉ hiển thị bước chuyển tiếp hợp lệ theo trạng thái hiện tại */}
          <div className="workflow-actions-bar no-print">
            <div className="workflow-actions-group">
              {isQuotePhase && (
                <>
                  <button className="btn sm" disabled={busy} onClick={() => runAct(() => api.roCreateRo(roId), 'Đã lập Lệnh sửa chữa (HRO)')}>
                    ▶ Duyệt Báo giá &amp; Lập Lệnh SC
                  </button>
                  {st !== 'W4P' && (
                    <button className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToWait4Part(roId), 'Đã chuyển trạng thái Chờ phụ tùng')}>
                      ⏳ Chờ phụ tùng
                    </button>
                  )}
                  {st !== 'NORE' && (
                    <button className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToResponding(roId), 'Đã chuyển trạng thái Chờ phản hồi KH')}>
                      📵 Chờ KH phản hồi
                    </button>
                  )}
                </>
              )}

              {st === 'HRO' && (
                <>
                  <button
                    className="btn sm"
                    disabled={busy}
                    onClick={() => runAct(startWorkshopRepair, 'Đã phân công KTV/Khoang và bắt đầu sửa chữa (INGA)')}
                  >
                    🔧 Phân công &amp; Bắt đầu sửa
                  </button>
                  <button className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToWait4Part(roId), 'Đã chuyển trạng thái Chờ phụ tùng')}>
                    ⏳ Chờ phụ tùng
                  </button>
                </>
              )}

              {(st === 'INGA' || st === 'RPR') && (
                <>
                  <span className="muted">Xác nhận từng công việc ở bảng "Công việc sửa chữa" bên dưới.</span>
                  <button className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToWait4Part(roId), 'Đã chuyển trạng thái Chờ phụ tùng')}>
                    ⏳ Chờ phụ tùng
                  </button>
                </>
              )}

              {st === 'RPRD' && (
                <button
                  className="btn sm"
                  disabled={busy || !allQcChecked}
                  title={allQcChecked ? 'Hoàn tất kiểm tra chất lượng' : 'Cần tích kiểm tra chất lượng cho từng công việc trước'}
                  onClick={() => runAct(() => api.roCheckEnd(roId), 'Đã hoàn tất kiểm tra chất lượng cuối')}
                >
                  ✓ Hoàn tất kiểm tra chất lượng
                </button>
              )}

              {st === 'CEND' && (
                <>
                  <button
                    className={`btn ${hasReminder ? 'ghost' : ''} sm`}
                    disabled={busy}
                    onClick={saveReminder}
                  >
                    📅 {hasReminder ? 'Cập nhật nhắc bảo dưỡng' : 'Lưu nhắc bảo dưỡng (bước trước khi thu tiền)'}
                  </button>
                  <button
                    className="btn success sm"
                    disabled={busy || !hasReminder}
                    title={hasReminder ? 'Quyết toán và thu tiền' : 'Vui lòng lưu nhắc bảo dưỡng trước khi thanh toán'}
                    onClick={() => runAct(() => api.roPaid({
                      roID: roId,
                      amountDiscountOther: Number(discOther) || 0,
                      amountFromMC: Number(amtFromMc) || 0
                    }), 'Đã quyết toán & thanh toán')}
                  >
                    ₫ Quyết toán &amp; Thanh toán
                  </button>
                </>
              )}

              {(st === 'PAID' || st === 'FNS') && !timeline?.eInvoice?.code && (
                <button className="btn ghost sm" disabled={busy} onClick={() => runAct(() => api.roIssueEInvoice(roId), 'Đã phát hành hóa đơn điện tử MiniTVAN')}>
                  🧾 Xuất HĐĐT MiniTVAN
                </button>
              )}

              {st === 'PAID' && (
                <button className="btn success sm" disabled={busy} onClick={() => runAct(() => api.roFinish(roId), 'Đã giao xe & hoàn tất Lệnh sửa chữa')}>
                  ★ Giao xe &amp; Hoàn tất
                </button>
              )}

              {isFinished && <span className="badge success">✓ Lệnh sửa chữa đã hoàn tất &amp; giao xe</span>}

              {hasParts && !h.stockOutOrderID && !isRejected && !isFinished && (
                <button className="btn ghost sm" disabled={busy} onClick={() => runAct(() => api.roStockOutOrder(roId), 'Đã tạo Phiếu YC Xuất kho phụ tùng')}>
                  📦 Tạo YC Xuất kho
                </button>
              )}
            </div>

            <div className="workflow-actions-group">
              {canEdit && <button type="button" className="btn ghost sm" onClick={() => onEdit(ro)}>✎ Sửa RO</button>}
              <button
                type="button"
                className="btn sm"
                onClick={() => downloadExportFile(`/export/ro/${roId}/slip.pdf`, `Phieu_RO_${h.roNo || roId}.pdf`).catch(e => setMsg({ ok: false, text: e.message }))}
              >
                <Icon name="printer" size={14} /> In Phiếu RO (.pdf)
              </button>
              <button type="button" className="btn ghost sm" onClick={() => window.print()}>
                In nhanh
              </button>
              <button type="button" className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roCopy(roId), 'Đã sao chép sang RO mới')}>⎘ Sao chép RO</button>
              <button type="button" className="btn gray sm" onClick={() => downloadCsv(`/ser-ro/${roId}/export`)}>Xuất CSV</button>
              {canCancel && (
                <button type="button" className="btn danger sm" disabled={busy} onClick={() => { setCancelReason(''); setCancelDlg(true) }}>
                  × Hủy phiếu sửa chữa
                </button>
              )}
            </div>
          </div>

          <div className="section-h">Công việc sửa chữa ({ro.lst_Ser_ROServiceItems?.length || 0})</div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>Mã CV</th><th>Tên công việc</th><th>Loại</th><th>Đối tượng</th><th>Trạng thái</th><th className="right">Đơn giá</th><th className="right">VAT%</th><th className="right">Sau VAT</th></tr></thead>
              <tbody>
                {(ro.lst_Ser_ROServiceItems || []).map(l => (
                  <tr key={l.itemID}><td className="mono">{l.serCode}</td><td>{l.serName}</td><td>{l.roType}</td><td>{EXPENSE_LABELS[l.expenseType] || l.expenseType}</td>
                    <td>
                      {l.status === '1' ? 'Đã xong' : (canConfirmItems
                        ? <button type="button" className="btn ghost xs" disabled={busy} onClick={() => confirmItem(l)}>✓ Xác nhận xong</button>
                        : 'Chưa xong')}
                      {st === 'RPRD' && (
                        <label style={{ display: 'inline-flex', gap: 4, alignItems: 'center', marginLeft: 6 }}>
                          <input type="checkbox" checked={Boolean(qcChecked[l.itemID])} onChange={e => setQcChecked(p => ({ ...p, [l.itemID]: e.target.checked }))} /> Đạt chất lượng
                        </label>
                      )}
                    </td><td className="right">{fmtMoney(l.price)}</td><td className="right">{l.vat}%</td><td className="right mono"><b>{fmtMoney(l.afterVat)}</b></td></tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="section-h">Phụ tùng xuất xưởng ({ro.lst_Ser_ROPartItems?.length || 0})</div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th>Đối tượng</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">VAT%</th><th className="right">Sau VAT</th></tr></thead>
              <tbody>
                {(ro.lst_Ser_ROPartItems || []).length === 0 && <tr><td colSpan={7} className="center muted">Không có phụ tùng.</td></tr>}
                {(ro.lst_Ser_ROPartItems || []).map(p => (
                  <tr key={p.itemID}><td className="mono">{p.partCode}</td><td>{p.vieName}</td><td>{EXPENSE_LABELS[p.expenseType] || p.expenseType}</td><td className="right">{p.quantity}</td><td className="right">{fmtMoney(p.price)}</td><td className="right">{p.vat}%</td><td className="right mono"><b>{fmtMoney(p.afterVat)}</b></td></tr>
                ))}
              </tbody>
            </table>
          </div>

          {timeline?.histories?.length > 0 && (
            <>
              <div className="section-h">Nhật ký Điều phối Xưởng (`SerROHistory` · {timeline.histories.length})</div>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>Thời gian</th><th>Trạng thái</th><th>Người thực hiện</th><th>Ghi chú</th></tr></thead>
                  <tbody>
                    {timeline.histories.map(hs => (
                      <tr key={hs.id}>
                        <td className="mono">{fmtDateTime(hs.logLUDateTime)}</td>
                        <td><StatusBadge value={hs.status} /></td>
                        <td className="mono">{hs.logLUBy || '—'}</td>
                        <td>{hs.note || '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </>
      )}

      {cancelDlg && (
        <Modal
          title="Hủy phiếu sửa chữa"
          onClose={() => setCancelDlg(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setCancelDlg(false)}>Không hủy</button>
              <button type="button" className="btn danger" disabled={busy || !cancelReason.trim()} onClick={submitCancel}>
                {busy ? 'Đang xử lý...' : 'Xác nhận hủy phiếu'}
              </button>
            </>
          }
        >
          <p>Bạn có chắc chắn muốn hủy phiếu sửa chữa <b>{h?.roNo}</b>? Thao tác này không thể hoàn tác.</p>
          <label>Lý do hủy (bắt buộc) *</label>
          <textarea rows={3} style={{ width: '100%' }} value={cancelReason} onChange={e => setCancelReason(e.target.value)} placeholder="Nhập lý do hủy phiếu..." />
        </Modal>
      )}
    </Modal>
  )
}
