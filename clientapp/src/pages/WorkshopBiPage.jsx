import React, { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, downloadExportFile, fmtMoney, fmtNum, getSession } from '../api'
import { EnterpriseBarChart, Icon } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

// Chưa có dữ liệu thì để trống, không hiện 0% hay 100%.
const pct = v => (v == null ? '—' : `${v}%`)
const WORKSHOP_BI_FIELD_LABELS = {
  engineerKey: 'Mã kỹ thuật viên',
  engineerName: 'Họ tên kỹ thuật viên',
  jobTitle: 'Chức danh',
  dealerCode: 'Mã đại lý',
  roCount: 'Số lệnh sửa chữa',
  completedTasks: 'Công việc hoàn thành',
  stdManHours: 'Giờ công tiêu chuẩn',
  actManHours: 'Giờ công thực tế',
  efficiencyPct: 'Hiệu suất (%)',
  laborRevenue: 'Doanh thu công lao động',
  cavityId: 'ID khoang sửa chữa',
  cavityNo: 'Mã khoang sửa chữa',
  cavityName: 'Tên khoang sửa chữa',
  cavityType: 'Loại khoang',
  status: 'Trạng thái',
  assignedJobs: 'Số lệnh điều phối',
  inUseNow: 'Đang sử dụng'
}

export default function WorkshopBiPage() {
  const sess = getSession()
  const [dealerCode, setDealerCode] = useState(sess?.dealerCode || '')
  const [data, setData] = useState(null)
  const [detail, setDetail] = useState(null)
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [exporting, setExporting] = useState('')
  const [techPage, setTechPage] = useState(1)
  const [techPageSize, setTechPageSize] = useState(15)
  const [bayPage, setBayPage] = useState(1)
  const [bayPageSize, setBayPageSize] = useState(15)

  const load = async (dc = dealerCode) => {
    setLoading(true); setErr('')
    try {
      const r = await api.workshopBi(dc === 'ALL' ? '' : dc)
      setData(r)
      setTechPage(1)
      setBayPage(1)
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(dealerCode) }, [])

  const funnelData = (data?.stageFunnel || []).map(s => ({
    label: s.code,
    value: s.count,
    color: s.code === 'RJCT' ? '#dc2626' : s.code === 'FNS' ? '#059669' : '#0369a1'
  }))

  const techs = data?.technicians || []
  const techSlice = techs.slice((techPage - 1) * techPageSize, techPage * techPageSize)
  const bays = data?.bays || []
  const baySlice = bays.slice((bayPage - 1) * bayPageSize, bayPage * bayPageSize)
  const war = data?.warranty || {}

  const biExport = useMemo(() => ({
    title: 'Báo cáo Công suất Xưởng, Hiệu suất Kỹ thuật viên & Thu hồi Bảo hành',
    fileNameBase: 'MiniService-Workshop-BI',
    onExportExcel: () => downloadExportFile('/export/workshop-bi.xlsx', { dealerCode }, 'MiniService_Workshop_BI.xlsx'),
    onExportPdf: () => downloadExportFile('/export/workshop-bi.pdf', { dealerCode }, 'MiniService_Workshop_BI.pdf')
  }), [dealerCode])
  useVinaPageExport(biExport, [biExport])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title"><Icon name="chart" size={18} /> Báo cáo Công suất Xưởng, Hiệu suất Kỹ thuật viên &amp; Thu hồi Bảo hành</h2>
            <div className="muted">
              Phân tích 8 công đoạn Lệnh sửa chữa · Công suất khoang sửa chữa · Hiệu suất giờ công Kỹ thuật viên · Thu hồi bồi thường Bảo hành
            </div>
          </div>
          <div className="row" style={{ alignItems: 'flex-end' }}>
            <div style={{ minWidth: 200 }}>
              <PickerField label="Phạm vi Đại lý" type="dealer" value={dealerCode} onChange={setDealerCode} />
            </div>
            <button type="button" className="btn sm" onClick={() => load(dealerCode)} disabled={loading}>
              {loading ? 'Đang tính toán...' : 'Phân tích lại'}
            </button>
          </div>
        </div>

        <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

        <div className="kpi-grid">
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Tổng Lệnh sửa chữa / Đang trong xưởng</span><span className="kpi-icon"><Icon name="order" size={15} /></span></div>
            <div className="kpi-val">{fmtNum(data?.totalROs ?? 0)} <span style={{ fontSize: 13, color: 'var(--brand)' }}>({fmtNum(data?.activeWorkshopROs ?? 0)} đang xử lý)</span></div>
            <div className="kpi-sub"><span>Hoàn tất: {fmtNum(data?.finishedROs ?? 0)}</span><span>Hủy: {fmtNum(data?.rejectedROs ?? 0)}</span></div>
          </div>

          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Tỷ lệ sửa đạt ngay lần đầu</span><span className="kpi-icon"><Icon name="wrench" size={15} /></span></div>
            <div className="kpi-val" style={{ color: 'var(--ok)' }}>{pct(data?.firstTimeFixRatePct)}</div>
            <div className="kpi-sub"><span>Sửa đạt ngay lần đầu</span><span>Thời gian TB: {data?.avgCycleHours ?? 0} giờ</span></div>
          </div>

          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Giao xe đúng hẹn</span><span className="kpi-icon"><Icon name="car" size={15} /></span></div>
            <div className="kpi-val" style={{ color: 'var(--brand)' }}>{pct(data?.onTimeDeliveryPct)}</div>
            <div className="kpi-sub"><span>Tổng doanh thu đã QToán</span><b>{fmtMoney(data?.totalRevenueVnd ?? 0)}</b></div>
          </div>

          <Link to="/warranty" className="kpi" style={{ textDecoration: 'none' }}>
            <div className="kpi-top"><span className="kpi-label">Bồi thường Bảo hành &amp; HMC</span><span className="kpi-icon"><Icon name="shield" size={15} /></span></div>
            <div className="kpi-val" style={{ color: 'var(--ok)' }}>{war.oemApprovalRatePct ?? 0}%</div>
            <div className="kpi-sub"><span>Đã duyệt: {fmtMoney(war.approvedRecoveryAmount ?? 0)}</span><span>{war.totalClaims ?? 0} hồ sơ</span></div>
          </Link>
        </div>
      </div>

      <div className="charts-grid">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title">Phễu Thông lượng Lệnh Sửa Chữa 8 Công đoạn</h3>
              <div className="muted">Phân bổ từ Tiếp nhận (ING) đến Thanh toán (PAID) và Giao xe (FNS)</div>
            </div>
            <span className="pill">{data?.dealerScope || 'TẤT CẢ'}</span>
          </div>
          <EnterpriseBarChart data={funnelData} height={225} valueFmt={v => `${v} lệnh`} />
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <h3 className="card-title">Trạng thái Hồ sơ Bảo hành NPP / HMC</h3>
            <Link to="/warranty" className="btn ghost xs">Mở Bảo hành →</Link>
          </div>
          <div className="dl">
            <div className="dl-item"><span className="k">Khởi tạo (PEND)</span><span className="v">{fmtNum(war.pendingCount ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Đã gửi NPP (SENT)</span><span className="v">{fmtNum(war.sentNppCount ?? 0)}</span></div>
            <div className="dl-item"><span className="k">NPP Xác nhận (CONF)</span><span className="v">{fmtNum(war.confirmedCount ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Đã chấp thuận (ACCE)</span><span className="v" style={{ color: 'var(--ok)' }}>{fmtNum(war.approvedCount ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Yêu cầu bổ sung (REVERT)</span><span className="v" style={{ color: 'var(--warn)' }}>{fmtNum(war.revertedCount ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Từ chối (REJ)</span><span className="v" style={{ color: 'var(--err)' }}>{fmtNum(war.rejectedCount ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Tổng yêu cầu BH</span><span className="v mono">{fmtMoney(war.totalClaimedAmount ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Thu hồi đã duyệt</span><span className="v mono" style={{ color: 'var(--ok)' }}>{fmtMoney(war.approvedRecoveryAmount ?? 0)}</span></div>
          </div>
        </div>
      </div>

      <div className="card" style={{ marginTop: 18 }}>
        <div className="card-header">
          <div>
            <h3 className="card-title">Hiệu suất Kỹ thuật viên (Giờ tiêu chuẩn / Giờ thực tế)</h3>
            <div className="muted">Đo lường số lệnh tham gia, công việc hoàn thành, giờ tiêu chuẩn / thực tế và hiệu suất (%)</div>
          </div>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã kỹ thuật viên</th><th>Họ tên Kỹ thuật viên</th><th>Chức danh</th><th>Đại lý</th>
                <th className="right">Số lệnh sửa chữa</th><th className="right">CV Hoàn thành</th>
                <th className="right">Giờ tiêu chuẩn</th><th className="right">Giờ Thực tế</th>
                <th className="right">Hiệu suất %</th><th className="right">Doanh thu Công</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={10} className="center muted" style={{ padding: 18 }}>Đang tải...</td></tr>}
              {!loading && techSlice.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 18 }}>Chưa có dữ liệu kỹ thuật viên.</td></tr>}
              {!loading && techSlice.map((t, i) => (
                <tr key={t.engineerKey + '_' + i} className="clickable" data-no-row-detail="true" onDoubleClick={() => setDetail({ title: 'Chi tiết kỹ thuật viên', row: t })} title="Nhấp đúp để xem chi tiết">
                  <td className="mono">{t.engineerKey}</td>
                  <td><b>{t.engineerName}</b></td>
                  <td>{t.jobTitle || 'Kỹ thuật viên xưởng'}</td>
                  <td className="mono">{t.dealerCode}</td>
                  <td className="right tnum">{fmtNum(t.roCount)}</td>
                  <td className="right tnum">{fmtNum(t.completedTasks)}</td>
                  <td className="right tnum">{t.stdManHours}</td>
                  <td className="right tnum">{t.actManHours}</td>
                  <td className="right tnum">{t.efficiencyPct == null ? '—' : <span className={`badge ${t.efficiencyPct >= 100 ? 'success' : t.efficiencyPct >= 80 ? 'info' : 'warning'}`}>{t.efficiencyPct}%</span>}</td>
                  <td className="right mono"><b>{fmtMoney(t.laborRevenue)}</b></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={techPage} pageSize={techPageSize} total={techs.length} onPage={setTechPage} onPageSize={s => { setTechPageSize(s); setTechPage(1) }} />
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h3 className="card-title">Công suất khoang sửa chữa</h3>
            <div className="muted">Tình trạng sử dụng khoang bảo dưỡng, sửa chữa chung và đồng sơn</div>
          </div>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã Khoang</th><th>Tên Khoang</th><th>Loại Khoang</th><th>Đại lý</th>
                <th>Trạng thái</th><th className="right">Số Lệnh đang / đã điều phối</th><th>Tình trạng tức thời</th>
              </tr>
            </thead>
            <tbody>
              {!loading && baySlice.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có khoang sửa chữa.</td></tr>}
              {!loading && baySlice.map(b => (
                <tr key={b.cavityId} className="clickable" data-no-row-detail="true" onDoubleClick={() => setDetail({ title: 'Chi tiết khoang sửa chữa', row: b })} title="Nhấp đúp để xem chi tiết">
                  <td className="mono"><b>{b.cavityNo}</b></td>
                  <td>{b.cavityName}</td>
                  <td>{b.cavityType}</td>
                  <td className="mono">{b.dealerCode}</td>
                  <td><StatusBadge value={b.status} /></td>
                  <td className="right tnum"><b>{fmtNum(b.assignedJobs)}</b></td>
                  <td><span className={`badge ${b.inUseNow ? 'warning' : 'success'}`}>{b.inUseNow ? 'Đang có xe' : 'Sẵn sàng'}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={bayPage} pageSize={bayPageSize} total={bays.length} onPage={setBayPage} onPageSize={s => { setBayPageSize(s); setBayPage(1) }} />
      </div>
      {detail && (
        <Modal title={detail.title} size="wide" onClose={() => setDetail(null)}>
          <div className="dl">
            {Object.entries(detail.row).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{WORKSHOP_BI_FIELD_LABELS[k] || k}</span>
                <span className="v">{typeof v === 'boolean' ? (v ? 'Có' : 'Không') : k === 'laborRevenue' ? fmtMoney(v) : String(v ?? '—')}</span>
              </div>
            ))}
          </div>
        </Modal>
      )}
    </div>
  )
}
