/**
 * WorkshopTabletStockPage.jsx — Điều hành Workshop Tablet & Cân đối Tồn kho Phụ tùng (SerInvStockBalance + WSCarSvTab).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, downloadExportFile, exportTablePdf, exportTableXlsx, fmtDate, fmtMoney, getSession } from '../api'
import { useConfirm, Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

const TAB_REPORTS = [
  { key: 'rpt-ro-revenue-by-report-type', label: 'Doanh thu theo kỳ / Loại' },
  { key: 'rpt-ro-revenue-by-dealer', label: 'Doanh thu theo Đại lý' },
  { key: 'rpt-ro-revenue-by-cvdv', label: 'Doanh thu theo CVDV' },
  { key: 'rpt-ro-exptp-rotp-by-dealer', label: 'Chi phí & Loại RO (Đại lý)' },
  { key: 'rpt-ro-exptp-rotp-by-cvdv', label: 'Chi phí & Loại RO (CVDV)' },
  { key: 'rpt-ro-revenue-part-shell', label: 'Dầu nhớt & Vật tư tiêu hao' },
]

export default function WorkshopTabletStockPage() {
  const sess = getSession()
  const [searchParams] = useSearchParams()
  const qSection = searchParams.get('section')
  const [section, setSection] = useState(() => (['stock', 'tablet', 'tab-reports'].includes(qSection) ? qSection : 'stock')) // 'stock' | 'tablet' | 'tab-reports'
  const [msg, setMsg] = useState(null)

  useEffect(() => {
    if (qSection && ['stock', 'tablet', 'tab-reports'].includes(qSection)) {
      setSection(qSection)
    }
  }, [qSection])
  const flash = (ok, text) => { const m = { ok, text }; setMsg(m); if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 4500) }

  // === 1. Stock Balance State ===
  const [sbRows, setSbRows] = useState([])
  const [sbTotal, setSbTotal] = useState(0)
  const [sbSummary, setSbSummary] = useState(null)
  const [sbPage, setSbPage] = useState(1)
  const [sbPageSize, setSbPageSize] = useState(15)
  const [sbFilters, setSbFilters] = useState({ partCode: '', locationCode: '', keyword: '' })
  const [sbLoading, setSbLoading] = useState(false)
  const [sbRecalcing, setSbRecalcing] = useState(false)
  const [ask, confirmUi] = useConfirm()
  const [sbModal, setSbModal] = useState(null) // { mode: 'create'|'edit', row }

  // === 2. Workshop Tablet RO Queue State ===
  const [roRows, setRoRows] = useState([])
  const [roTotal, setRoTotal] = useState(0)
  const [roPage, setRoPage] = useState(1)
  const [roPageSize, setRoPageSize] = useState(15)
  const [roFilters, setRoFilters] = useState({ keyword: '', status: '' })
  const [roLoading, setRoLoading] = useState(false)
  const [pauseModal, setPauseModal] = useState(null)
  const [roDetail, setRoDetail] = useState(null)
  const [rptDetail, setRptDetail] = useState(null)

  // === 3. Tablet Reports & Checklist State ===
  const [rptSlug, setRptSlug] = useState(TAB_REPORTS[0].key)
  const [rptType, setRptType] = useState('MONTH')
  const [rptRows, setRptRows] = useState([])
  const [rptLoading, setRptLoading] = useState(false)
  const [tabAssets, setTabAssets] = useState({ videos: [], errors: [], images: [] })

  const loadStockBalance = async (p = sbPage, ps = sbPageSize, f = sbFilters) => {
    setSbLoading(true)
    try {
      const r = await api.stockBalanceSearch({
        dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode,
        ...f,
        ft_PageIndex: p - 1,
        ft_PageSize: ps
      })
      setSbRows(r.items || [])
      setSbTotal(r.total || 0)
      setSbSummary(r.raw?.data?.summary || null)
    } catch (e) {
      flash(false, e.message)
      setSbRows([])
      setSbTotal(0)
    } finally {
      setSbLoading(false)
    }
  }

  const loadRoQueue = async (p = roPage, ps = roPageSize, f = roFilters) => {
    setRoLoading(true)
    try {
      const r = await api.tabRoQueue({
        dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode,
        ...f,
        ft_PageIndex: p - 1,
        ft_PageSize: ps
      })
      setRoRows(r.items || [])
      setRoTotal(r.total || 0)
    } catch (e) {
      flash(false, e.message)
      setRoRows([])
      setRoTotal(0)
    } finally {
      setRoLoading(false)
    }
  }

  const loadTabReport = async (slug = rptSlug, rt = rptType) => {
    setRptLoading(true)
    try {
      const res = await api.tabReport(slug, {
        dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode,
        reportType: rt
      })
      const list = res?.data?.lst_Rpt_Tab || []
      setRptRows(list)
    } catch (e) {
      flash(false, e.message)
      setRptRows([])
    } finally {
      setRptLoading(false)
    }
  }

  const loadTabAssets = async () => {
    try {
      const [v, err, img] = await Promise.all([
        api.tabReport('file-path-video', { ft_PageSize: 5 }),
        api.tabReport('reception-error', { ft_PageSize: 5 }),
        api.tabReport('model-aud-image', { ft_PageSize: 5 })
      ])
      setTabAssets({
        videos: v?.data?.items || [],
        errors: err?.data?.items || [],
        images: img?.data?.items || []
      })
    } catch (e) {
      console.debug('Tab assets:', e?.message)
    }
  }

  useEffect(() => {
    loadStockBalance(sbPage, sbPageSize, sbFilters)
  }, [sbPage, sbPageSize])

  useEffect(() => {
    loadRoQueue(roPage, roPageSize, roFilters)
  }, [roPage, roPageSize])

  useEffect(() => {
    if (section === 'tab-reports') {
      loadTabReport(rptSlug, rptType)
      loadTabAssets()
    }
  }, [section, rptSlug, rptType])

  const handleTogglePause = async (row, note = '') => {
    const nextFlag = row.flagPause === '1' ? '0' : '1'
    try {
      const res = await api.tabUpdateFlagPause({
        roID: row.roID,
        flagPause: nextFlag,
        dealerCode: row.dealerCode,
        note
      })
      flash(true, res?.message || (nextFlag === '1' ? 'Đã tạm dừng RO.' : 'Đã tiếp tục RO.'))
      setPauseModal(null)
      loadRoQueue(roPage, roPageSize, roFilters)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const handleStageChange = async (row, nextStatus) => {
    if (!nextStatus) return
    try {
      const res = await api.tabUpdateStatus({
        roID: row.roID,
        status: nextStatus,
        dealerCode: row.dealerCode
      })
      flash(true, res?.message || 'Đã cập nhật trạng thái RO trên Tablet.')
      loadRoQueue(roPage, roPageSize, roFilters)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const handleCreateRequisition = async (row) => {
    try {
      const res = await api.tabRequisitionCreate({
        roID: row.roID,
        dealerCode: row.dealerCode,
        description: `Yêu cầu xuất kho Tablet cho RO ${row.roNo}`
      })
      flash(true, res?.message || `Đã tạo phiếu yêu cầu xuất kho ${res?.data?.stockOutOrderNo || ''} cho RO ${row.roNo}!`)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const handleRecalcStock = async () => {
    setSbRecalcing(true)
    try {
      const res = await api.stockBalanceRecalculate({
        dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode
      })
      flash(true, res?.message || 'Đã tính lại cân đối tồn kho kỳ hiện tại.')
      loadStockBalance(sbPage, sbPageSize, sbFilters)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setSbRecalcing(false)
    }
  }

  const handleDeleteStock = async (row) => {
    if (!await ask({ title: `Xóa phụ tùng ${row.partCode}`, text: `Xóa hẳn mã ${row.partCode} — ${row.vieName} khỏi danh mục phụ tùng?`, ok: 'Xóa phụ tùng' })) return
    try {
      const res = await api.stockBalanceDelete(row.partID, row.dealerCode)
      flash(true, res?.message || `Đã xử lý tồn kho mã ${row.partCode}.`)
      loadStockBalance(sbPage, sbPageSize, sbFilters)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const handleExportActiveXlsx = async () => {
    try {
      if (section === 'stock') {
        await downloadExportFile('/ser-inv-stock-balance/export-xlsx', {
          dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode,
          ...sbFilters
        }, 'TonKhoKhaDung-StockBalance.xlsx')
        return
      }
      if (section === 'tablet') {
        await exportTableXlsx({
          title: 'Bảng Điều Hành Xưởng trên Tablet',
          sheetName: 'WorkshopTabletRO',
          fileName: 'WorkshopTablet-RO',
          columns: ['ID RO', 'Số RO', 'Đại lý', 'Biển số', 'Số khung', 'Khách hàng', 'CVDV', 'Trạng thái', 'Tạm dừng', 'Tổng tiền sau VAT'],
          rows: roRows.map(r => [
            r.roID, r.roNo, r.dealerCode, r.plateNo || '', r.frameNo || '', r.cusName || '',
            r.serviceAdvisor || '', r.statusName || r.status, r.flagPause === '1' ? 'Tạm dừng' : 'Đang chạy',
            r.totalAfterVat ?? 0
          ])
        })
        return
      }
      const cols = rptRows.length > 0 ? Object.keys(rptRows[0]) : ['Thông báo']
      await exportTableXlsx({
        title: `Báo cáo Workshop Tablet (${rptSlug})`,
        sheetName: 'TabletReport',
        fileName: `Tablet-${rptSlug}`,
        columns: cols,
        rows: rptRows.length > 0 ? rptRows.map(r => cols.map(c => r[c])) : [['Không có dữ liệu']]
      })
    } catch (e) {
      flash(false, e.message)
    }
  }

  const handleExportActivePdf = async () => {
    try {
      if (section === 'stock') {
        await downloadExportFile('/ser-inv-stock-balance/export-pdf', {
          dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode,
          ...sbFilters
        }, 'TonKhoKhaDung-StockBalance.pdf')
        return
      }
      if (section === 'tablet') {
        await exportTablePdf({
          title: 'Bảng Điều Hành Xưởng trên Tablet',
          sheetName: 'WorkshopTabletRO',
          fileName: 'WorkshopTablet-RO',
          columns: ['ID RO', 'Số RO', 'Đại lý', 'Biển số', 'Khách hàng', 'CVDV', 'Trạng thái', 'Tạm dừng', 'Tổng tiền'],
          rows: roRows.map(r => [
            r.roID, r.roNo, r.dealerCode, r.plateNo || '', r.cusName || '',
            r.serviceAdvisor || '', r.statusName || r.status, r.flagPause === '1' ? 'Tạm dừng' : 'Đang chạy',
            fmtMoney(r.totalAfterVat ?? 0)
          ])
        })
        return
      }
      const cols = rptRows.length > 0 ? Object.keys(rptRows[0]) : ['Thông báo']
      await exportTablePdf({
        title: `Báo cáo Workshop Tablet (${rptSlug})`,
        sheetName: 'TabletReport',
        fileName: `Tablet-${rptSlug}`,
        columns: cols,
        rows: rptRows.length > 0 ? rptRows.map(r => cols.map(c => r[c])) : [['Không có dữ liệu']]
      })
    } catch (e) {
      flash(false, e.message)
    }
  }

  const wtsExport = useMemo(() => {
    const labelMap = {
      stock: 'Tồn Kho Khả Dụng',
      tablet: 'Điều hành Xưởng trên Tablet',
      'tab-reports': `Báo cáo Workshop Tablet (${rptSlug})`
    }
    return {
      title: labelMap[section] || 'Workshop Tablet & Tồn kho',
      fileNameBase: section === 'stock' ? 'TonKhoKhaDung-StockBalance' : section === 'tablet' ? 'WorkshopTablet-RO' : `Tablet-${rptSlug}`,
      onExportExcel: handleExportActiveXlsx,
      onExportPdf: handleExportActivePdf
    }
  }, [section, sbFilters, roRows, rptSlug, rptRows])
  useVinaPageExport(wtsExport, [wtsExport])

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">
              Điều hành Xưởng &amp; Tồn Kho Khả Dụng
            </h2>
            <div className="muted">
              Điều hành tạm dừng/tiếp tục Lệnh sửa chữa trên Tablet, báo cáo doanh thu chi nhánh/cố vấn dịch vụ và cân đối tồn kho phụ tùng khả dụng.
            </div>
          </div>
          <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
            {section === 'stock' && (
              <>
                <button
                  type="button"
                  className="btn gray sm"
                  disabled={sbRecalcing}
                  onClick={handleRecalcStock}
                >
                  {sbRecalcing ? 'Đang tính lại...' : 'Tính lại cân đối tồn kho'}
                </button>
                <button
                  type="button"
                  className="btn sm"
                  onClick={() => setSbModal({
                    mode: 'create',
                    row: { dealerCode: sess?.dealerCode || 'VNN054', unit: 'cái', inStockQuantity: 0, stockOutQuantity: 0, vat: 10, price: 0 }
                  })}
                >
                  + Điều chỉnh / Thêm tồn kho
                </button>
              </>
            )}
          </div>
        </div>

        <div className="tabs" style={{ marginBottom: 8 }}>
          <button type="button" className={`tab-btn ${section === 'stock' ? 'active' : ''}`} onClick={() => setSection('stock')}>
            1. Tồn kho &amp; Khả dụng
          </button>
          <button type="button" className={`tab-btn ${section === 'tablet' ? 'active' : ''}`} onClick={() => setSection('tablet')}>
            2. Điều hành Xưởng (Tạm dừng / Chuyển bước Lệnh sửa chữa)
          </button>
          <button type="button" className={`tab-btn ${section === 'tab-reports' ? 'active' : ''}`} onClick={() => setSection('tab-reports')}>
            3. Báo cáo &amp; Dữ liệu Xưởng
          </button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {/* TAB 1: SER INV STOCK BALANCE */}
        {section === 'stock' && (
          <>
            {sbSummary && (
              <div className="kpi-grid" style={{ marginBottom: 12 }}>
                <div className="kpi">
                  <div className="kpi-label">Tổng mã phụ tùng</div>
                  <div className="kpi-val">{sbSummary.totalParts ?? sbTotal}</div>
                </div>
                <div className="kpi">
                  <div className="kpi-label">Tổng tồn vật lý</div>
                  <div className="kpi-val">{Number(sbSummary.totalInStock || 0).toLocaleString('vi-VN')}</div>
                </div>
                <div className="kpi">
                  <div className="kpi-label">SL khả dụng xuất</div>
                  <div className="kpi-val" style={{ color: '#0f766e' }}>{Number(sbSummary.totalAvailable || 0).toLocaleString('vi-VN')}</div>
                </div>
                <div className="kpi">
                  <div className="kpi-label">Đang giữ / xuất kho</div>
                  <div className="kpi-val" style={{ color: '#b45309' }}>{Number(sbSummary.totalStockOut || 0).toLocaleString('vi-VN')}</div>
                </div>
                <div className="kpi">
                  <div className="kpi-label">Giá trị tồn (giá vốn)</div>
                  <div className="kpi-val">{fmtMoney(sbSummary.totalValue || 0)}</div>
                </div>
              </div>
            )}

            <div className="filter-bar">
              <div className="f-item">
                <label>Mã phụ tùng</label>
                <input
                  value={sbFilters.partCode}
                  onChange={e => setSbFilters(p => ({ ...p, partCode: e.target.value }))}
                  onKeyDown={e => e.key === 'Enter' && (setSbPage(1), loadStockBalance(1, sbPageSize, sbFilters))}
                  placeholder="VD: 26300-..."
                />
              </div>
              <div className="f-item">
                <label>Vị trí kho</label>
                <input
                  value={sbFilters.locationCode}
                  onChange={e => setSbFilters(p => ({ ...p, locationCode: e.target.value }))}
                  onKeyDown={e => e.key === 'Enter' && (setSbPage(1), loadStockBalance(1, sbPageSize, sbFilters))}
                  placeholder="VD: A1-01"
                />
              </div>
              <div className="f-item">
                <label>Từ khóa</label>
                <input
                  value={sbFilters.keyword}
                  onChange={e => setSbFilters(p => ({ ...p, keyword: e.target.value }))}
                  onKeyDown={e => e.key === 'Enter' && (setSbPage(1), loadStockBalance(1, sbPageSize, sbFilters))}
                  placeholder="Tên PT hoặc vị trí..."
                />
              </div>
              <button type="button" className="btn sm" onClick={() => { setSbPage(1); loadStockBalance(1, sbPageSize, sbFilters) }}>
                Tìm kiếm
              </button>
              <button type="button" className="btn gray sm" onClick={() => {
                const empty = { partCode: '', locationCode: '', keyword: '' }
                setSbFilters(empty); setSbPage(1); loadStockBalance(1, sbPageSize, empty)
              }}>
                Làm mới
              </button>
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>PartID</th>
                    <th>Mã phụ tùng</th>
                    <th>Tên phụ tùng</th>
                    <th>ĐVT</th>
                    <th>Vị trí kho</th>
                    <th className="right">Đầu kỳ</th>
                    <th className="right">Nhập kỳ</th>
                    <th className="right">Xuất kỳ</th>
                    <th className="right">Cuối kỳ</th>
                    <th className="right">Khả dụng</th>
                    <th className="right">Đang giữ/xuất</th>
                    <th className="right">Chờ RO</th>
                    <th className="right">Đơn giá</th>
                    <th className="right">VAT %</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {sbLoading && <tr><td colSpan={15} className="center muted" style={{ padding: 20 }}>Đang tải dữ liệu tồn kho...</td></tr>}
                  {!sbLoading && sbRows.length === 0 && <tr><td colSpan={15} className="center muted" style={{ padding: 20 }}>Chưa có bản ghi tồn kho phù hợp.</td></tr>}
                  {!sbLoading && sbRows.map(r => (
                    <tr key={r.partID} className="clickable" data-no-row-detail="true" onDoubleClick={() => setSbModal({ mode: 'edit', row: r })} title="Nhấp đúp để xem chi tiết">
                      <td className="mono">{r.partID}</td>
                      <td className="mono"><b>{r.partCode}</b></td>
                      <td>{r.vieName}</td>
                      <td>{r.unit || 'cái'}</td>
                      <td>{r.locationCode ? `${r.locationCode} — ${r.locationName || ''}` : (r.locationName || '—')}</td>
                      <td className="right">{r.openingQuantity ?? r.inStockQuantity}</td>
                      <td className="right">{r.stockInQuantity ?? 0}</td>
                      <td className="right">{r.stockOutPeriodQuantity ?? 0}</td>
                      <td className="right"><b>{r.closingQuantity ?? r.inStockQuantity}</b></td>
                      <td className="right">
                        <span className={`badge ${r.availableQuantity <= 0 ? 'danger' : r.availableQuantity < r.minQuantity ? 'warning' : 'success'}`} title={r.availableQuantity < r.minQuantity ? `Dưới định mức tối thiểu ${r.minQuantity}` : ''}>{r.availableQuantity}{r.availableQuantity < r.minQuantity ? ` / ${r.minQuantity}` : ''}</span>
                      </td>
                      <td className="right">{r.stockOutQuantity}</td>
                      <td className="right">{r.qtyPay}</td>
                      <td className="right">{fmtMoney(r.price)}</td>
                      <td className="right">{r.vat}%</td>
                      <td>
                        <div className="row" style={{ gap: 4 }}>
                          <button type="button" className="btn ghost xs" onClick={() => setSbModal({ mode: 'edit', row: r })}>Sửa tồn</button>
                          <button type="button" className="btn danger xs" disabled={r.inStockQuantity > 0} title={r.inStockQuantity > 0 ? 'Còn tồn kho nên không xóa được. Hãy xuất hết hoặc kiểm kê về 0 trước.' : ''} onClick={() => handleDeleteStock(r)}>Xóa</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager
              page={sbPage}
              pageSize={sbPageSize}
              total={sbTotal}
              onPage={setSbPage}
              onPageSize={s => { setSbPageSize(s); setSbPage(1) }}
            />
          </>
        )}

        {/* TAB 2: WORKSHOP TABLET RO CONTROLS */}
        {section === 'tablet' && (
          <>
            <div className="filter-bar">
              <div className="f-item">
                <label>Tìm RO / Biển số / VIN / KH</label>
                <input
                  value={roFilters.keyword}
                  onChange={e => setRoFilters(p => ({ ...p, keyword: e.target.value }))}
                  onKeyDown={e => e.key === 'Enter' && (setRoPage(1), loadRoQueue(1, roPageSize, roFilters))}
                  placeholder="Số RO, biển số..."
                />
              </div>
              <div className="f-item">
                <label>Trạng thái RO</label>
                <select value={roFilters.status} onChange={e => setRoFilters(p => ({ ...p, status: e.target.value }))}>
                  <option value="">Tất cả trạng thái</option>
                  <option value="CRE">Mới tạo (CRE)</option>
                  <option value="HRO">Lệnh SC (HRO)</option>
                  <option value="INGA">Đang sửa (INGA)</option>
                  <option value="RPRD">Sửa xong (RPRD)</option>
                  <option value="CEND">KCS xong (CEND)</option>
                  <option value="PAID">Đã thanh toán (PAID)</option>
                  <option value="FNS">Hoàn tất (FNS)</option>
                </select>
              </div>
              <button type="button" className="btn sm" onClick={() => { setRoPage(1); loadRoQueue(1, roPageSize, roFilters) }}>
                Lọc RO Tablet
              </button>
              <button type="button" className="btn gray sm" onClick={() => {
                const empty = { keyword: '', status: '' }
                setRoFilters(empty); setRoPage(1); loadRoQueue(1, roPageSize, empty)
              }}>
                Làm mới
              </button>
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Số RO</th>
                    <th>Biển số / Model</th>
                    <th>Khách hàng</th>
                    <th>CVDV / KTV</th>
                    <th>Vào xưởng</th>
                    <th>Trạng thái</th>
                    <th>Tạm dừng Tablet</th>
                    <th className="right">Tổng tiền</th>
                    <th>Điều khiển Tablet</th>
                  </tr>
                </thead>
                <tbody>
                  {roLoading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải danh sách RO...</td></tr>}
                  {!roLoading && roRows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Không có lệnh sửa chữa nào.</td></tr>}
                  {!roLoading && roRows.map(r => {
                    const isPaused = r.flagPause === '1'
                    const locked = r.status === 'FNS' || r.status === 'REJ'
                    return (
                      <tr key={r.roID} className="clickable" data-no-row-detail="true" onDoubleClick={() => setRoDetail(r)} title="Nhấp đúp để xem chi tiết">
                        <td className="mono"><b>{r.roNo}</b><div className="muted" style={{ fontSize: 11 }}>{r.dealerCode}</div></td>
                        <td><b>{r.plateNo || '—'}</b><div className="muted" style={{ fontSize: 11 }}>{r.modelName || r.frameNo || ''}</div></td>
                        <td>{r.cusName || '—'}</td>
                        <td>{r.serviceAdvisor || '—'}<div className="muted" style={{ fontSize: 11 }}>{r.technician || 'Chưa gán KTV'}</div></td>
                        <td>{fmtDate(r.intakeAt)}</td>
                        <td><StatusBadge value={r.status} text={r.statusName} /></td>
                        <td>
                          <span className={`badge ${isPaused ? 'warning' : 'success'}`}>
                            {isPaused ? 'Đang tạm dừng (1)' : 'Đang vận hành (0)'}
                          </span>
                        </td>
                        <td className="right"><b>{fmtMoney(r.totalAfterVat ?? 0)}</b></td>
                        <td>
                          <div className="row" style={{ gap: 4, flexWrap: 'wrap' }}>
                            <button
                              type="button"
                              disabled={locked}
                              className={`btn xs ${isPaused ? 'success' : 'warning'}`}
                              onClick={() => isPaused ? handleTogglePause(r, 'Tiếp tục từ Workshop Tablet') : setPauseModal({ row: r, note: '' })}
                            >
                              {isPaused ? '▶ Tiếp tục RO' : '⏸ Tạm dừng RO'}
                            </button>
                            <select
                              aria-label={`Chuyển trạng thái ${r.roNo}`}
                              value=""
                              disabled={!r.nextStatus?.length}
                              onChange={e => handleStageChange(r, e.target.value)}
                              style={{ width: 'auto', padding: '2px 6px', fontSize: 11 }}
                            >
                              <option value="">Chuyển bước...</option>
                              {(r.nextStatus || []).map(s => <option key={s.code} value={s.code}>→ {s.name}</option>)}
                            </select>
                            <button
                              type="button"
                              disabled={locked}
                              className="btn ghost xs"
                              onClick={() => handleCreateRequisition(r)}
                            >
                              + YC Xuất kho
                            </button>
                          </div>
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
            <Pager
              page={roPage}
              pageSize={roPageSize}
              total={roTotal}
              onPage={setRoPage}
              onPageSize={s => { setRoPageSize(s); setRoPage(1) }}
            />
          </>
        )}

        {/* TAB 3: TABLET BI REPORTS & MASTER LISTS */}
        {section === 'tab-reports' && (
          <>
            <div className="filter-bar">
              <div className="f-item" style={{ minWidth: 260 }}>
                <label>Báo cáo Tablet</label>
                <select value={rptSlug} onChange={e => setRptSlug(e.target.value)}>
                  {TAB_REPORTS.map(r => <option key={r.key} value={r.key}>{r.label}</option>)}
                </select>
              </div>
              {rptSlug === 'rpt-ro-revenue-by-report-type' && (
                <div className="f-item">
                  <label>Nhóm kỳ báo cáo</label>
                  <select value={rptType} onChange={e => setRptType(e.target.value)}>
                    <option value="MONTH">Theo Tháng (MONTH)</option>
                    <option value="DAY">Theo Ngày (DAY)</option>
                    <option value="ROTYPE">Theo Loại RO (ROTYPE)</option>
                    <option value="EXPENSE">Theo Loại chi phí (EXPENSE)</option>
                  </select>
                </div>
              )}
              <button type="button" className="btn sm" onClick={() => loadTabReport(rptSlug, rptType)}>Tải báo cáo Tablet</button>
            </div>

            <div className="table-wrap" style={{ marginBottom: 14 }}>
              <table>
                <thead>
                  <tr>
                    {(rptRows.length > 0 ? Object.keys(rptRows[0]) : ['Kết quả']).map(c => <th key={c}>{c}</th>)}
                  </tr>
                </thead>
                <tbody>
                  {rptLoading && <tr><td colSpan={6} className="center muted" style={{ padding: 16 }}>Đang tổng hợp báo cáo Tablet...</td></tr>}
                  {!rptLoading && rptRows.length === 0 && <tr><td colSpan={6} className="center muted" style={{ padding: 16 }}>Chưa có dữ liệu phát sinh trong kỳ báo cáo.</td></tr>}
                  {!rptLoading && rptRows.map((row, idx) => (
                    <tr key={idx} className="clickable" data-no-row-detail="true" onDoubleClick={() => setRptDetail(row)} title="Nhấp đúp để xem chi tiết">
                      {Object.entries(row).map(([k, v]) => (
                        <td key={k} className={typeof v === 'number' ? 'right' : ''}>
                          {typeof v === 'number' ? v.toLocaleString('vi-VN') : String(v ?? '—')}
                        </td>
                      ))}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="kpi-grid">
              <div className="kpi">
                <div className="kpi-label">Video hướng dẫn Tablet</div>
                <div className="kpi-val">{tabAssets.videos.length} mục</div>
                <div className="muted" style={{ fontSize: 12, marginTop: 4 }}>
                  {tabAssets.videos.slice(0, 2).map(x => x.filePathVideoName || x.filePathVideoCode).join(' · ') || 'Đã sẵn sàng đồng bộ'}
                </div>
              </div>
              <div className="kpi">
                <div className="kpi-label">Sơ đồ kiểm tra 360°</div>
                <div className="kpi-val">{tabAssets.images.length} mẫu</div>
                <div className="muted" style={{ fontSize: 12, marginTop: 4 }}>
                  {tabAssets.images.slice(0, 2).map(x => `${x.modelCode || ''} (${x.receptionFAudType || ''})`).join(' · ') || 'Đã sẵn sàng đồng bộ'}
                </div>
              </div>
              <div className="kpi">
                <div className="kpi-label">Mã lỗi tiếp nhận Tablet</div>
                <div className="kpi-val">{tabAssets.errors.length} mã</div>
                <div className="muted" style={{ fontSize: 12, marginTop: 4 }}>
                  {tabAssets.errors.slice(0, 2).map(x => `${x.errorCode}: ${x.errorName}`).join(' · ') || 'Đã sẵn sàng đồng bộ'}
                </div>
              </div>
            </div>
          </>
        )}
      </div>

      {pauseModal && (
        <Modal
          title={`Tạm dừng lệnh sửa chữa — ${pauseModal.row.roNo}`}
          onClose={() => setPauseModal(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setPauseModal(null)}>Hủy</button>
              <button type="button" className="btn warning" onClick={() => handleTogglePause(pauseModal.row, pauseModal.note)}>Xác nhận Tạm dừng</button>
            </>
          }
        >
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div className="muted">Biển số: <b>{pauseModal.row.plateNo}</b> · Khách hàng: <b>{pauseModal.row.cusName}</b></div>
            <div>
              <label>Lý do tạm dừng trên Tablet</label>
              <input
                value={pauseModal.note}
                onChange={e => setPauseModal(p => ({ ...p, note: e.target.value }))}
                placeholder="VD: Chờ phụ tùng phát sinh / Chờ KH xác nhận báo giá..."
              />
            </div>
          </div>
        </Modal>
      )}

      {roDetail && (
        <Modal title={`Chi tiết RO — ${roDetail.roNo}`} onClose={() => setRoDetail(null)}
          footer={<button type="button" className="btn gray" onClick={() => setRoDetail(null)}>Đóng</button>}>
          <KvList data={roDetail} />
        </Modal>
      )}
      {rptDetail && (
        <Modal title="Chi tiết dòng báo cáo" onClose={() => setRptDetail(null)}
          footer={<button type="button" className="btn gray" onClick={() => setRptDetail(null)}>Đóng</button>}>
          <KvList data={rptDetail} />
        </Modal>
      )}

      {confirmUi}
      {sbModal && (
        <StockBalanceEditModal
          mode={sbModal.mode}
          initial={sbModal.row}
          onClose={() => setSbModal(null)}
          onSaved={(text) => {
            setSbModal(null)
            flash(true, text)
            loadStockBalance(sbPage, sbPageSize, sbFilters)
          }}
        />
      )}
    </div>
  )
}

function KvList({ data }) {
  return (
    <div className="form-grid">
      {Object.entries(data).filter(([, v]) => v == null || typeof v !== 'object').map(([k, v]) => (
        <div key={k}><label>{k}</label><div><b>{String(v ?? '—')}</b></div></div>
      ))}
    </div>
  )
}

function StockBalanceEditModal({ mode, initial, onClose, onSaved }) {
  const [form, setForm] = useState({
    partID: initial.partID || '',
    dealerCode: initial.dealerCode || 'VNN054',
    partCode: initial.partCode || '',
    vieName: initial.vieName || '',
    unit: initial.unit || 'cái',
    locationCode: initial.locationCode || '',
    locationName: initial.locationName || '',
    inStockQuantity: initial.inStockQuantity ?? 0,
    stockOutQuantity: initial.stockOutQuantity ?? 0,
    price: initial.price ?? 0,
    vat: initial.vat ?? 10
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault()
    setErr('')
    setSaving(true)
    try {
      const payload = {
        partID: form.partID ? Number(form.partID) : undefined,
        dealerCode: form.dealerCode,
        partCode: form.partCode,
        vieName: form.vieName,
        unit: form.unit,
        locationCode: form.locationCode,
        locationName: form.locationName,
        inStockQuantity: Number(form.inStockQuantity),
        stockOutQuantity: Number(form.stockOutQuantity),
        price: Number(form.price),
        vat: Number(form.vat)
      }
      if (mode === 'create') {
        await api.stockBalanceCreate(payload)
        onSaved(`Đã thêm / cập nhật tồn kho ${form.partCode}!`)
      } else {
        await api.stockBalanceUpdate(payload)
        onSaved(`Đã cập nhật tồn kho ${form.partCode}!`)
      }
    } catch (ex) {
      setErr(ex.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      title={mode === 'create' ? 'Thêm / Cân đối tồn kho phụ tùng' : `Cập nhật tồn kho — ${form.partCode}`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="sb-edit-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu cân đối tồn kho'}
          </button>
        </>
      }
    >
      <form id="sb-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div>
            <label>Mã phụ tùng *</label>
            <input required readOnly={mode === 'edit'} value={form.partCode} onChange={e => setForm(p => ({ ...p, partCode: e.target.value }))} />
          </div>
          <div>
            <label>Tên phụ tùng *</label>
            <input required value={form.vieName} onChange={e => setForm(p => ({ ...p, vieName: e.target.value }))} />
          </div>
          <div>
            <label>Đơn vị tính</label>
            <input value={form.unit} onChange={e => setForm(p => ({ ...p, unit: e.target.value }))} />
          </div>
          <div>
            <label>Mã vị trí kho</label>
            <input value={form.locationCode} onChange={e => setForm(p => ({ ...p, locationCode: e.target.value }))} placeholder="VD: KHO-A1" />
          </div>
          <div>
            <label>Tồn kho vật lý *</label>
            <input type="number" step="any" min="0" required value={form.inStockQuantity} onChange={e => setForm(p => ({ ...p, inStockQuantity: e.target.value }))} />
          </div>
          <div>
            <label>SL đang giữ / xuất</label>
            <input type="number" step="any" min="0" value={form.stockOutQuantity} onChange={e => setForm(p => ({ ...p, stockOutQuantity: e.target.value }))} />
          </div>
          <div>
            <label>Đơn giá bán (VNĐ)</label>
            <input type="number" step="any" min="0" value={form.price} onChange={e => setForm(p => ({ ...p, price: e.target.value }))} />
          </div>
          <div>
            <label>Thuế VAT (%)</label>
            <input type="number" step="any" min="0" max="100" value={form.vat} onChange={e => setForm(p => ({ ...p, vat: e.target.value }))} />
          </div>
        </div>
      </form>
    </Modal>
  )
}
