/**
 * BayGanttWarrantyPage.jsx — Điều độ Khoang Xưởng Gantt (Chấm công FRT Clock-In/Out)
 * & Vòng kín Yêu cầu Bảo hành Hãng (Closed-Loop OEM Warranty Claim).
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import {
  AlertTriangle,
  CheckCircle2,
  Clock,
  DollarSign,
  Gauge,
  History,
  PackageCheck,
  PackageX,
  Pause,
  Play,
  Plus,
  Send,
  ShieldCheck,
  Wrench,
  XCircle
} from 'lucide-react'
import { api, exportTablePdf, exportTableXlsx, fmtDateTime, fmtMoney } from '../api'
import { Flash, Modal } from '../components/UiKit'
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

const TIME_SLOTS = [8, 9, 10, 11, 12, 13, 14, 15, 16] // 08:00 -> 17:00 (9 hourly slots)

const BAY_STATUS_META = {
  Scheduled: { label: 'Đã xếp lịch', badge: 'secondary', bg: '#f1f5f9', border: '#cbd5e1', text: '#334155' },
  ClockedIn: { label: 'Đang bấm giờ', badge: 'primary', bg: '#eff6ff', border: '#60a5fa', text: '#1d4ed8' },
  Paused: { label: 'Tạm dừng', badge: 'warning', bg: '#fffbeb', border: '#fbbf24', text: '#b45309' },
  Completed: { label: 'Hoàn thành', badge: 'success', bg: '#ecfdf5', border: '#34d399', text: '#047857' }
}

const OEM_STATUS_META = {
  Draft: { label: 'Nháp tại đại lý', badge: 'secondary' },
  SubmittedToOem: { label: 'Đã gửi lên Hãng', badge: 'primary' },
  UnderReview: { label: 'Hãng đang thẩm định', badge: 'info' },
  ApprovedReimbursed: { label: 'Đã duyệt bồi hoàn', badge: 'success' },
  RejectedNeedsEvidence: { label: 'Từ chối / Cần bổ sung', badge: 'danger' }
}

const AUDIT_FIELD_LABELS = {
  status: 'Trạng thái công việc khoang',
  technicianName: 'Kỹ thuật viên thực hiện',
  frtHours: 'Định mức chuẩn FRT (giờ)',
  actualHours: 'Thời gian chấm công thực tế (giờ)',
  efficiencyPct: 'Hiệu suất KTV chuẩn FRT (%)',
  clockedInAtUtc: 'Thời điểm bấm giờ vào khoang',
  completedAtUtc: 'Thời điểm hoàn thành khoang',
  notes: 'Ghi chú điều độ khoang',
  oemStatus: 'Trạng thái xử lý Bảo hành Hãng',
  failedPartReturned: 'Xác nhận hoàn trả phụ tùng hỏng',
  partReturnTrackingNo: 'Mã vận đơn hoàn trả phụ tùng',
  approvedAmountVnd: 'Số tiền Hãng duyệt quyết toán (VND)',
  waiverReason: 'Lý do miễn trả phụ tùng hỏng',
  oemDecisionNote: 'Ghi chú thẩm định / quyết toán Hãng',
  submittedAtUtc: 'Thời điểm gửi hồ sơ lên Hãng',
  decidedAtUtc: 'Thời điểm Hãng ra quyết định'
}

function BayStatusBadge({ status }) {
  const m = BAY_STATUS_META[status] || { label: status || '—', badge: 'secondary' }
  return <span className={`badge ${m.badge}`}>{m.label}</span>
}

function OemStatusBadge({ status }) {
  const m = OEM_STATUS_META[status] || { label: status || '—', badge: 'secondary' }
  return <span className={`badge ${m.badge}`}>{m.label}</span>
}

function FrtEfficiencyBadge({ pct, actualHours }) {
  if (!actualHours || actualHours <= 0) {
    return <span className="badge secondary">Chưa bấm giờ</span>
  }
  const n = Number(pct || 0)
  const cls = n >= 100 ? 'success' : n >= 85 ? 'warning' : 'danger'
  const label = n >= 100 ? 'Vượt/Đạt FRT' : n >= 85 ? 'Cận định mức' : 'Chậm FRT'
  return (
    <span className={`badge ${cls}`} title={`${label} (${n.toFixed(1)}%)`}>
      {n.toFixed(1)}% · {label}
    </span>
  )
}

export default function BayGanttWarrantyPage() {
  const [activeTab, setActiveTab] = useState('gantt')
  const [summary, setSummary] = useState(null)
  const [bays, setBays] = useState([])
  const [bayJobs, setBayJobs] = useState([])
  const [claims, setClaims] = useState([])
  const [loading, setLoading] = useState(true)
  const [busyId, setBusyId] = useState('')
  const [msg, setMsg] = useState(null)

  // Filters per tab
  const [bayFilters, setBayFilters] = useState({ q: '', bayCode: 'all', status: 'all' })
  const [claimFilters, setClaimFilters] = useState({ q: '', oemStatus: 'all', missingReturnPart: 'all' })

  // Multi-select for VinaFloatingBulkBar (Warranty Claims)
  const [selectedClaimIds, setSelectedClaimIds] = useState([])
  const [bulkBusy, setBulkBusy] = useState(false)

  // Create Warranty Claim Modal
  const [createOpen, setCreateOpen] = useState(false)
  const [createBusy, setCreateBusy] = useState(false)
  const [createForm, setCreateForm] = useState({
    roCode: 'RO-2026-0812',
    plateNo: '30K-556.18',
    vin: 'RLUAB81C5RN004910',
    modelName: 'Santa Fe 2024',
    customerName: 'Nguyễn Hữu Thắng',
    defectCode: 'P0401-EG',
    defectDescription: 'Van tuần hoàn khí thải EGR kẹt mở, báo đèn kiểm tra động cơ',
    failedPartCode: '28410-2F600',
    failedPartName: 'Cụm van EGR chính hãng',
    failedPartSerial: 'SN-EGR-2026-4410',
    laborFrtHours: '1.8',
    laborFrtClaimedVnd: '1260000',
    partsClaimedVnd: '6850000',
    failedPartReturned: false,
    partReturnTrackingNo: ''
  })

  // Decision Modal (Approve / Reject / Submit with Waiver)
  const [decisionModal, setDecisionModal] = useState(null)
  const [decisionForm, setDecisionForm] = useState({ approvedAmountVnd: '', waiverReason: '', note: '' })
  const [decisionBusy, setDecisionBusy] = useState(false)

  // VinaAuditDiffDrawer state
  const [auditDrawer, setAuditDrawer] = useState({
    open: false,
    title: '',
    subtitle: '',
    entries: []
  })

  const flash = useCallback((ok, text) => {
    setMsg({ ok, text })
    if (ok) {
      setTimeout(() => {
        setMsg(cur => (cur?.text === text ? null : cur))
      }, 5500)
    }
  }, [])

  const loadAll = useCallback(async (bf = bayFilters, cf = claimFilters) => {
    setLoading(true)
    try {
      const [sumRes, bayRes, claimRes] = await Promise.all([
        api.bayWarrantySummary(),
        api.bayWarrantyBays({
          q: bf.q || undefined,
          bayCode: bf.bayCode !== 'all' ? bf.bayCode : undefined,
          status: bf.status !== 'all' ? bf.status : undefined
        }),
        api.bayWarrantyClaims({
          q: cf.q || undefined,
          oemStatus: cf.oemStatus !== 'all' ? cf.oemStatus : undefined,
          missingReturnPart: cf.missingReturnPart === 'missing'
            ? 'true'
            : cf.missingReturnPart === 'returned'
              ? 'false'
              : undefined
        })
      ])
      setSummary(sumRes)
      setBays(bayRes?.bays || [])
      setBayJobs(bayRes?.items || [])
      const nextClaims = claimRes?.items || []
      setClaims(nextClaims)
      setSelectedClaimIds(prev => prev.filter(id => nextClaims.some(c => c.id === id)))
    } catch (e) {
      flash(false, e?.message || 'Không thể tải dữ liệu Điều độ Khoang & Bảo hành Hãng.')
    } finally {
      setLoading(false)
    }
  }, [bayFilters, claimFilters, flash])

  useEffect(() => {
    loadAll(bayFilters, claimFilters)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [bayFilters.q, bayFilters.bayCode, bayFilters.status, claimFilters.q, claimFilters.oemStatus, claimFilters.missingReturnPart])

  // Register Excel & PDF export on Topbar
  const exportConfig = useMemo(() => ({
    title: 'Điều độ Khoang Gantt (FRT) & Bảo hành Hãng (OEM Warranty)',
    fileNameBase: 'MiniService-KhoangGantt-BaoHanhHang',
    onExportExcel: () => {
      if (activeTab === 'gantt') {
        return exportTableXlsx({
          title: 'Bảng Điều độ Khoang Xưởng & Chấm công FRT',
          sheetName: 'Khoang_Gantt_FRT',
          fileName: 'DieuDoKhoang_FRT',
          columns: ['Khoang', 'Mã phiếu', 'Số RO', 'Biển số', 'Kỹ thuật viên', 'Khung giờ', 'FRT (h)', 'Thực tế (h)', 'Hiệu suất %', 'Trạng thái'],
          rows: bayJobs.map(j => [
            j.bayName,
            j.jobCode,
            j.roCode,
            j.plateNo,
            j.technicianName,
            `${String(j.startSlotHour).padStart(2, '0')}:00 - ${String(j.startSlotHour + j.durationSlots).padStart(2, '0')}:00`,
            j.frtHours,
            j.actualHours,
            j.efficiencyPct,
            BAY_STATUS_META[j.status]?.label || j.status
          ])
        })
      }
      return exportTableXlsx({
        title: 'Danh sách Yêu cầu Bảo hành Hãng (Closed-Loop OEM Warranty)',
        sheetName: 'BaoHanh_OEM',
        fileName: 'YeuCauBaoHanh_OEM',
        columns: ['Mã BH', 'Số RO', 'Biển số', 'Số khung (VIN)', 'Mã lỗi', 'Serial PT hỏng', 'Trả PT hỏng', 'Tổng đề nghị (VND)', 'Tiền Hãng duyệt (VND)', 'Trạng thái'],
        rows: claims.map(c => [
          c.claimCode,
          c.roCode,
          c.plateNo,
          c.vin,
          c.defectCode,
          c.failedPartSerial,
          c.failedPartReturned ? `Đã trả (${c.partReturnTrackingNo || 'OK'})` : 'Chưa trả',
          c.totalClaimedVnd,
          c.approvedAmountVnd,
          OEM_STATUS_META[c.oemStatus]?.label || c.oemStatus
        ])
      })
    },
    onExportPdf: () => {
      if (activeTab === 'gantt') {
        return exportTablePdf({
          title: 'Báo cáo Điều độ Khoang Xưởng & Hiệu suất KTV chuẩn FRT',
          sheetName: 'Khoang_Gantt_FRT',
          fileName: 'BaoCao_KhoangGantt_FRT',
          columns: ['Khoang', 'Số RO', 'Biển số', 'KTV', 'FRT (h)', 'Thực (h)', 'Hiệu suất', 'Trạng thái'],
          rows: bayJobs.map(j => [
            j.bayCode,
            j.roCode,
            j.plateNo,
            j.technicianName,
            `${j.frtHours}h`,
            `${j.actualHours}h`,
            j.actualHours > 0 ? `${j.efficiencyPct}%` : '—',
            BAY_STATUS_META[j.status]?.label || j.status
          ])
        })
      }
      return exportTablePdf({
        title: 'Báo cáo Vòng kín Yêu cầu Bảo hành Hãng (OEM Warranty)',
        sheetName: 'BaoHanh_OEM',
        fileName: 'BaoCao_BaoHanh_OEM',
        columns: ['Mã BH', 'Số RO', 'Mã lỗi', 'Trả PT hỏng', 'Đề nghị', 'Hãng duyệt', 'Trạng thái'],
        rows: claims.map(c => [
          c.claimCode,
          c.roCode,
          c.defectCode,
          c.failedPartReturned ? 'Đã trả' : 'Chưa trả',
          fmtMoney(c.totalClaimedVnd),
          fmtMoney(c.approvedAmountVnd),
          OEM_STATUS_META[c.oemStatus]?.label || c.oemStatus
        ])
      })
    }
  }), [activeTab, bayJobs, claims])
  useVinaPageExport(exportConfig, [exportConfig])

  const openAuditDrawerFor = async (entityType = null, entityId = null, title = 'Nhật ký kiểm toán Điều độ Khoang & Bảo hành Hãng', subtitle = '') => {
    try {
      const res = await api.bayWarrantyAudit({
        entityType: entityType || undefined,
        entityId: entityId || undefined,
        limit: 40
      })
      const entries = res?.items || []
      setAuditDrawer({
        open: true,
        title,
        subtitle: subtitle || `Tổng ${entries.length} mốc kiểm toán trước/sau gần nhất`,
        entries: entries.length > 0 ? entries : [{
          id: 'empty-aud',
          actionLabel: 'Chưa có lịch sử thay đổi',
          actor: 'Hệ thống',
          timestamp: new Date().toISOString(),
          before: {},
          after: {}
        }]
      })
    } catch (e) {
      flash(false, e?.message || 'Không thể tải nhật ký kiểm toán.')
    }
  }

  // Tab 1: Clock-In / Pause / Complete handler
  const handleClockAction = async (job, action) => {
    setBusyId(`bay-${job.id}`)
    try {
      const res = await api.bayWarrantyClockAction(job.id, { action })
      flash(true, res?.message || 'Đã cập nhật chấm công FRT.')
      await loadAll(bayFilters, claimFilters)
    } catch (e) {
      flash(false, e?.message || 'Cập nhật chấm công khoang thất bại.')
    } finally {
      setBusyId('')
    }
  }

  // Tab 2: Toggle FailedPartReturned
  const handleTogglePartReturn = async (claim) => {
    setBusyId(`clm-${claim.id}`)
    try {
      const nextVal = !claim.failedPartReturned
      const res = await api.bayWarrantyClaimTransition(claim.id, {
        failedPartReturned: nextVal,
        note: nextVal
          ? `Xác nhận kho đã nhận phụ tùng hỏng serial ${claim.failedPartSerial} để hoàn trả Hãng.`
          : 'Hủy xác nhận hoàn trả phụ tùng hỏng để kiểm tra lại.'
      })
      flash(true, res?.message || 'Đã cập nhật trạng thái trả phụ tùng hỏng.')
      await loadAll(bayFilters, claimFilters)
    } catch (e) {
      flash(false, e?.message || 'Không thể cập nhật trạng thái hoàn trả phụ tùng.')
    } finally {
      setBusyId('')
    }
  }

  // Tab 2: Direct transition (e.g. Submit to OEM or UnderReview)
  const handleDirectTransition = async (claim, targetStatus, extra = {}) => {
    setBusyId(`clm-${claim.id}`)
    try {
      const res = await api.bayWarrantyClaimTransition(claim.id, {
        targetStatus,
        ...extra
      })
      flash(true, res?.message || 'Đã chuyển trạng thái hồ sơ bảo hành.')
      await loadAll(bayFilters, claimFilters)
      return true
    } catch (e) {
      flash(false, e?.message || 'Chuyển trạng thái hồ sơ bảo hành thất bại.')
      return false
    } finally {
      setBusyId('')
    }
  }

  const openDecision = (claim, mode) => {
    setDecisionModal({ claim, mode })
    setDecisionForm({
      approvedAmountVnd: String(claim.totalClaimedVnd || 0),
      waiverReason: claim.waiverReason || '',
      note: mode === 'approve'
        ? 'Hãng đã đối chiếu phụ tùng hoàn trả và phê duyệt bồi hoàn theo định mức FRT.'
        : mode === 'reject'
          ? 'Yêu cầu đại lý bổ sung ảnh chụp cận cảnh mã lỗi và thông số đo kiểm GDS.'
          : ''
    })
  }

  const handleConfirmDecision = async (e) => {
    e.preventDefault()
    if (!decisionModal) return
    setDecisionBusy(true)
    const { claim, mode } = decisionModal
    try {
      let payload
      if (mode === 'approve') {
        payload = {
          targetStatus: 'ApprovedReimbursed',
          approvedAmountVnd: Number(decisionForm.approvedAmountVnd) || claim.totalClaimedVnd,
          note: decisionForm.note.trim() || undefined
        }
      } else if (mode === 'reject') {
        payload = {
          targetStatus: 'RejectedNeedsEvidence',
          note: decisionForm.note.trim() || 'Yêu cầu bổ sung chứng cứ kỹ thuật.'
        }
      } else {
        // submit_waiver
        payload = {
          targetStatus: 'SubmittedToOem',
          waiverReason: decisionForm.waiverReason.trim() || undefined,
          note: decisionForm.note.trim() || undefined
        }
      }
      const res = await api.bayWarrantyClaimTransition(claim.id, payload)
      setDecisionModal(null)
      flash(true, res?.message || 'Đã cập nhật quyết định bảo hành Hãng.')
      await loadAll(bayFilters, claimFilters)
      if (res?.diff) {
        setAuditDrawer({
          open: true,
          title: `Audit Diff · ${claim.claimCode}`,
          subtitle: `${claim.roCode} · ${claim.plateNo || claim.vin}`,
          entries: [res.diff]
        })
      }
    } catch (err) {
      flash(false, err?.message || 'Không thể xử lý yêu cầu.')
    } finally {
      setDecisionBusy(false)
    }
  }

  const handleCreateClaim = async (e) => {
    e.preventDefault()
    setCreateBusy(true)
    try {
      const res = await api.bayWarrantyClaimCreate({
        roCode: createForm.roCode.trim(),
        plateNo: createForm.plateNo.trim(),
        vin: createForm.vin.trim(),
        modelName: createForm.modelName.trim(),
        customerName: createForm.customerName.trim(),
        defectCode: createForm.defectCode.trim(),
        defectDescription: createForm.defectDescription.trim(),
        failedPartCode: createForm.failedPartCode.trim(),
        failedPartName: createForm.failedPartName.trim(),
        failedPartSerial: createForm.failedPartSerial.trim(),
        laborFrtHours: Number(createForm.laborFrtHours) || 1.0,
        laborFrtClaimedVnd: Number(createForm.laborFrtClaimedVnd) || 0,
        partsClaimedVnd: Number(createForm.partsClaimedVnd) || 0,
        failedPartReturned: Boolean(createForm.failedPartReturned),
        partReturnTrackingNo: createForm.partReturnTrackingNo.trim()
      })
      setCreateOpen(false)
      setActiveTab('warranty')
      flash(true, res?.message || 'Đã lập hồ sơ bảo hành Hãng mới.')
      await loadAll(bayFilters, claimFilters)
    } catch (err) {
      flash(false, err?.message || 'Không thể lập hồ sơ bảo hành mới.')
    } finally {
      setCreateBusy(false)
    }
  }

  const handleBatchSubmitClaims = async () => {
    if (selectedClaimIds.length === 0) return
    setBulkBusy(true)
    try {
      const res = await api.bayWarrantyClaimsBatchSubmit({ ids: selectedClaimIds })
      flash(true, res?.message || 'Đã gửi hồ sơ bảo hành hàng loạt lên Hãng.')
      setSelectedClaimIds([])
      await loadAll(bayFilters, claimFilters)
    } catch (e) {
      flash(false, e?.message || 'Gửi hồ sơ bảo hành hàng loạt thất bại.')
    } finally {
      setBulkBusy(false)
    }
  }

  // Selection helpers (Tab 2)
  const allClaimsSelected = claims.length > 0 && selectedClaimIds.length === claims.length
  const eligibleSelectedCount = useMemo(
    () => claims.filter(c => selectedClaimIds.includes(c.id) && ['Draft', 'RejectedNeedsEvidence'].includes(c.oemStatus) && c.failedPartReturned).length,
    [claims, selectedClaimIds]
  )

  const toggleClaimSelect = (id) => {
    setSelectedClaimIds(prev => (prev.includes(id) ? prev.filter(x => x !== id) : [...prev, id]))
  }
  const toggleAllClaims = () => {
    if (allClaimsSelected) setSelectedClaimIds([])
    else setSelectedClaimIds(claims.map(c => c.id))
  }
  const selectEligibleForOem = () => {
    const ids = claims.filter(c => ['Draft', 'RejectedNeedsEvidence'].includes(c.oemStatus) && c.failedPartReturned).map(c => c.id)
    if (ids.length === 0) {
      flash(false, 'Không có hồ sơ Nháp/Cần bổ sung nào đã xác nhận trả phụ tùng hỏng trong danh sách hiện tại.')
      return
    }
    setSelectedClaimIds(ids)
  }

  // Group bay jobs by bayCode for Gantt board
  const jobsByBay = useMemo(() => {
    const map = new Map()
    for (const b of bays) map.set(b.bayCode, [])
    for (const j of bayJobs) {
      if (!map.has(j.bayCode)) map.set(j.bayCode, [])
      map.get(j.bayCode).push(j)
    }
    return map
  }, [bays, bayJobs])

  // 5 KPIs for VinaKpiStrip
  const kpiItems = useMemo(() => [
    {
      key: 'capacity',
      label: 'Công suất khoang xưởng',
      value: summary ? `${summary.bayCapacityPct}%` : '—',
      subtext: summary ? `${summary.activeBays}/${summary.totalBays} khoang đang mở · ${summary.totalBayJobs} phiếu` : 'Ca 08:00–17:00',
      tone: 'brand',
      icon: <Wrench size={15} />,
      onClick: () => setActiveTab('gantt')
    },
    {
      key: 'frt',
      label: 'Hiệu suất KTV chuẩn FRT',
      value: summary ? `${summary.avgFrtEfficiencyPct}%` : '—',
      delta: summary ? `${summary.totalFrtHours}h / ${summary.totalActualHours}h` : '',
      deltaType: (summary?.avgFrtEfficiencyPct ?? 0) >= 100 ? 'up' : 'down',
      subtext: 'FRT định mức / Chấm công thực tế',
      tone: (summary?.avgFrtEfficiencyPct ?? 0) >= 100 ? 'brand' : 'warn',
      icon: <Gauge size={15} />,
      onClick: () => {
        setActiveTab('gantt')
        setBayFilters(f => ({ ...f, status: 'all' }))
      }
    },
    {
      key: 'pendingOem',
      label: 'Yêu cầu BH đang chờ Hãng',
      value: summary ? String(summary.pendingOemClaimsCount) : '—',
      subtext: summary ? `Nháp: ${summary.draftClaimsCount} · Thiếu PT trả: ${summary.missingReturnPartCount}` : 'Chờ thẩm định OEM',
      tone: 'warn',
      icon: <Clock size={15} />,
      onClick: () => {
        setActiveTab('warranty')
        setClaimFilters(f => ({ ...f, oemStatus: 'SubmittedToOem', missingReturnPart: 'all' }))
      }
    },
    {
      key: 'approvalRate',
      label: 'Tỷ lệ Hãng duyệt bồi hoàn',
      value: summary ? `${summary.oemApprovalRatePct}%` : '—',
      subtext: summary ? `Duyệt ${summary.approvedClaimsCount} · Cần bổ sung ${summary.rejectedClaimsCount}` : 'Vòng kín OEM',
      tone: 'info',
      icon: <ShieldCheck size={15} />,
      onClick: () => {
        setActiveTab('warranty')
        setClaimFilters(f => ({ ...f, oemStatus: 'ApprovedReimbursed', missingReturnPart: 'all' }))
      }
    },
    {
      key: 'approvedVnd',
      label: 'Tổng tiền Hãng duyệt',
      value: summary ? fmtMoney(summary.totalApprovedVnd) : '—',
      subtext: summary ? `Tổng đề nghị: ${fmtMoney(summary.totalClaimedVnd)}` : 'Quyết toán bảo hành',
      tone: 'brand',
      icon: <DollarSign size={15} />,
      onClick: () => {
        setActiveTab('warranty')
        setClaimFilters(f => ({ ...f, oemStatus: 'all', missingReturnPart: 'all' }))
      }
    }
  ], [summary])

  const baySavedViews = useMemo(() => [
    { id: 'bv_clocked', name: 'Đang bấm giờ tại khoang', filters: { q: '', bayCode: 'all', status: 'ClockedIn' }, count: summary?.clockedInJobs },
    { id: 'bv_paused', name: 'Tạm dừng chờ phụ tùng', filters: { q: '', bayCode: 'all', status: 'Paused' }, count: summary?.pausedJobs },
    { id: 'bv_sched', name: 'Đã xếp lịch trong ca', filters: { q: '', bayCode: 'all', status: 'Scheduled' }, count: summary?.scheduledJobs },
    { id: 'bv_done', name: 'Đã chốt hiệu suất FRT', filters: { q: '', bayCode: 'all', status: 'Completed' }, count: summary?.completedJobs }
  ], [summary])

  const claimSavedViews = useMemo(() => [
    { id: 'cv_missing', name: 'Thiếu trả phụ tùng hỏng (Bị chặn)', filters: { q: '', oemStatus: 'all', missingReturnPart: 'missing' }, count: summary?.missingReturnPartCount },
    { id: 'cv_draft', name: 'Nháp sẵn sàng gửi Hãng', filters: { q: '', oemStatus: 'Draft', missingReturnPart: 'all' }, count: summary?.draftClaimsCount },
    { id: 'cv_pending', name: 'Đã gửi / Chờ Hãng thẩm định', filters: { q: '', oemStatus: 'SubmittedToOem', missingReturnPart: 'all' }, count: summary?.submittedClaimsCount },
    { id: 'cv_approved', name: 'Đã duyệt quyết toán tiền', filters: { q: '', oemStatus: 'ApprovedReimbursed', missingReturnPart: 'all' }, count: summary?.approvedClaimsCount }
  ], [summary])

  const bayStatusPills = useMemo(() => [
    { key: 'all', label: 'Tất cả', active: bayFilters.status === 'all', count: summary?.totalBayJobs, onClick: () => setBayFilters(f => ({ ...f, status: 'all' })) },
    { key: 'ClockedIn', label: 'Đang bấm giờ', active: bayFilters.status === 'ClockedIn', count: summary?.clockedInJobs, onClick: () => setBayFilters(f => ({ ...f, status: 'ClockedIn' })) },
    { key: 'Paused', label: 'Tạm dừng', active: bayFilters.status === 'Paused', count: summary?.pausedJobs, onClick: () => setBayFilters(f => ({ ...f, status: 'Paused' })) },
    { key: 'Scheduled', label: 'Xếp lịch', active: bayFilters.status === 'Scheduled', count: summary?.scheduledJobs, onClick: () => setBayFilters(f => ({ ...f, status: 'Scheduled' })) },
    { key: 'Completed', label: 'Hoàn thành', active: bayFilters.status === 'Completed', count: summary?.completedJobs, onClick: () => setBayFilters(f => ({ ...f, status: 'Completed' })) }
  ], [bayFilters.status, summary])

  const claimStatusPills = useMemo(() => [
    { key: 'all', label: 'Tất cả', active: claimFilters.oemStatus === 'all', count: summary?.totalWarrantyClaims, onClick: () => setClaimFilters(f => ({ ...f, oemStatus: 'all' })) },
    { key: 'Draft', label: 'Nháp', active: claimFilters.oemStatus === 'Draft', count: summary?.draftClaimsCount, onClick: () => setClaimFilters(f => ({ ...f, oemStatus: 'Draft' })) },
    { key: 'SubmittedToOem', label: 'Đã gửi Hãng', active: claimFilters.oemStatus === 'SubmittedToOem', count: summary?.submittedClaimsCount, onClick: () => setClaimFilters(f => ({ ...f, oemStatus: 'SubmittedToOem' })) },
    { key: 'UnderReview', label: 'Đang thẩm định', active: claimFilters.oemStatus === 'UnderReview', count: summary?.underReviewClaimsCount, onClick: () => setClaimFilters(f => ({ ...f, oemStatus: 'UnderReview' })) },
    { key: 'ApprovedReimbursed', label: 'Đã duyệt tiền', active: claimFilters.oemStatus === 'ApprovedReimbursed', count: summary?.approvedClaimsCount, onClick: () => setClaimFilters(f => ({ ...f, oemStatus: 'ApprovedReimbursed' })) },
    { key: 'RejectedNeedsEvidence', label: 'Cần bổ sung', active: claimFilters.oemStatus === 'RejectedNeedsEvidence', count: summary?.rejectedClaimsCount, onClick: () => setClaimFilters(f => ({ ...f, oemStatus: 'RejectedNeedsEvidence' })) }
  ], [claimFilters.oemStatus, summary])

  return (
    <div style={{ display: 'grid', gap: 14, minWidth: 0, maxWidth: '100%' }}>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      {/* 1. SHARED KPI STRIP (5 KPIs) */}
      <VinaKpiStrip
        items={kpiItems}
        loading={loading && !summary}
        activeKey={activeTab === 'gantt' ? 'capacity' : 'pendingOem'}
      />

      {/* 2. MAIN WORKSPACE CARD WITH 2 TABS */}
      <section className="card" style={{ marginBottom: 0, minWidth: 0, maxWidth: '100%' }}>
        <div className="card-header" style={{ flexWrap: 'wrap', gap: 10 }}>
          <div style={{ minWidth: 0 }}>
            <h2 className="card-title" style={{ margin: 0 }}>
              Điều độ Khoang Xưởng Gantt (FRT) &amp; Vòng kín Bảo hành Hãng (OEM)
            </h2>
            <div className="muted">
              Theo dõi tải 6 khoang sửa chữa theo khung giờ 08:00–17:00, bấm giờ KTV chuẩn Flat-Rate Time và kiểm soát hoàn trả phụ tùng hỏng bắt buộc trước khi gửi Hãng.
            </div>
          </div>

          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center' }}>
            <button
              type="button"
              className="btn ghost sm"
              onClick={() => openAuditDrawerFor(null, null, 'Nhật ký Audit · Điều độ Khoang & Bảo hành Hãng')}
            >
              <History size={14} /> Nhật ký Audit
            </button>
            <div className="tabs" style={{ marginBottom: 0 }}>
              <button
                type="button"
                className={`tab-btn ${activeTab === 'gantt' ? 'active' : ''}`}
                style={activeTab === 'gantt' ? { background: '#fff', color: 'var(--brand)', boxShadow: 'var(--shadow-xs)' } : undefined}
                onClick={() => setActiveTab('gantt')}
              >
                1. Bảng Gantt Khoang Xưởng &amp; Chấm công FRT ({bayJobs.length})
              </button>
              <button
                type="button"
                className={`tab-btn ${activeTab === 'warranty' ? 'active' : ''}`}
                style={activeTab === 'warranty' ? { background: '#fff', color: 'var(--brand)', boxShadow: 'var(--shadow-xs)' } : undefined}
                onClick={() => setActiveTab('warranty')}
              >
                2. Vòng kín Yêu cầu Bảo hành Hãng ({claims.length})
              </button>
            </div>
          </div>
        </div>

        {activeTab === 'gantt' ? (
          <div style={{ display: 'grid', gap: 14, minWidth: 0 }}>
            <VinaSavedViewsBar
              appCode="miniservice"
              screenKey="bay-gantt-jobs"
              currentFilters={bayFilters}
              defaultViews={baySavedViews}
              onApplyView={(f) => setBayFilters({
                q: f?.q || '',
                bayCode: f?.bayCode || 'all',
                status: f?.status || 'all'
              })}
              onResetFilters={() => setBayFilters({ q: '', bayCode: 'all', status: 'all' })}
              allLabel="Tất cả phiếu khoang"
              saveButtonLabel="Lưu góc nhìn"
            />

            <VinaListToolbar
              searchValue={bayFilters.q}
              onSearchChange={(q) => setBayFilters(f => ({ ...f, q }))}
              searchPlaceholder="Tìm RO, biển số, VIN, kỹ thuật viên, hạng mục..."
              filters={bayStatusPills}
              extra={
                <select
                  aria-label="Lọc theo khoang sửa chữa"
                  value={bayFilters.bayCode}
                  onChange={(e) => setBayFilters(f => ({ ...f, bayCode: e.target.value }))}
                  style={{ height: 34, padding: '0 10px', borderRadius: 8, border: '1px solid var(--border-strong)', background: '#fff', fontSize: 12.5, maxWidth: '100%' }}
                >
                  <option value="all">Tất cả 6 khoang sửa chữa</option>
                  {bays.map(b => (
                    <option key={b.bayCode} value={b.bayCode}>{b.bayName}</option>
                  ))}
                </select>
              }
              primaryAction={{
                label: 'Lập yêu cầu Bảo hành Hãng',
                icon: <Plus size={15} />,
                onClick: () => setCreateOpen(true)
              }}
            />

            {/* VISUAL HORIZONTAL GANTT TIME-SLOT BAY BOARD (08:00 - 17:00) */}
            {loading ? (
              <VinaSkeletonTable rows={6} columns={7} />
            ) : (
              <>
                <div
                  style={{
                    overflowX: 'auto',
                    maxWidth: '100%',
                    border: '1px solid var(--border)',
                    borderRadius: 12,
                    background: '#fff'
                  }}
                  aria-label="Bảng Gantt điều độ 6 khoang xưởng từ 08:00 đến 17:00"
                >
                  <div style={{ minWidth: 920 }}>
                    {/* Gantt Time Header */}
                    <div
                      style={{
                        display: 'grid',
                        gridTemplateColumns: '210px repeat(9, minmax(76px, 1fr))',
                        background: '#f8fafc',
                        borderBottom: '1px solid var(--border)',
                        fontSize: 12,
                        fontWeight: 700,
                        color: '#475569'
                      }}
                    >
                      <div style={{ padding: '10px 12px', borderRight: '1px solid var(--border)' }}>
                        Khoang sửa chữa (6 Bay)
                      </div>
                      {TIME_SLOTS.map(hr => (
                        <div
                          key={hr}
                          style={{
                            padding: '10px 6px',
                            textAlign: 'center',
                            borderRight: hr < 16 ? '1px dashed #e2e8f0' : 'none'
                          }}
                        >
                          {String(hr).padStart(2, '0')}:00
                        </div>
                      ))}
                    </div>

                    {/* 6 Bay Rows */}
                    {(bays.length > 0 ? bays : []).map((bay, bayIdx) => {
                      const rowJobs = jobsByBay.get(bay.bayCode) || []
                      return (
                        <div
                          key={bay.bayCode}
                          style={{
                            display: 'grid',
                            gridTemplateColumns: '210px repeat(9, minmax(76px, 1fr))',
                            borderBottom: bayIdx < bays.length - 1 ? '1px solid var(--border)' : 'none',
                            minHeight: 82,
                            position: 'relative',
                            background: bayIdx % 2 === 0 ? '#ffffff' : '#fcfcfd'
                          }}
                        >
                          {/* Bay Name Label */}
                          <div
                            style={{
                              padding: '10px 12px',
                              borderRight: '1px solid var(--border)',
                              display: 'flex',
                              flexDirection: 'column',
                              justifyContent: 'center',
                              gap: 4
                            }}
                          >
                            <span className="mono" style={{ fontSize: 11, fontWeight: 700, color: 'var(--brand)' }}>
                              {bay.bayCode}
                            </span>
                            <span style={{ fontSize: 12.5, fontWeight: 700, color: '#0f172a', lineHeight: 1.3 }}>
                              {bay.bayName.replace(/^Khoang \d+\s*—\s*/, '')}
                            </span>
                            <span className="muted" style={{ fontSize: 11 }}>
                              {rowJobs.length} công việc trong ca
                            </span>
                          </div>

                          {/* 9-hour Slot Track */}
                          <div
                            style={{
                              gridColumn: '2 / span 9',
                              display: 'grid',
                              gridTemplateColumns: 'repeat(9, minmax(0, 1fr))',
                              alignItems: 'center',
                              padding: '8px 4px',
                              gap: 4,
                              backgroundImage: 'repeating-linear-gradient(to right, transparent, transparent calc(100%/9 - 1px), #f1f5f9 calc(100%/9 - 1px), #f1f5f9 calc(100%/9))'
                            }}
                          >
                            {rowJobs.length === 0 ? (
                              <div
                                style={{
                                  gridColumn: '1 / -1',
                                  textAlign: 'center',
                                  fontSize: 12,
                                  color: '#94a3b8',
                                  padding: '8px 0'
                                }}
                              >
                                Khoang trống theo bộ lọc hiện tại
                              </div>
                            ) : (
                              rowJobs.map(job => {
                                const startCol = Math.max(1, Math.min(9, (job.startSlotHour - 8) + 1))
                                const span = Math.max(1, Math.min(10 - startCol, job.durationSlots || 1))
                                const st = BAY_STATUS_META[job.status] || BAY_STATUS_META.Scheduled
                                const isBusy = busyId === `bay-${job.id}`
                                return (
                                  <div
                                    key={job.id}
                                    style={{
                                      gridColumn: `${startCol} / span ${span}`,
                                      background: st.bg,
                                      border: `1px solid ${st.border}`,
                                      borderLeft: `4px solid ${st.border}`,
                                      borderRadius: 8,
                                      padding: '7px 9px',
                                      display: 'grid',
                                      gap: 4,
                                      minWidth: 0
                                    }}
                                  >
                                    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                                      <span className="mono" style={{ fontWeight: 800, fontSize: 12, color: st.text, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                                        {job.roCode} · {job.plateNo}
                                      </span>
                                      <span
                                        style={{
                                          fontSize: 10.5,
                                          fontWeight: 700,
                                          padding: '1px 6px',
                                          borderRadius: 999,
                                          background: '#ffffff',
                                          color: job.actualHours <= 0 ? '#64748b' : job.efficiencyPct >= 100 ? '#047857' : job.efficiencyPct >= 85 ? '#b45309' : '#b91c1c',
                                          border: '1px solid rgba(15,23,42,0.08)',
                                          whiteSpace: 'nowrap'
                                        }}
                                      >
                                        {job.actualHours > 0 ? `FRT ${job.efficiencyPct}%` : `FRT ${job.frtHours}h`}
                                      </span>
                                    </div>
                                    <div style={{ fontSize: 11.5, color: '#334155', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }} title={job.serviceSummary}>
                                      {job.technicianName} — {job.serviceSummary}
                                    </div>
                                    <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4, alignItems: 'center', marginTop: 2 }}>
                                      {job.status !== 'ClockedIn' && job.status !== 'Completed' && (
                                        <button
                                          type="button"
                                          className="btn xs"
                                          disabled={isBusy}
                                          onClick={() => handleClockAction(job, 'clock_in')}
                                          style={{ padding: '2px 7px', fontSize: 11 }}
                                        >
                                          <Play size={11} /> Vào
                                        </button>
                                      )}
                                      {job.status === 'ClockedIn' && (
                                        <button
                                          type="button"
                                          className="btn ghost xs"
                                          disabled={isBusy}
                                          onClick={() => handleClockAction(job, 'pause')}
                                          style={{ padding: '2px 7px', fontSize: 11 }}
                                        >
                                          <Pause size={11} /> Dừng
                                        </button>
                                      )}
                                      {job.status !== 'Completed' && (
                                        <button
                                          type="button"
                                          className="btn success xs"
                                          disabled={isBusy}
                                          onClick={() => handleClockAction(job, 'complete')}
                                          style={{ padding: '2px 7px', fontSize: 11 }}
                                        >
                                          <CheckCircle2 size={11} /> Xong
                                        </button>
                                      )}
                                      <button
                                        type="button"
                                        className="btn ghost xs"
                                        onClick={() => openAuditDrawerFor('BayJob', job.id, `Audit FRT · ${job.roCode}`, `${job.bayName} · ${job.technicianName}`)}
                                        style={{ padding: '2px 6px', fontSize: 11 }}
                                        title="Xem nhật ký chấm công trước/sau"
                                      >
                                        <History size={11} />
                                      </button>
                                    </div>
                                  </div>
                                )
                              })
                            )}
                          </div>
                        </div>
                      )
                    })}
                  </div>
                </div>

                {/* DETAILED CLOCK-IN / FRT TABLE */}
                {bayJobs.length === 0 ? (
                  <VinaEmptyState
                    title="Không có công việc khoang nào khớp bộ lọc"
                    description="Đặt lại bộ lọc khoang hoặc trạng thái để xem toàn bộ 10 phiếu điều độ trong ca."
                    action={{ label: 'Đặt lại bộ lọc', onClick: () => setBayFilters({ q: '', bayCode: 'all', status: 'all' }) }}
                  />
                ) : (
                  <div className="table-wrap" data-no-row-detail="true" style={{ overflowX: 'auto', maxWidth: '100%' }}>
                    <table>
                      <thead>
                        <tr>
                          <th>Khoang &amp; Khung giờ</th>
                          <th>Số RO / Xe</th>
                          <th>Kỹ thuật viên &amp; Hạng mục</th>
                          <th>Định mức FRT / Thực tế</th>
                          <th>Hiệu suất FRT%</th>
                          <th>Trạng thái</th>
                          <th style={{ width: 225 }}>Chấm công nhanh</th>
                        </tr>
                      </thead>
                      <tbody>
                        {bayJobs.map(job => {
                          const isBusy = busyId === `bay-${job.id}`
                          return (
                            <tr key={job.id}>
                              <td>
                                <div style={{ fontWeight: 700 }}>{job.bayCode}</div>
                                <div className="muted" style={{ fontSize: 11.5 }}>
                                  {String(job.startSlotHour).padStart(2, '0')}:00 – {String(job.startSlotHour + job.durationSlots).padStart(2, '0')}:00 ({job.durationSlots}h)
                                </div>
                              </td>
                              <td>
                                <div className="mono" style={{ fontWeight: 700 }}>{job.roCode}</div>
                                <div style={{ fontSize: 12 }}>{job.plateNo} · {job.modelName}</div>
                                <div className="muted mono" style={{ fontSize: 11 }}>{job.vin}</div>
                              </td>
                              <td>
                                <div style={{ fontWeight: 600 }}>{job.technicianName}</div>
                                <div style={{ fontSize: 12, color: '#334155' }}>{job.serviceSummary}</div>
                                {job.notes && <div className="muted" style={{ fontSize: 11.5 }}>{job.notes}</div>}
                              </td>
                              <td className="mono">
                                <div>FRT: <strong>{job.frtHours.toFixed(2)}h</strong></div>
                                <div className="muted">Thực: <strong>{job.actualHours.toFixed(2)}h</strong></div>
                              </td>
                              <td>
                                <FrtEfficiencyBadge pct={job.efficiencyPct} actualHours={job.actualHours} />
                              </td>
                              <td>
                                <BayStatusBadge status={job.status} />
                              </td>
                              <td>
                                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5 }}>
                                  {job.status !== 'ClockedIn' && job.status !== 'Completed' && (
                                    <button type="button" className="btn xs" disabled={isBusy} onClick={() => handleClockAction(job, 'clock_in')}>
                                      <Play size={12} /> Bấm giờ Vào
                                    </button>
                                  )}
                                  {job.status === 'ClockedIn' && (
                                    <button type="button" className="btn ghost xs" disabled={isBusy} onClick={() => handleClockAction(job, 'pause')}>
                                      <Pause size={12} /> Tạm dừng
                                    </button>
                                  )}
                                  {job.status !== 'Completed' && (
                                    <button type="button" className="btn success xs" disabled={isBusy} onClick={() => handleClockAction(job, 'complete')}>
                                      <CheckCircle2 size={12} /> Hoàn thành
                                    </button>
                                  )}
                                  <button
                                    type="button"
                                    className="btn ghost xs"
                                    onClick={() => openAuditDrawerFor('BayJob', job.id, `Audit FRT · ${job.jobCode}`, `${job.roCode} · ${job.bayName}`)}
                                  >
                                    <History size={12} /> Audit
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
              </>
            )}
          </div>
        ) : (
          /* TAB 2: CLOSED-LOOP OEM WARRANTY CLAIMS */
          <div style={{ display: 'grid', gap: 14, minWidth: 0 }}>
            <VinaSavedViewsBar
              appCode="miniservice"
              screenKey="oem-warranty-claims"
              currentFilters={claimFilters}
              defaultViews={claimSavedViews}
              onApplyView={(f) => setClaimFilters({
                q: f?.q || '',
                oemStatus: f?.oemStatus || 'all',
                missingReturnPart: f?.missingReturnPart || 'all'
              })}
              onResetFilters={() => setClaimFilters({ q: '', oemStatus: 'all', missingReturnPart: 'all' })}
              allLabel="Tất cả hồ sơ bảo hành"
              saveButtonLabel="Lưu góc nhìn"
            />

            <VinaListToolbar
              searchValue={claimFilters.q}
              onSearchChange={(q) => setClaimFilters(f => ({ ...f, q }))}
              searchPlaceholder="Tìm mã BH, số RO, biển số, VIN, mã lỗi, serial phụ tùng hỏng..."
              filters={claimStatusPills}
              extra={
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center' }}>
                  <select
                    aria-label="Lọc tình trạng trả phụ tùng hỏng"
                    value={claimFilters.missingReturnPart}
                    onChange={(e) => setClaimFilters(f => ({ ...f, missingReturnPart: e.target.value }))}
                    style={{ height: 34, padding: '0 10px', borderRadius: 8, border: '1px solid var(--border-strong)', background: '#fff', fontSize: 12.5 }}
                  >
                    <option value="all">Tất cả tình trạng trả PT hỏng</option>
                    <option value="missing">Chưa trả PT hỏng ({summary?.missingReturnPartCount ?? 0})</option>
                    <option value="returned">Đã xác nhận trả PT hỏng</option>
                  </select>
                  <button
                    type="button"
                    className="btn ghost sm"
                    onClick={selectEligibleForOem}
                    title="Chọn nhanh các hồ sơ đủ điều kiện gửi lên Hãng"
                  >
                    <Send size={14} /> Chọn hồ sơ đủ điều kiện gửi
                  </button>
                </div>
              }
              primaryAction={{
                label: 'Lập yêu cầu Bảo hành Hãng',
                icon: <Plus size={15} />,
                onClick: () => setCreateOpen(true)
              }}
            />

            {loading ? (
              <VinaSkeletonTable rows={6} columns={7} />
            ) : claims.length === 0 ? (
              <VinaEmptyState
                title="Không có hồ sơ bảo hành Hãng nào khớp bộ lọc"
                description="Đặt lại bộ lọc hoặc lập hồ sơ Yêu cầu Bảo hành mới liên kết với Lệnh sửa chữa (RO)."
                action={{ label: 'Đặt lại bộ lọc', onClick: () => setClaimFilters({ q: '', oemStatus: 'all', missingReturnPart: 'all' }) }}
                secondaryAction={{ label: '+ Lập yêu cầu Bảo hành Hãng', onClick: () => setCreateOpen(true) }}
              />
            ) : (
              <div className="table-wrap" data-no-row-detail="true" style={{ overflowX: 'auto', maxWidth: '100%' }}>
                <table>
                  <thead>
                    <tr>
                      <th style={{ width: 38, textAlign: 'center' }}>
                        <input
                          type="checkbox"
                          checked={allClaimsSelected}
                          onChange={toggleAllClaims}
                          aria-label="Chọn tất cả hồ sơ bảo hành hiển thị"
                        />
                      </th>
                      <th>Mã BH / Số RO</th>
                      <th>Xe &amp; Mã lỗi hư hỏng</th>
                      <th>Phụ tùng hỏng &amp; Hoàn trả Hãng</th>
                      <th>Chi phí đề nghị / Hãng duyệt</th>
                      <th>Trạng thái Hãng</th>
                      <th style={{ width: 235 }}>Vòng kín OEM</th>
                    </tr>
                  </thead>
                  <tbody>
                    {claims.map(c => {
                      const isSelected = selectedClaimIds.includes(c.id)
                      const isBusy = busyId === `clm-${c.id}`
                      const canSubmit = ['Draft', 'RejectedNeedsEvidence'].includes(c.oemStatus)
                      const canReview = c.oemStatus === 'SubmittedToOem'
                      const canDecide = ['SubmittedToOem', 'UnderReview'].includes(c.oemStatus)
                      return (
                        <tr key={c.id} style={isSelected ? { background: '#f0fdf4' } : undefined}>
                          <td style={{ textAlign: 'center' }}>
                            <input
                              type="checkbox"
                              checked={isSelected}
                              onChange={() => toggleClaimSelect(c.id)}
                              aria-label={`Chọn hồ sơ ${c.claimCode}`}
                            />
                          </td>
                          <td>
                            <div className="mono" style={{ fontWeight: 800, color: 'var(--brand)' }}>{c.claimCode}</div>
                            <div className="mono" style={{ fontSize: 12 }}>RO: {c.roCode}</div>
                            <div className="muted" style={{ fontSize: 11.5 }}>{c.customerName}</div>
                          </td>
                          <td>
                            <div style={{ fontWeight: 600 }}>{c.plateNo || '—'} · {c.modelName}</div>
                            <div className="mono muted" style={{ fontSize: 11 }}>{c.vin}</div>
                            <div style={{ marginTop: 4 }}>
                              <span className="badge danger mono">{c.defectCode}</span>{' '}
                              <span style={{ fontSize: 12 }}>{c.defectDescription}</span>
                            </div>
                          </td>
                          <td>
                            <div style={{ fontWeight: 600, fontSize: 12.5 }}>{c.failedPartName}</div>
                            <div className="mono muted" style={{ fontSize: 11.5 }}>
                              Serial: <strong>{c.failedPartSerial}</strong>
                            </div>
                            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, alignItems: 'center', marginTop: 6 }}>
                              {c.failedPartReturned ? (
                                <span className="badge success">
                                  <PackageCheck size={12} style={{ marginRight: 4 }} />
                                  Đã trả Hãng {c.partReturnTrackingNo ? `(${c.partReturnTrackingNo})` : ''}
                                </span>
                              ) : (
                                <span className="badge danger">
                                  <PackageX size={12} style={{ marginRight: 4 }} />
                                  Chưa trả PT hỏng — Chặn gửi
                                </span>
                              )}
                              {['Draft', 'RejectedNeedsEvidence'].includes(c.oemStatus) && (
                                <button
                                  type="button"
                                  className="btn ghost xs"
                                  disabled={isBusy}
                                  onClick={() => handleTogglePartReturn(c)}
                                >
                                  {c.failedPartReturned ? 'Hủy xác nhận' : 'Xác nhận đã trả PT'}
                                </button>
                              )}
                            </div>
                          </td>
                          <td className="mono" style={{ fontSize: 12 }}>
                            <div>Công FRT ({c.laborFrtHours}h): {fmtMoney(c.laborFrtClaimedVnd)}</div>
                            <div>Phụ tùng: {fmtMoney(c.partsClaimedVnd)}</div>
                            <div style={{ fontWeight: 700, borderTop: '1px dashed var(--border)', marginTop: 3, paddingTop: 3 }}>
                              Đề nghị: {fmtMoney(c.totalClaimedVnd)}
                            </div>
                            {c.approvedAmountVnd > 0 && (
                              <div style={{ color: '#047857', fontWeight: 800 }}>
                                Hãng duyệt: {fmtMoney(c.approvedAmountVnd)}
                              </div>
                            )}
                          </td>
                          <td>
                            <OemStatusBadge status={c.oemStatus} />
                            {c.oemDecisionNote && (
                              <div className="muted" style={{ fontSize: 11.5, marginTop: 4, maxWidth: 210 }}>
                                {c.oemDecisionNote}
                              </div>
                            )}
                            {c.submittedAtUtc && (
                              <div className="muted" style={{ fontSize: 11, marginTop: 2 }}>
                                Gửi: {fmtDateTime(c.submittedAtUtc)}
                              </div>
                            )}
                          </td>
                          <td>
                            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5 }}>
                              {canSubmit && (
                                <button
                                  type="button"
                                  className={`btn xs ${c.failedPartReturned ? '' : 'danger'}`}
                                  disabled={isBusy}
                                  onClick={() => {
                                    if (!c.failedPartReturned) {
                                      openDecision(c, 'submit_waiver')
                                    } else {
                                      handleDirectTransition(c, 'SubmittedToOem')
                                    }
                                  }}
                                >
                                  <Send size={12} /> Gửi Hãng
                                </button>
                              )}
                              {canReview && (
                                <button
                                  type="button"
                                  className="btn ghost xs"
                                  disabled={isBusy}
                                  onClick={() => handleDirectTransition(c, 'UnderReview', { note: 'Hãng đã tiếp nhận hồ sơ và chuyển tổ thẩm định kỹ thuật.' })}
                                >
                                  <Clock size={12} /> Thẩm định
                                </button>
                              )}
                              {canDecide && (
                                <>
                                  <button
                                    type="button"
                                    className="btn success xs"
                                    disabled={isBusy}
                                    onClick={() => openDecision(c, 'approve')}
                                  >
                                    <CheckCircle2 size={12} /> Duyệt tiền
                                  </button>
                                  <button
                                    type="button"
                                    className="btn danger xs"
                                    disabled={isBusy}
                                    onClick={() => openDecision(c, 'reject')}
                                  >
                                    <XCircle size={12} /> Yêu cầu bổ sung
                                  </button>
                                </>
                              )}
                              <button
                                type="button"
                                className="btn ghost xs"
                                onClick={() => openAuditDrawerFor('WarrantyClaim', c.id, `Audit Bảo hành · ${c.claimCode}`, `${c.roCode} · ${c.plateNo || c.vin}`)}
                              >
                                <History size={12} /> Audit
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
        )}
      </section>

      {/* 3. SHARED FLOATING BULK BAR (Gửi hồ sơ Bảo hành lên Hãng hàng loạt) */}
      <VinaFloatingBulkBar
        selectedCount={activeTab === 'warranty' ? selectedClaimIds.length : 0}
        totalCount={claims.length}
        unitLabel="hồ sơ bảo hành"
        onSelectAll={toggleAllClaims}
        onClearSelection={() => setSelectedClaimIds([])}
        actions={[
          {
            key: 'batch-submit-oem',
            label: `Gửi hồ sơ Bảo hành lên Hãng hàng loạt (${eligibleSelectedCount} hợp lệ)`,
            variant: 'primary',
            icon: <Send size={14} />,
            loading: bulkBusy,
            loadingLabel: 'Đang gửi lên Cổng Hãng...',
            onClick: handleBatchSubmitClaims
          }
        ]}
      />

      {/* 4. SHARED AUDIT DIFF DRAWER */}
      <VinaAuditDiffDrawer
        open={auditDrawer.open}
        onClose={() => setAuditDrawer(prev => ({ ...prev, open: false }))}
        title={auditDrawer.title}
        subtitle={auditDrawer.subtitle}
        entries={auditDrawer.entries}
        fieldLabels={AUDIT_FIELD_LABELS}
        initialChangedOnly={false}
      />

      {/* 5. MODAL: CREATE NEW OEM WARRANTY CLAIM */}
      {createOpen && (
        <Modal
          title="Lập Yêu cầu Bảo hành Hãng mới (OEM Warranty Claim)"
          top
          onClose={() => setCreateOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setCreateOpen(false)}>Hủy</button>
              <button type="submit" form="create-warranty-claim-form" className="btn sm" disabled={createBusy}>
                <Plus size={14} /> {createBusy ? 'Đang lưu...' : 'Tạo hồ sơ bảo hành'}
              </button>
            </>
          }
        >
          <form id="create-warranty-claim-form" onSubmit={handleCreateClaim} style={{ display: 'grid', gap: 10 }}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: 10 }}>
              <label className="field">
                <span>Số RO liên kết *</span>
                <input required value={createForm.roCode} onChange={e => setCreateForm(f => ({ ...f, roCode: e.target.value }))} />
              </label>
              <label className="field">
                <span>Số khung (VIN) *</span>
                <input required className="mono" value={createForm.vin} onChange={e => setCreateForm(f => ({ ...f, vin: e.target.value }))} />
              </label>
              <label className="field">
                <span>Biển số xe</span>
                <input value={createForm.plateNo} onChange={e => setCreateForm(f => ({ ...f, plateNo: e.target.value }))} />
              </label>
              <label className="field">
                <span>Dòng xe</span>
                <input value={createForm.modelName} onChange={e => setCreateForm(f => ({ ...f, modelName: e.target.value }))} />
              </label>
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: 10 }}>
              <label className="field">
                <span>Mã lỗi Hãng (Defect Code) *</span>
                <input required className="mono" value={createForm.defectCode} onChange={e => setCreateForm(f => ({ ...f, defectCode: e.target.value }))} />
              </label>
              <label className="field">
                <span>Serial phụ tùng hỏng *</span>
                <input className="mono" value={createForm.failedPartSerial} onChange={e => setCreateForm(f => ({ ...f, failedPartSerial: e.target.value }))} />
              </label>
              <label className="field">
                <span>Tên phụ tùng hỏng</span>
                <input value={createForm.failedPartName} onChange={e => setCreateForm(f => ({ ...f, failedPartName: e.target.value }))} />
              </label>
              <label className="field">
                <span>Khách hàng</span>
                <input value={createForm.customerName} onChange={e => setCreateForm(f => ({ ...f, customerName: e.target.value }))} />
              </label>
            </div>
            <label className="field">
              <span>Mô tả hư hỏng kỹ thuật</span>
              <input value={createForm.defectDescription} onChange={e => setCreateForm(f => ({ ...f, defectDescription: e.target.value }))} />
            </label>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: 10 }}>
              <label className="field">
                <span>Giờ công FRT</span>
                <input type="number" step="0.1" min="0.1" value={createForm.laborFrtHours} onChange={e => setCreateForm(f => ({ ...f, laborFrtHours: e.target.value }))} />
              </label>
              <label className="field">
                <span>Tiền công FRT đề nghị (VND)</span>
                <input type="number" min="0" value={createForm.laborFrtClaimedVnd} onChange={e => setCreateForm(f => ({ ...f, laborFrtClaimedVnd: e.target.value }))} />
              </label>
              <label className="field">
                <span>Tiền phụ tùng đề nghị (VND)</span>
                <input type="number" min="0" value={createForm.partsClaimedVnd} onChange={e => setCreateForm(f => ({ ...f, partsClaimedVnd: e.target.value }))} />
              </label>
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 12, alignItems: 'center', padding: '8px 10px', borderRadius: 8, background: '#f8fafc', border: '1px solid var(--border)' }}>
              <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontWeight: 600, cursor: 'pointer' }}>
                <input
                  type="checkbox"
                  checked={createForm.failedPartReturned}
                  onChange={e => setCreateForm(f => ({ ...f, failedPartReturned: e.target.checked }))}
                />
                Đã hoàn trả phụ tùng hỏng về kho bảo hành Hãng
              </label>
              {createForm.failedPartReturned && (
                <input
                  placeholder="Mã vận đơn hoàn trả (tùy chọn)"
                  value={createForm.partReturnTrackingNo}
                  onChange={e => setCreateForm(f => ({ ...f, partReturnTrackingNo: e.target.value }))}
                  style={{ flex: '1 1 180px', height: 34, padding: '0 10px', borderRadius: 8, border: '1px solid var(--border-strong)' }}
                />
              )}
            </div>
          </form>
        </Modal>
      )}

      {/* 6. MODAL: APPROVE / REJECT / SUBMIT GUARD */}
      {decisionModal && (
        <Modal
          title={
            decisionModal.mode === 'approve'
              ? `Hãng duyệt quyết toán · ${decisionModal.claim.claimCode}`
              : decisionModal.mode === 'reject'
                ? `Hãng từ chối / Yêu cầu bổ sung · ${decisionModal.claim.claimCode}`
                : `Cảnh báo thiếu trả phụ tùng hỏng · ${decisionModal.claim.claimCode}`
          }
          size="sm"
          top
          onClose={() => setDecisionModal(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDecisionModal(null)}>Đóng</button>
              {decisionModal.mode === 'submit_waiver' && (
                <button
                  type="button"
                  className="btn success sm"
                  disabled={decisionBusy}
                  onClick={async () => {
                    setDecisionBusy(true)
                    const ok = await handleDirectTransition(decisionModal.claim, 'SubmittedToOem', {
                      failedPartReturned: true,
                      note: 'Đã xác nhận nhận đủ phụ tùng hỏng và gửi hồ sơ lên Hãng.'
                    })
                    setDecisionBusy(false)
                    if (ok) setDecisionModal(null)
                  }}
                >
                  <PackageCheck size={14} /> Xác nhận đã trả PT &amp; Gửi Hãng
                </button>
              )}
              <button type="submit" form="warranty-decision-form" className={`btn sm ${decisionModal.mode === 'reject' ? 'danger' : ''}`} disabled={decisionBusy}>
                {decisionBusy ? 'Đang xử lý...' : decisionModal.mode === 'approve' ? 'Xác nhận duyệt bồi hoàn' : decisionModal.mode === 'reject' ? 'Gửi yêu cầu bổ sung' : 'Gửi kèm lý do miễn trả'}
              </button>
            </>
          }
        >
          <form id="warranty-decision-form" onSubmit={handleConfirmDecision} style={{ display: 'grid', gap: 12 }}>
            {decisionModal.mode === 'submit_waiver' && (
              <div style={{ padding: '10px 12px', borderRadius: 8, background: '#fef2f2', border: '1px solid #fca5a5', color: '#991b1b', fontSize: 12.5, display: 'flex', gap: 8 }}>
                <AlertTriangle size={18} style={{ flexShrink: 0, marginTop: 2 }} />
                <div>
                  Phụ tùng hỏng <strong className="mono">{decisionModal.claim.failedPartSerial}</strong> chưa được xác nhận hoàn trả về Hãng. Nếu gửi không có lý do miễn trả, máy chủ sẽ chặn mã lỗi <strong className="mono">400 FAILED_PART_NOT_RETURNED</strong>.
                </div>
              </div>
            )}

            {decisionModal.mode === 'approve' && (
              <label className="field">
                <span>Số tiền Hãng duyệt quyết toán (VND)</span>
                <input
                  type="number"
                  min="0"
                  required
                  value={decisionForm.approvedAmountVnd}
                  onChange={e => setDecisionForm(f => ({ ...f, approvedAmountVnd: e.target.value }))}
                />
                <span className="muted" style={{ fontSize: 11.5 }}>
                  Tổng đề nghị của đại lý: {fmtMoney(decisionModal.claim.totalClaimedVnd)}
                </span>
              </label>
            )}

            {decisionModal.mode === 'submit_waiver' && (
              <label className="field">
                <span>Lý do miễn trả phụ tùng hỏng (Waiver Reason — tùy chọn)</span>
                <input
                  placeholder="VD: Hãng duyệt tiêu hủy tại đại lý theo công văn OEM-WVR-2026"
                  value={decisionForm.waiverReason}
                  onChange={e => setDecisionForm(f => ({ ...f, waiverReason: e.target.value }))}
                />
              </label>
            )}

            <label className="field">
              <span>Ghi chú kiểm toán (Audit Note)</span>
              <textarea
                rows={3}
                value={decisionForm.note}
                onChange={e => setDecisionForm(f => ({ ...f, note: e.target.value }))}
              />
            </label>
          </form>
        </Modal>
      )}
    </div>
  )
}
