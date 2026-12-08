/**
 * ReportsHubPage.jsx — Trung tâm 52 Báo cáo Phân tích & Thống kê Xưởng Dịch vụ.
 * Hỗ trợ phân loại theo nghiệp vụ (RO & Xưởng, Kho & Phụ tùng, Bảo hành, Khách hàng & Tài chính),
 * chọn chế độ Đại lý / Hãng (HQ), xem trực tiếp bảng số liệu và xuất CSV.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { addDaysIso, api, downloadCsv, exportTablePdf, exportTableXlsx, extractList, getSession, monthIso, todayIso } from '../api'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { Flash, Modal, Pager, PickerField } from '../components/UiKit'

const REPORT_CATEGORIES = [
  { key: 'ALL', label: 'Tất cả' },
  { key: 'RO', label: 'RO & Xưởng' },
  { key: 'INV', label: 'Kho & PT' },
  { key: 'WAR', label: 'Bảo hành' },
  { key: 'CUS', label: 'KH & Tài chính' },
]

/**
 * Xác định nhóm nghiệp vụ của báo cáo phục vụ lọc danh mục.
 * @param {object} rpt
 * @returns {'RO'|'INV'|'WAR'|'CUS'}
 */
function classifyReport(rpt) {
  const s = `${rpt.code} ${rpt.title}`.toLowerCase()
  if (s.includes('baohanh') || s.includes('bảo hành') || s.includes('warranty')) return 'WAR'
  if (s.includes('inv') || s.includes('part') || s.includes('stock') || s.includes('phụ tùng') || s.includes('tồn kho') || s.includes('historycost')) return 'INV'
  if (s.includes('customer') || s.includes('khách') || s.includes('debit') || s.includes('công nợ') || s.includes('campaign') || s.includes('chiến dịch') || s.includes('revenue') || s.includes('doanh thu')) return 'CUS'
  return 'RO'
}

function detectRptPicker(name = '') {
  const n = name.toLowerCase()
  if (n === 'dealercode') return 'dealer'
  if (n === 'partcode') return 'part'
  if (n === 'modelcode') return 'model'
  return null
}

function buildDefaultFilters(rpt, defaultDealer) {
  const init = {}
  if (!rpt) return init
  const d30 = addDaysIso(-30)
  const today = todayIso()
  const ym = monthIso()
  for (const f of rpt.filters || []) {
    const nl = f.name.toLowerCase()
    if (nl === 'dealercode') init[f.name] = defaultDealer || 'VNN054'
    else if (nl === 'flagdatawh') init[f.name] = '0'
    else if (nl === 'typereport') init[f.name] = '1'
    else if (nl === 'top') init[f.name] = '10'
    else if (nl === 'datecount') init[f.name] = '90'
    else if (nl === 'datereport' || nl === 'periodmonth') init[f.name] = ym
    else if (nl === 'frommonth') init[f.name] = ym
    else if (nl === 'tomonth') init[f.name] = ym
    else if (f.type === 'date' && (nl.includes('from') || nl.includes('start'))) init[f.name] = d30
    else if (f.type === 'date' && (nl.includes('to') || nl.includes('end'))) init[f.name] = today
    else if (f.type === 'date') init[f.name] = today
    else if (f.type === 'number') init[f.name] = '10'
  }
  return init
}

export default function ReportsHubPage() {
  const sess = getSession()
  const defaultDealer = sess?.dealerCode || 'VNN054'
  const [searchParams] = useSearchParams()
  const [search, setSearch] = useState('')
  const [category, setCategory] = useState('ALL')
  const [selectedId, setSelectedId] = useState(() => searchParams.get('rpt') || REPORTS_CATALOG[0]?.id || '')
  const [modeIdx, setModeIdx] = useState(0)
  const [filters, setFilters] = useState({})
  const [result, setResult] = useState(null)
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')
  const [detailRow, setDetailRow] = useState(null)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)

  useEffect(() => {
    const qRpt = searchParams.get('rpt')
    if (qRpt && REPORTS_CATALOG.some(r => r.id === qRpt)) {
      setSelectedId(qRpt)
    }
  }, [searchParams])

  const filteredList = useMemo(() => {
    const q = search.trim().toLowerCase()
    return REPORTS_CATALOG.filter(r => {
      if (category !== 'ALL' && classifyReport(r) !== category) return false
      if (!q) return true
      return r.code.toLowerCase().includes(q) || r.title.toLowerCase().includes(q) || r.path.toLowerCase().includes(q)
    })
  }, [search, category])

  const active = useMemo(() => REPORTS_CATALOG.find(r => r.id === selectedId) || filteredList[0], [selectedId, filteredList])

  const activePath = useMemo(() => {
    if (!active) return ''
    if (active.searchModes?.length > 0) {
      return (active.searchModes[modeIdx] || active.searchModes[0]).path
    }
    return active.path
  }, [active, modeIdx])

  const runReport = async (rpt = active, flt = filters, p = activePath) => {
    if (!rpt || !p) return
    setLoading(true); setErr(''); setPage(1)
    try {
      const data = await api.report(p, flt)
      setResult(data)
    } catch (e) { setErr(e.message); setResult(null) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    setModeIdx(0)
    const def = buildDefaultFilters(active, defaultDealer)
    setFilters(def); setResult(null); setErr('')
    if (active) {
      const p0 = active.searchModes?.[0]?.path || active.path
      runReport(active, def, p0)
    }
  }, [active?.id])

  const rows = useMemo(() => {
    if (!result) return []
    const ext = extractList(result)
    return ext.items || []
  }, [result])

  const cols = useMemo(() => {
    if (rows.length === 0) return []
    return Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object').slice(0, 14)
  }, [rows])

  return (
    <div className="rpt-hub-grid" style={{ display: 'grid', gridTemplateColumns: '320px 1fr', gap: 16, alignItems: 'start' }}>
      <div className="card" style={{ padding: 12, position: 'sticky', top: 68, maxHeight: 'calc(100vh - 90px)', display: 'flex', flexDirection: 'column' }}>
        <h3 className="card-title" style={{ marginBottom: 8 }}>{REPORTS_CATALOG.length} Báo cáo Quản trị Dịch vụ</h3>
        <input
          placeholder="Tìm tên hoặc mã báo cáo..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          style={{ marginBottom: 8 }}
        />
        <div className="row" style={{ marginBottom: 8, flexWrap: 'wrap', gap: 4 }}>
          {REPORT_CATEGORIES.map(c => (
            <button key={c.key} type="button" className={`btn xs ${category === c.key ? '' : 'gray'}`} onClick={() => setCategory(c.key)}>
              {c.label}
            </button>
          ))}
        </div>
        <div style={{ overflowY: 'auto', flex: 1, display: 'flex', flexDirection: 'column', gap: 3 }}>
          {filteredList.map(r => (
            <button
              key={r.id}
              type="button"
              onClick={() => setSelectedId(r.id)}
              style={{
                textAlign: 'left', padding: '7px 9px', borderRadius: 6, border: '1px solid',
                borderColor: active?.id === r.id ? 'var(--brand)' : 'transparent',
                background: active?.id === r.id ? 'var(--brand-soft)' : 'transparent',
                cursor: 'pointer'
              }}
            >
              <div className="mono" style={{ fontWeight: 700, fontSize: 12, color: active?.id === r.id ? 'var(--brand)' : 'var(--text)' }}>{r.code}</div>
              <div className="muted" style={{ fontSize: 11.5, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{r.title}</div>
            </button>
          ))}
        </div>
      </div>

      <div>
        {active && (
          <div className="card">
            <div className="card-header">
              <div>
                <h2 className="card-title">{active.title} <span className="pill">{active.code}</span></h2>
                <div className="muted">Mã báo cáo: <span className="mono">{active.code}</span> · Bấm dòng để xem chi tiết chỉ số</div>
              </div>
              <div className="row">
                {active.searchModes?.length > 1 && (
                  <select value={modeIdx} onChange={e => { const idx = Number(e.target.value); setModeIdx(idx); runReport(active, filters, active.searchModes[idx].path) }}>
                    {active.searchModes.map((m, i) => <option key={m.path} value={i}>{m.label}</option>)}
                  </select>
                )}
                <button type="button" className="btn sm" onClick={() => runReport(active, filters, activePath)}>Chạy báo cáo</button>
                <button
                  type="button"
                  className="btn ghost sm"
                  onClick={() => exportTableXlsx({
                    title: active.title,
                    sheetName: active.code || 'BaoCao',
                    fileName: active.code || 'BaoCao',
                    columns: cols.length > 0 ? cols : ['Dữ liệu'],
                    rows: cols.length > 0 ? rows.map(r => cols.map(c => r[c])) : []
                  }).catch(e => setErr(e.message))}
                >
                  Xuất Excel (.xlsx)
                </button>
                <button
                  type="button"
                  className="btn ghost sm"
                  onClick={() => exportTablePdf({
                    title: active.title,
                    sheetName: active.code || 'BaoCao',
                    fileName: active.code || 'BaoCao',
                    columns: cols.length > 0 ? cols : ['Dữ liệu'],
                    rows: cols.length > 0 ? rows.map(r => cols.map(c => r[c])) : []
                  }).catch(e => setErr(e.message))}
                >
                  Tải PDF
                </button>
                {active.exportPath && (
                  <button type="button" className="btn ghost sm" onClick={() => downloadCsv(active.exportPath, filters)}>Xuất CSV</button>
                )}
              </div>
            </div>

            {active.filters.length > 0 && (
              <div className="filter-bar">
                {active.filters.map(f => {
                  const pk = detectRptPicker(f.name)
                  if (pk) {
                    return (
                      <div className="f-item" key={f.name} style={{ minWidth: 185 }}>
                        <PickerField label={f.label} type={pk} value={filters[f.name] || ''}
                          onChange={v => setFilters(p => ({ ...p, [f.name]: v }))} />
                      </div>
                    )
                  }
                  return (
                    <div className="f-item" key={f.name}>
                      <label>{f.label}</label>
                      <input
                        type={f.type === 'date' ? 'date' : f.type === 'month' ? 'month' : f.type === 'number' ? 'number' : 'text'}
                        value={filters[f.name] || ''}
                        onChange={e => setFilters(p => ({ ...p, [f.name]: e.target.value }))}
                      />
                    </div>
                  )
                })}
              </div>
            )}

            {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

            <div className="muted" style={{ marginBottom: 8 }}>
              {loading ? 'Đang truy vấn dữ liệu báo cáo...' : `Kết quả: ${rows.length} dòng hiển thị.`}
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    {cols.length > 0 ? cols.map(c => <th key={c}>{c}</th>) : <th>Dữ liệu</th>}
                  </tr>
                </thead>
                <tbody>
                  {!loading && rows.length === 0 && (
                    <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 20 }}>
                      Không có bản ghi nào khớp điều kiện lọc hiện tại.
                    </td></tr>
                  )}
                  {rows.slice((page - 1) * pageSize, page * pageSize).map((r, i) => (
                    <tr key={i} className="clickable" onClick={() => setDetailRow(r)}>
                      {cols.map(c => <td key={c}>{r[c] === null || r[c] === undefined ? '—' : String(r[c])}</td>)}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={rows.length} onPage={setPage} onPageSize={s => { setPageSize(s); setPage(1) }} />
          </div>
        )}
      </div>

      {detailRow && (
        <Modal title={`Chi tiết dòng báo cáo — ${active?.title || ''}`} size="wide" onClose={() => setDetailRow(null)}>
          <div className="dl">
            {Object.entries(detailRow)
              .filter(([_, v]) => v === null || typeof v !== 'object')
              .map(([k, v]) => (
                <div className="dl-item" key={k}>
                  <span className="k">{k}</span>
                  <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
                </div>
              ))}
          </div>
        </Modal>
      )}
    </div>
  )
}
