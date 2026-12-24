/**
 * ReportsHubPage.jsx — Trung tâm 52 Báo cáo Phân tích & Thống kê Xưởng Dịch vụ.
 * Hỗ trợ phân loại theo nghiệp vụ (RO & Xưởng, Kho & Phụ tùng, Bảo hành, Khách hàng & Tài chính),
 * chọn chế độ Đại lý / Hãng (HQ), xem trực tiếp bảng số liệu và xuất CSV.
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx, getSession } from '../api'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { MAX_ROWS, MODE_LABELS, defaultFilters, exportCell, fieldLabel, filterOptions, formatCell, isRequired, missingFilters, reportColumns, reportParams, reportTables } from '../utils/reportFields'
import { Flash, Modal, Pager, PickerField } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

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
  const [tableIdx, setTableIdx] = useState(0)
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')
  const [detailRow, setDetailRow] = useState(null)
  const resultRef = useRef(null)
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
      return r.code.toLowerCase().includes(q) || r.title.toLowerCase().includes(q)
    })
  }, [search, category])

  const active = useMemo(() => REPORTS_CATALOG.find(r => r.id === selectedId) || filteredList[0], [selectedId, filteredList])

  // Backend trả 403 cho đại lý ở endpoint Hãng (HQ) nên không mời chọn chế độ đó.
  const isDealer = Boolean(sess?.dealerCode) && sess.dealerCode.toUpperCase() !== 'HTC'
  const modes = useMemo(() => {
    // Chế độ export-* là đường tải tệp, không phải cách xem; xuất tệp dùng nút Xuất trên thanh tiêu đề.
    const all = (active?.searchModes || []).filter(m => !m.label.startsWith('export'))
    const allowed = isDealer ? all.filter(m => !/-hq$/.test(m.path)) : all
    return allowed.length > 0 ? allowed : all
  }, [active, isDealer])

  const activePath = useMemo(() => {
    if (!active) return ''
    return (modes[modeIdx] || modes[0])?.path || active.path
  }, [active, modes, modeIdx])

  const runReport = async (rpt = active, flt = filters, p = activePath) => {
    if (!rpt || !p) return
    const missing = missingFilters(rpt, flt)
    if (missing.length > 0) { setResult(null); setErr(`Hãy nhập ${missing.map(fieldLabel).join(', ').toLowerCase()} rồi bấm Chạy báo cáo.`); return }
    setLoading(true); setErr(''); setPage(1); setTableIdx(0)
    try {
      const data = await api.report(p, reportParams(flt, p))
      setResult(data)
    } catch (e) { setErr(e.message); setResult(null) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    setModeIdx(0)
    const def = defaultFilters(active, defaultDealer)
    setFilters(def); setResult(null); setErr('')
    // Báo cáo cần nhập điều kiện trước thì chờ người dùng, không mở ra lỗi.
    if (active && missingFilters(active, def).length === 0) {
      const p0 = modes[0]?.path || active.path
      runReport(active, def, p0)
    }
  }, [active?.id])

  const tables = useMemo(() => (result ? reportTables(result) : []), [result])
  const rows = tables[tableIdx]?.rows || []
  const cols = useMemo(() => reportColumns(rows), [rows])

  // Máy chủ chỉ trả một phần số dòng: báo trên màn và ghi ngay trong tệp xuất.
  const warning = (result?.data ?? result)?.warning
  const note = warning ? [[warning, ...cols.slice(1).map(() => '')]] : []

  const rptExport = useMemo(() => ({
    title: active ? `${active.title} (${active.code})` : 'Báo cáo Quản trị Dịch vụ',
    fileNameBase: active?.code || 'MiniService-BaoCao',
    onExportExcel: () => exportTableXlsx({
      title: active?.title || 'Báo cáo Dịch vụ',
      sheetName: active?.code || 'BaoCao',
      fileName: active?.code || 'BaoCao',
      columns: cols.length > 0 ? cols.map(fieldLabel) : ['Dữ liệu'],
      rows: [...note, ...rows.map(r => cols.map(c => exportCell(c, r[c])))]
    }),
    onExportPdf: () => exportTablePdf({
      title: active?.title || 'Báo cáo Dịch vụ',
      sheetName: active?.code || 'BaoCao',
      fileName: active?.code || 'BaoCao',
      columns: cols.length > 0 ? cols.map(fieldLabel) : ['Dữ liệu'],
      rows: [...note, ...rows.map(r => cols.map(c => formatCell(c, r[c])))]
    })
  }), [active, cols, rows, warning])
  useVinaPageExport(rptExport, [rptExport])

  return (
    <div className="rpt-hub-grid" style={{ display: 'grid', gridTemplateColumns: '320px 1fr', gap: 16, alignItems: 'start' }}>
      <div className="card" style={{ padding: 12, position: 'sticky', top: 68, maxHeight: 'calc(100vh - 90px)', display: 'flex', flexDirection: 'column' }}>
        <h3 className="card-title" style={{ marginBottom: 8 }}>{REPORTS_CATALOG.length} Báo cáo Quản trị Dịch vụ</h3>
        <input
          placeholder="Tìm báo cáo..."
          aria-label="Tìm báo cáo"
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
              onClick={() => { setSelectedId(r.id); if (window.innerWidth <= 900) resultRef.current?.scrollIntoView({ behavior: 'smooth' }) }}
              style={{
                textAlign: 'left', padding: '7px 9px', borderRadius: 6, border: '1px solid',
                borderColor: active?.id === r.id ? 'var(--brand)' : 'transparent',
                background: active?.id === r.id ? 'var(--brand-soft)' : 'transparent',
                cursor: 'pointer'
              }}
            >
              <div style={{ fontWeight: 600, fontSize: 13, color: active?.id === r.id ? 'var(--brand)' : 'var(--text)' }}>{r.title}</div>
            </button>
          ))}
        </div>
      </div>

      <div ref={resultRef} style={{ minWidth: 0 }}>
        {active && (
          <div className="card">
            <div className="card-header">
              <div>
                <h2 className="card-title">{active.title}</h2>
                <div className="muted">Nhấp đúp vào dòng để xem đủ chỉ số</div>
              </div>
              <div className="row">
                {modes.length > 1 && (
                  <select value={modeIdx} onChange={e => { const idx = Number(e.target.value); setModeIdx(idx); runReport(active, filters, modes[idx].path) }}>
                    {modes.map((m, i) => <option key={m.path} value={i}>{MODE_LABELS[m.label] || 'Đại lý'}</option>)}
                  </select>
                )}
                <button type="button" className="btn sm" onClick={() => runReport(active, filters, activePath)}>Chạy báo cáo</button>
              </div>
            </div>

            {active.filters.length > 0 && (
              <div className="filter-bar">
                {active.filters.filter(f => f.name !== 'reportType').map(f => {
                  const pk = detectRptPicker(f.name)
                  const label = (fieldLabel(f.name) || 'Điều kiện') + (isRequired(active, f.name) ? ' *' : '')
                  const options = filterOptions(f.name)
                  if (pk) {
                    return (
                      <div className="f-item" key={f.name} style={{ minWidth: 185 }}>
                        <PickerField label={label} type={pk} value={filters[f.name] || ''}
                          onChange={v => setFilters(p => ({ ...p, [f.name]: v }))} />
                      </div>
                    )
                  }
                  if (options) {
                    return (
                      <div className="f-item" key={f.name}>
                        <label htmlFor={`rf-${f.name}`}>{label}</label>
                        <select id={`rf-${f.name}`} value={filters[f.name] ?? ''} onChange={e => setFilters(p => ({ ...p, [f.name]: e.target.value }))}>
                          {options.map(([v, text]) => <option key={v} value={v}>{text}</option>)}
                        </select>
                      </div>
                    )
                  }
                  return (
                    <div className="f-item" key={f.name}>
                      <label htmlFor={`rf-${f.name}`}>{label}</label>
                      <input
                        id={`rf-${f.name}`}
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
            {!loading && warning && <div className="flash err" role="status">{warning}</div>}

            <div className="muted" style={{ marginBottom: 8 }}>
              {tables.length > 1 && !loading && (
                <span className="row" style={{ display: 'inline-flex', gap: 4, marginRight: 10 }}>
                  {tables.map((t, i) => (
                    <button key={i} type="button" className={`btn xs ${i === tableIdx ? '' : 'gray'}`} onClick={() => { setTableIdx(i); setPage(1) }}>{t.label} ({t.rows.length})</button>
                  ))}
                </span>
              )}
              {loading ? 'Đang tải số liệu...' : result && `${rows.length.toLocaleString('vi-VN')} dòng${rows.length >= MAX_ROWS ? ' đầu tiên, hãy lọc hẹp hơn để xem đủ' : ''}`}
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    {cols.length > 0 ? cols.map(c => <th key={c} className={typeof rows[0][c] === 'number' ? 'right' : ''} style={{ whiteSpace: 'nowrap' }}>{fieldLabel(c)}</th>) : <th>Dữ liệu</th>}
                  </tr>
                </thead>
                <tbody>
                  {!loading && rows.length === 0 && (
                    <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 20 }}>
                      {result ? 'Không có dòng nào khớp điều kiện lọc.' : 'Chưa có kết quả.'}
                    </td></tr>
                  )}
                  {rows.slice((page - 1) * pageSize, page * pageSize).map((r, i) => (
                    <tr key={i} className="clickable" data-no-row-detail="true" onDoubleClick={() => setDetailRow(r)} title="Nhấp đúp để xem chi tiết">
                      {cols.map(c => <td key={c} className={typeof r[c] === 'number' ? 'right tnum' : ''} style={String(r[c] ?? '').length <= 40 ? { whiteSpace: 'nowrap' } : { minWidth: 260 }}>{formatCell(c, r[c])}</td>)}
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
              .filter(([k, v]) => fieldLabel(k) && (v === null || typeof v !== 'object'))
              .map(([k, v]) => (
                <div className="dl-item" key={k}>
                  <span className="k">{fieldLabel(k)}</span>
                  <span className="v">{formatCell(k, v)}</span>
                </div>
              ))}
          </div>
        </Modal>
      )}
    </div>
  )
}
