/**
 * UiKit.jsx — Bộ điều khiển giao diện lõi: Flash thông báo, StatusBadge, Modal, Pager và PopupPickerModal.
 */
import React, { useEffect, useId, useRef, useState } from 'react'
import { lookups } from '../api'

export function Flash({ msg, onClose }) {
  if (!msg) return null
  return (
    <div className={`flash ${msg.ok ? 'ok' : 'err'}`} role="alert">
      <span>{msg.text}</span>
      {onClose && <button type="button" className="btn xs gray" onClick={onClose}>×</button>}
    </div>
  )
}

export function StatusBadge({ value, text }) {
  const v = String(value ?? '').toUpperCase()
  const map = {
    '0': ['warning', 'Chờ xử lý'],
    '1': ['info', 'Mới tạo / Đang hoạt động'],
    '2': ['primary', 'Đang thực hiện'],
    '3': ['success', 'Hoàn thành'],
    '4': ['warning', 'Điều chỉnh'],
    '5': ['danger', 'Đã hủy'],
    ING: ['info', 'Chờ tiếp nhận (ING)'],
    WAIT: ['info', 'Đợi (WAIT)'],
    PNDG: ['warning', 'Chờ PT (PNDG)'],
    RPR: ['primary', 'Đang sửa (RPR)'],
    RPRD: ['info', 'Sửa xong (RPRD)'],
    CEND: ['info', 'Kiểm tra cuối (CEND)'],
    PAID: ['success', 'Đã thanh toán (PAID)'],
    FNS: ['success', 'Hoàn tất (FNS)'],
    RJCT: ['danger', 'Từ chối / Hủy (RJCT)'],
    CONF: ['primary', 'Đã xác nhận (CONF)'],
    PEND: ['warning', 'Chờ duyệt (PEND)'],
    SENT: ['info', 'Đã gửi NPP (SENT)'],
    ACCE: ['success', 'Đã chấp nhận (ACCE)'],
    REVERT: ['warning', 'Hoàn lại (REVERT)'],
    REJ: ['danger', 'Đã từ chối (REJ)'],
    CANC: ['danger', 'Đã hủy (CANC)'],
    P: ['warning', 'Chờ duyệt (P)'],
    A: ['success', 'Đã duyệt (A)'],
    F: ['primary', 'Hoàn tất (F)'],
    C: ['dark', 'Đã hủy (C)'],
  }
  const [css, fallback] = map[v] || ['secondary', text || value || '—']
  return <span className={`badge ${css}`}>{text || fallback}</span>
}

// Hộp mở sau cùng nhận phím; hộp nằm dưới đứng yên.
const openModals = []

export function Modal({ title, onClose, size = '', top = false, footer, children }) {
  const downOnBackdrop = useRef(false)
  const box = useRef(null)
  const titleId = useId()
  // Đang nhập dở trong form thì hỏi lại trước khi Esc, bấm nền hay bấm Đóng làm mất dữ liệu.
  const dirty = useRef(false)
  const [askClose, setAskClose] = useState(false)
  const tryClose = () => { if (askClose) setAskClose(false); else if (dirty.current) setAskClose(true); else onClose?.() }
  const close = useRef(tryClose)
  close.current = tryClose
  const onInput = (e) => {
    const form = e.target.closest('form')
    if (form && e.currentTarget.contains(form) && e.target.closest('.modal') === e.currentTarget) dirty.current = true
  }
  useEffect(() => {
    const el = box.current
    const before = document.activeElement
    openModals.push(el)
    if (!el.contains(before)) el.focus()
    const onKey = (e) => {
      if (openModals[openModals.length - 1] !== el) return
      if (e.key === 'Escape') { close.current?.(); return }
      if (e.key !== 'Tab') return
      const items = [...el.querySelectorAll('a[href], button, input, select, textarea, [tabindex]:not([tabindex="-1"])')].filter(x => !x.disabled && x.offsetParent)
      if (!items.length) return
      const first = items[0], last = items[items.length - 1], cur = document.activeElement
      if (e.shiftKey && (cur === first || !el.contains(cur) || cur === el)) { e.preventDefault(); last.focus() }
      else if (!e.shiftKey && (cur === last || !el.contains(cur))) { e.preventDefault(); first.focus() }
    }
    window.addEventListener('keydown', onKey)
    return () => {
      window.removeEventListener('keydown', onKey)
      openModals.splice(openModals.indexOf(el), 1)
      if (before?.isConnected) before.focus?.()
    }
  }, [])

  return (
    <div
      className={`modal-bg ${top ? 'top' : ''}`}
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => { if (downOnBackdrop.current && e.target === e.currentTarget) tryClose(); downOnBackdrop.current = false }}
    >
      <div ref={box} tabIndex={-1} className={`modal ${size}`} role="dialog" aria-modal="true" aria-labelledby={titleId} onInput={onInput} onClick={e => e.stopPropagation()}>
        <div className="modal-head">
          <h2 id={titleId}>{title}</h2>
          <button type="button" className="btn gray sm" onClick={tryClose} aria-label="Đóng hộp thoại">Đóng</button>
        </div>
        {askClose && (
          <div className="flash err" role="alert" style={{ margin: '12px 20px 0' }}>
            <span>Nội dung đang nhập chưa lưu. Đóng hộp này sẽ mất nội dung đó.</span>
            <span className="row">
              <button type="button" className="btn gray sm" autoFocus onClick={() => setAskClose(false)}>Nhập tiếp</button>
              <button type="button" className="btn danger sm" onClick={onClose}>Bỏ, đóng</button>
            </span>
          </div>
        )}
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  )
}

/** Hỏi lại trước thao tác khó lùi: const [ask, confirmUi] = useConfirm(); if (!await ask({ title, text, ok })) return */
export function useConfirm() {
  const [q, setQ] = useState(null)
  const ask = (opts) => new Promise(resolve => setQ({ ...opts, resolve }))
  const done = (v) => { q.resolve(v); setQ(null) }
  const ui = q && (
    <Modal title={q.title} top onClose={() => done(false)}
      footer={
        <>
          <button type="button" className="btn gray" autoFocus onClick={() => done(false)}>Không, quay lại</button>
          <button type="button" className={`btn ${q.safe ? '' : 'danger'}`} onClick={() => done(true)}>{q.ok}</button>
        </>
      }>
      <p style={{ margin: 0 }}>{q.text}</p>
    </Modal>
  )
  return [ask, ui]
}

export function Pager({ page, pageSize = 15, total, onPage, onPageSize }) {
  const size = Number(pageSize) || 15
  const pages = Math.max(1, Math.ceil((total || 0) / size))
  return (
    <div className="pager">
      <span>Tổng <b>{total}</b> bản ghi · Trang <b>{page}/{pages}</b></span>
      <div className="row" style={{ alignItems: 'center', gap: 6 }}>
        {onPageSize && (
          <select
            aria-label="Số dòng mỗi trang"
            value={size}
            onChange={e => onPageSize(Number(e.target.value))}
            style={{ width: 'auto', padding: '4px 8px', fontSize: 12 }}
          >
            <option value={15}>15 dòng/trang</option>
            <option value={25}>25 dòng/trang</option>
            <option value={50}>50 dòng/trang</option>
          </select>
        )}
        <button type="button" className="btn sm gray" disabled={page <= 1} onClick={() => onPage(page - 1)}>← Trước</button>
        <button type="button" className="btn sm gray" disabled={page >= pages} onClick={() => onPage(page + 1)}>Sau →</button>
      </div>
    </div>
  )
}

export function getPropCI(obj, key) {
  if (!obj || !key) return undefined
  if (obj[key] !== undefined) return obj[key]
  const low = key.toLowerCase()
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === low) return obj[k]
  }
  return undefined
}

export const PICKER_CONFIGS = {
  dealer: {
    title: 'Chọn Đại lý',
    fetch: lookups.dealers,
    keyField: 'dealerCode',
    labelField: 'dealerName',
    cols: [
      { k: 'dealerCode', l: 'Mã ĐL' },
      { k: 'dealerName', l: 'Tên đại lý' },
      { k: 'provinceCode', l: 'Tỉnh' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  customer: {
    title: 'Chọn Khách hàng',
    fetch: lookups.customers,
    keyField: 'cusID',
    labelField: 'cusName',
    cols: [
      { k: 'cusID', l: 'Mã KH' },
      { k: 'cusName', l: 'Tên khách hàng' },
      { k: 'mobile', l: 'SĐT' },
      { k: 'address', l: 'Địa chỉ' },
      { k: 'dealerCode', l: 'Đại lý' },
    ]
  },
  customerCar: {
    title: 'Chọn Khách hàng & Xe',
    fetch: lookups.customerCars,
    keyField: 'carID',
    labelField: 'plateNo',
    cols: [
      { k: 'carID', l: 'Mã xe' },
      { k: 'plateNo', l: 'Biển số' },
      { k: 'frameNo', l: 'VIN' },
      { k: 'modelName', l: 'Model' },
      { k: 'cusName', l: 'Khách hàng' },
      { k: 'mobile', l: 'SĐT' },
      { k: 'dealerCode', l: 'ĐL' },
    ]
  },
  part: {
    title: 'Chọn Phụ tùng',
    fetch: lookups.parts,
    keyField: 'partCode',
    labelField: 'vieName',
    cols: [
      { k: 'partID', l: 'ID' },
      { k: 'partCode', l: 'Mã PT' },
      { k: 'vieName', l: 'Tên phụ tùng' },
      { k: 'unit', l: 'ĐVT' },
      { k: 'price', l: 'Đơn giá' },
      { k: 'vat', l: 'VAT%' },
      { k: 'quantity', l: 'Tồn' },
    ]
  },
  stockInLine: {
    title: 'Chọn dòng phiếu nhập cần trả',
    fetch: lookups.stockInLines,
    keyField: 'lineKey',
    labelField: 'vieName',
    cols: [
      { k: 'stockInNo', l: 'Phiếu nhập' },
      { k: 'supplierID', l: 'NCC' },
      { k: 'partCode', l: 'Mã PT' },
      { k: 'vieName', l: 'Tên phụ tùng' },
      { k: 'stockInQty', l: 'SL nhập' },
      { k: 'qtyInventory', l: 'Tồn' },
      { k: 'price', l: 'Giá nhập' },
    ]
  },
  quote: {
    title: 'Chọn Báo giá phụ tùng',
    fetch: lookups.quotes,
    keyField: 'quoteID',
    labelField: 'quoteNo',
    cols: [
      { k: 'quoteID', l: 'ID' },
      { k: 'quoteNo', l: 'Số báo giá' },
      { k: 'cusName', l: 'Khách hàng' },
      { k: 'sumAmount', l: 'Tổng tiền' },
      { k: 'statusText', l: 'Trạng thái' },
    ]
  },
  service: {
    title: 'Chọn Công việc sửa chữa',
    fetch: lookups.services,
    keyField: 'serCode',
    labelField: 'serName',
    cols: [
      { k: 'serID', l: 'Mã DV' },
      { k: 'serCode', l: 'Mã CV' },
      { k: 'serName', l: 'Tên công việc' },
      { k: 'roType', l: 'Loại' },
      { k: 'stdManHour', l: 'Giờ TC' },
      { k: 'price', l: 'Đơn giá' },
      { k: 'vat', l: 'VAT%' },
    ]
  },
  supplier: {
    title: 'Chọn Nhà cung cấp',
    fetch: lookups.suppliers,
    keyField: 'supplierID',
    labelField: 'supplierName',
    cols: [
      { k: 'supplierID', l: 'ID' },
      { k: 'supplierCode', l: 'Mã NCC' },
      { k: 'supplierName', l: 'Tên nhà cung cấp' },
      { k: 'phone', l: 'SĐT' },
      { k: 'dealerCode', l: 'Đại lý' },
    ]
  },
  cavity: {
    title: 'Chọn Khoang sửa chữa',
    fetch: lookups.cavities,
    keyField: 'cavityID',
    labelField: 'cavityName',
    cols: [
      { k: 'cavityID', l: 'ID' },
      { k: 'cavityNo', l: 'Mã khoang' },
      { k: 'cavityName', l: 'Tên khoang' },
      { k: 'cavityType', l: 'Loại' },
      { k: 'statusUse', l: 'Trạng thái' },
    ]
  },
  model: {
    title: 'Chọn Model Xe',
    fetch: lookups.models,
    keyField: 'modelCode',
    labelField: 'modelName',
    cols: [
      { k: 'modelCode', l: 'Mã Model' },
      { k: 'modelName', l: 'Tên Model' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  province: {
    title: 'Chọn Tỉnh / Thành phố',
    fetch: lookups.provinces,
    keyField: 'provinceCode',
    labelField: 'provinceName',
    cols: [
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'provinceName', l: 'Tên tỉnh/TP' },
    ]
  },
  ro: {
    title: 'Chọn Lệnh sửa chữa',
    fetch: lookups.ros,
    keyField: 'roID',
    labelField: 'roNo',
    cols: [
      { k: 'roID', l: 'ID' },
      { k: 'roNo', l: 'Số RO' },
      { k: 'plateNo', l: 'Biển số' },
      { k: 'cusName', l: 'Khách hàng' },
      { k: 'statusName', l: 'Trạng thái' },
      { k: 'totalAfterVat', l: 'Sau VAT' },
    ]
  },
  stockOutOrder: {
    title: 'Chọn Lệnh xuất kho',
    fetch: lookups.stockOutOrders,
    keyField: 'stockOutOrderID',
    labelField: 'stockOutOrderNo',
    cols: [
      { k: 'stockOutOrderID', l: 'ID' },
      { k: 'stockOutOrderNo', l: 'Số Lệnh XK' },
      { k: 'roNo', l: 'Số RO' },
      { k: 'plateNo', l: 'Biển số' },
      { k: 'cusName', l: 'Khách hàng' },
      { k: 'statusText', l: 'Trạng thái' },
    ]
  }
}

PICKER_CONFIGS.openStockOutOrder = {
  ...PICKER_CONFIGS.stockOutOrder,
  fetch: (q) => lookups.stockOutOrders(q).then(r => ({ ...r, items: r.items.filter(x => !['3', '7'].includes(String(x.status))) }))
}

export function PopupPickerModal({ type, multi = false, onSelect, onClose, title }) {
  const cfg = PICKER_CONFIGS[type]
  const [q, setQ] = useState('')
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [picked, setPicked] = useState({})

  const load = async (kw = q) => {
    setLoading(true); setErr('')
    try {
      const r = await cfg.fetch(kw)
      setRows(r.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load('') }, [type])

  // Lọc thêm phía client để khớp cả mã, biển số, SĐT
  const filteredRows = rows.filter(row => {
    const kw = q.trim().toLowerCase()
    if (!kw) return true
    return cfg.cols.some(c => String(getPropCI(row, c.k) ?? '').toLowerCase().includes(kw))
  })

  const toggle = (row, idx) => {
    const k = String(getPropCI(row, cfg.keyField) ?? idx)
    setPicked(prev => {
      const next = { ...prev }
      if (next[k]) delete next[k]
      else next[k] = row
      return next
    })
  }

  const confirmMulti = () => {
    const arr = Object.values(picked)
    if (arr.length > 0) onSelect(arr)
    onClose()
  }

  return (
    <Modal
      title={title || cfg?.title || 'Chọn dữ liệu'}
      size="wide"
      top
      onClose={onClose}
      footer={multi ? (
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>Đã chọn: <b>{Object.keys(picked).length}</b> dòng</span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn" disabled={Object.keys(picked).length === 0} onClick={confirmMulti}>
            Áp dụng ({Object.keys(picked).length})
          </button>
        </>
      ) : null}
    >
      <div className="toolbar">
        <input
          style={{ flex: 1 }}
          placeholder="Nhập mã / tên / biển số để lọc nhanh..."
          value={q}
          onChange={e => setQ(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && (e.preventDefault(), load(q))}
          autoFocus
        />
        <button type="button" className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="table-wrap" style={{ maxHeight: 420, overflowY: 'auto' }}>
        <table>
          <thead>
            <tr>
              {multi && <th style={{ width: 56 }}>Chọn</th>}
              {cfg.cols.map(c => <th key={c.k}>{c.l}</th>)}
              {!multi && <th style={{ width: 76 }}>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Đang tải dữ liệu...</td></tr>}
            {!loading && filteredRows.length === 0 && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Không có dữ liệu phù hợp.</td></tr>}
            {!loading && filteredRows.map((row, idx) => {
              const kv = String(getPropCI(row, cfg.keyField) ?? idx)
              const isSel = Boolean(picked[kv])
              return (
                <tr key={kv + '_' + idx} className="clickable" onClick={() => multi ? toggle(row, idx) : (onSelect(row), onClose())}>
                  {multi && <td className="center"><input type="checkbox" checked={isSel} onChange={() => toggle(row, idx)} onClick={e => e.stopPropagation()} /></td>}
                  {cfg.cols.map(c => {
                    const rawVal = getPropCI(row, c.k)
                    const disp = (c.k === 'price' && rawVal !== undefined && rawVal !== null) ? Number(rawVal).toLocaleString('vi-VN') : String(rawVal ?? '—')
                    return <td key={c.k} className={c.k === cfg.keyField ? 'mono' : ''}>{disp}</td>
                  })}
                  {!multi && (
                    <td>
                      <button type="button" className="btn xs" onClick={e => { e.stopPropagation(); onSelect(row); onClose() }}>Chọn</button>
                    </td>
                  )}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

export function PickerField({ label, type, value, onChange, onPickRow, placeholder, required, readOnly }) {
  const [open, setOpen] = useState(false)
  const cfg = PICKER_CONFIGS[type]
  return (
    <div>
      {label && <label>{label}{required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>}
      <div className="picker-box">
        <input
          value={value ?? ''}
          onChange={e => onChange(e.target.value)}
          placeholder={placeholder || `Nhập hoặc chọn ${label || type}...`}
          readOnly={readOnly}
          required={required}
        />
        <button type="button" className="btn ghost sm" title={`Mở popup chọn ${cfg?.title || type}`} onClick={() => setOpen(true)}>
          Chọn
        </button>
      </div>
      {open && (
        <PopupPickerModal
          type={type}
          onClose={() => setOpen(false)}
          onSelect={(row) => {
            const val = getPropCI(row, cfg.keyField) ?? ''
            onChange(String(val))
            if (onPickRow) onPickRow(row)
          }}
        />
      )}
    </div>
  )
}
