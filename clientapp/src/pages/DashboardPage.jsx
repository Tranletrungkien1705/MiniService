/**
 * DashboardPage.jsx — Bảng điều hành tổng quan Xưởng Dịch vụ Hyundai Service Workshop Pro.
 * Hiển thị: KPI điều hành, Biểu đồ cột doanh thu/lượt RO 12 tháng, Biểu đồ Donut pipeline trạng thái RO,
 * Hàng đợi xe trong xưởng thời gian thực, và Bảng tổng hợp theo kỳ DAY/MONTH/QUARTER/YEAR.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, fmtMoney, fmtNum, getSession } from '../api'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { Flash, PickerField, StatusBadge } from '../components/UiKit'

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
  const [dealerCode, setDealerCode] = useState(sess?.dealerCode || 'VNN054')
  const [summary, setSummary] = useState(null)
  const [canon, setCanon] = useState(null)
  const [inv, setInv] = useState(null)
  const [roQueue, setRoQueue] = useState([])
  const [barMode, setBarMode] = useState('revenue') // 'revenue' | 'count'
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(true)

  /** Tải đồng thời số liệu tổng hợp, báo cáo kỳ, kho phụ tùng và danh sách RO xưởng. */
  const loadAll = async (dc = dealerCode) => {
    setLoading(true); setErr('')
    try {
      const [l, c, iv, ros] = await Promise.allSettled([
        api.dashboardSummary(),
        api.dashboardCanonical(dc),
        api.inventoryDashboard(),
        api.roSearch({ dealerCode: dc === 'ALL' || dc === 'HTC' ? '' : dc, ft_PageIndex: 0, ft_PageSize: 120 }),
      ])
      if (l.status === 'fulfilled') setSummary(l.value)
      if (c.status === 'fulfilled') setCanon(c.value?.data || null)
      if (iv.status === 'fulfilled') setInv(iv.value)
      if (ros.status === 'fulfilled') setRoQueue(ros.value?.items || [])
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
      { label: 'Chờ tiếp nhận / PT (WAIT)', value: counts.WAIT, color: '#f59e0b' },
      { label: 'Đang sửa chữa (RPR)', value: counts.RPR, color: '#0369a1' },
      { label: 'Đã xong việc (RPRD)', value: counts.RPRD, color: '#0ea5e9' },
      { label: 'Kiểm tra cuối (CEND)', value: counts.CEND, color: '#6366f1' },
      { label: 'Đã thanh toán (PAID)', value: counts.PAID, color: '#10b981' },
      { label: 'Hoàn tất giao xe (FNS)', value: counts.FNS, color: '#059669' },
    ]
  }, [roQueue, summary])

  const monthRow = listD.find(x => x.type === 'MONTH')
  const monthRevenue = monthRow?.totalAmount ?? summary?.revenueMonth ?? 0

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">
              <Icon name="dashboard" size={18} />
              Bảng điều hành Xưởng Dịch vụ 3S
            </h2>
            <div className="muted">Giám sát công suất khoang sửa chữa, tiến độ lệnh sửa chữa (RO), tồn kho phụ tùng và doanh thu theo thời gian thực.</div>
          </div>
          <div className="row" style={{ alignItems: 'flex-end' }}>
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
            <div className="kpi-sub"><span>Quản lý Lệnh SC (Ser_RO)</span><span className="delta-up">Mở</span></div>
          </Link>

          <Link to="/repair-orders" className="kpi" style={{ textDecoration: 'none' }}>
            <div className="kpi-top">
              <span className="kpi-label">Xe đang sửa trong xưởng</span>
              <span className="kpi-icon"><Icon name="wrench" size={16} /></span>
            </div>
            <div className="kpi-val">{fmtNum(summary?.inGarage ?? 0)}</div>
            <div className="kpi-sub"><span>Theo dõi tiến độ khoang</span><span className="pill">RPR</span></div>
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
                {barMode === 'revenue' ? 'Doanh thu dịch vụ & phụ tùng theo tháng (đơn vị: triệu đồng)' : 'Sản lượng lượt xe hoàn thành (RO) theo tháng'}
              </div>
            </div>
            <div className="tabs" style={{ marginBottom: 0 }}>
              <button type="button" className={`tab-btn ${barMode === 'revenue' ? 'active' : ''}`} onClick={() => setBarMode('revenue')}>
                Doanh thu (Tr đ)
              </button>
              <button type="button" className={`tab-btn ${barMode === 'count' ? 'active' : ''}`} onClick={() => setBarMode('count')}>
                Lượt xe (RO)
              </button>
            </div>
          </div>
          <EnterpriseBarChart
            data={barData}
            height={225}
            valueFmt={v => barMode === 'revenue' ? `${v.toLocaleString('vi-VN')} triệu đ` : `${v} RO`}
            topLabelFmt={v => barMode === 'revenue' ? `${v}M` : `${v}`}
          />
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title">Pipeline Trạng thái Lệnh SC</h3>
              <div className="muted">Phân bổ WAIT · RPR · RPRD · CEND · PAID · FNS</div>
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
                <tr key={r.roID}>
                  <td className="mono"><b>{r.roNo}</b></td>
                  <td className="mono"><b>{r.plateNo}</b></td>
                  <td>{r.cusName}</td>
                  <td>{r.modelName || '—'}</td>
                  <td style={{ maxWidth: 280, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{r.cusRequest || '—'}</td>
                  <td className="right mono"><b>{fmtMoney(r.totalAfterVat)}</b></td>
                  <td><StatusBadge value={r.status} text={`${r.status} · ${r.statusName}`} /></td>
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
                <tr key={i}>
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
                <tr key={i}>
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
    </div>
  )
}
