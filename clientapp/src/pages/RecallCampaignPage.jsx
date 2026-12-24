/**
 * RecallCampaignPage.jsx — Chiến dịch Triệu hồi Hãng (OEM Recall), Auto-Alert Khóa RO tại xưởng
 * và Báo cáo kết quả thực hiện lên Cục Đăng kiểm Việt Nam theo Thông tư 25/2019/TT-BGTVT.
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import {
  AlertTriangle,
  CheckCircle2,
  ClipboardCheck,
  FileCheck2,
  History,
  Lock,
  Plus,
  ScanLine,
  Send,
  ShieldAlert,
  ShieldCheck,
  Unlock,
  Wrench
} from 'lucide-react'
import { api, exportTablePdf, exportTableXlsx, fmtDateTime } from '../api'
import { Flash, Modal } from '../components/UiKit'
import { ConfirmModal } from './GenericModulePage'
import {
  VinaAuditDiffDrawer,
  VinaEmptyState,
  VinaFloatingBulkBar,
  VinaKpiStrip,
  VinaListToolbar,
  VinaSavedViewsBar,
  VinaSkeletonTable,
  useVinaPageExport
} from '../vinacore-ui'

const STATUS_META = {
  PendingAlert: { label: 'Chờ cảnh báo / Hẹn xưởng', badge: 'warning' },
  LockedOnRo: { label: 'Đang khóa RO chờ xử lý', badge: 'danger' },
  InProgress: { label: 'Đang khắc phục tại khoang', badge: 'primary' },
  Completed: { label: 'Đã hoàn thành (Chờ báo cáo ĐK)', badge: 'info' },
  ReportedToVr: { label: 'Đã báo cáo Cục Đăng kiểm', badge: 'success' }
}

const SEVERITY_META = {
  Critical: { label: 'Khẩn cấp — Khóa RO bắt buộc', badge: 'danger' },
  High: { label: 'Ưu tiên cao', badge: 'warning' },
  Advisory: { label: 'Khuyến nghị kỹ thuật', badge: 'info' }
}

const AUDIT_FIELD_LABELS = {
  status: 'Trạng thái xử lý triệu hồi',
  isRoLocked: 'Trạng thái khóa Lệnh sửa chữa (RO)',
  roNo: 'Số Lệnh sửa chữa (RO)',
  technicianName: 'Kỹ thuật viên thực hiện',
  remedyNotes: 'Ghi chú khắc phục kỹ thuật',
  completedAtUtc: 'Thời điểm hoàn thành & mở khóa RO',
  vrReportBatchNo: 'Mã lô báo cáo Cục Đăng kiểm VN',
  vrReportedAtUtc: 'Thời điểm nộp Cục Đăng kiểm (TT 25/2019)',
  campaignCode: 'Mã chiến dịch triệu hồi'
}

const SAMPLE_SCAN_VINS = [
  { vin: 'RLUAB81C8RN001421', tag: 'Khóa RO · ABS' },
  { vin: 'RLUHC41C4KN018902', tag: 'Chờ tiếp nhận · Takata' },
  { vin: 'KMHKR81AFPU012345', tag: 'Khóa RO · Pin EV' },
  { vin: 'RLUAB81C9RN001422', tag: 'Đã hoàn thành' }
]

function RecallStatusBadge({ status }) {
  const m = STATUS_META[status] || { label: status || '—', badge: 'secondary' }
  return <span className={`badge ${m.badge}`}>{m.label}</span>
}

function SeverityBadge({ severity }) {
  const m = SEVERITY_META[severity] || { label: severity || '—', badge: 'secondary' }
  return <span className={`badge ${m.badge}`}>{m.label}</span>
}

export default function RecallCampaignPage() {
  const [activeTab, setActiveTab] = useState('vins')
  const [summary, setSummary] = useState(null)
  const [campaigns, setCampaigns] = useState([])
  const [vins, setVins] = useState([])
  const [loading, setLoading] = useState(true)
  const [msg, setMsg] = useState(null)

  // Filters
  const [filters, setFilters] = useState({ q: '', status: 'all', campaignCode: 'all' })

  // Quick VIN Auto-Alert Scanner state
  const [scanVin, setScanVin] = useState('')
  const [scanRoNo, setScanRoNo] = useState('')
  const [scanBusy, setScanBusy] = useState(false)
  const [scanResult, setScanResult] = useState(null)

  // Multi-select for VinaFloatingBulkBar
  const [selectedIds, setSelectedIds] = useState([])
  const [bulkBusy, setBulkBusy] = useState(false)
  const [reportOpen, setReportOpen] = useState(false)
  const [reportNo, setReportNo] = useState('')
  const canManage = summary?.canManageCampaigns === true

  // Complete & Unlock RO modal
  const [completeTarget, setCompleteTarget] = useState(null)
  const [completeForm, setCompleteForm] = useState({ roNo: '', technicianName: '', remedyNotes: '' })
  const [completeBusy, setCompleteBusy] = useState(false)

  // Create campaign modal
  const [createOpen, setCreateOpen] = useState(false)
  const [createBusy, setCreateBusy] = useState(false)
  const [createForm, setCreateForm] = useState({
    campaignCode: '',
    title: '',
    oemBulletinNo: '',
    severity: 'Critical',
    mandatorySafetyLock: true,
    affectedModels: '',
    remedyAction: '',
    standardLaborHours: '1.0',
    partKitCode: '',
    vrNoticeRef: '',
    initialVinsText: ''
  })

  // Audit Diff Drawer state
  const [auditDrawer, setAuditDrawer] = useState({
    open: false,
    title: '',
    subtitle: '',
    entries: []
  })

  const flash = useCallback((ok, text) => {
    const m = { ok, text }
    setMsg(m)
    if (ok) {
      setTimeout(() => {
        setMsg(cur => (cur === m ? null : cur))
      }, 5500)
    }
  }, [])

  const loadAll = useCallback(async (f = filters) => {
    setLoading(true)
    try {
      const [sumRes, campRes, vinRes] = await Promise.all([
        api.recallSummary(),
        api.recallCampaigns(),
        api.recallVins({
          q: f.q || undefined,
          status: f.status !== 'all' ? f.status : undefined,
          campaignCode: f.campaignCode !== 'all' ? f.campaignCode : undefined
        })
      ])
      setSummary(sumRes)
      setCampaigns(campRes?.items || [])
      setVins(vinRes?.items || [])
      setSelectedIds(prev => prev.filter(id => (vinRes?.items || []).some(v => v.id === id)))
    } catch (e) {
      flash(false, e?.message || 'Không thể tải dữ liệu chiến dịch triệu hồi.')
    } finally {
      setLoading(false)
    }
  }, [filters, flash])

  useEffect(() => {
    loadAll(filters)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filters.q, filters.status, filters.campaignCode])

  // Register topbar Excel / PDF export
  const exportConfig = useMemo(() => ({
    title: 'Chiến dịch Triệu hồi Hãng (OEM Recall) & Báo cáo Cục Đăng kiểm',
    fileNameBase: 'MiniService-ChienDichTrieuHoi-TT25',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh sách xe thuộc diện triệu hồi Hãng (TT 25/2019/TT-BGTVT)',
      sheetName: 'TrieuHoi_OEM',
      fileName: 'ChienDichTrieuHoi_OEM',
      columns: ['Mã chiến dịch', 'Số khung (VIN)', 'Biển số', 'Dòng xe', 'Chủ xe', 'Số RO', 'Khóa RO', 'Trạng thái', 'Mã lô Cục ĐK'],
      rows: vins.map(v => [
        v.campaignCode,
        v.vin,
        v.plateNo || '',
        v.modelName || '',
        v.customerName || '',
        v.roNo || '',
        v.isRoLocked ? 'ĐANG KHÓA RO' : 'Đã mở',
        STATUS_META[v.status]?.label || v.status,
        v.vrReportBatchNo || ''
      ])
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Báo cáo Chiến dịch Triệu hồi Hãng (TT 25/2019/TT-BGTVT)',
      sheetName: 'TrieuHoi_OEM',
      fileName: 'BaoCao_TrieuHoi_TT25',
      columns: ['Chiến dịch', 'Số khung (VIN)', 'Biển số', 'Chủ xe', 'Số RO', 'Trạng thái', 'Lô Cục ĐK'],
      rows: vins.map(v => [
        v.campaignCode,
        v.vin,
        v.plateNo || '',
        v.customerName || '',
        v.roNo || '',
        STATUS_META[v.status]?.label || v.status,
        v.vrReportBatchNo || ''
      ])
    })
  }), [vins])
  useVinaPageExport(exportConfig, [exportConfig])

  // VIN Scanner submit
  const handleCheckVin = async (overrideVin = null, autoLock = false) => {
    const query = String(overrideVin ?? scanVin).trim().toUpperCase()
    if (!query) {
      flash(false, 'Vui lòng nhập hoặc quét số khung (VIN) / biển số để kiểm tra cảnh báo khóa RO.')
      return
    }
    if (overrideVin !== null) setScanVin(query)
    setScanBusy(true)
    try {
      const res = autoLock ? await api.recallLockVin(query, scanRoNo.trim()) : await api.recallCheckVin(query)
      setScanResult(res)
      if (autoLock) {
        flash(true, `Đã khóa lệnh ${scanRoNo.trim()} của xe ${query}.`)
        await loadAll(filters)
      }
    } catch (e) {
      flash(false, e?.message || 'Tra cứu số khung (VIN) thất bại.')
    } finally {
      setScanBusy(false)
    }
  }

  const [lockTarget, setLockTarget] = useState(null)
  const handleQuickLockRo = async (row, { roNo }) => {
    try {
      const res = await api.recallVinLockRo(row.id, { roNo: roNo.trim() })
      flash(true, res?.message || `Đã khóa RO cho VIN ${row.vin}.`)
      await loadAll(filters)
      if (scanResult?.vin) {
        const refreshed = await api.recallCheckVin(scanResult.vin)
        setScanResult(refreshed)
      }
    } catch (e) {
      flash(false, e?.message || 'Không thể khóa RO.')
    }
  }

  const openCompleteModal = (row) => {
    setMsg(null)
    setCompleteTarget(row)
    setCompleteForm({
      roNo: row.roNo || '',
      technicianName: row.technicianName || '',
      remedyNotes: ''
    })
  }

  const handleConfirmComplete = async (e) => {
    e.preventDefault()
    if (!completeTarget) return
    setCompleteBusy(true)
    try {
      const res = await api.recallVinComplete(completeTarget.id, completeForm)
      const updated = res?.item
      setCompleteTarget(null)
      flash(true, res?.message || 'Đã hoàn thành triệu hồi và mở khóa RO.')
      await loadAll(filters)
      if (scanResult?.vin && updated?.vin && scanResult.vin.toUpperCase() === updated.vin.toUpperCase()) {
        const refreshed = await api.recallCheckVin(scanResult.vin)
        setScanResult(refreshed)
      }
      if (updated) {
        openAuditDrawer(updated)
      }
    } catch (err) {
      flash(false, err?.message || 'Xác nhận hoàn thành thất bại.')
    } finally {
      setCompleteBusy(false)
    }
  }

  const handleBatchReportVr = async (e) => {
    e.preventDefault()
    if (selectedIds.length === 0) return
    setBulkBusy(true)
    try {
      const res = await api.recallVinsBatchReportVr({ ids: selectedIds, reportBatchNo: reportNo.trim() })
      setReportOpen(false)
      setReportNo('')
      const skippedHint = res?.skippedCount > 0
        ? ` (Bỏ qua ${res.skippedCount} xe chưa ở trạng thái 'Đã hoàn thành')`
        : ''
      flash(true, `${res?.message || 'Đã ghi nhận hồ sơ báo cáo.'}${skippedHint}`)
      setSelectedIds([])
      await loadAll(filters)
    } catch (e) {
      flash(false, e?.message || 'Không ghi nhận được hồ sơ báo cáo.')
    } finally {
      setBulkBusy(false)
    }
  }

  const handleCreateCampaign = async (e) => {
    e.preventDefault()
    setCreateBusy(true)
    try {
      const initialVins = createForm.initialVinsText
        .split(/[\n,;]+/)
        .map(s => s.trim().toUpperCase())
        .filter(Boolean)

      const res = await api.recallCampaignCreate({
        campaignCode: createForm.campaignCode.trim(),
        title: createForm.title.trim(),
        oemBulletinNo: createForm.oemBulletinNo.trim() || undefined,
        severity: createForm.severity,
        mandatorySafetyLock: Boolean(createForm.mandatorySafetyLock),
        affectedModels: createForm.affectedModels.trim() || undefined,
        remedyAction: createForm.remedyAction.trim() || undefined,
        standardLaborHours: Number(createForm.standardLaborHours) || 1.0,
        partKitCode: createForm.partKitCode.trim() || undefined,
        vrNoticeRef: createForm.vrNoticeRef.trim() || undefined,
        initialVins
      })
      setCreateOpen(false)
      setCreateForm({
        campaignCode: '',
        title: '',
        oemBulletinNo: '',
        severity: 'Critical',
        mandatorySafetyLock: true,
        affectedModels: '',
        remedyAction: '',
        standardLaborHours: '1.0',
        partKitCode: '',
        vrNoticeRef: '',
        initialVinsText: ''
      })
      flash(true, res?.message || 'Đã tạo chiến dịch triệu hồi mới.')
      await loadAll(filters)
    } catch (err) {
      flash(false, err?.message || 'Không thể tạo chiến dịch triệu hồi.')
    } finally {
      setCreateBusy(false)
    }
  }

  const openAuditDrawer = (row) => {
    setAuditDrawer({
      open: true,
      title: `Nhật ký triệu hồi · VIN ${row.vin}`,
      subtitle: `${row.campaignCode} — ${row.plateNo || 'Chưa gắn biển số'} · ${row.customerName || 'Khách hàng'}`,
      entries: Array.isArray(row.auditHistory) && row.auditHistory.length > 0
        ? row.auditHistory
        : [{
            id: `snap-${row.id}`,
            actionLabel: 'Trạng thái hiện tại',
            actor: 'Hệ thống',
            timestamp: row.updatedAtUtc,
            before: {},
            after: {
              status: row.status,
              isRoLocked: row.isRoLocked,
              roNo: row.roNo,
              technicianName: row.technicianName,
              vrReportBatchNo: row.vrReportBatchNo
            }
          }]
    })
  }

  // Selection helpers
  const allVisibleSelected = vins.length > 0 && selectedIds.length === vins.length
  const selectedCompletedCount = useMemo(
    () => vins.filter(v => selectedIds.includes(v.id) && v.status === 'Completed').length,
    [vins, selectedIds]
  )

  const toggleSelectRow = (id) => {
    setSelectedIds(prev => (prev.includes(id) ? prev.filter(x => x !== id) : [...prev, id]))
  }

  const toggleSelectAll = () => {
    if (allVisibleSelected) setSelectedIds([])
    else setSelectedIds(vins.map(v => v.id))
  }

  const selectAllCompletedForVr = () => {
    const readyIds = vins.filter(v => v.status === 'Completed').map(v => v.id)
    if (readyIds.length === 0) {
      flash(false, 'Hiện không có xe nào ở trạng thái Đã hoàn thành chờ báo cáo Cục Đăng kiểm trong danh sách đang lọc.')
      return
    }
    setSelectedIds(readyIds)
  }

  // KPI Strip items (5 KPIs required)
  const kpiItems = useMemo(() => [
    {
      key: 'campaigns',
      label: 'Chiến dịch đang mở',
      value: summary ? `${summary.openCampaigns} / ${summary.totalCampaigns}` : '—',
      subtext: 'OEM Recall hoạt động',
      tone: 'brand',
      icon: <ShieldAlert size={15} />,
      onClick: () => setActiveTab('campaigns')
    },
    {
      key: 'totalVins',
      label: 'Tổng VIN diện triệu hồi',
      value: summary ? String(summary.totalAffectedVins) : '—',
      subtext: `Chờ tiếp nhận: ${summary?.pendingAlertVins ?? 0}`,
      tone: 'info',
      icon: <ClipboardCheck size={15} />,
      onClick: () => {
        setActiveTab('vins')
        setFilters(f => ({ ...f, status: 'all' }))
      }
    },
    {
      key: 'completedRate',
      label: 'Tỷ lệ VIN đã hoàn thành',
      value: summary ? `${summary.completionRatePct}%` : '—',
      delta: summary ? `${summary.completedVins}/${summary.totalAffectedVins} xe` : '',
      deltaType: 'up',
      subtext: 'Đã khắc phục xong',
      tone: 'brand',
      icon: <CheckCircle2 size={15} />,
      onClick: () => {
        setActiveTab('vins')
        setFilters(f => ({ ...f, status: 'Completed' }))
      }
    },
    {
      key: 'lockedRo',
      label: 'VIN đang khóa RO chờ xử lý',
      value: summary ? String(summary.lockedOnRoVins) : '—',
      subtext: `Đang làm tại khoang: ${summary?.inProgressVins ?? 0}`,
      tone: 'danger',
      icon: <Lock size={15} />,
      onClick: () => {
        setActiveTab('vins')
        setFilters(f => ({ ...f, status: 'LockedOnRo' }))
      }
    },
    {
      key: 'reportedVr',
      label: 'Đã báo cáo Cục Đăng kiểm',
      value: summary ? String(summary.reportedToVrVins) : '—',
      subtext: `Sẵn sàng nộp ĐK: ${summary?.readyForVrReportVins ?? 0}`,
      tone: 'warn',
      icon: <FileCheck2 size={15} />,
      onClick: () => {
        setActiveTab('vins')
        setFilters(f => ({ ...f, status: 'ReportedToVr' }))
      }
    }
  ], [summary])

  const savedDefaultViews = useMemo(() => [
    { id: 'v_locked', name: 'Đang khóa RO bắt buộc', filters: { q: '', status: 'LockedOnRo', campaignCode: 'all' }, count: summary?.lockedOnRoVins },
    { id: 'v_ready_vr', name: 'Chờ báo cáo Cục Đăng kiểm', filters: { q: '', status: 'Completed', campaignCode: 'all' }, count: summary?.readyForVrReportVins },
    { id: 'v_pending', name: 'Chưa vào xưởng (Nhắc hẹn)', filters: { q: '', status: 'PendingAlert', campaignCode: 'all' }, count: summary?.pendingAlertVins },
    { id: 'v_reported', name: 'Đã nộp TT 25/2019/TT-BGTVT', filters: { q: '', status: 'ReportedToVr', campaignCode: 'all' }, count: summary?.reportedToVrVins }
  ], [summary])

  const statusFilterPills = useMemo(() => [
    { key: 'all', label: 'Tất cả', active: filters.status === 'all', count: summary?.totalAffectedVins, onClick: () => setFilters(f => ({ ...f, status: 'all' })) },
    { key: 'LockedOnRo', label: 'Khóa RO', active: filters.status === 'LockedOnRo', count: summary?.lockedOnRoVins, onClick: () => setFilters(f => ({ ...f, status: 'LockedOnRo' })) },
    { key: 'InProgress', label: 'Đang sửa', active: filters.status === 'InProgress', count: summary?.inProgressVins, onClick: () => setFilters(f => ({ ...f, status: 'InProgress' })) },
    { key: 'PendingAlert', label: 'Chờ hẹn', active: filters.status === 'PendingAlert', count: summary?.pendingAlertVins, onClick: () => setFilters(f => ({ ...f, status: 'PendingAlert' })) },
    { key: 'Completed', label: 'Chờ báo cáo ĐK', active: filters.status === 'Completed', count: summary?.readyForVrReportVins, onClick: () => setFilters(f => ({ ...f, status: 'Completed' })) },
    { key: 'ReportedToVr', label: 'Đã báo cáo ĐK', active: filters.status === 'ReportedToVr', count: summary?.reportedToVrVins, onClick: () => setFilters(f => ({ ...f, status: 'ReportedToVr' })) }
  ], [filters.status, summary])

  return (
    <div style={{ display: 'grid', gap: 14, minWidth: 0, maxWidth: '100%' }}>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      {/* 1. INSTANT VIN AUTO-ALERT SCANNER BOX */}
      <section
        className="card"
        style={{
          marginBottom: 0,
          borderColor: scanResult?.mustLockRo ? '#fca5a5' : 'var(--brand-border)',
          background: scanResult?.mustLockRo
            ? 'linear-gradient(180deg, #fff5f5 0%, #ffffff 100%)'
            : 'linear-gradient(180deg, #f0fdf4 0%, #ffffff 100%)'
        }}
        aria-label="Tra cứu nhanh số khung VIN khóa RO"
      >
        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 10, marginBottom: 12 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, minWidth: 0 }}>
            <div
              style={{
                width: 38,
                height: 38,
                borderRadius: 10,
                background: scanResult?.mustLockRo ? '#fee2e2' : 'var(--brand)',
                color: scanResult?.mustLockRo ? '#b91c1c' : '#ffffff',
                display: 'grid',
                placeItems: 'center',
                flexShrink: 0
              }}
            >
              <ScanLine size={20} />
            </div>
            <div style={{ minWidth: 0 }}>
              <h2 className="card-title" style={{ margin: 0, fontSize: 15.5 }}>
                Tra cứu nhanh số khung (VIN) khóa RO tại Cổng Tiếp nhận Xưởng
              </h2>
              <div className="muted">
                Quét số khung (VIN) hoặc biển số để tự động phát hiện chiến dịch triệu hồi an toàn bắt buộc và kích hoạt khóa RO theo Thông tư 25/2019/TT-BGTVT.
              </div>
            </div>
          </div>
          <span className="badge info" style={{ whiteSpace: 'nowrap' }}>TT 25/2019/TT-BGTVT</span>
        </div>

        <form
          onSubmit={(e) => { e.preventDefault(); handleCheckVin() }}
          style={{
            display: 'flex',
            flexWrap: 'wrap',
            gap: 10,
            alignItems: 'center'
          }}
        >
          <input
            type="text"
            className="mono"
            value={scanVin}
            onChange={(e) => setScanVin(e.target.value)}
            placeholder="Nhập hoặc quét 17 ký tự VIN / Biển số (VD: RLUAB81C8RN001421)..."
            aria-label="Số khung VIN hoặc biển số cần tra cứu"
            style={{ flex: '2 1 240px', minWidth: 0, width: '100%', height: 38, padding: '0 12px', borderRadius: 8, border: '1px solid var(--border-strong)', background: '#fff' }}
          />
          <input
            type="text"
            className="mono"
            value={scanRoNo}
            onChange={(e) => setScanRoNo(e.target.value)}
            placeholder="Số RO (bắt buộc khi khóa lệnh)"
            aria-label="Số lệnh sửa chữa RO tiếp nhận"
            style={{ flex: '1 1 170px', minWidth: 0, width: '100%', height: 38, padding: '0 12px', borderRadius: 8, border: '1px solid var(--border-strong)', background: '#fff' }}
          />
          <button type="submit" className="btn" disabled={scanBusy} style={{ height: 38, flexShrink: 0 }}>
            <ScanLine size={15} /> {scanBusy ? 'Đang quét...' : 'Kiểm tra VIN ngay'}
          </button>
        </form>

        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 6, marginTop: 10 }}>
          <span className="muted" style={{ fontSize: 12 }}>Quét nhanh mẫu:</span>
          {SAMPLE_SCAN_VINS.map(s => (
            <button
              key={s.vin}
              type="button"
              className="btn ghost xs"
              onClick={() => handleCheckVin(s.vin)}
            >
              <span className="mono">{s.vin}</span>
              <span style={{ opacity: 0.72 }}>({s.tag})</span>
            </button>
          ))}
        </div>

        {scanResult && (
          <div
            role="status"
            style={{
              marginTop: 12,
              padding: '12px 14px',
              borderRadius: 10,
              border: `1px solid ${scanResult.mustLockRo ? '#fca5a5' : scanResult.hasOpenRecalls ? '#fcd34d' : '#86efac'}`,
              background: scanResult.mustLockRo ? '#fef2f2' : scanResult.hasOpenRecalls ? '#fffbeb' : '#f0fdf4'
            }}
          >
            <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
              <div style={{ display: 'flex', alignItems: 'flex-start', gap: 10, minWidth: 0, flex: 1 }}>
                {scanResult.mustLockRo ? (
                  <AlertTriangle size={20} color="#dc2626" style={{ flexShrink: 0, marginTop: 2 }} />
                ) : scanResult.hasOpenRecalls ? (
                  <ShieldAlert size={20} color="#d97706" style={{ flexShrink: 0, marginTop: 2 }} />
                ) : (
                  <ShieldCheck size={20} color="#059669" style={{ flexShrink: 0, marginTop: 2 }} />
                )}
                <div style={{ minWidth: 0 }}>
                  <div style={{ fontWeight: 800, color: scanResult.mustLockRo ? '#991b1b' : scanResult.hasOpenRecalls ? '#92400e' : '#065f46' }}>
                    {scanResult.mustLockRo
                      ? `AUTO-ALERT KHÓA RO BẮT BUỘC — VIN ${scanResult.vin}`
                      : scanResult.hasOpenRecalls
                        ? `CẢNH BÁO KỸ THUẬT — VIN ${scanResult.vin}`
                        : `AN TOÀN — KHÔNG CÓ TRIỆU HỒI ĐANG MỞ (${scanResult.vin})`}
                  </div>
                  <div style={{ fontSize: 12.5, color: '#334155', marginTop: 2 }}>{scanResult.lockReason}</div>
                </div>
              </div>

              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                {scanResult.mustLockRo && scanResult.alerts?.some(a => a.status === 'PendingAlert') && (
                  <button
                    type="button"
                    className="btn danger sm"
                    disabled={scanBusy}
                    onClick={() => handleCheckVin(scanResult.vin, true)}
                  >
                    <Lock size={14} /> Khóa RO ngay
                  </button>
                )}
                <button type="button" className="btn gray xs" onClick={() => setScanResult(null)}>
                  Đóng kết quả
                </button>
              </div>
            </div>

            {Array.isArray(scanResult.alerts) && scanResult.alerts.length > 0 && (
              <div style={{ display: 'grid', gap: 8, marginTop: 10 }}>
                {scanResult.alerts.map(a => (
                  <div
                    key={a.id}
                    style={{
                      display: 'flex',
                      flexWrap: 'wrap',
                      alignItems: 'center',
                      justifyContent: 'space-between',
                      gap: 10,
                      padding: '10px 12px',
                      borderRadius: 8,
                      background: '#ffffff',
                      border: '1px solid var(--border)'
                    }}
                  >
                    <div style={{ minWidth: 0, flex: 1 }}>
                      <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 6 }}>
                        <span className="mono" style={{ fontWeight: 700 }}>{a.campaignCode}</span>
                        <SeverityBadge severity={a.severity} />
                        <RecallStatusBadge status={a.status} />
                        {a.roNo && <span className="badge secondary mono">RO: {a.roNo}</span>}
                      </div>
                      <div style={{ fontWeight: 600, marginTop: 4 }}>{a.campaignTitle}</div>
                      <div className="muted" style={{ marginTop: 2 }}>
                        Biện pháp: {a.remedyAction} · Bộ phụ tùng: <span className="mono">{a.partKitCode || 'Phần mềm'}</span> · Giờ công: {a.standardLaborHours}h
                      </div>
                    </div>
                    <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                      {a.status === 'PendingAlert' && (
                        <button type="button" className="btn danger xs" onClick={() => handleQuickLockRo(a)}>
                          <Lock size={13} /> Khóa RO
                        </button>
                      )}
                      {['PendingAlert', 'LockedOnRo', 'InProgress'].includes(a.status) && (
                        <button type="button" className="btn success xs" onClick={() => openCompleteModal(a)}>
                          <Unlock size={13} /> Hoàn thành & Mở khóa RO
                        </button>
                      )}
                      <button type="button" className="btn ghost xs" onClick={() => openAuditDrawer(a)}>
                        <History size={13} /> Lịch sử Audit
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        )}
      </section>

      {/* 2. KPI STRIP (Shared @vinacore/ui-kit block) */}
      <VinaKpiStrip
        items={kpiItems}
        loading={loading && !summary}
        activeKey={
          activeTab === 'campaigns'
            ? 'campaigns'
            : filters.status === 'LockedOnRo'
              ? 'lockedRo'
              : filters.status === 'Completed'
                ? 'completedRate'
                : filters.status === 'ReportedToVr'
                  ? 'reportedVr'
                  : 'totalVins'
        }
      />

      {/* 3. MAIN WORKSPACE CARD */}
      <section className="card" style={{ marginBottom: 0 }}>
        <div className="card-header">
          <div>
            <h2 className="card-title">
              Quản trị Chiến dịch Triệu hồi Hãng (OEM Recall) &amp; Tuân thủ Cục Đăng kiểm
            </h2>
            <div className="muted">
              Tự động cảnh báo khóa RO khi xe diện triệu hồi vào xưởng, lưu nhật ký kiểm toán mở khóa và nộp báo cáo hàng loạt theo TT 25/2019/TT-BGTVT.
            </div>
          </div>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center' }}>
            <div className="tabs" style={{ marginBottom: 0 }}>
              <button
                type="button"
                className={`tab-btn ${activeTab === 'vins' ? 'active' : ''}`}
                style={activeTab === 'vins' ? { background: '#fff', color: 'var(--brand)', boxShadow: 'var(--shadow-xs)' } : undefined}
                onClick={() => setActiveTab('vins')}
              >
                Danh sách VIN &amp; Khóa RO ({vins.length})
              </button>
              <button
                type="button"
                className={`tab-btn ${activeTab === 'campaigns' ? 'active' : ''}`}
                style={activeTab === 'campaigns' ? { background: '#fff', color: 'var(--brand)', boxShadow: 'var(--shadow-xs)' } : undefined}
                onClick={() => setActiveTab('campaigns')}
              >
                Chiến dịch Hãng ({campaigns.length})
              </button>
            </div>
          </div>
        </div>

        {activeTab === 'vins' ? (
          <div style={{ display: 'grid', gap: 12 }}>
            {/* Shared VinaSavedViewsBar */}
            <VinaSavedViewsBar
              appCode="miniservice"
              screenKey="oem-recalls-vins"
              currentFilters={filters}
              defaultViews={savedDefaultViews}
              onApplyView={(f) => setFilters({
                q: f?.q || '',
                status: f?.status || 'all',
                campaignCode: f?.campaignCode || 'all'
              })}
              onResetFilters={() => setFilters({ q: '', status: 'all', campaignCode: 'all' })}
              allLabel="Tất cả VIN"
              saveButtonLabel="Lưu bộ lọc"
            />

            {/* Shared VinaListToolbar */}
            <VinaListToolbar
              searchValue={filters.q}
              onSearchChange={(q) => setFilters(f => ({ ...f, q }))}
              searchPlaceholder="Tìm VIN, biển số, chủ xe, số RO, mã chiến dịch..."
              filters={statusFilterPills}
              extra={
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center' }}>
                  <select
                    aria-label="Lọc theo chiến dịch triệu hồi"
                    value={filters.campaignCode}
                    onChange={(e) => setFilters(f => ({ ...f, campaignCode: e.target.value }))}
                    style={{ height: 34, padding: '0 10px', borderRadius: 8, border: '1px solid var(--border-strong)', background: '#fff', fontSize: 12.5 }}
                  >
                    <option value="all">Tất cả chiến dịch ({campaigns.length})</option>
                    {campaigns.map(c => (
                      <option key={c.campaignCode} value={c.campaignCode}>
                        {c.campaignCode} — {c.title.slice(0, 34)}
                      </option>
                    ))}
                  </select>
                  <button
                    type="button"
                    className="btn ghost sm"
                    onClick={selectAllCompletedForVr}
                    title="Chọn nhanh các VIN đã hoàn thành để gửi báo cáo Cục Đăng kiểm VN"
                  >
                    <Send size={14} /> Chọn xe chờ báo cáo ĐK ({summary?.readyForVrReportVins ?? 0})
                  </button>
                </div>
              }
              primaryAction={canManage ? {
                label: 'Tạo chiến dịch triệu hồi',
                icon: <Plus size={15} />,
                onClick: () => { setMsg(null); setCreateOpen(true) }
              } : undefined}
            />

            {loading ? (
              <VinaSkeletonTable rows={6} columns={7} />
            ) : vins.length === 0 ? (
              <VinaEmptyState
                title="Không có số khung (VIN) nào khớp bộ lọc"
                description="Thử xóa từ khóa tìm kiếm, đặt lại trạng thái hoặc tạo mới chiến dịch triệu hồi Hãng."
                action={{ label: 'Đặt lại bộ lọc', onClick: () => setFilters({ q: '', status: 'all', campaignCode: 'all' }) }}
                secondaryAction={canManage ? { label: '+ Tạo chiến dịch mới', onClick: () => { setMsg(null); setCreateOpen(true) } } : undefined}
              />
            ) : (
              <div className="table-wrap" data-no-row-detail="true" style={{ overflowX: 'auto', maxWidth: '100%' }}>
                <table>
                  <thead>
                    <tr>
                      <th style={{ width: 38, textAlign: 'center' }}>
                        <input
                          type="checkbox"
                          checked={allVisibleSelected}
                          onChange={toggleSelectAll}
                          aria-label="Chọn tất cả VIN hiển thị"
                        />
                      </th>
                      <th>Số khung (VIN) / Biển số</th>
                      <th>Chiến dịch OEM</th>
                      <th>Khách hàng &amp; Xe</th>
                      <th>Lệnh SC (RO) / Khóa xưởng</th>
                      <th>Trạng thái &amp; Báo cáo ĐK</th>
                      <th style={{ width: 210 }}>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {vins.map(row => {
                      const isSelected = selectedIds.includes(row.id)
                      const canComplete = ['PendingAlert', 'LockedOnRo', 'InProgress'].includes(row.status)
                      return (
                        <tr
                          key={row.id}
                          style={row.isRoLocked ? { background: '#fff8f8' } : isSelected ? { background: '#f0fdf4' } : undefined}
                        >
                          <td style={{ textAlign: 'center' }}>
                            <input
                              type="checkbox"
                              checked={isSelected}
                              onChange={() => toggleSelectRow(row.id)}
                              aria-label={`Chọn VIN ${row.vin}`}
                            />
                          </td>
                          <td>
                            <div className="mono" style={{ fontWeight: 700, color: 'var(--text)' }}>{row.vin}</div>
                            <div style={{ display: 'flex', gap: 6, alignItems: 'center', marginTop: 2, flexWrap: 'wrap' }}>
                              <span className="badge secondary mono">{row.plateNo || 'Chưa biển số'}</span>
                              <span className="muted" style={{ fontSize: 11.5 }}>{row.dealerCode}</span>
                            </div>
                          </td>
                          <td>
                            <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
                              <span className="mono" style={{ fontWeight: 700, color: 'var(--brand)' }}>{row.campaignCode}</span>
                              <SeverityBadge severity={row.severity} />
                            </div>
                            <div style={{ fontSize: 12.5, marginTop: 2, maxWidth: 280 }}>{row.campaignTitle}</div>
                            <div className="muted" style={{ fontSize: 11.5 }}>
                              Bộ PT: <span className="mono">{row.partKitCode || 'Phần mềm'}</span> · {row.standardLaborHours}h
                            </div>
                          </td>
                          <td>
                            <div style={{ fontWeight: 600 }}>{row.customerName || '—'}</div>
                            <div className="muted" style={{ fontSize: 12 }}>
                              {row.customerPhone || '—'} · {row.modelName || '—'}
                            </div>
                          </td>
                          <td>
                            {row.roNo ? (
                              <div className="mono" style={{ fontWeight: 700 }}>{row.roNo}</div>
                            ) : (
                              <div className="muted">Chưa lập RO</div>
                            )}
                            <div style={{ marginTop: 4 }}>
                              {row.isRoLocked ? (
                                <span className="badge danger" style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                                  <Lock size={11} /> ĐANG KHÓA RO
                                </span>
                              ) : (
                                <span className="badge success" style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                                  <Unlock size={11} /> Không khóa
                                </span>
                              )}
                            </div>
                            {row.technicianName && (
                              <div className="muted" style={{ fontSize: 11.5, marginTop: 3 }}>
                                <Wrench size={11} style={{ verticalAlign: 'middle' }} /> {row.technicianName}
                              </div>
                            )}
                          </td>
                          <td>
                            <RecallStatusBadge status={row.status} />
                            {row.vrReportBatchNo ? (
                              <div className="muted mono" style={{ fontSize: 11.5, marginTop: 4 }}>
                                Lô ĐK: {row.vrReportBatchNo}
                              </div>
                            ) : row.completedAtUtc ? (
                              <div className="muted" style={{ fontSize: 11.5, marginTop: 4 }}>
                                Xong: {fmtDateTime(row.completedAtUtc)}
                              </div>
                            ) : null}
                          </td>
                          <td>
                            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                              {row.status === 'PendingAlert' && (
                                <button
                                  type="button"
                                  className="btn danger xs"
                                  onClick={() => { setMsg(null); setLockTarget(row) }}
                                  title="Kích hoạt khóa RO khi xe vào xưởng"
                                >
                                  <Lock size={12} /> Khóa RO
                                </button>
                              )}
                              {canComplete && (
                                <button
                                  type="button"
                                  className="btn success xs"
                                  onClick={() => openCompleteModal(row)}
                                  title="Xác nhận hoàn thành khắc phục & mở khóa RO"
                                >
                                  <Unlock size={12} /> Hoàn thành
                                </button>
                              )}
                              <button
                                type="button"
                                className="btn ghost xs"
                                onClick={() => openAuditDrawer(row)}
                                title="Xem lịch sử thay đổi trước/sau (Nhật ký theo dõi thay đổi)"
                              >
                                <History size={12} /> Audit ({row.auditHistory?.length || 1})
                              </button>
                            </div>
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        ) : (
          /* TAB 2: OEM RECALL CAMPAIGNS */
          <div style={{ display: 'grid', gap: 12 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
              <div className="muted">
                Danh mục các chiến dịch triệu hồi an toàn kỹ thuật do Hãng ban hành và đăng ký với Cục Đăng kiểm Việt Nam theo Thông tư 25/2019/TT-BGTVT.
              </div>
              {canManage && <button type="button" className="btn sm" onClick={() => { setMsg(null); setCreateOpen(true) }}>
                <Plus size={15} /> Tạo chiến dịch triệu hồi mới
              </button>}
            </div>

            {loading ? (
              <VinaSkeletonTable rows={5} columns={6} />
            ) : (
              <div className="table-wrap" style={{ overflowX: 'auto', maxWidth: '100%' }}>
                <table>
                  <thead>
                    <tr>
                      <th>Mã chiến dịch / Thông báo ĐK</th>
                      <th>Nội dung &amp; Biện pháp khắc phục</th>
                      <th>Mức độ &amp; Khóa RO</th>
                      <th>Dòng xe &amp; Bộ phụ tùng</th>
                      <th>Tiến độ hoàn thành</th>
                      <th style={{ width: 140 }}>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {campaigns.map(c => (
                      <tr key={c.id}>
                        <td>
                          <div className="mono" style={{ fontWeight: 800, color: 'var(--brand)' }}>{c.campaignCode}</div>
                          <div className="muted mono" style={{ fontSize: 11.5 }}>{c.vrNoticeRef}</div>
                          <div className="muted" style={{ fontSize: 11.5 }}>Ban hành: {c.issuedDate}</div>
                        </td>
                        <td style={{ maxWidth: 340 }}>
                          <div style={{ fontWeight: 700 }}>{c.title}</div>
                          <div className="muted" style={{ fontSize: 12, marginTop: 3 }}>{c.remedyAction}</div>
                        </td>
                        <td>
                          <SeverityBadge severity={c.severity} />
                          <div style={{ marginTop: 5 }}>
                            {c.mandatorySafetyLock ? (
                              <span className="badge danger" style={{ fontSize: 11 }}>Bắt buộc khóa RO</span>
                            ) : (
                              <span className="badge secondary" style={{ fontSize: 11 }}>Không khóa RO</span>
                            )}
                          </div>
                        </td>
                        <td>
                          <div style={{ fontWeight: 600, fontSize: 12.5 }}>{c.affectedModels}</div>
                          <div className="muted mono" style={{ fontSize: 11.5, marginTop: 3 }}>
                            Kit: {c.partKitCode || 'Cập nhật phần mềm'} · {c.standardLaborHours}h
                          </div>
                        </td>
                        <td style={{ minWidth: 165 }}>
                          <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12, fontWeight: 700 }}>
                            <span>{c.completedVins}/{c.totalVins} xe</span>
                            <span className="tnum">{c.completionRatePct}%</span>
                          </div>
                          <div style={{ height: 7, background: '#e2e8f0', borderRadius: 99, overflow: 'hidden', marginTop: 5 }}>
                            <div
                              style={{
                                width: `${Math.min(100, c.completionRatePct)}%`,
                                height: '100%',
                                background: c.completionRatePct >= 80 ? '#059669' : '#0284c7',
                                borderRadius: 99
                              }}
                            />
                          </div>
                          <div className="muted" style={{ fontSize: 11.5, marginTop: 4 }}>
                            Khóa RO: <b>{c.lockedVins}</b> · Đã nộp ĐK: <b>{c.reportedVins}</b>
                          </div>
                        </td>
                        <td>
                          <button
                            type="button"
                            className="btn ghost xs"
                            onClick={() => {
                              setFilters(f => ({ ...f, campaignCode: c.campaignCode, status: 'all' }))
                              setActiveTab('vins')
                            }}
                          >
                            Xem danh sách VIN →
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}
      </section>

      {/* 4. SHARED VinaFloatingBulkBar */}
      <VinaFloatingBulkBar
        selectedCount={selectedIds.length}
        totalCount={vins.length}
        unitLabel="xe (VIN)"
        onClearSelection={() => setSelectedIds([])}
        onSelectAll={toggleSelectAll}
        actions={[
          {
            key: 'batch-vr',
            label: `Ghi nhận đã nộp hồ sơ Cục Đăng kiểm${selectedCompletedCount > 0 ? ` (${selectedCompletedCount} xe đạt)` : ''}`,
            loadingLabel: 'Đang ghi nhận...',
            loading: bulkBusy,
            variant: 'primary',
            icon: <Send size={14} />,
            onClick: () => selectedCompletedCount > 0 ? (setMsg(null), setReportOpen(true)) : flash(false, "Chưa có xe nào đã hoàn thành trong danh sách chọn.")
          }
        ]}
      />

      {/* 5. SHARED VinaAuditDiffDrawer */}
      <VinaAuditDiffDrawer
        open={auditDrawer.open}
        onClose={() => setAuditDrawer(prev => ({ ...prev, open: false }))}
        title={auditDrawer.title}
        subtitle={auditDrawer.subtitle}
        entries={auditDrawer.entries}
        fieldLabels={AUDIT_FIELD_LABELS}
        initialChangedOnly={true}
      />

      {lockTarget && (
        <ConfirmModal
          title="Khóa lệnh sửa chữa"
          target={`Khóa lệnh của xe ${lockTarget.plateNo || lockTarget.vin} đến khi làm xong triệu hồi ${lockTarget.campaignCode}.`}
          danger
          okLabel="Khóa RO"
          inputs={[{ name: 'roNo', label: 'Số lệnh sửa chữa của xe này', required: true }]}
          onClose={() => setLockTarget(null)}
          onOk={body => { const row = lockTarget; setLockTarget(null); handleQuickLockRo(row, body) }}
        />
      )}

      {reportOpen && (
        <Modal
          title={`Ghi nhận hồ sơ đã nộp (${selectedCompletedCount} xe)`}
          top
          onClose={() => setReportOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setReportOpen(false)}>Hủy</button>
              <button type="submit" form="recall-report-form" className="btn sm" disabled={bulkBusy}>
                <Send size={14} /> {bulkBusy ? 'Đang ghi nhận...' : 'Ghi nhận'}
              </button>
            </>
          }
        >
          <form id="recall-report-form" onSubmit={handleBatchReportVr} style={{ display: 'grid', gap: 8 }}>
            <label htmlFor="recall-report-no">Số công văn hoặc mã hồ sơ đã nộp</label>
            <input id="recall-report-no" className="mono" value={reportNo} onChange={(e) => setReportNo(e.target.value)} required maxLength={60} autoFocus />
            <div className="muted">Phần mềm chỉ ghi nhận, không tự gửi hồ sơ tới Cục Đăng kiểm.</div>
          </form>
        </Modal>
      )}

      {/* 6. MODAL HOÀN THÀNH TRIỆU HỒI & MỞ KHÓA RO */}
      {completeTarget && (
        <Modal
          title={`Hoàn thành triệu hồi & Mở khóa RO — ${completeTarget.vin}`}
          top
          onClose={() => setCompleteTarget(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setCompleteTarget(null)}>Hủy</button>
              <button
                type="submit"
                form="recall-complete-form"
                className="btn success sm"
                disabled={completeBusy}
              >
                <Unlock size={14} /> {completeBusy ? 'Đang xử lý...' : 'Xác nhận hoàn thành & Mở khóa RO'}
              </button>
            </>
          }
        >
          <form id="recall-complete-form" onSubmit={handleConfirmComplete} style={{ display: 'grid', gap: 12 }}>
            <div style={{ padding: '10px 12px', borderRadius: 8, background: '#f8fafc', border: '1px solid var(--border)' }}>
              <div style={{ fontWeight: 700 }}>{completeTarget.campaignCode} — {completeTarget.campaignTitle}</div>
              <div className="muted" style={{ marginTop: 2 }}>
                Biển số: <b>{completeTarget.plateNo || '—'}</b> · Chủ xe: <b>{completeTarget.customerName || '—'}</b> · Bộ PT: <span className="mono">{completeTarget.partKitCode || 'Phần mềm'}</span>
              </div>
            </div>
            <div>
              <label>Số Lệnh sửa chữa (RO) thực hiện</label>
              <input
                className="mono"
                value={completeForm.roNo}
                onChange={(e) => setCompleteForm(f => ({ ...f, roNo: e.target.value }))}
                placeholder="VD: RO-2026-0412"
                required
              />
            </div>
            <div>
              <label>Kỹ thuật viên / KCS nghiệm thu</label>
              <input
                value={completeForm.technicianName}
                onChange={(e) => setCompleteForm(f => ({ ...f, technicianName: e.target.value }))}
                placeholder="Họ tên kỹ thuật viên thực hiện"
                required
              />
            </div>
            <div>
              <label>Ghi chú khắc phục &amp; Mã seri phụ tùng (lưu hồ sơ Cục Đăng kiểm)</label>
              <textarea
                rows={3}
                value={completeForm.remedyNotes}
                onChange={(e) => setCompleteForm(f => ({ ...f, remedyNotes: e.target.value }))}
                placeholder="Nhập kết quả đo kiểm, phiên bản phần mềm hoặc số seri phụ tùng thay thế..."
                required
              />
            </div>
          </form>
        </Modal>
      )}

      {/* 7. MODAL TẠO CHIẾN DỊCH TRIỆU HỒI HÃNG MỚI */}
      {createOpen && (
        <Modal
          title="Tạo Chiến dịch Triệu hồi Hãng (OEM Recall) mới"
          size="wide"
          top
          onClose={() => setCreateOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setCreateOpen(false)}>Hủy</button>
              <button
                type="submit"
                form="recall-create-form"
                className="btn sm"
                disabled={createBusy}
              >
                <Plus size={14} /> {createBusy ? 'Đang lưu...' : 'Ban hành chiến dịch'}
              </button>
            </>
          }
        >
          <form id="recall-create-form" onSubmit={handleCreateCampaign} style={{ display: 'grid', gap: 12 }}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))', gap: 10 }}>
              <div>
                <label>Mã chiến dịch OEM *</label>
                <input
                  className="mono"
                  value={createForm.campaignCode}
                  onChange={(e) => setCreateForm(f => ({ ...f, campaignCode: e.target.value }))}
                  placeholder="VD: RC-2026-BRAKE07"
                  required
                />
              </div>
              <div>
                <label>Số thông báo Cục Đăng kiểm (TT 25/2019)</label>
                <input
                  className="mono"
                  value={createForm.vrNoticeRef}
                  onChange={(e) => setCreateForm(f => ({ ...f, vrNoticeRef: e.target.value }))}
                  placeholder="VD: VR-25/2019-TH-2026-077"
                />
              </div>
              <div>
                <label>Mức độ an toàn</label>
                <select
                  value={createForm.severity}
                  onChange={(e) => setCreateForm(f => ({
                    ...f,
                    severity: e.target.value,
                    mandatorySafetyLock: e.target.value === 'Critical' ? true : f.mandatorySafetyLock
                  }))}
                >
                  <option value="Critical">Khẩn cấp — Khóa RO bắt buộc</option>
                  <option value="High">Ưu tiên cao</option>
                  <option value="Advisory">Khuyến nghị kỹ thuật</option>
                </select>
              </div>
            </div>

            <div>
              <label>Tên chiến dịch triệu hồi *</label>
              <input
                value={createForm.title}
                onChange={(e) => setCreateForm(f => ({ ...f, title: e.target.value }))}
                placeholder="VD: Kiểm tra & thay thế cảm biến áp suất dầu phanh"
                required
              />
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: 10 }}>
              <div>
                <label>Dòng xe ảnh hưởng</label>
                <input
                  value={createForm.affectedModels}
                  onChange={(e) => setCreateForm(f => ({ ...f, affectedModels: e.target.value }))}
                  placeholder="VD: Tucson 2024-2025, Santa Fe"
                />
              </div>
              <div>
                <label>Mã bộ phụ tùng (Kit Code)</label>
                <input
                  className="mono"
                  value={createForm.partKitCode}
                  onChange={(e) => setCreateForm(f => ({ ...f, partKitCode: e.target.value }))}
                  placeholder="VD: 58510-N9000-RC"
                />
              </div>
              <div>
                <label>Giờ công tiêu chuẩn (giờ)</label>
                <input
                  type="number"
                  step="0.1"
                  min="0.1"
                  value={createForm.standardLaborHours}
                  onChange={(e) => setCreateForm(f => ({ ...f, standardLaborHours: e.target.value }))}
                />
              </div>
            </div>

            <div>
              <label>Hướng dẫn khắc phục kỹ thuật</label>
              <textarea
                rows={2}
                value={createForm.remedyAction}
                onChange={(e) => setCreateForm(f => ({ ...f, remedyAction: e.target.value }))}
                placeholder="Mô tả quy trình thay thế / cập nhật phần mềm cho kỹ thuật viên..."
              />
            </div>

            <div>
              <label>Danh sách số khung (VIN) ban đầu (tùy chọn, mỗi dòng hoặc dấu phẩy 1 VIN)</label>
              <textarea
                rows={2}
                className="mono"
                value={createForm.initialVinsText}
                onChange={(e) => setCreateForm(f => ({ ...f, initialVinsText: e.target.value }))}
                placeholder="RLUAB81C8RN009901, RLUAB81C8RN009902"
              />
            </div>

            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
              <input
                type="checkbox"
                checked={createForm.mandatorySafetyLock}
                onChange={(e) => setCreateForm(f => ({ ...f, mandatorySafetyLock: e.target.checked }))}
              />
              <span>Tự động kích hoạt cảnh báo <b>Khóa Lệnh sửa chữa (RO)</b> khi xe diện này vào xưởng</span>
            </label>
          </form>
        </Modal>
      )}
    </div>
  )
}
