import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, fmtMoney, fmtNum, getSession } from '../api'
import { Flash, PickerField } from '../components/UiKit'

export default function DashboardPage() {
  const sess = getSession()
  const [dealerCode, setDealerCode] = useState(sess?.dealerCode || 'VNN054')
  const [legacy, setLegacy] = useState(null)
  const [canon, setCanon] = useState(null)
  const [inv, setInv] = useState(null)
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(true)

  const loadAll = async (dc = dealerCode) => {
    setLoading(true); setErr('')
    try {
      const [l, c, iv] = await Promise.allSettled([
        api.dashboardLegacy(),
        api.dashboardCanonical(dc),
        api.inventoryDashboard(),
      ])
      if (l.status === 'fulfilled') setLegacy(l.value)
      if (c.status === 'fulfilled') setCanon(c.value?.data || null)
      if (iv.status === 'fulfilled') setInv(iv.value)
      if (l.status === 'rejected' && c.status === 'rejected') {
        setErr(c.reason?.message || l.reason?.message || 'Lỗi tải dashboard')
      }
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { loadAll(dealerCode) }, [])

  const listD = canon?.list_Dashboard || []
  const listM = canon?.list_Dashboard_Month || []

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Tổng quan Xưởng Dịch vụ (Dashboard)</h2>
            <div className="muted">Số liệu thực thời gian thực từ <span className="mono">/api/v1/dashboard</span>, <span className="mono">/api/v1/ser-dashboard/dl</span> &amp; <span className="mono">/api/v1/inventory/dashboard</span></div>
          </div>
          <div className="row" style={{ alignItems: 'flex-end' }}>
            <div style={{ minWidth: 210 }}>
              <PickerField label="Đại lý (DealerCode)" type="dealer" value={dealerCode} onChange={setDealerCode} />
            </div>
            <button className="btn sm" onClick={() => loadAll(dealerCode)} disabled={loading}>
              {loading ? 'Đang tải...' : 'Tải lại số liệu'}
            </button>
          </div>
        </div>

        <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

        <div className="kpi-grid">
          <Link to="/repair-orders" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Lệnh sửa chữa đang mở</span>
            <span className="v">{fmtNum(legacy?.openRO ?? 0)}</span>
            <span className="s">Mở danh sách Ser_RO →</span>
          </Link>
          <Link to="/repair-orders" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Xe đang trong xưởng</span>
            <span className="v">{fmtNum(legacy?.inGarage ?? 0)}</span>
            <span className="s">Theo dõi tiến độ sửa chữa →</span>
          </Link>
          <Link to="/repair-orders" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Hoàn thành hôm nay</span>
            <span className="v">{fmtNum(legacy?.doneToday ?? 0)}</span>
            <span className="s">Xem RO đã giao →</span>
          </Link>
          <Link to="/reports" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Doanh thu dịch vụ tháng</span>
            <span className="v" style={{ color: 'var(--success)' }}>{fmtMoney(legacy?.revenueMonth ?? 0)}</span>
            <span className="s">Xem 52 Báo cáo Rpt* →</span>
          </Link>
          <Link to="/customers-cars" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Xe quản lý trong hệ thống</span>
            <span className="v">{fmtNum(legacy?.cars ?? 0)}</span>
            <span className="s">Khách hàng &amp; Xe →</span>
          </Link>
          <Link to="/inventory-stock" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Mã phụ tùng / Sắp hết</span>
            <span className="v">{fmtNum(inv?.parts ?? 0)} <span style={{ fontSize: 14, color: 'var(--danger)' }}>({fmtNum(inv?.lowStock ?? 0)} thấp)</span></span>
            <span className="s">Nhập / Xuất kho phụ tùng →</span>
          </Link>
          <Link to="/inventory-stock" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Giá trị tồn kho phụ tùng</span>
            <span className="v">{fmtMoney(inv?.stockValue ?? 0)}</span>
            <span className="s">Xuất hôm nay: {fmtNum(inv?.stockOutsToday ?? 0)} phiếu</span>
          </Link>
          <Link to="/appointments" className="kpi" style={{ textDecoration: 'none' }}>
            <span className="l">Đặt hẹn &amp; Bảo hành</span>
            <span className="v">Lịch hẹn · BH</span>
            <span className="s">Tiếp nhận đặt hẹn Ser_App →</span>
          </Link>
        </div>

        {legacy?.byStatus?.length > 0 && (
          <div style={{ marginTop: 6 }}>
            <div className="section-h">Phân bổ Lệnh sửa chữa theo trạng thái</div>
            <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
              {legacy.byStatus.map((s, idx) => (
                <span key={idx} className="pill">{s.statusText}: <b>{s.count}</b></span>
              ))}
            </div>
          </div>
        )}
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Tổng hợp Dịch vụ theo kỳ — DAY / MONTH / QUARTER / YEAR</h3>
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
                  <td className="right">{fmtNum(x.qtyROCreated)}</td>
                  <td className="right">{fmtNum(x.qtyROFinished)}</td>
                  <td className="right">{fmtMoney(x.totalAmountServiceVAT)}</td>
                  <td className="right">{fmtMoney(x.totalAmountPartVAT)}</td>
                  <td className="right"><b>{fmtMoney(x.totalAmount)}</b></td>
                  <td className="right">{fmtNum(x.targetLDV)}</td>
                  <td className="right">{x.targetPercentLDV ?? 0}%</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Biểu đồ số liệu 12 tháng gần nhất (Dashboard_Month)</h3>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Tháng</th><th>DateMonth</th><th>Đại lý</th>
                <th className="right">Target LDV</th><th className="right">Thực tế LDV</th>
                <th className="right">Target DT DVSC</th><th className="right">Thực tế Doanh thu</th><th className="right">DT PT ngoài VAT</th>
              </tr>
            </thead>
            <tbody>
              {listM.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 16 }}>Chưa có dữ liệu 12 tháng.</td></tr>}
              {listM.map((x, i) => (
                <tr key={i}>
                  <td className="mono">{x.monthCode}</td>
                  <td className="mono">{x.dateMonth}</td>
                  <td className="mono">{x.dealerCode}</td>
                  <td className="right">{fmtNum(x.targetLDV)}</td>
                  <td className="right">{fmtNum(x.qtyROFinished)}</td>
                  <td className="right">{fmtMoney(x.targetDTDVSC)}</td>
                  <td className="right"><b>{fmtMoney(x.totalAmount)}</b></td>
                  <td className="right">{fmtMoney(x.totalAmountPartQuoteVAT)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
