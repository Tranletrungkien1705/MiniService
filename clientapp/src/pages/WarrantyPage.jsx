/**
 * WarrantyPage.jsx — Quản lý Báo cáo Bảo hành Đại lý & Nhà phân phối (Ser_ROWarrantyReport).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { api, downloadExportFile, exportTablePdf, fmtDateTime, fmtMoney, warStatusLabel } from '../api'
import { WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

const WARRANTY_STEPS = [
  'Khởi tạo',
  'Gửi nhà phân phối',
  'Nhà phân phối xác nhận',
  'Duyệt / Hoàn lại',
  'Đồng bộ Hãng'
]

function warrantyStepIdx(status = '', hmcSynced = false) {
  const s = String(status).toUpperCase()
  if (hmcSynced) return 4
  if (s === 'ACCE') return 3
  if (s === 'CONF') return 2
  if (s === 'SENT') return 1
  return 0
}

export default function WarrantyPage() {
  const [meta, setMeta] = useState({ warrantyTypes: [], errorCodesPN: [], errorCodesCD: [] })
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ dealerCode: '', frameNo: '', plateNo: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [detail, setDetail] = useState(null)
  const [attachments, setAttachments] = useState([])
  const [newPhotoName, setNewPhotoName] = useState('')
  const [newPhotoType, setNewPhotoType] = useState('WARRANTY_PART')
  const [reasonDlg, setReasonDlg] = useState(null) // null | 'reject' | 'REVERT'
  const [reasonText, setReasonText] = useState('')
  const [nppBusy, setNppBusy] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  useEffect(() => {
    api.warMeta().then(d => d && setMeta(d)).catch(e => flash(false, e?.message || 'Không tải được danh mục bảo hành'))
  }, [])

  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.warSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex, filter.ft_PageSize])

  const openDetail = async (id) => {
    try {
      const d = await api.warGet(id)
      setDetail(d)
      const roId = d?.header?.roID || d?.ser_ROWarrantyReport?.roID
      if (roId) {
        const atts = await api.roAttachments(roId).catch(() => [])
        setAttachments(Array.isArray(atts) ? atts : [])
      } else {
        setAttachments([])
      }
    }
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

  /** Thao tác của Nhà phân phối: confirm | ACCE | REVERT | reject. Từ chối/yêu cầu bổ sung bắt buộc nhập lý do. */
  const nppAct = async (action, note = '') => {
    if (!h) return
    setNppBusy(true)
    try {
      let r
      if (action === 'confirm') r = await api.warNppConfirm(h.rowID, { note: note || undefined })
      else if (action === 'reject') r = await api.warNppReject(h.rowID, { note })
      else r = await api.warNppAcceptRevert({ Ser_ROWarrantyReport: { ROWID: h.rowID, WarrantyStatus: action, Note: note || null } })
      flash(true, r?.message || 'Đã cập nhật trạng thái bảo hành!')
      setReasonDlg(null); setReasonText('')
      load(filter); openDetail(h.rowID)
    } catch (e) { flash(false, e.message) }
    finally { setNppBusy(false) }
  }

  const sendHmc = async () => {
    if (!h) return
    try {
      const r = await api.warSendHmc(h.rowID)
      flash(true, r?.message || 'Đã đồng bộ báo cáo bảo hành sang Hãng sản xuất!')
      load(filter); openDetail(h.rowID)
    } catch (e) { flash(false, e.message) }
  }

  const addEvidencePhoto = async () => {
    if (!h?.roID || !newPhotoName.trim()) return flash(false, 'Nhập tên tệp ảnh minh chứng bảo hành.')
    try {
      await api.roUploadAttachments({
        ROID: h.roID,
        Lst_Ser_ROAttachment: [{
          ImageName: newPhotoName.trim(),
          AttachmentType: newPhotoType,
          ROWPTCode: h.errorCodePN || 'BH',
          FlagHMC: '1',
          Remark: `Ảnh chứng từ BCBH ${h.rowNo}`
        }]
      })
      setNewPhotoName('')
      flash(true, 'Đã thêm ảnh minh chứng bảo hành!')
      openDetail(h.rowID)
    } catch (e) { flash(false, e.message) }
  }

  const toggleFlagHmc = async (att) => {
    try {
      const next = att.flagHMC === '1' ? '0' : '1'
      await api.warUpdateAttachmentFlagHmc({ Lst_Ser_ROAttachment: [{ ID: att.id, FlagHMC: next }] })
      await api.warUpdateAttachmentType({ Lst_Ser_ROAttachment: [{ ID: att.id, AttachmentType: att.attachmentType || 'WARRANTY_PART', ROWPTCode: h?.errorCodePN || 'BH' }] })
      flash(true, next === '1' ? 'Đã đánh dấu gửi Hãng!' : 'Đã bỏ đánh dấu gửi Hãng!')
      openDetail(h.rowID)
    } catch (e) { flash(false, e.message) }
  }

  const warrantyExport = useMemo(() => ({
    title: 'Báo cáo Bảo hành Đại lý & Nhà phân phối',
    fileNameBase: 'MiniService-BaoCaoBaoHanh',
    onExportExcel: () => downloadExportFile('/export/warranty.xlsx', {
      dealerCode: filter.dealerCode,
      plateNo: filter.plateNo,
      frameNo: filter.frameNo
    }, 'BaoCaoBaoHanh.xlsx'),
    onExportPdf: () => exportTablePdf({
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
        warStatusLabel(r.warrantyStatus)
      ])
    })
  }), [filter.dealerCode, filter.plateNo, filter.frameNo, rows])
  useVinaPageExport(warrantyExport, [warrantyExport])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Báo cáo Bảo hành Đại lý &amp; Nhà phân phối</h2>
            <div className="muted">Chọn Lệnh RO &amp; Phụ tùng lỗi · Quy trình Đại lý → Gửi NPP → NPP Xác nhận → Chấp nhận / Hoàn lại</div>
          </div>
          <div className="row">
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
                <tr key={r.rowID} className="clickable" onDoubleClick={() => openDetail(r.rowID)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono">{r.rowID}</td>
                  <td className="mono"><b>{r.rowNo}</b></td>
                  <td>{r.roNo} · <span className="mono">{r.plateNo}</span></td>
                  <td>{r.rowTypeName || r.rowTypeCode}</td>
                  <td className="right mono"><b>{fmtMoney(r.totalAmount)}</b></td>
                  <td><StatusBadge value={r.warrantyStatus} text={warStatusLabel(r.warrantyStatus)} /></td>
                  <td><button className="btn ghost xs" onClick={e => { e.stopPropagation(); openDetail(r.rowID) }}>Chi tiết / Duyệt</button></td>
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

      {showCreate && (
        <WarrantyCreateModal
          meta={meta}
          onClose={() => setShowCreate(false)}
          onSaved={(id, text) => { setShowCreate(false); flash(true, text); load(filter); if (id) openDetail(id) }}
        />
      )}

      {detail && h && (
        <Modal title={`Báo cáo Bảo hành ${h.rowNo} (#${h.rowID})`} size="xl" onClose={() => setDetail(null)}>
          <WorkflowStepper steps={WARRANTY_STEPS} currentIdx={warrantyStepIdx(wst, h.hmcApiStatus === 'A')} />
          <div className="dl">
            <div className="dl-item"><span className="k">Số BCBH / Trạng thái</span><span className="v"><span className="mono">{h.rowNo}</span> <StatusBadge value={h.warrantyStatus} text={warStatusLabel(h.warrantyStatus)} /></span></div>
            <div className="dl-item"><span className="k">RO / Khách hàng</span><span className="v">{h.roNo} (ID={h.roID}) · {h.cusName}</span></div>
            <div className="dl-item"><span className="k">Biển số / VIN</span><span className="v mono">{h.plateNo} / {h.frameNo}</span></div>
            <div className="dl-item"><span className="k">Loại BH / Lỗi PN-CD</span><span className="v">{h.rowTypeName} · {h.errorCodePN}/{h.errorCodeCD}</span></div>
            <div className="dl-item"><span className="k">Tổng tiền BH</span><span className="v" style={{ color: 'var(--primary)' }}>{fmtMoney(h.totalAmount)}</span></div>
            <div className="dl-item"><span className="k">Đồng bộ Hãng / Số tiếp nhận</span><span className="v mono">{h.clmRcptNo || (h.hmcApiStatus === 'A' ? 'Đã gửi Hãng' : 'Chưa đồng bộ')}</span></div>
          </div>
          <div className="row" style={{ gap: 8, marginBottom: 12, flexWrap: 'wrap' }}>
            {(wst === 'PEND' || wst === 'REVERT' || !wst) && (
              <button className="btn sm" onClick={sendNpp}>📤 Gửi nhà phân phối thẩm định</button>
            )}
            {wst === 'SENT' && (
              <>
                <button className="btn sm" disabled={nppBusy} onClick={() => nppAct('confirm')}>✓ Nhà phân phối xác nhận tiếp nhận</button>
                <button className="btn danger sm" disabled={nppBusy} onClick={() => { setReasonText(''); setReasonDlg('reject') }}>× Nhà phân phối từ chối</button>
              </>
            )}
            {wst === 'CONF' && (
              <>
                <button className="btn success sm" disabled={nppBusy} onClick={() => nppAct('ACCE')}>★ Chấp nhận bồi thường</button>
                <button className="btn warning sm" disabled={nppBusy} onClick={() => { setReasonText(''); setReasonDlg('REVERT') }}>↺ Yêu cầu bổ sung</button>
                <button className="btn danger sm" disabled={nppBusy} onClick={() => { setReasonText(''); setReasonDlg('reject') }}>× Nhà phân phối từ chối</button>
              </>
            )}
            {(wst === 'CONF' || wst === 'ACCE') && h.hmcApiStatus !== 'A' && (
              <button className="btn sm" onClick={sendHmc}>🏭 Gửi Hãng sản xuất</button>
            )}
            {h.hmcApiStatus === 'A' && <span className="badge info">🏭 Đã đồng bộ Hãng ({h.clmRcptNo || 'Thành công'})</span>}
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
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table><thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th>Loại</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">Thành tiền</th></tr></thead>
              <tbody>{(detail.lst_Ser_ROWarrantyReportPartItems || []).map((p, i) => <tr key={i}><td className="mono">{p.partCode}</td><td>{p.vieName}</td><td>{p.rowPartType}</td><td className="right">{p.quantity}</td><td className="right">{fmtMoney(p.price)}</td><td className="right">{fmtMoney(p.amount)}</td></tr>)}</tbody>
            </table>
          </div>
          <div className="section-h">Hồ sơ Ảnh &amp; Chứng từ Bảo hành ({attachments.length})</div>
          <div className="row" style={{ marginBottom: 8 }}>
            <input placeholder="Tên tệp ảnh (VD: pt_loi_bom_xang.jpg)" value={newPhotoName} onChange={e => setNewPhotoName(e.target.value)} style={{ flex: 1 }} />
            <select value={newPhotoType} onChange={e => setNewPhotoType(e.target.value)} style={{ width: 'auto' }}>
              <option value="BEFORE_REPAIR">Trước sửa chữa</option>
              <option value="WARRANTY_PART">Phụ tùng lỗi</option>
              <option value="AFTER_REPAIR">Sau sửa chữa</option>
            </select>
            <button type="button" className="btn sm" onClick={addEvidencePhoto}>+ Thêm chứng từ</button>
          </div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table><thead><tr><th>Tệp ảnh</th><th>Phân loại</th><th>Gửi Hãng</th><th>Ghi chú</th><th>Thao tác</th></tr></thead>
              <tbody>
                {attachments.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có tệp ảnh/chứng từ đính kèm cho RO #{h.roID}.</td></tr>}
                {attachments.map(a => (
                  <tr key={a.id}>
                    <td className="mono">{a.imageName}</td>
                    <td>{a.attachmentType}</td>
                    <td><StatusBadge value={a.flagHMC === '1' ? '3' : '0'} text={a.flagHMC === '1' ? 'Đã chọn gửi Hãng' : 'Nội bộ'} /></td>
                    <td>{a.remark || '—'}</td>
                    <td><button type="button" className="btn ghost xs" onClick={() => toggleFlagHmc(a)}>{a.flagHMC === '1' ? 'Bỏ gửi Hãng' : 'Đánh dấu gửi Hãng'}</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {(detail.lst_Ser_ROWarrantyReportTransaction || []).length > 0 && (
            <>
              <div className="section-h">Lịch sử Thẩm định Bảo hành ({detail.lst_Ser_ROWarrantyReportTransaction.length})</div>
              <div className="table-wrap">
                <table><thead><tr><th>Thời gian</th><th>Trạng thái</th><th>Người xử lý</th><th>Ghi chú</th></tr></thead>
                  <tbody>
                    {detail.lst_Ser_ROWarrantyReportTransaction.map((t, i) => (
                      <tr key={i}><td className="mono">{fmtDateTime(t.createdDate)}</td><td><StatusBadge value={t.currentStatus} text={warStatusLabel(t.currentStatus)} /></td><td className="mono">{t.creator}</td><td>{t.note || '—'}</td></tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </Modal>
      )}

      {reasonDlg && (
        <Modal
          title={reasonDlg === 'reject' ? 'Từ chối báo cáo bảo hành' : 'Yêu cầu bổ sung hồ sơ bảo hành'}
          onClose={() => setReasonDlg(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setReasonDlg(null)}>Đóng</button>
              <button
                type="button"
                className={`btn ${reasonDlg === 'reject' ? 'danger' : ''}`}
                disabled={nppBusy || !reasonText.trim()}
                onClick={() => nppAct(reasonDlg, reasonText.trim())}
              >
                {nppBusy ? 'Đang xử lý...' : 'Xác nhận'}
              </button>
            </>
          }
        >
          <label>Lý do (bắt buộc) *</label>
          <textarea rows={3} style={{ width: '100%' }} value={reasonText} onChange={e => setReasonText(e.target.value)} placeholder="Nhập lý do..." />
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
