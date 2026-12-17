/**
 * DashboardPage.jsx — Bảng điều hành tổng quan Xưởng Dịch vụ Hyundai Service Workshop Pro.
 * Hiển thị: KPI điều hành, Biểu đồ cột doanh thu/lượt RO 12 tháng, Biểu đồ Donut pipeline trạng thái RO,
 * Hàng đợi xe trong xưởng thời gian thực, và Bảng tổng hợp theo kỳ DAY/MONTH/QUARTER/YEAR.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx, fmtMoney, fmtNum, getSession, roStatusLabel } from '../api'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { Flash, Modal, PickerField, StatusBadge } from '../components/UiKit'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui'

/**
 * Chuẩn hóa mã trạng thái RO về 6 giai đoạn pipeline chuẩn trên biểu đồ Donut.
 * @param {string} rawStatus
 * @returns {'WAIT'|'RPR'|'RPRD'|'CEND'|'PAID'|'FNS'|'OTHER'}
 */
function mapRoStage(rawStatus = '') {
  const s = String(rawStatus).toUpperCase()
  if (['CRE', 'PRT', 'HRO', 'W4P', 'HPA', 'WAIT', 'PNDG', 'NORE'].includes(s)) return 'WAIT'
  if (['INGA', 'RPR'].includes(s)) return 'RPR'
  if (s === 'RPRD') return 'RPRD'
  if (s === 'CEND') return 'CEND'
  if (s === 'PAID') return 'PAID'
  if (s === 'FNS') return 'FNS'
  return 'OTHER'
}

export default function DashboardPage() {
  const sess = getSession()
  const navigate = useNavigate()
  const [dealerCode, setDealerCode] = useState(sess?.dealerCode || 'VNN054')
  const [summary, setSummary] = useState(null)
  const [canon, setCanon] = useState(null)
  const [inv, setInv] = useState(null)
  const [roQueue, setRoQueue] = useState([])
  const [apps, setApps] = useState([])
  const [warranties, setWarranties] = useState([])
  const [stockOuts, setStockOuts] = useState([])
  const [barMode, setBarMode] = useState('revenue') // 'revenue' | 'count'
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(true)
  const [exporting, setExporting] = useState('')
  const [roPreview, setRoPreview] = useState(null) // { row, detail }
  const [periodPreview, setPeriodPreview] = useState(null) // { title, item, kind }

  const openRoQuickModal = async (r) => {
    setRoPreview({ row: r, detail: null })
    try {
      const d = await api.roGet(r.roID)
      setRoPreview({ row: r, detail: d })
    } catch (e) { setErr(e?.message || 'Không thể tải chi tiết RO') }
  }

  /** Tải đồng thời số liệu tổng hợp, báo cáo kỳ, kho phụ tùng và danh sách RO xưởng. */
  const loadAll = async (dc = dealerCode) => {
    setLoading(true); setErr('')
    try {
      const dcParam = dc === 'ALL' || dc === 'HTC' ? '' : dc
      const [l, c, iv, ros, ap, wr, so] = await Promise.allSettled([
        api.dashboardSummary(),
        api.dashboardCanonical(dc),
        api.inventoryDashboard(),
        api.roSearch({ dealerCode: dcParam, ft_PageIndex: 0, ft_PageSize: 120 }),
        api.appSearch({ dealerCode: dcParam, ft_PageIndex: 0, ft_PageSize: 100 }),
        api.warSearch({ dealerCode: dcParam, ft_PageIndex: 0, ft_PageSize: 100 }),
        api.stockOutSearch({ dealerCode: dcParam, ft_PageIndex: 0, ft_PageSize: 100 }),
      ])
      if (l.status === 'fulfilled') setSummary(l.value)
      if (c.status === 'fulfilled') setCanon(c.value?.data || null)
      if (iv.status === 'fulfilled') setInv(iv.value)
      if (ros.status === 'fulfilled') setRoQueue(ros.value?.items || [])
      if (ap.status === 'fulfilled') setApps(ap.value?.items || [])
      if (wr.status === 'fulfilled') setWarranties(wr.value?.items || [])
      if (so.status === 'fulfilled') setStockOuts(so.value?.items || [])
      if (l.status === 'rejected' && c.status === 'rejected') {
        setErr(c.reason?.message || l.reason?.message || 'Lỗi tải dữ liệu bảng điều hành')
      }
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { loadAll(dealerCode) }, [])

  const listD = canon?.list_Dashboard || []
  const listM = canon?.list_Dashboard_Month || []

  // Dữ liệu biểu đồ cột 12 tháng (Doanh thu triệu đ hoặc Số lượt RO hoàn thành)
  const barData = useMemo(() => {
    return listM.map(m => ({
      label: m.monthCode || m.dateMonth,
      value: barMode === 'revenue'
        ? Math.round((Number(m.totalAmount) || 0) / 1_000_000 * 10) / 10
        : (Number(m.qtyROFinished) || 0),
      color: barMode === 'revenue' ? 'var(--brand)' : 'var(--accent)',
    }))
  }, [listM, barMode])

  // Dữ liệu biểu đồ Donut phân bổ 6 trạng thái Pipeline RO: WAIT/RPR/RPRD/CEND/PAID/FNS
  const donutSlices = useMemo(() => {
    const counts = { WAIT: 0, RPR: 0, RPRD: 0, CEND: 0, PAID: 0, FNS: 0 }
    if (roQueue.length > 0) {
      for (const r of roQueue) {
        const st = mapRoStage(r.status)
        if (counts[st] !== undefined) counts[st] += 1
      }
    } else if (summary?.byStatus?.length) {
      for (const s of summary.byStatus) {
        const st = mapRoStage(s.statusCode || s.statusText)
        if (counts[st] !== undefined) counts[st] += Number(s.count || 0)
      }
    }
    return [
      { label: 'Chờ tiếp nhận / phụ tùng', value: counts.WAIT, color: '#f59e0b' },
      { label: 'Đang sửa chữa', value: counts.RPR, color: '#0369a1' },
      { label: 'Hoàn tất sửa chữa', value: counts.RPRD, color: '#0ea5e9' },
      { label: 'Đã kiểm tra chất lượng', value: counts.CEND, color: '#6366f1' },
      { label: 'Đã thanh toán', value: counts.PAID, color: '#10b981' },
      { label: 'Hoàn tất giao xe', value: counts.FNS, color: '#059669' },
    ]
  }, [roQueue, summary])

  const monthRow = listD.find(x => x.type === 'MONTH')
  const monthRevenue = monthRow?.totalAmount ?? summary?.revenueMonth ?? 0

  // Xuất đúng số liệu tổng hợp Bảng điều hành đang hiển thị (KPI + tổng hợp theo kỳ + 12 tháng), không phải danh sách RO
  const dashExport = useMemo(() => {
    const buildPayload = (ext) => {
      const columns = ['Nhóm', 'Chỉ tiêu / Kỳ', 'Đại lý', 'Lượt tạo RO', 'Lượt giao xe', 'DT Công (VAT)', 'DT Phụ tùng (VAT)', 'Tổng doanh thu', 'Mục tiêu LDV', '% Đạt']
      const dc = dealerCode || 'Tất cả'
      const kpiRows = [
        ['Chỉ số điều hành', 'Lệnh sửa chữa đang mở', dc, summary?.openRO ?? 0, '', '', '', '', '', ''],
        ['Chỉ số điều hành', 'Xe đang sửa trong xưởng', dc, '', summary?.inGarage ?? 0, '', '', '', '', ''],
        ['Chỉ số điều hành', 'Hoàn thành & giao hôm nay', dc, '', summary?.doneToday ?? 0, '', '', '', '', ''],
        ['Chỉ số điều hành', 'Doanh thu dịch vụ tháng', dc, '', '', '', '', monthRevenue ?? 0, '', ''],
        ['Chỉ số điều hành', 'Phụ tùng / Cảnh báo tồn thấp', dc, inv?.parts ?? 0, inv?.lowStock ?? 0, '', '', inv?.stockValue ?? 0, '', '']
      ]
      const stageRows = donutSlices.map(s => ['Phân bổ trạng thái RO', s.label, dc, s.value, '', '', '', '', '', ''])
      const periodRows = listD.map(x => ['Tổng hợp theo kỳ', x.type || '', x.dealerCode || dc, x.qtyROCreated ?? 0, x.qtyROFinished ?? 0, x.totalAmountServiceVAT ?? 0, x.totalAmountPartVAT ?? 0, x.totalAmount ?? 0, x.targetLDV ?? 0, x.targetPercentLDV ?? 0])
      const monthRows = listM.map(x => ['Doanh thu 12 tháng', x.monthCode || x.dateMonth || '', x.dealerCode || dc, '', x.qtyROFinished ?? 0, '', x.totalAmountPartQuoteVAT ?? 0, x.totalAmount ?? 0, x.targetLDV ?? 0, ''])
      return {
        title: `Báo cáo tổng hợp Bảng điều hành Xưởng Dịch vụ — Đại lý: ${dc}`,
        sheetName: 'TongHopDieuHanh',
        fileName: 'MiniService-BaoCao-TongHop',
        columns,
        rows: [...kpiRows, ...stageRows, ...periodRows, ...monthRows],
        ext
      }
    }
    return {
      title: 'Điều hành Xưởng Dịch vụ 3S',
      fileNameBase: 'MiniService-BaoCao-TongHop',
      onExportExcel: () => exportTableXlsx(buildPayload('xlsx')),
      onExportPdf: () => exportTablePdf(buildPayload('pdf'))
    }
  }, [dealerCode, summary, inv, monthRevenue, donutSlices, listD, listM])
  useVinaPageExport(dashExport, [dashExport])

  const workflowSteps = useMemo(() => {
    const pendingApps = apps.filter(a => ['1', '2', '5'].includes(String(a.appStatus || ''))).length
    const waitRos = roQueue.filter(r => mapRoStage(r.status) === 'WAIT').length
    const inRepair = roQueue.filter(r => mapRoStage(r.status) === 'RPR').length || Number(summary?.inGarage || 0)
    const qcQueue = roQueue.filter(r => ['RPRD', 'CEND'].includes(mapRoStage(r.status))).length
    const pendingWar = warranties.filter(w => ['PEND', 'SENT'].includes(String(w.status || '').toUpperCase())).length
    const billingQueue = roQueue.filter(r => ['CEND', 'PAID'].includes(mapRoStage(r.status))).length
    const finishedCount = roQueue.filter(r => mapRoStage(r.status) === 'FNS').length || Number(summary?.doneToday || 0)
    const lowStock = Number(inv?.lowStock || 0)
    const openRoTotal = waitRos || Number(summary?.openRO || 0)

    return [
      {
        id: 'msv-b1',
        stepNo: 1,
        phase: 'input',
        title: 'Tiếp nhận Đặt hẹn & Khách xe',
        subtitle: 'Check-in lịch hẹn dịch vụ, tra cứu hồ sơ xe & tiếp nhận yêu cầu khách hàng.',
        role: 'Cố vấn DV',
        count: apps.length,
        countLabel: pendingApps > 0 ? `(${pendingApps} chờ)` : 'lịch hẹn',
        status: pendingApps > 0 ? 'warn' : 'ok',
        route: '/appointments',
        passLabel: 'Mở Lệnh SC',
        passRoute: '/repair-orders',
        failLabel: 'Kiểm tra Triệu hồi',
        failRoute: '/recalls',
      },
      {
        id: 'msv-b2',
        stepNo: 2,
        phase: 'input',
        title: 'Mở Lệnh sửa chữa & Báo giá',
        subtitle: 'Lập Lệnh sửa chữa, kê công việc, phụ tùng & chốt báo giá dịch vụ.',
        role: 'Cố vấn DV',
        count: openRoTotal,
        countLabel: 'lệnh đang mở',
        status: waitRos > 0 ? 'warn' : 'ok',
        route: '/repair-orders',
        passLabel: 'Điều phối Khoang',
        passRoute: '/workshop-tablet-stock?section=tablet',
        failLabel: 'Khóa RO / Triệu hồi',
        failRoute: '/recalls',
      },
      {
        id: 'msv-b3',
        stepNo: 3,
        phase: 'process',
        title: 'Phân công Khoang & Kỹ thuật viên',
        subtitle: 'Điều phối khoang sửa chữa, phân công Kỹ thuật viên & theo dõi tiến độ Xưởng.',
        role: 'Điều phối',
        count: inRepair,
        countLabel: 'xe tại khoang',
        status: 'ok',
        route: '/workshop-tablet-stock?section=tablet',
      },
      {
        id: 'msv-b4',
        stepNo: 4,
        phase: 'process',
        title: 'Xuất Phụ tùng & Vật tư Xưởng',
        subtitle: 'Lĩnh vật tư theo lệnh sửa chữa, kiểm soát tồn khả dụng & cảnh báo thiếu kho.',
        role: 'Kho PT',
        count: stockOuts.length || Number(inv?.parts || 0),
        countLabel: lowStock > 0 ? `(${lowStock} thiếu)` : 'phiếu xuất PT',
        status: lowStock > 0 ? 'danger' : 'ok',
        route: '/inventory-stock?tab=stockout',
        passLabel: 'Nghiệm thu KCS',
        passRoute: '/warranty',
        failLabel: 'Nhập bù Kho PT',
        failRoute: '/inventory-stock?tab=stockin',
      },
      {
        id: 'msv-b5',
        stepNo: 5,
        phase: 'approve',
        title: 'Kiểm tra Chất lượng (QC) & Bảo hành',
        subtitle: 'Nghiệm thu KCS (RPRD/CEND), đối chiếu ảnh QC & gửi yêu cầu bảo hành NPP.',
        role: 'KCS',
        count: qcQueue + pendingWar,
        countLabel: 'QC / bảo hành',
        status: qcQueue + pendingWar > 0 ? 'warn' : 'ok',
        route: '/warranty',
        passLabel: 'Quyết toán & Thu ngân',
        passRoute: '/catalog/ser-payment',
        failLabel: 'Xử lý Khiếu nại DV',
        failRoute: '/catalog/ser-order-complain',
      },
      {
        id: 'msv-b6',
        stepNo: 6,
        phase: 'finance',
        title: 'Quyết toán, Thu ngân & HĐĐT',
        subtitle: 'Xác nhận thanh toán lệnh sửa chữa, thu ngân & xuất chứng từ quyết toán.',
        role: 'Kế toán',
        count: billingQueue,
        countLabel: 'lệnh quyết toán',
        status: billingQueue > 0 ? 'warn' : 'ok',
        route: '/catalog/ser-payment',
        passLabel: 'Giao xe & BI 72h',
        passRoute: '/workshop-bi',
        failLabel: 'Công nợ Khách hàng',
        failRoute: '/catalog/ser-cus-debit-payment',
      },
      {
        id: 'msv-b7',
        stepNo: 7,
        phase: 'done',
        title: 'Giao xe, CSKH 72h & Báo cáo BI',
        subtitle: 'Bàn giao xe (FNS), khảo sát CSKH sau 72h & BI công suất Xưởng 3S.',
        role: 'Quản lý',
        count: finishedCount,
        countLabel: 'lượt giao xe',
        status: 'ok',
        route: '/workshop-bi',
      },
    ]
  }, [apps, roQueue, summary, inv, warranties, stockOuts])

  return (
    <div>
      <VinaWorkflowMap
        title="Bản đồ Luồng Xưởng Dịch vụ 3S — 7 Bước Chuẩn"
        subtitle="Lọc theo vai trò (Cố vấn DV, Điều phối, Kho PT, KCS, Kế toán, Quản lý) hoặc bấm trực tiếp từng bước để thao tác."
        steps={workflowSteps}
        activeStepId="msv-b2"
        onSelectStep={(step) => step?.route && navigate(step.route)}
      />

      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">
              <Icon name="dashboard" size={18} />
              Bảng điều hành Xưởng Dịch vụ 3S
            </h2>
            <div className="muted">Giám sát công suất khoang sửa chữa, tiến độ lệnh sửa chữa, tồn kho phụ tùng và doanh thu theo thời gian thực.</div>
          </div>
          <div className="row" style={{ alignItems: 'flex-end' }}>
            <Link to="/workshop-bi" className="btn ghost sm">
              <Icon name="chart" size={14} /> BI Công suất Xưởng
            </Link>
            <div style={{ minWidth: 220 }}>
              <PickerField label="Chi nhánh / Đại lý" type="dealer" value={dealerCode} onChange={setDealerCode} />
            </div>
            <button type="button" className="btn sm" onClick={() => loadAll(dealerCode)} disabled={loading}>
              {loading ? 'Đang đồng bộ...' : 'Làm mới số liệu'}
            </button>
          </div>
        </div>

        <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

        <div className="kpi-grid">
          <Link to="/repair-orders" className="kpi" style={{ textDecoration: 'none' }}>
            <div className="kpi-top">
              <span className="kpi-label">Lệnh sửa chữa đang mở</span>
              <span className="kpi-icon"><Icon name="order" size={16} /></span>
            </div>
            <div className="kpi-val">{fmtNum(summary?.openRO ?? 0)}</div>
            <div className="kpi-sub"><span>Quản lý Lệnh sửa chữa</span><span className="delta-up">Mở</span></div>
          </Link>

          <Link to="/repair-orders" className="kpi" style={{ textDecoration: 'none' }}>
            <div className="kpi-top">
              <span className="kpi-label">Xe đang sửa trong xưởng</span>
              <span className="kpi-icon"><Icon name="wrench" size={16} /></span>
            </div>
            <div className="kpi-val">{fmtNum(summary?.inGarage ?? 0)}</div>
            <div className="kpi-sub"><span>Theo dõi tiến độ khoang</span><span className="pill">Đang sửa</span></div>
          </Link>

          <Link to="/repair-orders" className="kpi" style={{ textDecoration: 'none' }}>
            <div className="kpi-top">
              <span className="kpi-label">Hoàn thành &amp; giao hôm nay</span>
              <span className="kpi-icon"><Icon name="car" size={16} /></span>
            </div>
            <div className="kpi-val">{fmtNum(summary?.doneToday ?? 0)}</div>
            <div className="kpi-sub"><span>Tổng xe quản lý: {fmtNum(summary?.cars ?? 0)}</span><span className="delta-up">Hôm nay</span></div>
          </Link>

          <Link to="/reports" className="kpi" style={{ textDecoration: 'none' }}>
            <div className="kpi-top">
              <span className="kpi-label">Doanh thu dịch vụ tháng</span>
              <span className="kpi-icon"><Icon name="finance" size={16} /></span>
            </div>
            <div className="kpi-val" style={{ color: 'var(--ok)' }}>{fmtMoney(monthRevenue)}</div>
            <div className="kpi-sub"><span>Trung tâm Báo cáo phân tích</span><span className="delta-up">Tháng</span></div>
          </Link>

          <Link to="/inventory-stock" className="kpi" style={{ textDecoration: 'none' }}>
            <div className="kpi-top">
              <span className="kpi-label">Phụ tùng &amp; cảnh báo tồn</span>
              <span className="kpi-icon"><Icon name="warehouse" size={16} /></span>
            </div>
            <div className="kpi-val">
              {fmtNum(inv?.parts ?? 0)}{' '}
              <span style={{ fontSize: 13, color: 'var(--err)', fontWeight: 700 }}>({fmtNum(inv?.lowStock ?? 0)} thấp)</span>
            </div>
            <div className="kpi-sub"><span>Giá trị kho: {fmtMoney(inv?.stockValue ?? 0)}</span></div>
          </Link>
        </div>
      </div>

      <div className="charts-grid">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title">Hiệu suất Dịch vụ 12 Tháng</h3>
              <div className="muted">
                {barMode === 'revenue' ? 'Doanh thu dịch vụ & phụ tùng theo tháng (đơn vị: triệu đồng)' : 'Sản lượng lượt xe hoàn thành theo tháng'}
              </div>
            </div>
            <div className="tabs" style={{ marginBottom: 0 }}>
              <button type="button" className={`tab-btn ${barMode === 'revenue' ? 'active' : ''}`} onClick={() => setBarMode('revenue')}>
                Doanh thu (Tr đ)
              </button>
              <button type="button" className={`tab-btn ${barMode === 'count' ? 'active' : ''}`} onClick={() => setBarMode('count')}>
                Lượt xe hoàn thành
              </button>
            </div>
          </div>
          <EnterpriseBarChart
            data={barData}
            height={225}
            valueFmt={v => barMode === 'revenue' ? `${v.toLocaleString('vi-VN')} triệu đ` : `${v} lượt xe`}
            topLabelFmt={v => barMode === 'revenue' ? `${v}M` : `${v}`}
          />
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title">Tiến trình Trạng thái Lệnh sửa chữa</h3>
              <div className="muted">Phân bổ theo 6 giai đoạn từ tiếp nhận đến giao xe</div>
            </div>
            <span className="pill">{dealerCode || 'Tất cả'}</span>
          </div>
          <EnterpriseDonutChart slices={donutSlices} size={168} centerLabel="Tổng RO" />
        </div>
      </div>

      <div className="card" style={{ marginTop: 18 }}>
        <div className="card-header">
          <div>
            <h3 className="card-title">Hàng đợi Khoang xưởng &amp; Lệnh sửa chữa gần nhất</h3>
            <div className="muted">Theo dõi trực tiếp các xe đang tiếp nhận, đang sửa chữa và chờ quyết toán tại xưởng</div>
          </div>
          <Link to="/repair-orders" className="btn ghost sm">Mở toàn bộ danh sách RO →</Link>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Số RO</th><th>Biển số</th><th>Khách hàng</th><th>Model xe</th><th>Yêu cầu dịch vụ</th>
                <th className="right">Tổng sau VAT</th><th>Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={7} rows={4} />}
              {!loading && roQueue.length === 0 && (
                <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có Lệnh sửa chữa nào trong đại lý đã chọn.</td></tr>
              )}
              {!loading && roQueue.slice(0, 8).map(r => (
                <tr key={r.roID} className="clickable" onDoubleClick={() => openRoQuickModal(r)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono"><b>{r.roNo}</b></td>
                  <td className="mono"><b>{r.plateNo}</b></td>
                  <td>{r.cusName}</td>
                  <td>{r.modelName || '—'}</td>
                  <td style={{ maxWidth: 280, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{r.cusRequest || '—'}</td>
                  <td className="right mono"><b>{fmtMoney(r.totalAfterVat)}</b></td>
                  <td><StatusBadge value={r.status} text={roStatusLabel(r.status, r.statusName)} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Tổng hợp Dịch vụ theo kỳ — Ngày / Tháng / Quý / Năm</h3>
          <span className="pill">Đại lý: {dealerCode || 'ALL'}</span>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Kỳ</th><th>Đại lý</th><th className="right">Lượt tạo RO</th><th className="right">Lượt giao xe</th>
                <th className="right">DT Công (VAT)</th><th className="right">DT Phụ tùng (VAT)</th>
                <th className="right">Tổng DT Dịch vụ</th><th className="right">Mục tiêu LDV</th><th className="right">% Đạt</th>
              </tr>
            </thead>
            <tbody>
              {listD.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 16 }}>Chưa có dữ liệu kỳ.</td></tr>}
              {listD.map((x, i) => (
                <tr key={i} className="clickable" onDoubleClick={() => setPeriodPreview({ title: `Chi tiết Tổng hợp Kỳ: ${x.type}`, kind: 'period', item: x })} title="Nhấp đúp để xem chi tiết">
                  <td className="mono"><b>{x.type}</b></td>
                  <td className="mono">{x.dealerCode}</td>
                  <td className="right tnum">{fmtNum(x.qtyROCreated)}</td>
                  <td className="right tnum">{fmtNum(x.qtyROFinished)}</td>
                  <td className="right tnum">{fmtMoney(x.totalAmountServiceVAT)}</td>
                  <td className="right tnum">{fmtMoney(x.totalAmountPartVAT)}</td>
                  <td className="right tnum"><b>{fmtMoney(x.totalAmount)}</b></td>
                  <td className="right tnum">{fmtNum(x.targetLDV)}</td>
                  <td className="right tnum">{x.targetPercentLDV ?? 0}%</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Bảng chi tiết sản lượng &amp; doanh thu 12 tháng</h3>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Tháng</th><th>Kỳ tháng</th><th>Đại lý</th>
                <th className="right">Mục tiêu LDV</th><th className="right">Thực tế LDV</th>
                <th className="right">Mục tiêu DT DVSC</th><th className="right">Thực tế Doanh thu</th><th className="right">DT PT ngoài VAT</th>
              </tr>
            </thead>
            <tbody>
              {listM.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 16 }}>Chưa có dữ liệu 12 tháng.</td></tr>}
              {listM.map((x, i) => (
                <tr key={i} className="clickable" onDoubleClick={() => setPeriodPreview({ title: `Chi tiết Sản lượng & Doanh thu Tháng ${x.monthCode}`, kind: 'month', item: x })} title="Nhấp đúp để xem chi tiết">
                  <td className="mono">{x.monthCode}</td>
                  <td className="mono">{x.dateMonth}</td>
                  <td className="mono">{x.dealerCode}</td>
                  <td className="right tnum">{fmtNum(x.targetLDV)}</td>
                  <td className="right tnum">{fmtNum(x.qtyROFinished)}</td>
                  <td className="right tnum">{fmtMoney(x.targetDTDVSC)}</td>
                  <td className="right tnum"><b>{fmtMoney(x.totalAmount)}</b></td>
                  <td className="right tnum">{fmtMoney(x.totalAmountPartQuoteVAT)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {roPreview && (
        <Modal
          title={`Lệnh sửa chữa ${roPreview.row.roNo} — ${roPreview.row.plateNo}`}
          size="wide"
          onClose={() => setRoPreview(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setRoPreview(null)}>Đóng</button>
              <button type="button" className="btn sm" onClick={() => { const id = roPreview.row.roID; setRoPreview(null); navigate(`/repair-orders?roId=${id}`) }}>
                Mở xử lý Lệnh RO →
              </button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Số RO / Trạng thái</span><span className="v"><span className="mono">{roPreview.row.roNo}</span> <StatusBadge value={roPreview.row.status} text={roStatusLabel(roPreview.row.status, roPreview.row.statusName)} /></span></div>
            <div className="dl-item"><span className="k">Biển số / Khách hàng</span><span className="v">{roPreview.row.plateNo} · {roPreview.row.cusName}</span></div>
            <div className="dl-item"><span className="k">Model / VIN</span><span className="v mono">{roPreview.row.modelName || '—'} · {roPreview.detail?.ser_RO?.frameNo || roPreview.row.frameNo || '—'}</span></div>
            <div className="dl-item"><span className="k">Tổng sau VAT</span><span className="v" style={{ color: 'var(--brand)' }}>{fmtMoney(roPreview.row.totalAfterVat)}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Yêu cầu dịch vụ</span><span className="v">{roPreview.row.cusRequest || '—'}</span></div>
          </div>
          {roPreview.detail && (
            <>
              <div className="section-h">Công việc &amp; Phụ tùng ({(roPreview.detail.lst_Ser_ROServiceItems?.length || 0)} CV · {(roPreview.detail.lst_Ser_ROPartItems?.length || 0)} PT)</div>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>Mã</th><th>Hạng mục</th><th className="right">SL</th><th className="right">Sau VAT</th></tr></thead>
                  <tbody>
                    {(roPreview.detail.lst_Ser_ROServiceItems || []).map(s => (
                      <tr key={`s_${s.itemID}`}><td className="mono">{s.serCode}</td><td>{s.serName}</td><td className="right">1</td><td className="right mono">{fmtMoney(s.afterVat)}</td></tr>
                    ))}
                    {(roPreview.detail.lst_Ser_ROPartItems || []).map(p => (
                      <tr key={`p_${p.itemID}`}><td className="mono">{p.partCode}</td><td>{p.vieName}</td><td className="right">{p.quantity}</td><td className="right mono">{fmtMoney(p.afterVat)}</td></tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </Modal>
      )}

      {periodPreview && (
        <Modal title={periodPreview.title} onClose={() => setPeriodPreview(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Đại lý</span><span className="v mono">{periodPreview.item.dealerCode || dealerCode}</span></div>
            <div className="dl-item"><span className="k">Kỳ / Tháng</span><span className="v mono">{periodPreview.item.type || periodPreview.item.monthCode}</span></div>
            <div className="dl-item"><span className="k">Mục tiêu LDV</span><span className="v">{fmtNum(periodPreview.item.targetLDV)} lượt</span></div>
            <div className="dl-item"><span className="k">RO Hoàn thành</span><span className="v">{fmtNum(periodPreview.item.qtyROFinished)} lượt</span></div>
            <div className="dl-item"><span className="k">Doanh thu Công (VAT)</span><span className="v">{fmtMoney(periodPreview.item.totalAmountServiceVAT)}</span></div>
            <div className="dl-item"><span className="k">Doanh thu Phụ tùng (VAT)</span><span className="v">{fmtMoney(periodPreview.item.totalAmountPartVAT ?? periodPreview.item.totalAmountPartQuoteVAT)}</span></div>
            <div className="dl-item"><span className="k">Tổng Doanh thu Dịch vụ</span><span className="v" style={{ color: 'var(--ok)' }}>{fmtMoney(periodPreview.item.totalAmount)}</span></div>
            <div className="dl-item"><span className="k">Tỷ lệ đạt mục tiêu</span><span className="v">{periodPreview.item.targetPercentLDV ?? 0}%</span></div>
          </div>
        </Modal>
      )}
    </div>
  )
}
