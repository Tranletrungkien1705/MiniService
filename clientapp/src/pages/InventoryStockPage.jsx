/**
 * InventoryStockPage.jsx — Quản lý Nhập kho, Xuất kho & Tồn kho Phụ tùng (Ser_Inv_StockIn / StockOut / Part).
 */
import React, { useEffect, useState } from 'react'
import { api, downloadCsv, fmtDate, fmtMoney, getSession } from '../api'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'

export default function InventoryStockPage() {
  const [tab, setTab] = useState('stockin') // 'stockin' | 'stockout' | 'parts'
  return (
    <div>
      <div className="tabs">
        <button className={`tab-btn ${tab === 'stockin' ? 'active' : ''}`} onClick={() => setTab('stockin')}>1. Nhập kho phụ tùng (Ser_Inv_StockIn)</button>
        <button className={`tab-btn ${tab === 'stockout' ? 'active' : ''}`} onClick={() => setTab('stockout')}>2. Xuất kho phụ tùng (Ser_Inv_StockOut)</button>
        <button className={`tab-btn ${tab === 'parts' ? 'active' : ''}`} onClick={() => setTab('parts')}>3. Tồn kho &amp; Danh mục Phụ tùng (Ser_MST_Part)</button>
      </div>
      {tab === 'stockin' && <StockInTab />}
      {tab === 'stockout' && <StockOutTab />}
      {tab === 'parts' && <PartsTab />}
    </div>
  )
}

// =========================================================================
// 1. NHẬP KHO PHỤ TÙNG (Ser_Inv_StockIn)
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

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.stockInSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Phiếu Nhập kho Phụ tùng (Ser_Inv_StockIn)</h2>
          <div className="muted">Popup chọn Nhà cung cấp &amp; nhiều Phụ tùng · Tính VAT tự động · Duyệt Executing → Finished (cộng tồn kho)</div>
        </div>
        <div className="row">
          <button className="btn ghost sm" onClick={() => downloadCsv('/ser-inv-stockin/export-dl', filter)}>Xuất CSV</button>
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
              <tr key={r.stockInID} className="clickable" onClick={() => setDetailId(r.stockInID)}>
                <td className="mono">{r.stockInID}</td>
                <td className="mono"><b>{r.stockInNo}</b></td>
                <td>{r.supplierID} {r.supplierName ? `· ${r.supplierName}` : ''}</td>
                <td className="mono">{fmtDate(r.stockInDate)}</td>
                <td className="right mono"><b>{fmtMoney(r.totalAfterTax)}</b></td>
                <td><StatusBadge value={r.status} text={`${r.status} · ${r.statusText}`} /></td>
                <td><button className="btn ghost xs" onClick={e => { e.stopPropagation(); setDetailId(r.stockInID) }}>Chi tiết / Duyệt</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager page={filter.ft_PageIndex + 1} pageSize={filter.ft_PageSize} total={total} onPage={p => setFilter({ ...filter, ft_PageIndex: p - 1 })} />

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
  const [hdr, setHdr] = useState({ stockInNo: '', supplierID: '', dealerCode: defaultDealer, billNo: '', truckNo: '', staffID: 'NVK01', description: '' })
  const [lines, setLines] = useState([])
  const [picker, setPicker] = useState(null) // null | { multi, rowIdx }
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    api.stockInMaxNo(defaultDealer).then(r => r?.data && setHdr(h => ({ ...h, stockInNo: r.data }))).catch(() => {})
  }, [])

  const totalBefore = lines.reduce((s, l) => s + (Number(l.quantity) || 0) * (Number(l.price) || 0), 0)
  const totalAfter = lines.reduce((s, l) => s + (Number(l.quantity) || 0) * (Number(l.price) || 0) * (1 + (Number(l.vat) || 0) / 100), 0)

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!hdr.supplierID?.trim()) return setErr('Vui lòng chọn Nhà cung cấp (Popup).')
    if (lines.length === 0) return setErr('Vui lòng chọn ít nhất 1 phụ tùng nhập kho.')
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
          StaffID: hdr.staffID || 'NVK01',
          Description: hdr.description.trim(),
        },
        Lst_Ser_Inv_StockInDetail: lines.map(l => ({
          PartID: l.partID ? Number(l.partID) : 0,
          PartCode: l.partCode,
          Quantity: Number(l.quantity) || 1,
          Price: Number(l.price) || 0,
          VAT: Number(l.vat) || 10,
          PlanLocationCode: l.planLocationCode || 'K1-A01',
          ActualLocationID: l.actualLocationID || 'LOC01',
        }))
      }
      const res = await api.stockInCreate(payload)
      onSaved(res?.data?.stockInID, res?.message || `Đã tạo phiếu nhập ${hdr.stockInNo}`)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Tạo Phiếu Nhập kho Phụ tùng đa dòng (Ser_Inv_StockIn)" size="xl" onClose={onClose}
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
          <PickerField label="Nhà cung cấp (SupplierID)" type="supplier" required value={hdr.supplierID} onChange={v => setHdr({ ...hdr, supplierID: v })} />
          <div><label>Số hóa đơn NCC</label><input value={hdr.billNo} onChange={e => setHdr({ ...hdr, billNo: e.target.value })} placeholder="HD00123" /></div>
          <div><label>Biển số xe chở</label><input value={hdr.truckNo} onChange={e => setHdr({ ...hdr, truckNo: e.target.value })} /></div>
          <div><label>Nhân viên kho</label><input value={hdr.staffID} onChange={e => setHdr({ ...hdr, staffID: e.target.value })} /></div>
          <div><label>Ghi chú</label><input value={hdr.description} onChange={e => setHdr({ ...hdr, description: e.target.value })} /></div>
        </div>

        <div className="section-h">
          <span>Danh sách Phụ tùng nhập kho ({lines.length} dòng)</span>
          <button type="button" className="btn ghost sm" onClick={() => setPicker({ multi: true })}>+ Chọn nhiều Phụ tùng (Popup)</button>
        </div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th style={{ width: 85 }}>SL</th><th style={{ width: 120 }}>Đơn giá</th><th style={{ width: 70 }}>VAT%</th><th>Vị trí DK</th><th>Vị trí TT</th><th className="right">Sau VAT</th><th style={{ width: 38 }}></th></tr></thead>
            <tbody>
              {lines.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 16 }}>Bấm "+ Chọn nhiều Phụ tùng (Popup)" để thêm phụ tùng nhập kho.</td></tr>}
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
          setLines(prev => [...prev, ...items.map(r => ({
            partID: getPropCI(r, 'partID'), partCode: getPropCI(r, 'partCode'), vieName: getPropCI(r, 'vieName'),
            quantity: 5, price: Number(getPropCI(r, 'price') || 100000), vat: Number(getPropCI(r, 'vat') || 10),
            planLocationCode: 'K1-A01', actualLocationID: 'LOC01'
          }))])
        }} />
      )}
    </Modal>
  )
}

function StockInDetailModal({ stockInId, onClose, onChanged }) {
  const [d, setD] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const load = async () => { try { setD(await api.stockInGet(stockInId)) } catch (e) { setMsg({ ok: false, text: e.message }) } }
  useEffect(() => { load() }, [stockInId])

  const act = async (fn, okText) => {
    setBusy(true); setMsg(null)
    try { const r = await fn(); const t = r?.message || okText; setMsg({ ok: true, text: t }); await load(); onChanged(t) }
    catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const h = d?.ser_Inv_StockIn
  return (
    <Modal title={h ? `Phiếu Nhập ${h.stockInNo} (#${h.stockInID})` : 'Chi tiết Phiếu Nhập'} size="xl" onClose={onClose}>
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
            <button className="btn sm" disabled={busy} onClick={() => act(() => api.stockInExecuting(stockInId), 'Đã chuyển Đang thực hiện')}>▶ Thực hiện (Executing)</button>
            <button className="btn success sm" disabled={busy} onClick={() => act(() => api.stockInFinished(stockInId), 'Đã Hoàn thành Nhập kho (Finished)!')}>✓ Hoàn tất Nhập kho (Finished)</button>
            <button className="btn gray sm" disabled={busy} onClick={() => act(() => api.stockInPending(stockInId), 'Đã chuyển Chờ xử lý')}>↺ Chờ xử lý (Pending)</button>
            <button className="btn warning sm" disabled={busy} onClick={() => act(() => api.stockInReject(stockInId, 'Hủy qua UI'), 'Đã hủy phiếu nhập')}>× Hủy phiếu (Reject)</button>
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
// 2. XUẤT KHO PHỤ TÙNG (Ser_Inv_StockOut)
// =========================================================================
function StockOutTab() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ stockOutNo: '', stockOutOrderNo: '', stockOutType: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [detailId, setDetailId] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.stockOutSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Phiếu Xuất kho Phụ tùng (Ser_Inv_StockOut)</h2>
          <div className="muted">Popup chọn Lệnh xuất kho (từ RO) hoặc Báo giá · Xuất đa dòng · Hoàn tất (Finish) trừ tồn kho thực tế</div>
        </div>
        <div className="row">
          <button className="btn ghost sm" onClick={() => downloadCsv('/ser-inv-stockout/export-dl', filter)}>Xuất CSV</button>
          <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Phiếu Xuất kho</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item"><label>Số phiếu xuất</label><input value={filter.stockOutNo} onChange={e => setFilter({ ...filter, stockOutNo: e.target.value })} /></div>
        <div className="f-item"><label>Số lệnh XK / RO</label><input value={filter.stockOutOrderNo} onChange={e => setFilter({ ...filter, stockOutOrderNo: e.target.value })} /></div>
        <div className="f-item">
          <label>Loại xuất</label>
          <select value={filter.stockOutType} onChange={e => setFilter({ ...filter, stockOutType: e.target.value })}>
            <option value="">Tất cả</option><option value="1">1 - Xuất dịch vụ (RO)</option><option value="2">2 - Xuất bán lẻ (Quote)</option><option value="3">3 - Xuất khác</option>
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
              <tr key={r.stockOutID} className="clickable" onClick={() => setDetailId(r.stockOutID)}>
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
      <Pager page={filter.ft_PageIndex + 1} pageSize={filter.ft_PageSize} total={total} onPage={p => setFilter({ ...filter, ft_PageIndex: p - 1 })} />

      {showCreate && (
        <StockOutCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(id, text) => { setShowCreate(false); flash(true, text); load(filter); if (id) setDetailId(id) }}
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

function StockOutCreateModal({ onClose, onSaved }) {
  const [stockOutNo, setStockOutNo] = useState('')
  const [sourceKind, setSourceKind] = useState('service-order')
  const [sourceId, setSourceId] = useState('')
  const [loadedSrc, setLoadedSrc] = useState(null)
  const [lines, setLines] = useState([])
  const [desc, setDesc] = useState('')
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => { api.stockOutMaxNo().then(r => r?.data && setStockOutNo(r.data)).catch(() => {}) }, [])

  const loadFromSource = async (id = sourceId, kind = sourceKind) => {
    if (!id) return setErr('Vui lòng chọn hoặc nhập ID Lệnh xuất kho.')
    setErr('')
    try {
      const d = await api.stockOutForCreate(kind, id)
      setLoadedSrc(d)
      if (d.suggestedStockOutNo) setStockOutNo(d.suggestedStockOutNo)
      setLines((d.details || []).map(x => ({
        partID: x.partID, partCode: x.partCode, vieName: x.vieName,
        orderQuantity: x.orderQuantity, inStockQuantity: x.inStockQuantity,
        quantity: x.quantity, price: x.price, vat: x.vat ?? 10,
        planLocationID: x.planLocationID || 'KHO-CHINH', actualLocationID: x.planLocationID || 'KHO-CHINH'
      })))
    } catch (e) { setErr(e.message) }
  }

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!loadedSrc) return setErr('Vui lòng chọn Lệnh xuất kho và nạp danh sách phụ tùng trước.')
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
        Lst_Ser_Inv_StockOutDetail: lines.map(l => ({
          PartID: Number(l.partID), Quantity: Number(l.quantity), Price: Number(l.price), VAT: Number(l.vat),
          PlanLocationID: l.planLocationID, ActualLocationID: l.actualLocationID
        }))
      }
      const res = await api.stockOutCreate(payload)
      onSaved(res?.data?.ser_Inv_StockOut?.stockOutID, res?.message || 'Đã tạo phiếu xuất kho!')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Tạo Phiếu Xuất kho Phụ tùng (Ser_Inv_StockOut)" size="xl" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="so-form" className="btn" disabled={saving || !loadedSrc}>{saving ? 'Đang lưu...' : 'Lưu Phiếu Xuất kho'}</button></>}>
      <form id="so-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div>
            <label>Nguồn xuất kho</label>
            <select value={sourceKind} onChange={e => setSourceKind(e.target.value)}>
              <option value="service-order">Lệnh xuất kho Dịch vụ (RO)</option>
              <option value="order">Lệnh xuất kho Thường</option>
              <option value="quote">Báo giá bán lẻ (Quote)</option>
            </select>
          </div>
          <PickerField label="Lệnh xuất kho (ID)" type="stockOutOrder" value={sourceId}
            onChange={v => setSourceId(v)}
            onPickRow={row => {
              const id = String(getPropCI(row, 'stockOutOrderID') ?? '')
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
            <thead><tr><th>Mã PT</th><th>Tên phụ tùng</th><th className="right">SL YC</th><th className="right">Tồn</th><th style={{ width: 85 }}>SL xuất</th><th style={{ width: 115 }}>Đơn giá</th><th style={{ width: 65 }}>VAT%</th><th>Vị trí</th></tr></thead>
            <tbody>
              {lines.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 16 }}>Chọn Lệnh xuất kho (Popup) và bấm "Nạp phụ tùng từ nguồn".</td></tr>}
              {lines.map((l, i) => (
                <tr key={i}>
                  <td className="mono">{l.partCode}</td><td>{l.vieName}</td>
                  <td className="right">{l.orderQuantity}</td><td className="right">{l.inStockQuantity}</td>
                  <td><input type="number" step="0.01" style={{ width: 75 }} value={l.quantity} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, quantity: e.target.value } : x))} /></td>
                  <td><input type="number" style={{ width: 105 }} value={l.price} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} /></td>
                  <td><input type="number" style={{ width: 55 }} value={l.vat} onChange={e => setLines(p => p.map((x, j) => j === i ? { ...x, vat: e.target.value } : x))} /></td>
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
  const [d, setD] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const load = async () => { try { setD(await api.stockOutGet(stockOutId)) } catch (e) { setMsg({ ok: false, text: e.message }) } }
  useEffect(() => { load() }, [stockOutId])

  const h = d?.ser_Inv_StockOut
  const isSvc = h?.stockOutType === '1'
  const buildBody = () => ({ Ser_Inv_StockOut: { StockOutID: h.stockOutID, StockOutNo: h.stockOutNo, StockOutType: h.stockOutType } })

  const act = async (fn, okText) => {
    setBusy(true); setMsg(null)
    try { const r = await fn(); const t = r?.message || okText; setMsg({ ok: true, text: t }); await load(); onChanged(t) }
    catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  return (
    <Modal title={h ? `Phiếu Xuất ${h.stockOutNo} (#${h.stockOutID})` : 'Chi tiết Phiếu Xuất'} size="xl" onClose={onClose}>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      {!h ? <div className="muted">Đang tải...</div> : (
        <>
          <div className="dl">
            <div className="dl-item"><span className="k">Số phiếu / Trạng thái</span><span className="v"><span className="mono">{h.stockOutNo}</span> <StatusBadge value={h.status} text={h.statusText} /></span></div>
            <div className="dl-item"><span className="k">Loại / YC xuất</span><span className="v">{h.stockOutTypeText} · {h.stockOutOrderNo}</span></div>
            <div className="dl-item"><span className="k">RO / Biển số / KH</span><span className="v">{h.roNo || '—'} · {h.plateNo || '—'} · {h.cusName || '—'}</span></div>
            <div className="dl-item"><span className="k">Đã trừ tồn / Tổng tiền</span><span className="v">{h.stockDeducted ? 'Đã trừ tồn' : 'Chưa'} · <b style={{ color: 'var(--primary)' }}>{fmtMoney(h.totalAmount)}</b></span></div>
          </div>

          <div className="row" style={{ gap: 8, marginBottom: 12, flexWrap: 'wrap' }}>
            {isSvc && <button className="btn sm" disabled={busy} onClick={() => act(() => api.stockOutExecService(buildBody()), 'Đã chuyển Đang thực hiện')}>▶ Thực hiện (Executing)</button>}
            <button className="btn success sm" disabled={busy} onClick={() => act(() => api.stockOutFinish(isSvc, buildBody()), 'Đã Hoàn thành Xuất kho (trừ tồn)!')}>✓ Hoàn tất Xuất kho (Finish)</button>
            {isSvc && <button className="btn gray sm" disabled={busy} onClick={() => act(() => api.stockOutRevertService(buildBody()), 'Đã hoàn tác xuất kho')}>↺ Hoàn tác (Revert)</button>}
            <button className="btn warning sm" disabled={busy} onClick={() => act(() => api.stockOutReject(stockOutId, 'Hủy qua UI'), 'Đã hủy phiếu xuất')}>× Hủy phiếu (Reject)</button>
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
// 3. DANH MỤC & TỒN KHO PHỤ TÙNG (Ser_MST_Part)
// =========================================================================
function PartsTab() {
  const sess = getSession()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ partCode: '', vieName: '', isActive: '1', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [modal, setModal] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }
  const load = async (f = filter) => {
    setLoading(true)
    try { const r = await api.partsSearch(f); setRows(r.items); setTotal(r.total) }
    catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.ft_PageIndex])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Danh mục Phụ tùng &amp; Tồn kho (Ser_MST_Part)</h2>
          <div className="muted">Tra cứu mã phụ tùng, đơn giá bán, giá vốn, định mức tồn kho &amp; thêm mới phụ tùng</div>
        </div>
        <button className="btn sm" onClick={() => setModal({
          dealerCode: sess?.dealerCode || 'VNN054', partCode: '', vieName: '', engName: '', unit: 'Cái',
          price: 250000, cost: 180000, vat: 10, minQuantity: 5, quantity: 20, partTypeID: 'PT01', partGroupID: 'PG01', isActive: '1'
        })}>+ Thêm Phụ tùng mới</button>
      </div>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <div className="filter-bar">
        <div className="f-item"><label>Mã phụ tùng</label><input value={filter.partCode} onChange={e => setFilter({ ...filter, partCode: e.target.value })} /></div>
        <div className="f-item"><label>Tên phụ tùng</label><input value={filter.vieName} onChange={e => setFilter({ ...filter, vieName: e.target.value })} /></div>
        <button className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
      </div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>ID</th><th>Mã PT</th><th>Tên tiếng Việt</th><th>ĐVT</th><th className="right">Giá bán</th><th className="right">VAT%</th><th className="right">Tồn kho</th><th className="right">Định mức</th><th>TT</th></tr></thead>
          <tbody>
            {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 18 }}>Đang tải...</td></tr>}
            {!loading && rows.map(p => (
              <tr key={p.partID}>
                <td className="mono">{p.partID}</td><td className="mono"><b>{p.partCode}</b></td><td>{p.vieName}</td><td>{p.unit}</td>
                <td className="right">{fmtMoney(p.price)}</td><td className="right">{p.vat}%</td>
                <td className="right"><b>{p.quantity ?? p.qty ?? 0}</b></td><td className="right">{p.minQuantity ?? 0}</td>
                <td><StatusBadge value={p.isActive} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager page={filter.ft_PageIndex + 1} pageSize={filter.ft_PageSize} total={total} onPage={p => setFilter({ ...filter, ft_PageIndex: p - 1 })} />

      {modal && <PartCreateModal initial={modal} onClose={() => setModal(null)} onSaved={(t) => { setModal(null); flash(true, t); load(filter) }} />}
    </div>
  )
}

function PartCreateModal({ initial, onClose, onSaved }) {
  const [f, setF] = useState(initial)
  const [meta, setMeta] = useState({ partGroups: [], partTypes: [] })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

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
      await api.partCreate({
        dealerCode: f.dealerCode, partCode: f.partCode.trim(), vieName: f.vieName.trim(), engName: f.engName || f.vieName.trim(),
        unit: f.unit || 'Cái', price: Number(f.price) || 0, cost: Number(f.cost) || 0, vat: Number(f.vat) || 10,
        minQuantity: Number(f.minQuantity) || 0, quantity: Number(f.quantity) || 0,
        partTypeID: f.partTypeID || 'PT01', partGroupID: f.partGroupID || 'PG01', isActive: '1'
      })
      onSaved(`Đã thêm phụ tùng ${f.partCode} thành công!`)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Thêm mới Phụ tùng (Ser_MST_Part)" size="wide" onClose={onClose}
      footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="part-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Phụ tùng'}</button></>}>
      <form id="part-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>Mã phụ tùng *</label><input required value={f.partCode} onChange={e => setF({ ...f, partCode: e.target.value })} placeholder="PT-LOCDAU-01" /></div>
          <div><label>Tên phụ tùng (VN) *</label><input required value={f.vieName} onChange={e => setF({ ...f, vieName: e.target.value })} placeholder="Lọc dầu động cơ" /></div>
          <div><label>Đơn vị tính</label><input value={f.unit} onChange={e => setF({ ...f, unit: e.target.value })} /></div>
          <div><label>Đơn giá bán</label><input type="number" value={f.price} onChange={e => setF({ ...f, price: e.target.value })} /></div>
          <div><label>Giá vốn</label><input type="number" value={f.cost} onChange={e => setF({ ...f, cost: e.target.value })} /></div>
          <div><label>VAT (%)</label><input type="number" value={f.vat} onChange={e => setF({ ...f, vat: e.target.value })} /></div>
          <div><label>Tồn kho ban đầu</label><input type="number" value={f.quantity} onChange={e => setF({ ...f, quantity: e.target.value })} /></div>
          <div><label>Định mức tối thiểu</label><input type="number" value={f.minQuantity} onChange={e => setF({ ...f, minQuantity: e.target.value })} /></div>
          <div>
            <label>Loại phụ tùng (PartTypeID)</label>
            <select value={f.partTypeID} onChange={e => setF({ ...f, partTypeID: e.target.value })}>
              {(meta.partTypes || []).map(t => <option key={t.partTypeID} value={t.partTypeID}>{t.partTypeID} — {t.typeName}</option>)}
              {(!meta.partTypes || meta.partTypes.length === 0) && <option value="PT01">PT01 — Phụ tùng bảo dưỡng</option>}
            </select>
          </div>
          <div>
            <label>Nhóm phụ tùng (PartGroupID)</label>
            <select value={f.partGroupID} onChange={e => setF({ ...f, partGroupID: e.target.value })}>
              {(meta.partGroups || []).map(g => <option key={g.partGroupID} value={g.partGroupID}>{g.partGroupID} — {g.groupName}</option>)}
              {(!meta.partGroups || meta.partGroups.length === 0) && <option value="PG01">PG01 — Phụ tùng chính hãng</option>}
            </select>
          </div>
        </div>
      </form>
    </Modal>
  )
}
