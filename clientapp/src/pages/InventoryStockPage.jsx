/**
 * InventoryStockPage.jsx — Quản lý Nhập kho, Xuất kho & Tồn kho Phụ tùng.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx, fmtDate, fmtMoney, getSession } from '../api'
import { useConfirm, Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'
import { MediaFields, MediaThumb } from '../components/MediaThumb'
import { getMediaBundle, isImageUrl, mediaScope, saveMediaBundle, splitMediaUrls, useMediaBundles } from '../utils/attachmentPreview'

const partScope = (p) => mediaScope('ser-mst-part', String(p?.dealerCode || '').toUpperCase(), String(p?.partCode || '').trim())

const vatOf = (v) => (v === '' || v === null || v === undefined ? 10 : Number(v))

export default function InventoryStockPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const qTab = searchParams.get('tab')
  const qOrderId = searchParams.get('stockOutOrderId')
  const qStockOutId = searchParams.get('stockOutId')

  const [tab, setTab] = useState(() => {
    if (qTab && ['stockin', 'stockout', 'parts'].includes(qTab)) return qTab
    if (qOrderId || qStockOutId) return 'stockout'
    return 'stockin'
  })

  useEffect(() => {
    if (qTab && ['stockin', 'stockout', 'parts'].includes(qTab)) {
      setTab(qTab)
    } else if (qOrderId || qStockOutId) {
      setTab('stockout')
    }
  }, [qTab, qOrderId, qStockOutId])

  const clearDeepLinks = () => {
    const next = new URLSearchParams(searchParams)
    next.delete('stockOutOrderId')
    next.delete('stockOutId')
    setSearchParams(next, { replace: true })
  }

  return (
    <div>
      <div className="row" style={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8, marginBottom: 8 }}>
        <div className="tabs" style={{ marginBottom: 0 }}>
          <button className={`tab-btn ${tab === 'stockin' ? 'active' : ''}`} onClick={() => setTab('stockin')}>1. Nhập kho phụ tùng</button>
          <button className={`tab-btn ${tab === 'stockout' ? 'active' : ''}`} onClick={() => setTab('stockout')}>2. Xuất kho phụ tùng</button>
          <button className={`tab-btn ${tab === 'parts' ? 'active' : ''}`} onClick={() => setTab('parts')}>3. Tồn kho &amp; Danh mục Phụ tùng</button>
        </div>
      </div>
      {tab === 'stockin' && <StockInTab />}
      {tab === 'stockout' && (
        <StockOutTab
          initialStockOutOrderId={qOrderId}
          initialStockOutId={qStockOutId}
          onHandledDeepLink={clearDeepLinks}
        />
      )}
      {tab === 'parts' && <PartsTab />}
    </div>
  )
}

// =========================================================================
// 1. NHẬP KHO PHỤ TÙNG
// =========================================================================
function StockInTab() {
  const sess = getSession()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ stockInNo: '', supplierID: '', orderNo: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [detailId, setDetailId] = useState(null)

  const flash = (ok, text) => { const m = { ok, text }; setMsg(m); if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.stockInSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex, filter.ft_PageSize])

  const stockInExport = useMemo(() => ({
    title: 'Phiếu Nhập kho Phụ tùng',
    fileNameBase: 'MiniService-PhieuNhapKho',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh sách Phiếu Nhập kho Phụ tùng',
      sheetName: 'PhieuNhapKho',
      fileName: 'MiniService-PhieuNhapKho',
      columns: ['ID', 'Số phiếu', 'NCC', 'Ngày nhập', 'Tổng sau VAT', 'Trạng thái'],
      rows: rows.map(r => [r.stockInID, r.stockInNo || '', `${r.supplierID || ''}${r.supplierName ? ` · ${r.supplierName}` : ''}`, fmtDate(r.stockInDate), r.totalAfterTax ?? 0, r.statusText || r.status || ''])
    }),
    onExportPdf: () => exportTablePdf({
      title: 'DANH SÁCH PHIẾU NHẬP KHO PHỤ TÙNG',
      sheetName: 'PhieuNhapKho',
      fileName: 'MiniService-PhieuNhapKho',
      columns: ['ID', 'Số phiếu', 'NCC', 'Ngày nhập', 'Tổng sau VAT', 'Trạng thái'],
      rows: rows.map(r => [r.stockInID, r.stockInNo || '', `${r.supplierID || ''}${r.supplierName ? ` · ${r.supplierName}` : ''}`, fmtDate(r.stockInDate), fmtMoney(r.totalAfterTax), r.statusText || r.status || ''])
    })
  }), [rows])
  useVinaPageExport(stockInExport, [stockInExport])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Phiếu Nhập kho Phụ tùng</h2>
          <div className="muted">Chọn Nhà cung cấp &amp; nhiều Phụ tùng · Tính VAT tự động · Duyệt Thực hiện → Hoàn tất để cộng tồn kho</div>
        </div>
        <div className="row">
          <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Phiếu Nhập kho</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item"><label>Số phiếu nhập</label><input value={filter.stockInNo} onChange={e => setFilter({ ...filter, stockInNo: e.target.value })} /></div>
        <div className="f-item" style={{ minWidth: 200 }}><PickerField label="Nhà cung cấp" type="supplier" value={filter.supplierID} onChange={v => setFilter({ ...filter, supplierID: v })} /></div>
        <div className="f-item"><label>Số ĐH phụ tùng</label><input value={filter.orderNo} onChange={e => setFilter({ ...filter, orderNo: e.target.value })} /></div>
        <button className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>ID</th><th>Số phiếu</th><th>NCC</th><th>Ngày nhập</th><th className="right">Tổng sau VAT</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có phiếu nhập kho.</td></tr>}
            {!loading && rows.map(r => (
              <tr key={r.stockInID} className="clickable" data-no-row-detail="true" onDoubleClick={() => setDetailId(r.stockInID)} title="Nhấp đúp để xem chi tiết">
                <td className="mono">{r.stockInID}</td>
                <td className="mono"><b>{r.stockInNo}</b></td>
                <td>{r.supplierID} {r.supplierName ? `· ${r.supplierName}` : ''}</td>
                <td className="mono">{fmtDate(r.stockInDate)}</td>
                <td className="right mono"><b>{fmtMoney(r.totalAfterTax)}</b></td>
                <td><StatusBadge value={r.status} text={r.statusText || r.status} /></td>
                <td><button className="btn ghost xs" onClick={e => { e.stopPropagation(); setDetailId(r.stockInID) }}>Chi tiết / Duyệt</button></td>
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

      {showCreate && (
        <StockInCreateModal
          defaultDealer={sess?.dealerCode || 'VNN054'}
          onClose={() => setShowCreate(false)}
          onSaved={(id, text) => { setShowCreate(false); flash(true, text); load(filter); if (id) setDetailId(id) }}
        />
      )}

      {detailId && (
        <StockInDetailModal
          stockInId={detailId}
          onClose={() => setDetailId(null)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

function StockInCreateModal({ defaultDealer, onClose, onSaved }) {
  const [hdr, setHdr] = useState({ stockInNo: '', supplierID: '', dealerCode: defaultDealer, billNo: '', truckNo: '', staffID: '', description: '' })
  const [lines, setLines] = useState([])
  const [picker, setPicker] = useState(null)
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    api.stockInMaxNo(defaultDealer).then(r => r?.data && setHdr(h => ({ ...h, stockInNo: r.data }))).catch(() => {})
  }, [])

  const totalBefore = lines.reduce((s, l) => s + (Number(l.quantity) || 0) * (Number(l.price) || 0), 0)
  const totalAfter = lines.reduce((s, l) => s + (Number(l.quantity) || 0) * (Number(l.price) || 0) * (1 + (Number(l.vat) || 0) / 100), 0)

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!hdr.supplierID?.trim()) return setErr('Vui lòng chọn Nhà cung cấp.')
    if (lines.length === 0) return setErr('Vui lòng chọn ít nhất 1 phụ tùng nhập kho.')
    const noQty = lines.find(l => !(Number(l.quantity) > 0))
    if (noQty) return setErr(`Số lượng nhập của ${noQty.partCode} phải lớn hơn 0.`)
    const noLoc = lines.find(l => !l.actualLocationID?.trim())
    if (noLoc) return setErr(`Chưa nhập vị trí thực tế của ${noLoc.partCode}.`)
    setSaving(true)
    try {
      const payload = {
        Ser_Inv_StockIn: {
          StockInNo: hdr.stockInNo.trim(),
          SupplierID: hdr.supplierID.trim(),
          StockInType: '1',
          DealerCode: hdr.dealerCode || defaultDealer,
          BillNo: hdr.billNo.trim(),
          TruckNo: hdr.truckNo.trim(),
          StaffID: hdr.staffID.trim() || undefined,
          Description: hdr.description.trim(),
        },
        Lst_Ser_Inv_StockInDetail: lines.map(l => ({
          PartID: l.partID ? Number(l.partID) : 0,
          PartCode: l.partCode,
          Quantity: Number(l.quantity),
          Price: Number(l.price) || 0,
          VAT: vatOf(l.vat),
          PlanLocationCode: l.planLocationCode?.trim() || l.actualLocationID.trim(),
          ActualLocationID: l.actualLocationID.trim(),
        }))
      }
      const res = await api.stockInCreate(payload)
      onSaved(res?.data?.stockInID, res?.message || `Đã tạo phiếu nhập ${hdr.stockInNo}`)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Tạo Phiếu Nhập kho Phụ tùng" size="xl" onClose={onClose}
      footer={
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>Trước VAT: <b>{fmtMoney(totalBefore)}</b> · Sau VAT: <b style={{ color: 'var(--primary)' }}>{fmtMoney(totalAfter)}</b></span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="si-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Phiếu Nhập'}</button>
        </>
      }>
      <form id="si-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>Số phiếu nhập *</label><input required value={hdr.stockInNo} onChange={e => setHdr({ ...hdr, stockInNo: e.target.value })} /></div>
          <PickerField label="Nhà cung cấp" type="supplier" required value={hdr.supplierID} onChange={v => setHdr({ ...hdr, supplierID: v })} />
          <div><label>Số hóa đơn NCC</label><input value={hdr.billNo} onChange={e => setHdr({ ...hdr, billNo: e.target.value })} placeholder="HD00123" /></div>
          <div><label>Biển số xe chở</label><input value={hdr.truckNo} onChange={e => setHdr({ ...hdr, truckNo: e.target.value })} /></div>
          <div><label>Nhân viên kho</label><input placeholder="Để trống: người đang đăng nhập" value={hdr.staffID} onChange={e => setHdr({ ...hdr, staffID: e.target.value })} /></div>
          <div><label>Ghi chú</label><input value={hdr.description} onChange={e => setHdr({ ...hdr, description: e.target.value })} /></div>
        </div>

        <div className="section-h">
          <span>Danh sách Phụ tùng nhập kho ({lines.length} dòng)</span>
          <button type="button" className="btn ghost sm" onClick={() => setPicker({ multi: true })}>+ Chọn nhiều Phụ tùng</button>
        </div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th style={{ width: 85 }}>SL</th><th style={{ width: 120 }}>Giá nhập</th><th style={{ width: 70 }}>VAT%</th><th>Vị trí dự kiến</th><th>Vị trí thực tế *</th><th className="right">Sau VAT</th><th style={{ width: 38 }}></th></tr></thead>
            <tbody>
              {lines.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 16 }}>Bấm "+ Chọn nhiều Phụ tùng" để thêm phụ tùng nhập kho.</td></tr>}
              {lines.map((l, i) => (
                <tr key={i}>
                  <td className="mono">{l.partCode}</td>
                  <td>{l.vieName}</td>
                  <td><input type="number" min="0.01" step="0.01" style={{ width: 75 }} value={l.quantity} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, quantity: e.target.value } : x))} /></td>
                  <td><input type="number" style={{ width: 110 }} value={l.price} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} /></td>
                  <td><input type="number" style={{ width: 60 }} value={l.vat} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, vat: e.target.value } : x))} /></td>
                  <td><input style={{ width: 85 }} value={l.planLocationCode} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, planLocationCode: e.target.value } : x))} /></td>
                  <td><input style={{ width: 85 }} value={l.actualLocationID} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, actualLocationID: e.target.value } : x))} /></td>
                  <td className="right mono"><b>{fmtMoney((Number(l.quantity) || 0) * (Number(l.price) || 0) * (1 + (Number(l.vat) || 0) / 100))}</b></td>
                  <td><button type="button" className="btn danger xs" onClick={() => setLines(p => p.filter((_, j) => j !== i))}>×</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </form>
      {picker && (
        <PopupPickerModal type="part" multi={picker.multi} onClose={() => setPicker(null)} onSelect={arr => {
          const items = Array.isArray(arr) ? arr : [arr]
          setLines(prev => [...prev, ...items.map(r => {
            const loc = getPropCI(r, 'locationCode') || getPropCI(r, 'location') || ''
            return {
              partID: getPropCI(r, 'partID'), partCode: getPropCI(r, 'partCode'), vieName: getPropCI(r, 'vieName'),
              quantity: '', price: getPropCI(r, 'cost') || '', vat: vatOf(getPropCI(r, 'vat')),
              planLocationCode: loc, actualLocationID: loc
            }
          })])
        }} />
      )}
    </Modal>
  )
}

function StockInDetailModal({ stockInId, onClose, onChanged }) {
  const [d, setD] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [ask, confirmUi] = useConfirm()

  const load = async () => { try { setD(await api.stockInGet(stockInId)) } catch (e) { setMsg({ ok: false, text: e.message }) } }
  useEffect(() => { load() }, [stockInId])

  const act = async (fn, okText) => {
    setBusy(true); setMsg(null)
    try { const r = await fn(); const t = r?.message || okText; setMsg({ ok: true, text: t }); await load(); onChanged(t) }
    catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const h = d?.ser_Inv_StockIn
  const st = String(h?.status ?? '')
  return (
    <Modal title={h ? `Phiếu Nhập ${h.stockInNo} (#${h.stockInID})` : 'Chi tiết Phiếu Nhập'} size="xl" onClose={onClose}>
      {confirmUi}
      <Flash msg={msg} onClose={() => setMsg(null)} />
      {!h ? <div className="muted">Đang tải...</div> : (
        <>
          <div className="dl">
            <div className="dl-item"><span className="k">Số phiếu / TT</span><span className="v"><span className="mono">{h.stockInNo}</span> <StatusBadge value={h.status} text={h.statusText} /></span></div>
            <div className="dl-item"><span className="k">Nhà cung cấp</span><span className="v">{h.supplierID} · {h.supplierName}</span></div>
            <div className="dl-item"><span className="k">Tổng trước VAT / Sau VAT</span><span className="v">{fmtMoney(h.totalBeforeTax)} / <b style={{ color: 'var(--primary)' }}>{fmtMoney(h.totalAfterTax)}</b></span></div>
            <div className="dl-item"><span className="k">Hóa đơn / NV kho</span><span className="v">{h.billNo || '—'} · {h.staffID}</span></div>
          </div>

          <div className="row" style={{ gap: 8, marginBottom: 12, flexWrap: 'wrap' }}>
            {st === '1' && <button className="btn sm" disabled={busy} onClick={() => act(() => api.stockInExecuting(stockInId), 'Đã chuyển Đang thực hiện')}>▶ Thực hiện nhập kho</button>}
            {(st === '1' || st === '2') && <button className="btn success sm" disabled={busy} onClick={() => act(() => api.stockInFinished(stockInId), 'Đã hoàn tất nhập kho!')}>✓ Hoàn tất Nhập kho</button>}
            {st === '2' && <button className="btn gray sm" disabled={busy} onClick={() => act(() => api.stockInPending(stockInId), 'Đã chuyển Chờ xử lý')}>↺ Chờ xử lý</button>}
            {(st === '1' || st === '2') && <button className="btn danger sm" disabled={busy} onClick={async () => await ask({ title: `Hủy phiếu nhập ${h.stockInNo}`, text: 'Phiếu đã hủy không mở lại được.', ok: 'Hủy phiếu' }) && act(() => api.stockInReject(stockInId, 'Hủy phiếu qua giao diện'), 'Đã hủy phiếu nhập')}>× Hủy phiếu</button>}
            {st === '3' && <span className="badge success">✓ Phiếu đã hoàn tất nhập kho</span>}
            {st === '5' && <span className="badge danger">× Phiếu đã hủy</span>}
          </div>

          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">VAT%</th><th className="right">Sau VAT</th><th>Vị trí TT</th></tr></thead>
              <tbody>
                {(d.lst_Ser_Inv_StockInDetail || []).map((x, i) => (
                  <tr key={i}><td className="mono">{x.partCode}</td><td>{x.vieName}</td><td className="right">{x.quantity}</td><td className="right">{fmtMoney(x.price)}</td><td className="right">{x.vat}%</td><td className="right mono"><b>{fmtMoney(x.afterTax)}</b></td><td>{x.actualLocationID}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </Modal>
  )
}

// =========================================================================
// 2. XUẤT KHO PHỤ TÙNG
// =========================================================================
function StockOutTab({ initialStockOutOrderId, initialStockOutId, onHandledDeepLink }) {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ stockOutNo: '', stockOutOrderNo: '', stockOutType: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [createModal, setCreateModal] = useState(null) // null | { initialOrderId }
  const [detailId, setDetailId] = useState(null)

  const flash = (ok, text) => { const m = { ok, text }; setMsg(m); if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.stockOutSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex, filter.ft_PageSize])

  // Xử lý nhảy thẳng từ RO (StockOutOrderID) hoặc link trực tiếp (stockOutId)
  useEffect(() => {
    if (initialStockOutId && Number(initialStockOutId) > 0) {
      setDetailId(Number(initialStockOutId))
      onHandledDeepLink?.()
      return
    }
    if (initialStockOutOrderId && Number(initialStockOutOrderId) > 0) {
      const targetOrderId = Number(initialStockOutOrderId)
      api.stockOutSearch({ ft_PageIndex: 0, ft_PageSize: 100 })
        .then(async r => {
          const mine = (r.items || []).filter(x => Number(x.stockOutOrderID) === targetOrderId)
          // Mở phiếu đang làm; đã xuất một phần thì lập phiếu cho phần còn thiếu; xuất đủ rồi thì xem phiếu cũ.
          const open = mine.find(x => ['1', '2'].includes(String(x.status)))
          const done = mine.find(x => String(x.status) === '3')
          const remains = !open && done && await api.stockOutForCreate('service-order', targetOrderId).then(() => true, () => false)
          if (open || (done && !remains)) {
            setDetailId((open || done).stockOutID)
          } else {
            setCreateModal({ initialOrderId: String(targetOrderId) })
          }
          onHandledDeepLink?.()
        })
        .catch(() => {
          setCreateModal({ initialOrderId: String(targetOrderId) })
          onHandledDeepLink?.()
        })
    }
  }, [initialStockOutOrderId, initialStockOutId])

  const stockOutExport = useMemo(() => ({
    title: 'Phiếu Xuất kho Phụ tùng',
    fileNameBase: 'MiniService-PhieuXuatKho',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh sách Phiếu Xuất kho Phụ tùng',
      sheetName: 'PhieuXuatKho',
      fileName: 'MiniService-PhieuXuatKho',
      columns: ['ID', 'Số phiếu xuất', 'Loại xuất', 'RO / Nguồn', 'Biển số', 'Khách hàng', 'Tổng tiền', 'Trạng thái'],
      rows: rows.map(r => [r.stockOutID, r.stockOutNo || '', r.stockOutTypeText || '', r.roNo || r.quoteNo || r.stockOutOrderNo || '', r.plateNo || '', r.cusName || '', r.totalAmount ?? 0, r.statusText || r.status || ''])
    }),
    onExportPdf: () => exportTablePdf({
      title: 'DANH SÁCH PHIẾU XUẤT KHO PHỤ TÙNG',
      sheetName: 'PhieuXuatKho',
      fileName: 'MiniService-PhieuXuatKho',
      columns: ['ID', 'Số phiếu xuất', 'Loại / Nguồn', 'Biển số / KH', 'Tổng tiền', 'Trạng thái'],
      rows: rows.map(r => [r.stockOutID, r.stockOutNo || '', `${r.stockOutTypeText || ''} (${r.roNo || r.quoteNo || r.stockOutOrderNo || '—'})`, `${r.plateNo || '—'} · ${r.cusName || ''}`, fmtMoney(r.totalAmount), r.statusText || r.status || ''])
    })
  }), [rows])
  useVinaPageExport(stockOutExport, [stockOutExport])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Phiếu Xuất kho Phụ tùng</h2>
          <div className="muted">Chọn Lệnh xuất kho (từ RO) hoặc Báo giá · Xuất đa dòng · Hoàn tất để trừ tồn kho thực tế</div>
        </div>
        <div className="row">
          <button className="btn sm" onClick={() => setCreateModal({ initialOrderId: '' })}>+ Tạo Phiếu Xuất kho</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item"><label>Số phiếu xuất</label><input value={filter.stockOutNo} onChange={e => setFilter({ ...filter, stockOutNo: e.target.value })} /></div>
        <div className="f-item"><label>Số lệnh XK / RO</label><input value={filter.stockOutOrderNo} onChange={e => setFilter({ ...filter, stockOutOrderNo: e.target.value })} /></div>
        <div className="f-item">
          <label>Loại xuất</label>
          <select value={filter.stockOutType} onChange={e => setFilter({ ...filter, stockOutType: e.target.value })}>
            <option value="">Tất cả</option><option value="1">1 - Xuất dịch vụ (RO)</option><option value="2">2 - Xuất bán lẻ (Báo giá)</option><option value="3">3 - Xuất khác</option>
          </select>
        </div>
        <button className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>ID</th><th>Số phiếu xuất</th><th>Loại / Nguồn</th><th>Biển số / KH</th><th className="right">Tổng tiền</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có phiếu xuất kho.</td></tr>}
            {!loading && rows.map(r => (
              <tr key={r.stockOutID} className="clickable" data-no-row-detail="true" onDoubleClick={() => setDetailId(r.stockOutID)} title="Nhấp đúp để xem chi tiết">
                <td className="mono">{r.stockOutID}</td>
                <td className="mono"><b>{r.stockOutNo}</b></td>
                <td>{r.stockOutTypeText}<div className="muted" style={{ fontSize: 11.5 }}>{r.roNo || r.quoteNo || r.stockOutOrderNo || '—'}</div></td>
                <td>{r.plateNo || '—'} · {r.cusName || ''}</td>
                <td className="right mono"><b>{fmtMoney(r.totalAmount)}</b></td>
                <td><StatusBadge value={r.status} text={r.statusText} /></td>
                <td><button className="btn ghost xs" onClick={e => { e.stopPropagation(); setDetailId(r.stockOutID) }}>Chi tiết / Duyệt</button></td>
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

      {createModal && (
        <StockOutCreateModal
          initialOrderId={createModal.initialOrderId}
          onClose={() => setCreateModal(null)}
          onSaved={(id, text) => { setCreateModal(null); flash(true, text); load(filter); if (id) setDetailId(id) }}
          onOpenExisting={(id) => { setCreateModal(null); setDetailId(id) }}
        />
      )}

      {detailId && (
        <StockOutDetailModal
          stockOutId={detailId}
          onClose={() => setDetailId(null)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

function StockOutCreateModal({ initialOrderId = '', onClose, onSaved, onOpenExisting }) {
  const [stockOutNo, setStockOutNo] = useState('')
  const [sourceKind, setSourceKind] = useState(initialOrderId ? 'service-order' : 'request')
  const [sourceId, setSourceId] = useState(initialOrderId)
  const [loadedSrc, setLoadedSrc] = useState(null)
  const [lines, setLines] = useState([])
  const [desc, setDesc] = useState('')
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => { api.stockOutMaxNo().then(r => r?.data && setStockOutNo(r.data)).catch(e => setErr(e?.message || 'Không lấy được số phiếu gợi ý')) }, [])

  const loadFromSource = async (id = sourceId, kind = sourceKind) => {
    if (!id) return setErr('Vui lòng chọn lệnh xuất kho hoặc báo giá.')
    setLoadedSrc(null); setLines([])
    setErr('')
    try {
      const d = await api.stockOutForCreate(kind, id)
      setLoadedSrc(d)
      if (d.suggestedStockOutNo) setStockOutNo(d.suggestedStockOutNo)
      setLines((d.details || []).map(x => ({
        partID: x.partID, partCode: x.partCode, vieName: x.vieName,
        orderQuantity: x.orderQuantity, inStockQuantity: x.inStockQuantity,
        quantity: x.quantity, price: x.price, vat: x.vat ?? 10,
        planLocationID: x.planLocationID || '', actualLocationID: x.planLocationID || ''
      })))
    } catch (e) {
      if (kind === 'service-order' && String(e.code).includes('StockOutIDExist') && onOpenExisting) {
        try {
          const sr = await api.stockOutSearch({ ft_PageIndex: 0, ft_PageSize: 100 })
          const match = (sr.items || []).find(x => Number(x.stockOutOrderID) === Number(id) && String(x.status) !== '5')
          if (match) { onOpenExisting(match.stockOutID); return }
        } catch (lookupErr) { console.debug('StockOut lookup fallback:', lookupErr?.message) }
      }
      setErr(e.message)
    }
  }

  useEffect(() => {
    if (initialOrderId) loadFromSource(initialOrderId, 'service-order')
  }, [initialOrderId])

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!loadedSrc) return setErr('Vui lòng chọn Lệnh xuất kho và nạp danh sách phụ tùng trước.')
    const issue = lines.filter(l => Number(l.quantity) > 0)
    if (issue.length === 0) return setErr('Nhập số lượng xuất cho ít nhất 1 phụ tùng.')
    const noLoc = issue.find(l => !l.actualLocationID?.trim())
    if (noLoc) return setErr(`Chưa nhập vị trí lấy hàng của ${noLoc.partCode}.`)
    setSaving(true)
    try {
      const payload = {
        Ser_Inv_StockOut: {
          StockOutNo: stockOutNo.trim(),
          StockOutType: loadedSrc.stockOutType,
          StockOutOrderID: loadedSrc.stockOutOrderID,
          Description: desc.trim()
        },
        Lst_Ser_Inv_StockOutOrderStockOut: [{ StockOutOrderID: loadedSrc.stockOutOrderID, StockOutOrderNo: loadedSrc.stockOutOrderNo }],
        Lst_Ser_Inv_StockOutDetail: issue.map(l => ({
          PartID: Number(l.partID), Quantity: Number(l.quantity), Price: Number(l.price), VAT: Number(l.vat),
          PlanLocationID: l.planLocationID || l.actualLocationID, ActualLocationID: l.actualLocationID
        }))
      }
      const res = await api.stockOutCreate(payload)
      onSaved(res?.data?.ser_Inv_StockOut?.stockOutID, res?.message || 'Đã tạo phiếu xuất kho!')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title={initialOrderId ? `Lập Phiếu Xuất kho từ Lệnh XK #${initialOrderId}` : 'Tạo Phiếu Xuất kho Phụ tùng'} size="xl" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="so-form" className="btn" disabled={saving || !loadedSrc}>{saving ? 'Đang lưu...' : 'Lưu Phiếu Xuất kho'}</button></>}>
      <form id="so-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div>
            <label>Nguồn xuất kho</label>
            <select value={sourceKind} onChange={e => { setSourceKind(e.target.value); setSourceId(''); setLoadedSrc(null); setLines([]) }}>
              {initialOrderId && <option value="service-order">Lệnh xuất kho từ RO</option>}
              <option value="request">Lệnh xuất kho</option>
              <option value="quote">Báo giá bán lẻ</option>
            </select>
          </div>
          <PickerField label={sourceKind === 'quote' ? 'Báo giá' : 'Lệnh xuất kho'} type={sourceKind === 'quote' ? 'quote' : 'openStockOutOrder'} value={sourceId}
            readOnly={sourceKind === 'service-order'}
            onChange={v => setSourceId(v)}
            onPickRow={row => {
              const id = String(getPropCI(row, sourceKind === 'quote' ? 'quoteID' : 'stockOutOrderID') ?? '')
              setSourceId(id)
              if (id) loadFromSource(id, sourceKind)
            }} />
          <div style={{ display: 'flex', alignItems: 'flex-end' }}>
            <button type="button" className="btn ghost sm" onClick={() => loadFromSource()}>Nạp phụ tùng từ nguồn</button>
          </div>
          <div><label>Số phiếu xuất *</label><input required value={stockOutNo} onChange={e => setStockOutNo(e.target.value)} /></div>
          <div style={{ gridColumn: 'span 2' }}><label>Ghi chú xuất kho</label><input value={desc} onChange={e => setDesc(e.target.value)} /></div>
        </div>

        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th className="right">SL YC</th><th className="right">Tồn</th><th style={{ width: 85 }}>SL xuất</th><th className="right">Đơn giá</th><th className="right">VAT%</th><th>Vị trí *</th></tr></thead>
            <tbody>
              {lines.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 16 }}>Chọn Lệnh xuất kho và bấm "Nạp phụ tùng từ nguồn".</td></tr>}
              {lines.map((l, i) => (
                <tr key={i}>
                  <td className="mono">{l.partCode}</td><td>{l.vieName}</td>
                  <td className="right">{l.orderQuantity}</td><td className="right">{l.inStockQuantity}</td>
                  <td><input type="number" min="0" step="0.01" aria-label={`SL xuất ${l.partCode}`} style={{ width: 75 }} value={l.quantity} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, quantity: e.target.value } : x))} /></td>
                  <td className="right mono">{fmtMoney(l.price)}</td>
                  <td className="right">{l.vat}%</td>
                  <td><input style={{ width: 95 }} value={l.actualLocationID} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, actualLocationID: e.target.value } : x))} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </form>
    </Modal>
  )
}

function StockOutDetailModal({ stockOutId, onClose, onChanged }) {
  const navigate = useNavigate()
  const [d, setD] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [ask, confirmUi] = useConfirm()

  const load = async () => { try { setD(await api.stockOutGet(stockOutId)) } catch (e) { setMsg({ ok: false, text: e.message }) } }
  useEffect(() => { load() }, [stockOutId])

  const h = d?.ser_Inv_StockOut
  const isSvc = h?.stockOutType === '1'
  const st = String(h?.status ?? '')
  const buildBody = () => ({ Ser_Inv_StockOut: { StockOutID: h.stockOutID, StockOutNo: h.stockOutNo, StockOutType: h.stockOutType } })

  const act = async (fn, okText) => {
    setBusy(true); setMsg(null)
    try { const r = await fn(); const t = r?.message || okText; setMsg({ ok: true, text: t }); await load(); onChanged(t) }
    catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  return (
    <Modal title={h ? `Phiếu Xuất ${h.stockOutNo} (#${h.stockOutID})` : 'Chi tiết Phiếu Xuất'} size="xl" onClose={onClose}>
      {confirmUi}
      <Flash msg={msg} onClose={() => setMsg(null)} />
      {!h ? <div className="muted">Đang tải...</div> : (
        <>
          <div className="dl">
            <div className="dl-item"><span className="k">Số phiếu / Trạng thái</span><span className="v"><span className="mono">{h.stockOutNo}</span> <StatusBadge value={h.status} text={h.statusText} /></span></div>
            <div className="dl-item"><span className="k">Loại / YC xuất</span><span className="v">{h.stockOutTypeText} · {h.stockOutOrderNo || `#${h.stockOutOrderID}`}</span></div>
            <div className="dl-item">
              <span className="k">RO / Biển số / KH</span>
              <span className="v">
                {h.roID ? (
                  <button type="button" className="link-chip" onClick={() => { onClose(); navigate(`/repair-orders?roId=${h.roID}`) }}>
                    {h.roNo || `RO #${h.roID}`} →
                  </button>
                ) : '—'} · {h.plateNo || '—'} · {h.cusName || '—'}
              </span>
            </div>
            <div className="dl-item"><span className="k">Đã trừ tồn / Tổng tiền</span><span className="v">{h.stockDeducted ? 'Đã trừ tồn' : 'Chưa trừ tồn'} · <b style={{ color: 'var(--primary)' }}>{fmtMoney(h.totalAmount)}</b></span></div>
          </div>

          <div className="row" style={{ gap: 8, marginBottom: 12, flexWrap: 'wrap' }}>
            {isSvc && st === '1' && <button className="btn sm" disabled={busy} onClick={() => act(() => api.stockOutExecService(buildBody()), 'Đã chuyển Đang thực hiện')}>▶ Thực hiện xuất kho</button>}
            {(st === '1' || st === '2') && <button className="btn success sm" disabled={busy} onClick={() => act(() => api.stockOutFinish(isSvc, buildBody()), 'Đã Hoàn thành Xuất kho (trừ tồn)!')}>✓ Hoàn tất Xuất kho</button>}
            {isSvc && (st === '2' || st === '3') && <button className="btn gray sm" disabled={busy} onClick={async () => await ask({ title: `Hoàn tác phiếu xuất ${h.stockOutNo}`, text: st === '3' ? 'Số lượng đã xuất sẽ cộng lại vào tồn kho và phiếu về trạng thái chờ.' : 'Phiếu trở về trạng thái chờ.', ok: 'Hoàn tác' }) && act(() => api.stockOutRevertService(buildBody()), 'Đã hoàn tác xuất kho')}>↺ Hoàn tác xuất kho</button>}
            {(st === '1' || st === '2') && <button className="btn danger sm" disabled={busy} onClick={async () => await ask({ title: `Hủy phiếu xuất ${h.stockOutNo}`, text: 'Phiếu đã hủy không mở lại được.', ok: 'Hủy phiếu' }) && act(() => api.stockOutReject(stockOutId, 'Hủy qua giao diện'), 'Đã hủy phiếu xuất')}>× Hủy phiếu</button>}
            {st === '3' && !isSvc && <span className="badge success">✓ Phiếu đã hoàn tất xuất kho</span>}
            {st === '5' && <span className="badge danger">× Phiếu đã hủy</span>}
          </div>

          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th>ĐVT</th><th className="right">SL xuất</th><th className="right">Đơn giá</th><th className="right">VAT%</th><th className="right">Thành tiền</th></tr></thead>
              <tbody>
                {(d.lst_Ser_Inv_StockOutDetail || []).map((x, i) => (
                  <tr key={i}><td className="mono">{x.partCode}</td><td>{x.vieName}</td><td>{x.unit}</td><td className="right"><b>{x.quantity}</b></td><td className="right">{fmtMoney(x.price)}</td><td className="right">{x.vat}%</td><td className="right mono">{fmtMoney(x.amount)}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </Modal>
  )
}

// =========================================================================
// 3. DANH MỤC & TỒN KHO PHỤ TÙNG
// =========================================================================
function PartsTab() {
  const sess = getSession()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ partCode: '', vieName: '', isActive: '1', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [modal, setModal] = useState(null) // null | { mode: 'create'|'edit', data }
  const media = useMediaBundles('ser-mst-part')

  const flash = (ok, text) => { const m = { ok, text }; setMsg(m); if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 4000) }
  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.partsSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex, filter.ft_PageSize])

  const partsExport = useMemo(() => ({
    title: 'Danh mục & Tồn kho Phụ tùng',
    fileNameBase: 'TonKhoPhuTung',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh mục & Tồn kho Phụ tùng',
      sheetName: 'TonKhoPhuTung',
      fileName: 'TonKhoPhuTung',
      columns: ['ID', 'Mã PT', 'Tên tiếng Việt', 'ĐVT', 'Giá bán', 'VAT %', 'Tồn kho', 'Định mức', 'Trạng thái'],
      rows: rows.map(p => [
        p.partID, p.partCode || '', p.vieName || '', p.unit || '',
        p.price ?? 0, p.vat ?? 0, p.quantity ?? p.qty ?? 0, p.minQuantity ?? 0,
        p.isActive === '1' ? 'Hoạt động' : 'Ngưng'
      ])
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Danh mục & Tồn kho Phụ tùng',
      sheetName: 'TonKhoPhuTung',
      fileName: 'TonKhoPhuTung',
      columns: ['ID', 'Mã PT', 'Tên tiếng Việt', 'ĐVT', 'Giá bán', 'VAT %', 'Tồn kho', 'Định mức', 'Trạng thái'],
      rows: rows.map(p => [
        p.partID, p.partCode || '', p.vieName || '', p.unit || '',
        p.price ?? 0, p.vat ?? 0, p.quantity ?? p.qty ?? 0, p.minQuantity ?? 0,
        p.isActive === '1' ? 'Hoạt động' : 'Ngưng'
      ])
    })
  }), [rows])
  useVinaPageExport(partsExport, [partsExport])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Danh mục Phụ tùng &amp; Tồn kho</h2>
          <div className="muted">Tra cứu mã phụ tùng, đơn giá bán, giá vốn, định mức tồn kho · Bấm dòng để xem &amp; cập nhật chi tiết</div>
        </div>
        <div className="row">
          <button className="btn sm" onClick={() => setModal({
            mode: 'create',
            data: {
              dealerCode: sess?.dealerCode || 'VNN054', partCode: '', vieName: '', engName: '', unit: 'Cái',
              price: '', cost: '', vat: 10, minQuantity: 0, quantity: 0, partTypeID: '', partGroupID: '', isActive: '1', location: '', model: ''
            }
          })}>+ Thêm Phụ tùng mới</button>
        </div>
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <Flash msg={media.error ? { ok: false, text: media.error } : null} onClose={media.clearError} />
      <div className="filter-bar">
        <div className="f-item"><label>Mã phụ tùng</label><input value={filter.partCode} onChange={e => setFilter({ ...filter, partCode: e.target.value })} /></div>
        <div className="f-item"><label>Tên phụ tùng</label><input value={filter.vieName} onChange={e => setFilter({ ...filter, vieName: e.target.value })} /></div>
        <button className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
      </div>
      <div className="table-wrap">
        <table>
          <thead><tr><th style={{ width: 58 }}>Ảnh</th><th>ID</th><th>Mã PT</th><th>Tên tiếng Việt</th><th>ĐVT</th><th className="right">Giá bán</th><th className="right">VAT%</th><th className="right">Tồn kho</th><th className="right">Định mức</th><th>TT</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <tr><td colSpan={11} className="center muted" style={{ padding: 18 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={11} className="center muted" style={{ padding: 18 }}>Chưa có phụ tùng nào.</td></tr>}
            {!loading && rows.map(p => {
              const thumbSrc = splitMediaUrls(getMediaBundle(partScope(p)).images).find(isImageUrl) || p.imageUrl
              return (
              <tr key={p.partID} className="clickable" data-no-row-detail="true" onDoubleClick={() => setModal({ mode: 'edit', data: { ...p, quantity: p.quantity ?? p.qty ?? 0 } })} title="Nhấp đúp để xem chi tiết">
                <td>
                  <MediaThumb src={thumbSrc} alt={p.vieName || p.partCode} data-zoomable="1" data-zoom-title={p.vieName || p.partCode} />
                </td>
                <td className="mono">{p.partID}</td><td className="mono"><b>{p.partCode}</b></td><td>{p.vieName}</td><td>{p.unit}</td>
                <td className="right">{fmtMoney(p.price)}</td><td className="right">{p.vat}%</td>
                <td className="right">{Number(p.quantity ?? 0) < Number(p.minQuantity ?? 0)
                  ? <span className={`badge ${Number(p.quantity) > 0 ? 'warning' : 'danger'}`} title="Dưới định mức tối thiểu">{p.quantity ?? 0} · thiếu</span>
                  : <b>{p.quantity ?? 0}</b>}</td><td className="right">{p.minQuantity ?? 0}</td>
                <td><StatusBadge value={p.isActive} /></td>
                <td><button className="btn ghost xs" onClick={e => { e.stopPropagation(); setModal({ mode: 'edit', data: { ...p, quantity: p.quantity ?? p.qty ?? 0 } }) }}>Chi tiết / Sửa</button></td>
              </tr>
            )})}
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

      {modal && <PartFormModal mode={modal.mode} initial={modal.data} onClose={() => setModal(null)} onSaved={(t, ok = true) => { setModal(null); flash(ok, t); load(filter) }} />}
    </div>
  )
}

function PartFormModal({ mode, initial, onClose, onSaved }) {
  const [f, setF] = useState(initial)
  const [meta, setMeta] = useState({ partGroups: [], partTypes: [] })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const [savedMedia] = useState(() => getMediaBundle(partScope(initial)))
  const [mediaBundle, setMediaBundle] = useState(savedMedia)

  // Phụ tùng đã lưu xong; ảnh hỏng thì nói rõ phần ảnh.
  const finish = async (part, text) => {
    try {
      if (mediaBundle !== savedMedia) await saveMediaBundle(partScope(part), mediaBundle)
      onSaved(text)
    } catch (ex) { onSaved(`Đã lưu phụ tùng ${part.partCode}, nhưng ảnh chưa gắn được: ${ex.message}`, false) }
  }

  useEffect(() => {
    api.partMeta().then(m => {
      if (!m) return
      setMeta(m)
      setF(prev => ({
        ...prev,
        partTypeID: prev.partTypeID || m.partTypes?.[0]?.partTypeID || 'PT01',
        partGroupID: prev.partGroupID || m.partGroups?.[0]?.partGroupID || 'PG01',
      }))
    }).catch(() => {})
  }, [])

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const payload = {
        partID: f.partID ? Number(f.partID) : undefined,
        dealerCode: f.dealerCode || 'VNN054',
        partCode: f.partCode.trim(),
        vieName: f.vieName.trim(),
        engName: f.engName || f.vieName.trim(),
        unit: f.unit || 'Cái',
        price: Number(f.price) || 0,
        cost: Number(f.cost) || 0,
        vat: vatOf(f.vat),
        minQuantity: Number(f.minQuantity) || 0,
        quantity: mode === 'edit' && Number(f.quantity) === Number(initial.quantity) ? undefined : Number(f.quantity) || 0,
        location: f.location || f.locationCode || '',
        model: f.model || '',
        note: f.note || '',
        partTypeID: f.partTypeID || 'PT01',
        partGroupID: f.partGroupID || 'PG01',
        isActive: f.isActive || '1'
      }
      if (mode === 'edit') {
        await api.partUpdate(payload)
        await finish(payload, `Đã cập nhật phụ tùng ${f.partCode} thành công!`)
      } else {
        await api.partCreate(payload)
        await finish(payload, `Đã thêm phụ tùng ${f.partCode} thành công!`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title={mode === 'edit' ? `Chi tiết & Cập nhật Phụ tùng ${f.partCode}` : 'Thêm mới Phụ tùng'} size="wide" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Đóng</button><button type="submit" form="part-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Phụ tùng'}</button></>}>
      <form id="part-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>Mã phụ tùng *</label><input required readOnly={mode === 'edit'} value={f.partCode || ''} onChange={e => setF({ ...f, partCode: e.target.value })} placeholder="PT-LOCDAU-01" /></div>
          <div><label>Tên phụ tùng (VN) *</label><input required value={f.vieName || ''} onChange={e => setF({ ...f, vieName: e.target.value })} placeholder="Lọc dầu động cơ" /></div>
          <div><label>Tên tiếng Anh</label><input value={f.engName || ''} onChange={e => setF({ ...f, engName: e.target.value })} /></div>
          <div><label>Đơn vị tính</label><input value={f.unit || ''} onChange={e => setF({ ...f, unit: e.target.value })} /></div>
          <div><label>Đơn giá bán</label><input type="number" value={f.price ?? 0} onChange={e => setF({ ...f, price: e.target.value })} /></div>
          <div><label>Giá vốn</label><input type="number" value={f.cost ?? 0} onChange={e => setF({ ...f, cost: e.target.value })} /></div>
          <div><label>VAT (%)</label><input type="number" value={f.vat ?? 10} onChange={e => setF({ ...f, vat: e.target.value })} /></div>
          <div><label>Tồn kho hiện tại</label><input type="number" value={f.quantity ?? 0} onChange={e => setF({ ...f, quantity: e.target.value })} /></div>
          <div><label>Định mức tối thiểu</label><input type="number" value={f.minQuantity ?? 0} onChange={e => setF({ ...f, minQuantity: e.target.value })} /></div>
          <div><label>Vị trí kệ kho</label><input value={f.location || f.locationCode || ''} onChange={e => setF({ ...f, location: e.target.value })} /></div>
          <div><label>Model áp dụng</label><input value={f.model || ''} onChange={e => setF({ ...f, model: e.target.value })} /></div>
          <div>
            <label>Loại phụ tùng</label>
            <select value={f.partTypeID || 'PT01'} onChange={e => setF({ ...f, partTypeID: e.target.value })}>
              {(meta.partTypes || []).map(t => <option key={t.partTypeID} value={t.partTypeID}>{t.partTypeID} — {t.typeName}</option>)}
              {(!meta.partTypes || meta.partTypes.length === 0) && <option value="PT01">PT01 — Phụ tùng bảo dưỡng</option>}
              {meta.partTypes && meta.partTypes.length > 0 && (f.partTypeID || 'PT01') && !meta.partTypes.some(t => t.partTypeID === (f.partTypeID || 'PT01')) && (
                <option value={f.partTypeID || 'PT01'}>{f.partTypeID || 'PT01'}</option>
              )}
            </select>
          </div>
          <div>
            <label>Nhóm phụ tùng</label>
            <select value={f.partGroupID || 'PG01'} onChange={e => setF({ ...f, partGroupID: e.target.value })}>
              {(meta.partGroups || []).map(g => <option key={g.partGroupID} value={g.partGroupID}>{g.partGroupID} — {g.groupName}</option>)}
              {(!meta.partGroups || meta.partGroups.length === 0) && <option value="PG01">PG01 — Phụ tùng chính hãng</option>}
              {meta.partGroups && meta.partGroups.length > 0 && (f.partGroupID || 'PG01') && !meta.partGroups.some(g => g.partGroupID === (f.partGroupID || 'PG01')) && (
                <option value={f.partGroupID || 'PG01'}>{f.partGroupID || 'PG01'}</option>
              )}
            </select>
          </div>
          <div>
            <label>Trạng thái</label>
            <select value={f.isActive || '1'} onChange={e => setF({ ...f, isActive: e.target.value })}>
              <option value="1">Đang sử dụng</option>
              <option value="0">Ngưng sử dụng</option>
            </select>
          </div>
        </div>
        <MediaFields title="Ảnh, video và catalog PDF" name={f.vieName || f.partCode} bundle={mediaBundle} onChange={setMediaBundle} />
      </form>
    </Modal>
  )
}
