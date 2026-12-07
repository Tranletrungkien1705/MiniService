/**
 * WarrantyPage.jsx — Quản lý Báo cáo Bảo hành Đại lý & Nhà phân phối (Ser_ROWarrantyReport).
 */
import React, { useEffect, useState } from 'react'
import { api, downloadCsv, downloadExportFile, exportTablePdf, fmtMoney } from '../api'
import { Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'

export default function WarrantyPage() {
  const [meta, setMeta] = useState({ warrantyTypes: [], errorCodesPN: [], errorCodesCD: [] })
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ dealerCode: '', frameNo: '', plateNo: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [detail, setDetail] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  useEffect(() => { api.warMeta().then(d => d && setMeta(d)).catch(() => {}) }, [])

  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.warSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex])

  const openDetail = async (id) => {
    try { setDetail(await api.warGet(id)) }
    catch (e) { flash(false, e.message) }
  }

  const h = detail?.header || detail?.ser_ROWarrantyReport
  const wst = String(h?.warrantyStatus || '').toUpperCase()

  const sendNpp = async () => {
    if (!h) return
    const nowIso = new Date().toISOString()
    try {
      const r = await api.warSentNpp({
        Ser_ROWarrantyReport: {
          ROWID: h.rowID, ROID: h.roID, ROWTypeCode: h.rowTypeCode, ROWTypeDtlCode: h.rowTypeDtlCode,
          PartIDError: h.partIDError, ErrorCodePN: h.errorCodePN, ErrorCodeCD: h.errorCodeCD,
          CusRequest: h.cusRequest, CarStatus: h.carStatus,
          StartDate: h.startDate || nowIso, FinishedDate: h.finishedDate || nowIso,
          UserPhone: h.userPhone || '0901234567', FlagReadySend: '1', Note: 'Gửi NPP từ React SPA'
        },
        Lst_Ser_ROWarrantyReportServiceItems: (detail.lst_Ser_ROWarrantyReportServiceItems || []).map(s => ({
          ItemID: s.itemID, SerID: s.serID, SerCode: s.serCode, SerName: s.serName,
          StdManHour: s.stdManHour, ActManHour: s.actManHour, Factor: s.factor, Price: s.price, VAT: s.vat, ROWSerType: s.rowSerType
        })),
        Lst_Ser_ROWarrantyReportPartItems: (detail.lst_Ser_ROWarrantyReportPartItems || []).map(p => ({
          ItemID: p.itemID, PartID: p.partID, Need: p.need, Quantity: p.quantity, Factor: p.factor,
          Price: p.price, VAT: p.vat, ROWPartType: p.rowPartType, PartOrderType: p.partOrderType, PartOrderNo: p.partOrderNo
        }))
      })
      flash(true, r?.message || 'Đã gửi NPP!')
      load(filter); openDetail(h.rowID)
    } catch (e) { flash(false, e.message) }
  }

  const nppAct = async (kind) => {
    if (!h) return
    try {
      if (kind === 'confirm') await api.warNppConfirm(h.rowID, { Note: 'NPP Xác nhận qua UI' })
      else if (kind === 'reject') await api.warNppReject(h.rowID, { Note: 'Từ chối qua UI' })
      else await api.warNppAcceptRevert({ Ser_ROWarrantyReport: { ROWID: h.rowID, ROID: h.roID, WarrantyStatus: kind, Note: `NPP ${kind}` } })
      flash(true, `Đã thực hiện ${kind} cho BCBH #${h.rowID}`)
      load(filter); openDetail(h.rowID)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Báo cáo Bảo hành Đại lý &amp; Nhà phân phối</h2>
            <div className="muted">Chọn Lệnh RO &amp; Phụ tùng lỗi · Quy trình Đại lý → Gửi NPP → NPP Xác nhận → Chấp nhận / Hoàn lại</div>
          </div>
          <div className="row">
            <button
              type="button"
              className="btn ghost sm"
              onClick={() => downloadExportFile('/export/warranty.xlsx', {
                dealerCode: filter.dealerCode,
                plateNo: filter.plateNo,
                frameNo: filter.frameNo
              }, 'BaoCaoBaoHanh.xlsx').catch(e => flash(false, e.message))}
            >
              Xuất Excel Bảo hành (.xlsx)
            </button>
            <button
              type="button"
              className="btn ghost sm"
              onClick={() => exportTablePdf({
                title: 'Danh sách Báo cáo Bảo hành',
                sheetName: 'BaoCaoBaoHanh',
                fileName: 'BaoCaoBaoHanh',
                columns: ['ID', 'Số BCBH', 'Số RO', 'Biển số', 'Số khung (VIN)', 'Loại BH', 'Tổng tiền', 'Trạng thái'],
                rows: rows.map(r => [
                  r.rowID,
                  r.rowNo || '',
                  r.roNo || '',
                  r.plateNo || '',
                  r.frameNo || '',
                  r.rowTypeName || r.rowTypeCode || '',
                  r.totalAmount ?? 0,
                  r.warrantyStatus || ''
                ])
              }).catch(e => flash(false, e.message))}
            >
              Tải PDF
            </button>
            <button className="btn ghost sm" onClick={() => downloadCsv('/ser-ro-warranty-report/export-dl', filter)}>Xuất CSV</button>
            <button className="btn sm" onClick={() => setShowCreate(true)}>+ Lập Báo cáo Bảo hành</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ minWidth: 185 }}><PickerField label="Đại lý" type="dealer" value={filter.dealerCode} onChange={v => setFilter({ ...filter, dealerCode: v })} /></div>
          <div className="f-item"><label>Biển số</label><input value={filter.plateNo} onChange={e => setFilter({ ...filter, plateNo: e.target.value })} /></div>
          <div className="f-item"><label>Số khung (VIN)</label><input value={filter.frameNo} onChange={e => setFilter({ ...filter, frameNo: e.target.value })} /></div>
          <button className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead><tr><th>ID</th><th>Số BCBH</th><th>Số RO / Biển số</th><th>Loại BH</th><th className="right">Tổng tiền</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
            <tbody>
              {loading && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có báo cáo bảo hành.</td></tr>}
              {!loading && rows.map(r => (
                <tr key={r.rowID} className="clickable" onClick={() => openDetail(r.rowID)}>
                  <td className="mono">{r.rowID}</td>
                  <td className="mono"><b>{r.rowNo}</b></td>
                  <td>{r.roNo} · <span className="mono">{r.plateNo}</span></td>
                  <td>{r.rowTypeName || r.rowTypeCode}</td>
                  <td className="right mono"><b>{fmtMoney(r.totalAmount)}</b></td>
                  <td><StatusBadge value={r.warrantyStatus} /></td>
                  <td><button className="btn ghost xs" onClick={e => { e.stopPropagation(); openDetail(r.rowID) }}>Chi tiết / Duyệt</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={filter.ft_PageIndex + 1} pageSize={filter.ft_PageSize} total={total} onPage={p => setFilter({ ...filter, ft_PageIndex: p - 1 })} />
      </div>

      {showCreate && (
        <WarrantyCreateModal
          meta={meta}
          onClose={() => setShowCreate(false)}
          onSaved={(id, text) => { setShowCreate(false); flash(true, text); load(filter); if (id) openDetail(id) }}
        />
      )}

      {detail && h && (
        <Modal title={`Báo cáo Bảo hành ${h.rowNo} (#${h.rowID})`} size="xl" onClose={() => setDetail(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Số BCBH / Trạng thái</span><span className="v"><span className="mono">{h.rowNo}</span> <StatusBadge value={h.warrantyStatus} /></span></div>
            <div className="dl-item"><span className="k">RO / Khách hàng</span><span className="v">{h.roNo} (ID={h.roID}) · {h.cusName}</span></div>
            <div className="dl-item"><span className="k">Biển số / VIN</span><span className="v mono">{h.plateNo} / {h.frameNo}</span></div>
            <div className="dl-item"><span className="k">Loại BH / Lỗi PN-CD</span><span className="v">{h.rowTypeName} · {h.errorCodePN}/{h.errorCodeCD}</span></div>
            <div className="dl-item"><span className="k">Tổng tiền BH</span><span className="v" style={{ color: 'var(--primary)' }}>{fmtMoney(h.totalAmount)}</span></div>
          </div>
          <div className="row" style={{ gap: 8, marginBottom: 12, flexWrap: 'wrap' }}>
            {(wst === 'PEND' || wst === 'REVERT' || !wst) && (
              <button className="btn sm" onClick={sendNpp}>📤 Gửi NPP thẩm định</button>
            )}
            {wst === 'SENT' && (
              <>
                <button className="btn sm" onClick={() => nppAct('confirm')}>✓ NPP Xác nhận tiếp nhận</button>
                <button className="btn danger sm" onClick={() => nppAct('reject')}>× NPP Từ chối</button>
              </>
            )}
            {wst === 'CONF' && (
              <>
                <button className="btn success sm" onClick={() => nppAct('ACCE')}>★ NPP Chấp nhận bồi thường</button>
                <button className="btn warning sm" onClick={() => nppAct('REVERT')}>↺ NPP Yêu cầu bổ sung</button>
                <button className="btn danger sm" onClick={() => nppAct('reject')}>× NPP Từ chối</button>
              </>
            )}
            {wst === 'ACCE' && <span className="badge success">★ Đã chấp nhận bảo hành</span>}
            {wst === 'REJ' && <span className="badge danger">× Đã từ chối bảo hành</span>}
          </div>
          <div className="section-h">Công việc Bảo hành</div>
          <div className="table-wrap" style={{ marginBottom: 10 }}>
            <table><thead><tr><th>Mã CV</th><th>Tên công việc</th><th>Loại</th><th className="right">Giờ TC</th><th className="right">Đơn giá</th><th className="right">Thành tiền</th></tr></thead>
              <tbody>{(detail.lst_Ser_ROWarrantyReportServiceItems || []).map((s, i) => <tr key={i}><td className="mono">{s.serCode}</td><td>{s.serName}</td><td>{s.rowSerType}</td><td className="right">{s.stdManHour}</td><td className="right">{fmtMoney(s.price)}</td><td className="right">{fmtMoney(s.amount)}</td></tr>)}</tbody>
            </table>
          </div>
          <div className="section-h">Phụ tùng Bảo hành</div>
          <div className="table-wrap">
            <table><thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th>Loại</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">Thành tiền</th></tr></thead>
              <tbody>{(detail.lst_Ser_ROWarrantyReportPartItems || []).map((p, i) => <tr key={i}><td className="mono">{p.partCode}</td><td>{p.vieName}</td><td>{p.rowPartType}</td><td className="right">{p.quantity}</td><td className="right">{fmtMoney(p.price)}</td><td className="right">{fmtMoney(p.amount)}</td></tr>)}</tbody>
            </table>
          </div>
        </Modal>
      )}
    </div>
  )
}

function WarrantyCreateModal({ meta, onClose, onSaved }) {
  const firstType = meta.warrantyTypes?.[0] ? `${meta.warrantyTypes[0].rowTypeCode}|${meta.warrantyTypes[0].rowTypeDtlCode}` : 'XM|A'
  const [f, setF] = useState({
    roID: '', rowType: firstType,
    errorCodePN: meta.errorCodesPN?.[0]?.errorCode || 'PN01',
    errorCodeCD: meta.errorCodesCD?.[0]?.errorCode || 'CD01',
    cusRequest: 'Xe có tiếng kêu bất thường cần kiểm tra BH',
    carStatus: 'Đạt điều kiện bảo hành',
    partIDError: '', serId: 'SV01', note: ''
  })
  useEffect(() => {
    setF(prev => ({
      ...prev,
      rowType: meta.warrantyTypes?.[0] ? `${meta.warrantyTypes[0].rowTypeCode}|${meta.warrantyTypes[0].rowTypeDtlCode}` : prev.rowType,
      errorCodePN: meta.errorCodesPN?.[0]?.errorCode || prev.errorCodePN,
      errorCodeCD: meta.errorCodesCD?.[0]?.errorCode || prev.errorCodeCD,
    }))
  }, [meta])
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!f.roID) return setErr('Vui lòng chọn Lệnh sửa chữa (ROID ở trạng thái FNS/RPRD/CEND).')
    setSaving(true)
    try {
      const [rowTypeCode, rowTypeDtlCode] = (f.rowType || 'XM|A').split('|')
      const partErr = Number(f.partIDError || 0)
      const payload = {
        Ser_ROWarrantyReport: {
          ROID: Number(f.roID), ROWTypeCode: rowTypeCode, ROWTypeDtlCode: rowTypeDtlCode,
          ErrorCodePN: f.errorCodePN, ErrorCodeCD: f.errorCodeCD,
          CusRequest: f.cusRequest.trim(), CarStatus: f.carStatus.trim(),
          PartIDError: partErr > 0 ? partErr : null, Note: f.note.trim() || null
        },
        Lst_Ser_ROWarrantyReportServiceItems: [{ SerID: f.serId || 'SV01', ROWSerType: 'CVC', StdManHour: 1, ActManHour: 1, Factor: 1, Price: 250000, VAT: 10 }],
        Lst_Ser_ROWarrantyReportPartItems: partErr > 0 ? [{ PartID: partErr, Quantity: 1, Need: 1, Price: 120000, VAT: 10, ROWPartType: 'PTTT', PartOrderType: 'OTHER' }] : []
      }
      const res = await api.warCreate(payload)
      const row = res?.data?.header || res?.data?.ser_ROWarrantyReport
      onSaved(row?.rowID, res?.message || 'Đã tạo Báo cáo Bảo hành!')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Lập Báo cáo Bảo hành mới" size="wide" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="war-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Tạo Báo cáo BH'}</button></>}>
      <form id="war-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField label="Lệnh sửa chữa" type="ro" required value={f.roID} onChange={v => setF({ ...f, roID: v })} />
          <div>
            <label>Loại Bảo hành</label>
            <select value={f.rowType} onChange={e => setF({ ...f, rowType: e.target.value })}>
              {(meta.warrantyTypes || []).map((w, i) => <option key={i} value={`${w.rowTypeCode}|${w.rowTypeDtlCode}`}>{w.rowTypeName} ({w.rowTypeDtlName})</option>)}
              {(!meta.warrantyTypes || meta.warrantyTypes.length === 0) && <option value="XM|A">Bảo hành xe mới (AVN)</option>}
            </select>
          </div>
          <div>
            <label>Lỗi phàn nàn (PN)</label>
            <select value={f.errorCodePN} onChange={e => setF({ ...f, errorCodePN: e.target.value })}>
              {(meta.errorCodesPN || []).map(x => <option key={x.errorCode} value={x.errorCode}>{x.errorCode} — {x.errorName}</option>)}
              {(!meta.errorCodesPN || meta.errorCodesPN.length === 0) && <option value="PN01">PN01</option>}
            </select>
          </div>
          <div>
            <label>Lỗi chẩn đoán (CD)</label>
            <select value={f.errorCodeCD} onChange={e => setF({ ...f, errorCodeCD: e.target.value })}>
              {(meta.errorCodesCD || []).map(x => <option key={x.errorCode} value={x.errorCode}>{x.errorCode} — {x.errorName}</option>)}
              {(!meta.errorCodesCD || meta.errorCodesCD.length === 0) && <option value="CD01">CD01</option>}
            </select>
          </div>
          <PickerField label="Phụ tùng lỗi" type="part" value={f.partIDError}
            onChange={v => setF({ ...f, partIDError: v })}
            onPickRow={r => setF(p => ({ ...p, partIDError: String(getPropCI(r, 'partID') ?? '') }))} />
          <PickerField label="Công việc chính" type="service" value={f.serId}
            onChange={v => setF({ ...f, serId: v })}
            onPickRow={r => setF(p => ({ ...p, serId: String(getPropCI(r, 'serID') ?? 'SV01') }))} />
          <div><label>Yêu cầu khách hàng *</label><input required value={f.cusRequest} onChange={e => setF({ ...f, cusRequest: e.target.value })} /></div>
          <div><label>Tình trạng xe *</label><input required value={f.carStatus} onChange={e => setF({ ...f, carStatus: e.target.value })} /></div>
          <div style={{ gridColumn: '1 / -1' }}><label>Ghi chú</label><input value={f.note} onChange={e => setF({ ...f, note: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}
