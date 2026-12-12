/**
 * RepairOrderDetailPage.jsx — Không gian làm việc Toàn trang 6-Tab cho Lệnh Sửa chữa & Báo giá xưởng (Ser_RO).
 * Route: /repair-orders/new và /repair-orders/:roId
 */
import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  api,
  downloadExportFile,
  fetchExportBlob,
  fmtDate,
  fmtDateTime,
  fmtMoney,
  fmtNum,
  getSession,
  localDtInput,
  roStatusLabel,
  warStatusLabel
} from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui'
import {
  ATTACHMENT_TYPE_LABELS,
  readImageFileAsDataUrl,
  resolveAttachmentImageSrc
} from '../utils/attachmentPreview'

const RO_10_STAGES = [
  'Tiếp nhận',
  'Báo giá',
  'Lập Lệnh SC',
  'Chờ phụ tùng',
  'Phân khoang',
  'Đang sửa',
  'Xong CV',
  'Kiểm tra QC',
  'Thanh toán',
  'Bàn giao xe'
]

function roStage10Index(statusCode = '', hasBayAssigned = false, hasPartsIssued = false) {
  const s = String(statusCode || '').toUpperCase()
  if (s === 'FNS') return 9
  if (s === 'PAID') return 8
  if (s === 'CEND') return 7
  if (s === 'RPRD') return 6
  if (s === 'RPR') return 5
  if (s === 'INGA') return hasPartsIssued ? 5 : 4
  if (s === 'W4P' || s === 'HPA') return 3
  if (s === 'HRO') return hasBayAssigned ? 4 : 2
  if (s === 'PRT' || s === 'NORE') return 1
  return 0
}

const EXPENSE_LABELS = {
  ROREPAIR: 'Khách hàng',
  ROINSURANCE: 'Bảo hiểm',
  ROWARRANTY: 'Bảo hành',
  LOCAL: 'Nội bộ'
}

const FUEL_LEVELS = [
  { code: 'E', label: 'Cạn (E)' },
  { code: '1/4', label: '1/4 bình' },
  { code: '1/2', label: '1/2 bình' },
  { code: '3/4', label: '3/4 bình' },
  { code: 'F', label: 'Đầy (F)' }
]

const CHECKLIST_ITEMS = [
  { key: 'exterior', label: 'Kiểm tra ngoại thất & vết trầy xước' },
  { key: 'interior', label: 'Kiểm tra nội thất & tài sản trên xe' },
  { key: 'docs', label: 'Đăng kiểm / Đăng ký / Sổ bảo hành' },
  { key: 'spareTire', label: 'Lốp dự phòng, kích & bộ đồ nghề' },
  { key: 'warningLights', label: 'Kiểm tra đèn cảnh báo bảng táp-lô' },
  { key: 'wipersLights', label: 'Kiểm tra gạt mưa, đèn chiếu sáng, còi' }
]

const emptySvcLine = () => ({
  itemID: null,
  serCode: 'BD20K',
  serName: 'Bảo dưỡng định kỳ',
  stdManHour: 1,
  actManHour: 1,
  engineerID: '',
  engineerName: '',
  price: 500000,
  vat: 10,
  factor: 1,
  roType: 'BDD',
  expenseType: 'ROREPAIR',
  status: '0'
})

const emptyPartLine = () => ({
  itemID: null,
  partID: '',
  partCode: '',
  vieName: '',
  unit: 'Cái',
  quantity: 1,
  inventoryQuantity: null,
  price: 0,
  vat: 10,
  factor: 1,
  expenseType: 'ROREPAIR',
  flagPTC: '0'
})

function buildPrefillFromApp(app, defaultDealer = 'VNN054') {
  const svcList = (app.serviceItems || []).map(s => ({
    itemID: null,
    serCode: s.serCode || 'BD20K',
    serName: s.serName || 'Công việc bảo dưỡng',
    stdManHour: Number(s.stdManHour ?? 1),
    actManHour: Number(s.actManHour ?? 1),
    engineerID: '',
    engineerName: '',
    price: Number(s.price ?? 500000),
    vat: Number(s.vat ?? 10),
    factor: 1,
    roType: app.appTypeCode || 'BDD',
    expenseType: 'ROREPAIR',
    status: '0'
  }))
  const partList = (app.partItems || []).map(p => ({
    itemID: null,
    partID: p.partID || '',
    partCode: p.partCode || '',
    vieName: p.vieName || '',
    unit: p.unit || 'Cái',
    quantity: Number(p.quantity || 1),
    inventoryQuantity: p.inventoryQuantity ?? null,
    price: Number(p.price ?? 0),
    vat: Number(p.vat ?? 10),
    factor: 1,
    expenseType: 'ROREPAIR',
    flagPTC: '0'
  }))
  return {
    appId: app.appId ? String(app.appId) : '',
    appNo: app.appNo || '',
    carID: app.carID ? String(app.carID) : '',
    cusID: app.cusID ? String(app.cusID) : '',
    cusName: app.cusName || '',
    dealerCode: app.dealerCode || defaultDealer,
    plateNo: app.plateNo || '',
    frameNo: app.frameNo || '',
    modelID: app.modelID || app.modelName || 'ACCENT',
    modelName: app.modelName || '',
    km: app.currentKm || 20000,
    cusRequest: app.cusRequest || 'Bảo dưỡng định kỳ theo lịch hẹn',
    carStatus: 'Tiếp nhận từ lịch hẹn — Tình trạng bình thường',
    svcs: svcList.length > 0 ? svcList : [emptySvcLine()],
    parts: partList
  }
}

function buildPrefillFromCar(row, defaultDealer = 'VNN054') {
  return {
    appId: '',
    appNo: '',
    carID: row.carID ? String(row.carID) : '',
    cusID: row.cusID ? String(row.cusID) : '',
    cusName: row.cusName || '',
    dealerCode: row.dealerCode || defaultDealer,
    plateNo: row.plateNo || '',
    frameNo: row.frameNo || '',
    modelID: row.modelID || row.modelName || 'ACCENT',
    modelName: row.modelName || '',
    km: row.currentKm || 20000,
    cusRequest: 'Kiểm tra và bảo dưỡng định kỳ',
    carStatus: 'Bình thường, đầy đủ phụ kiện',
    svcs: [emptySvcLine()],
    parts: []
  }
}

export default function RepairOrderDetailPage() {
  const { roId: roIdParam } = useParams()
  const isNew = !roIdParam || roIdParam === 'new'
  const roId = isNew ? null : Number(roIdParam)
  const navigate = useNavigate()
  const location = useLocation()
  const [searchParams] = useSearchParams()
  const sess = getSession()
  const defaultDealer = sess?.dealerCode || 'VNN054'

  const [activeTab, setActiveTab] = useState(1)
  const [loading, setLoading] = useState(!isNew)
  const [saving, setSaving] = useState(false)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [ro, setRo] = useState(null)
  const [timeline, setTimeline] = useState(null)
  const [cavities, setCavities] = useState([])
  const [engineers, setEngineers] = useState([])
  const [stockMap, setStockMap] = useState({})
  const [attachments, setAttachments] = useState([])
  const [insAttachments, setInsAttachments] = useState({ items: [], insNo: '', insName: '' })
  const [debitData, setDebitData] = useState(null)
  const [linkedWarranty, setLinkedWarranty] = useState(null)

  const [form, setForm] = useState(() => ({
    roID: null,
    appId: '',
    appNo: '',
    carID: '',
    cusID: '',
    cusName: '',
    dealerCode: defaultDealer,
    plateNo: '',
    frameNo: '',
    modelID: 'ACCENT',
    modelName: '',
    km: 25000,
    checkInDate: localDtInput(),
    planedDeliveryDate: localDtInput(new Date(Date.now() + 4 * 3600000)),
    cusRequest: 'Bảo dưỡng định kỳ + kiểm tra phanh gầm',
    carStatus: 'Bình thường, đầy đủ phụ kiện',
    assistant: sess?.name || 'Cố vấn dịch vụ 3S',
    advisoryCode: sess?.userName || 'CVD-01',
    advisoryPhone: '0901234567',
    cusWaiting: '0',
    carWashRequested: '1',
    roType: '',
    receptionFNo: '',
    insNo: '',
    insName: '',
    insuranceMienThuong: 0,
    insuranceCheTai: 0
  }))
  const [svcs, setSvcs] = useState([emptySvcLine()])
  const [parts, setParts] = useState([])

  const [fuelLevel, setFuelLevel] = useState('1/2')
  const [checklist, setChecklist] = useState({
    exterior: true,
    interior: true,
    docs: true,
    spareTire: true,
    warningLights: false,
    wipersLights: true
  })
  const [selCavityId, setSelCavityId] = useState('')
  const [selEngineerId, setSelEngineerId] = useState('')
  const [deliveryReason, setDeliveryReason] = useState('')
  const [qcChecked, setQcChecked] = useState({})
  const [picker, setPicker] = useState(null)

  // Tab 4: Photo & Insurance upload state
  const [photoType, setPhotoType] = useState('RECEPTION')
  const [photoName, setPhotoName] = useState('')
  const [photoRemark, setPhotoRemark] = useState('')
  const [photoFlagHmc, setPhotoFlagHmc] = useState(false)
  const [photoDataUrl, setPhotoDataUrl] = useState('')
  const [uploadingPhoto, setUploadingPhoto] = useState(false)
  const photoInputRef = useRef(null)

  const [insDocCode, setInsDocCode] = useState('HSBH-01')
  const [insDocName, setInsDocName] = useState('Biên bản giám định tổn thất')
  const [insDocNote, setInsDocNote] = useState('')

  // Tab 5: Payment, Voucher, Debit & E-Invoice state
  const [discOther, setDiscOther] = useState('0')
  const [amtFromMc, setAmtFromMc] = useState('0')
  const [memberNo, setMemberNo] = useState('')
  const [voucherCode, setVoucherCode] = useState('')
  const [voucherPoints, setVoucherPoints] = useState('0')
  const [remDate, setRemDate] = useState('')
  const [remKm, setRemKm] = useState('')
  const [remNote, setRemNote] = useState('')
  const [debitAmount, setDebitAmount] = useState('')
  const [debitDate, setDebitDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [debitNote, setDebitNote] = useState('')

  // Cancel modal (lightweight confirm prompt only)
  const [cancelDlg, setCancelDlg] = useState(false)
  const [cancelReason, setCancelReason] = useState('')

  const flash = useCallback((ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(cur => (cur?.text === text ? null : cur)), 5000)
  }, [])

  const loadWorkResources = useCallback(async (dc = defaultDealer) => {
    const [cavRes, engRes, stockRes] = await Promise.all([
      api.cavitiesAssignment(dc).catch(() => ({ items: [] })),
      api.engineersAssignment(dc).catch(() => ({ items: [] })),
      api.stockBalanceList({ dealerCode: dc, ft_PageIndex: 0, ft_PageSize: 100 }).catch(() => ({ items: [] }))
    ])
    setCavities(cavRes.items || [])
    setEngineers(engRes.items || [])
    const sMap = {}
    for (const row of stockRes.items || []) {
      const code = String(row.partCode || row.PartCode || '').toUpperCase()
      const idKey = row.partID ?? row.PartID
      const avail = Number(row.availableQty ?? row.AvailableQty ?? row.stockQty ?? row.StockQty ?? row.quantity ?? 0)
      if (code) sMap[code] = avail
      if (idKey) sMap[`id:${idKey}`] = avail
    }
    setStockMap(sMap)
    return { cavities: cavRes.items || [], engineers: engRes.items || [] }
  }, [defaultDealer])

  const loadExistingRo = useCallback(async (id) => {
    if (!id) return
    setLoading(true)
    try {
      const [d, tl, atts, insAtts] = await Promise.all([
        api.roGet(id),
        api.roTimeline(id).catch(() => null),
        api.roAttachments(id).catch(() => []),
        api.roInsuranceAttachments(id).catch(() => ({ items: [] }))
      ])
      setRo(d)
      setTimeline(tl)
      setAttachments(Array.isArray(atts) ? atts : [])
      setInsAttachments(insAtts || { items: [] })

      const h = d?.ser_RO
      if (h?.plateNo || h?.frameNo) {
        const warList = await api.warSearch({
          plateNo: h.plateNo || undefined,
          frameNo: h.frameNo || undefined,
          ft_PageIndex: 0,
          ft_PageSize: 20
        }).catch(() => ({ items: [] }))
        const matchedWar = (warList.items || []).find(w => Number(w.roID) === Number(id)) || null
        setLinkedWarranty(matchedWar ? { header: matchedWar } : null)
      } else {
        setLinkedWarranty(null)
      }
      if (h) {
        setForm({
          roID: h.roID,
          appId: h.appId || '',
          appNo: '',
          carID: String(h.carID || ''),
          cusID: String(h.cusID || ''),
          cusName: h.cusName || '',
          dealerCode: h.dealerCode || defaultDealer,
          plateNo: h.plateNo || '',
          frameNo: h.frameNo || '',
          modelID: h.modelID || h.modelName || 'ACCENT',
          modelName: h.modelName || '',
          km: h.km || 0,
          checkInDate: h.checkInDate ? localDtInput(new Date(h.checkInDate)) : localDtInput(),
          planedDeliveryDate: h.planedDeliveryDate ? localDtInput(new Date(h.planedDeliveryDate)) : localDtInput(new Date(Date.now() + 4 * 3600000)),
          cusRequest: h.cusRequest || '',
          carStatus: h.carStatus || '',
          assistant: h.assistant || sess?.name || '',
          advisoryCode: h.advisoryCode || '',
          advisoryPhone: h.advisoryPhone || '',
          cusWaiting: h.cusWaiting || '0',
          carWashRequested: h.carWashRequested || '0',
          roType: h.roType || '',
          receptionFNo: h.receptionFNo || '',
          insNo: h.insNo || '',
          insName: h.insName || '',
          insuranceMienThuong: h.insuranceMienThuong || 0,
          insuranceCheTai: h.insuranceCheTai || 0
        })
        if (h.reminderMaintanceDate) setRemDate(String(h.reminderMaintanceDate).slice(0, 10))
        if (h.reminderMaintanceKm) setRemKm(String(h.reminderMaintanceKm))
        if (h.workDoneSoon) setRemNote(h.workDoneSoon)
        if (h.memberNo) setMemberNo(h.memberNo)
        if (h.amountDiscountOther) setDiscOther(String(h.amountDiscountOther))
        if (h.amountFromMC) setAmtFromMc(String(h.amountFromMC))

        const statusUpper = String(h.status || '').toUpperCase()
        if (['CEND', 'PAID', 'FNS'].includes(statusUpper)) {
          const deb = await api.roDebit(id).catch(() => null)
          setDebitData(deb)
          if (deb?.defaultDebitAmount && !debitAmount) {
            setDebitAmount(String(deb.defaultDebitAmount))
          }
        } else {
          setDebitData(null)
        }

        const { cavities: cavs, engineers: engs } = await loadWorkResources(h.dealerCode || defaultDealer)
        const assignedCav = tl?.assignment?.sccCavityID || cavs?.[0]?.cavityID || cavs?.[0]?.id || ''
        const assignedEng = tl?.assignment?.engineers?.[0]?.engineerID || engs?.[0]?.engineerID || engs?.[0]?.id || ''
        if (assignedCav) setSelCavityId(String(assignedCav))
        if (assignedEng) setSelEngineerId(String(assignedEng))
      }

      setSvcs((d?.lst_Ser_ROServiceItems || []).map(s => ({
        itemID: s.itemID,
        serCode: s.serCode || '',
        serName: s.serName || '',
        stdManHour: Number(s.stdManHour ?? 1),
        actManHour: Number(s.actManHour ?? s.stdManHour ?? 1),
        engineerID: s.engineerID || '',
        engineerName: s.engineerName || '',
        price: Number(s.price || 0),
        vat: Number(s.vat ?? 10),
        factor: Number(s.factor ?? 1),
        roType: s.roType || 'BDD',
        expenseType: s.expenseType || 'ROREPAIR',
        status: s.status || '0'
      })))
      setParts((d?.lst_Ser_ROPartItems || []).map(p => ({
        itemID: p.itemID,
        partID: p.partID || '',
        partCode: p.partCode || '',
        vieName: p.vieName || '',
        unit: p.unit || 'Cái',
        quantity: Number(p.quantity || 1),
        inventoryQuantity: p.inventoryQuantity ?? null,
        price: Number(p.price || 0),
        vat: Number(p.vat ?? 10),
        factor: Number(p.factor ?? 1),
        expenseType: p.expenseType || 'ROREPAIR',
        flagPTC: p.flagPTC || '0'
      })))
    } catch (e) {
      flash(false, e.message || 'Không tải được chi tiết Lệnh sửa chữa.')
    } finally {
      setLoading(false)
    }
  }, [defaultDealer, flash, loadWorkResources, sess?.name])

  useEffect(() => {
    if (!isNew && roId) {
      loadExistingRo(roId)
      return
    }
    // New mode: load cavities/engineers + check prefill from Appointment / Car
    loadWorkResources(defaultDealer)
    const st = location.state
    const qFromApp = searchParams.get('fromApp')
    if (st?.fromAppointment) {
      const pre = buildPrefillFromApp(st.fromAppointment, defaultDealer)
      setForm(f => ({ ...f, ...pre }))
      setSvcs(pre.svcs)
      setParts(pre.parts)
    } else if (st?.fromCustomerCar) {
      const pre = buildPrefillFromCar(st.fromCustomerCar, defaultDealer)
      setForm(f => ({ ...f, ...pre }))
      setSvcs(pre.svcs)
      setParts(pre.parts)
    } else if (qFromApp) {
      api.appGet(Number(qFromApp)).then(d => {
        if (d?.ser_App) {
          const pre = buildPrefillFromApp({
            ...d.ser_App,
            serviceItems: d.lst_Ser_AppServiceItems || [],
            partItems: d.lst_Ser_AppPartItems || []
          }, defaultDealer)
          setForm(f => ({ ...f, ...pre }))
          setSvcs(pre.svcs)
          setParts(pre.parts)
        }
      }).catch(e => flash(false, e.message))
    }
  }, [isNew, roId, defaultDealer, loadExistingRo, loadWorkResources, location.state, searchParams, flash])

  // Auto-fill VIN when creating from appointment/car without frameNo
  useEffect(() => {
    if (!isNew || !form.carID || form.frameNo?.trim()) return
    api.customerCarsSearch({ plateNo: form.plateNo, ft_PageIndex: 0, ft_PageSize: 20 })
      .then(r => {
        const match = (r.items || []).find(c => String(c.carID) === String(form.carID)) || r.items?.[0]
        if (match) {
          setForm(f => ({
            ...f,
            frameNo: f.frameNo || match.frameNo || '',
            modelID: f.modelID || match.modelID || match.modelName || 'ACCENT',
            modelName: f.modelName || match.modelName || '',
            km: match.currentKm || f.km
          }))
        }
      }).catch(() => {})
  }, [isNew, form.carID, form.frameNo, form.plateNo])

  const h = ro?.ser_RO
  const s = ro?.summary
  const st = (h?.status || (isNew ? 'CRE' : '')).toUpperCase()
  const isQuotePhase = ['CRE', 'PRT', 'W4P', 'HPA', 'NORE'].includes(st)
  const isRejected = st === 'REJ' || st === 'RJCT'
  const isFinished = st === 'FNS'
  const canEdit = isNew || !['PAID', 'FNS', 'REJ', 'RJCT'].includes(st)
  const canCancel = !isNew && ['CRE', 'PRT', 'W4P', 'HPA', 'NORE', 'HRO', 'INGA', 'RPR'].includes(st)
  const canConfirmItems = !isNew && ['HRO', 'INGA', 'RPR'].includes(st)
  const hasParts = parts.length > 0
  const hasPartsIssued = Boolean(h?.stockOutOrderID) || !hasParts
  const hasBayAssigned = Boolean(timeline?.assignment?.sccCavityID || h?.engineer)
  const hasReminder = Boolean(h?.reminderMaintanceDate && h?.reminderMaintanceKm && h?.workDoneSoon)

  const calc = useMemo(() => {
    let laborBefore = 0, laborVat = 0, partBefore = 0, partVat = 0
    let cusTotal = 0, insTotal = 0, warTotal = 0, localTotal = 0
    svcs.forEach(l => {
      if (!l.serName?.trim()) return
      const b = (Number(l.price) || 0) * (Number(l.factor) || 1)
      const v = b * ((Number(l.vat) || 0) / 100)
      laborBefore += b
      laborVat += v
      const af = b + v
      if (l.expenseType === 'ROINSURANCE') insTotal += af
      else if (l.expenseType === 'ROWARRANTY') warTotal += af
      else if (l.expenseType === 'LOCAL') localTotal += af
      else cusTotal += af
    })
    parts.forEach(p => {
      if (!p.vieName?.trim() && !p.partCode?.trim()) return
      const b = (Number(p.quantity) || 0) * (Number(p.price) || 0) * (Number(p.factor) || 1)
      const v = b * ((Number(p.vat) || 0) / 100)
      partBefore += b
      partVat += v
      const af = b + v
      if (p.expenseType === 'ROINSURANCE') insTotal += af
      else if (p.expenseType === 'ROWARRANTY') warTotal += af
      else if (p.expenseType === 'LOCAL') localTotal += af
      else cusTotal += af
    })
    return {
      laborBefore,
      laborVat,
      laborAfter: laborBefore + laborVat,
      partBefore,
      partVat,
      partAfter: partBefore + partVat,
      totalBefore: laborBefore + partBefore,
      totalVat: laborVat + partVat,
      totalAfter: laborBefore + laborVat + partBefore + partVat,
      cusTotal,
      insTotal,
      warTotal,
      localTotal
    }
  }, [svcs, parts])

  const completedSvcCount = useMemo(() => svcs.filter(l => l.status === '1').length, [svcs])
  const allQcChecked = useMemo(
    () => (ro?.lst_Ser_ROServiceItems || []).every(l => qcChecked[l.itemID]),
    [ro?.lst_Ser_ROServiceItems, qcChecked]
  )

  const handleOpenPdfA4 = useCallback(async () => {
    if (!roId) return flash(false, 'Vui lòng lưu Lệnh sửa chữa trước khi in Phiếu A4.')
    try {
      const { blob, fileName } = await fetchExportBlob(`/export/ro/${roId}/slip.pdf`)
      openVinaPdfPreview(blob, `Phiếu Lệnh Sửa Chữa ${h?.roNo || `#${roId}`} (A4)`, fileName || `Phieu_RO_${h?.roNo || roId}.pdf`)
    } catch (e) {
      flash(false, e.message || 'Không thể tải Phiếu Lệnh SC A4.')
    }
  }, [roId, h?.roNo, flash])

  const handleExportExcel = useCallback(async () => {
    if (!roId) return flash(false, 'Vui lòng lưu Lệnh sửa chữa trước khi xuất Excel.')
    try {
      await downloadExportFile(`/ser-ro/${roId}/export`, `LenhSuaChua_${h?.roNo || roId}.xlsx`)
    } catch (e) {
      flash(false, e.message || 'Xuất Excel thất bại.')
    }
  }, [roId, h?.roNo, flash])

  const pageExport = useMemo(() => ({
    title: isNew ? 'Lập Lệnh Sửa chữa mới' : `Lệnh Sửa chữa ${h?.roNo || `#${roId}`}`,
    fileNameBase: `MiniService-RO-${h?.roNo || roId || 'new'}`,
    onExportExcel: roId ? handleExportExcel : null,
    onExportPdf: roId ? handleOpenPdfA4 : null
  }), [isNew, h?.roNo, roId, handleExportExcel, handleOpenPdfA4])
  useVinaPageExport(pageExport, [pageExport])

  const handleSaveRo = async (e) => {
    if (e?.preventDefault) e.preventDefault()
    if (!form.carID || !form.cusID) {
      setActiveTab(1)
      return flash(false, 'Vui lòng chọn Khách hàng & Xe ở Tab 1.')
    }
    if (!form.frameNo?.trim()) {
      setActiveTab(1)
      return flash(false, 'Vui lòng nhập Số khung (VIN) thực tế.')
    }
    const validSvcs = svcs.filter(x => x.serName?.trim())
    const validParts = parts.filter(x => x.vieName?.trim() || x.partID)
    if (validSvcs.length === 0 && validParts.length === 0) {
      setActiveTab(2)
      return flash(false, 'Cần ít nhất 1 dòng Công việc hoặc Phụ tùng.')
    }
    const checkedLabels = CHECKLIST_ITEMS.filter(ci => checklist[ci.key]).map(ci => ci.label)
    const statusNote = form.carStatus?.trim() || `Nhiên liệu ${fuelLevel} · Đã kiểm ${checkedLabels.length}/${CHECKLIST_ITEMS.length} hạng mục`

    setSaving(true)
    try {
      const payload = {
        ser_RO: {
          roID: form.roID ? Number(form.roID) : null,
          appId: form.appId ? String(form.appId) : null,
          carID: Number(form.carID),
          cusID: Number(form.cusID),
          cusName: form.cusName || 'Khách hàng',
          dealerCode: form.dealerCode || defaultDealer,
          plateNo: form.plateNo,
          frameNo: form.frameNo.trim(),
          modelID: form.modelID || form.modelName || 'MODEL',
          modelName: form.modelName || form.modelID,
          km: Number(form.km) || 0,
          checkInDate: form.checkInDate,
          planedDeliveryDate: form.planedDeliveryDate,
          cusRequest: form.cusRequest,
          carStatus: statusNote,
          assistant: form.assistant?.trim() || null,
          advisoryCode: form.advisoryCode?.trim() || null,
          advisoryPhone: form.advisoryPhone?.trim() || null,
          cusWaiting: form.cusWaiting,
          carWashRequested: form.carWashRequested,
          roType: form.roType || null,
          receptionFNo: form.receptionFNo?.trim() || null,
          insNo: form.insNo?.trim() || null,
          insName: form.insName?.trim() || null,
          insuranceMienThuong: Number(form.insuranceMienThuong) || 0,
          insuranceCheTai: Number(form.insuranceCheTai) || 0
        },
        lst_Ser_ROServiceItems: validSvcs.map(l => ({
          itemID: l.itemID || null,
          serCode: l.serCode?.trim() || 'CV01',
          serName: l.serName.trim(),
          stdManHour: Number(l.stdManHour) || 1,
          actManHour: Number(l.actManHour) || 1,
          engineerID: l.engineerID ? String(l.engineerID) : null,
          engineerName: l.engineerName || null,
          price: Number(l.price) || 0,
          factor: Number(l.factor) || 1,
          vat: Number(l.vat) || 0,
          roType: l.roType || 'BDD',
          expenseType: l.expenseType || 'ROREPAIR',
          status: l.status || '0'
        })),
        lst_Ser_ROPartItems: validParts.map(p => ({
          itemID: p.itemID || null,
          partID: p.partID ? Number(p.partID) : null,
          partCode: p.partCode?.trim() || 'PT-CUSTOM',
          vieName: p.vieName.trim(),
          unit: p.unit || 'Cái',
          quantity: Number(p.quantity) || 1,
          price: Number(p.price) || 0,
          factor: Number(p.factor) || 1,
          vat: Number(p.vat) || 0,
          expenseType: p.expenseType || 'ROREPAIR',
          flagPTC: p.flagPTC === '1' ? '1' : '0'
        }))
      }
      const res = isNew ? await api.roCreate(payload) : await api.roUpdate(payload)
      const savedRo = res?.data?.ser_RO
      flash(true, res?.message || `Đã lưu Lệnh sửa chữa ${savedRo?.roNo || ''} thành công!`)
      if (isNew && savedRo?.roID) {
        navigate(`/repair-orders/${savedRo.roID}`, { replace: true })
      } else if (roId) {
        await loadExistingRo(roId)
      }
    } catch (ex) {
      flash(false, ex.message || 'Lưu Lệnh sửa chữa thất bại.')
    } finally {
      setSaving(false)
    }
  }

  const runAct = async (fn, okText) => {
    setBusy(true)
    setMsg(null)
    try {
      const r = await fn()
      flash(true, r?.message || r?.msg || okText)
      if (roId) await loadExistingRo(roId)
    } catch (e) {
      flash(false, e.message || 'Thao tác thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const startWorkshopRepair = async () => {
    const selectedEng = engineers.find(e => String(e.engineerID || e.id) === String(selEngineerId))
    const engLabel = selectedEng ? (selectedEng.engineerName || selectedEng.engineerNo) : (h?.engineer || '')
    const engIdNum = Number(selEngineerId)
    const cavIdNum = Number(selCavityId)
    if (engIdNum > 0) {
      const assignPayload = {
        ROID: roId,
        DealerCode: h?.dealerCode,
        SCCCavityID: cavIdNum > 0 ? cavIdNum : undefined,
        SCCPlanStartDTime: new Date().toISOString(),
        SCCPlanFinishDTime: new Date(Date.now() + 2 * 3600000).toISOString(),
        Engineers: [{ EngineerID: engIdNum, WorkType: 'SCC' }]
      }
      if (timeline?.assignment?.id) await api.assignmentUpdate(assignPayload)
      else await api.assignmentCreate(assignPayload)
    }
    return api.roUpdateRoMeta({
      roID: roId,
      levelOfInspection: h?.levelOfInspection || '1',
      startDate: new Date().toISOString(),
      targetStatus: 'INGA',
      engineer: engLabel || undefined
    })
  }

  const handleUpdatePromisedDelivery = async () => {
    if (!roId) return
    if (!deliveryReason.trim()) return flash(false, 'Vui lòng nhập lý do điều chỉnh ngày giao xe dự kiến.')
    await runAct(() => api.roUpdatePlanedDelivery({
      roID: roId,
      planedDeliveryDate: form.planedDeliveryDate,
      srpddhRemark: deliveryReason.trim()
    }), 'Đã cập nhật ngày giao xe dự kiến.')
    setDeliveryReason('')
  }

  const handlePickPhotoFile = async (e) => {
    const file = e.target.files?.[0]
    if (!file) return
    try {
      const dataUrl = await readImageFileAsDataUrl(file, 1080)
      setPhotoDataUrl(dataUrl)
      if (!photoName.trim()) setPhotoName(file.name)
    } catch (err) {
      flash(false, err.message)
    }
  }

  const handleUploadAttachment = async () => {
    if (!roId) return flash(false, 'Vui lòng lưu Lệnh sửa chữa trước khi tải ảnh giám định.')
    const finalName = photoName.trim() || `giam_dinh_${Date.now()}.jpg`
    setUploadingPhoto(true)
    try {
      await api.roUploadAttachments({
        ROID: roId,
        Lst_Ser_ROAttachment: [{
          ImageName: finalName,
          ImagePath: photoDataUrl || undefined,
          AttachmentType: photoType,
          ROWPTCode: photoType === 'WARRANTY_PART' ? 'BH' : photoType,
          FlagHMC: photoFlagHmc ? '1' : '0',
          Remark: photoRemark.trim() || `${ATTACHMENT_TYPE_LABELS[photoType] || photoType} · ${h?.plateNo || ''}`
        }]
      })
      setPhotoName('')
      setPhotoRemark('')
      setPhotoDataUrl('')
      setPhotoFlagHmc(false)
      if (photoInputRef.current) photoInputRef.current.value = ''
      flash(true, `Đã lưu ảnh giám định "${finalName}" vào hồ sơ RO!`)
      const atts = await api.roAttachments(roId).catch(() => [])
      setAttachments(Array.isArray(atts) ? atts : [])
    } catch (e) {
      flash(false, e.message || 'Tải ảnh giám định thất bại.')
    } finally {
      setUploadingPhoto(false)
    }
  }

  const handleRemoveAttachment = async (att) => {
    await runAct(() => api.roRemoveAttachment(att.id), `Đã xóa tệp ảnh "${att.imageName}".`)
  }

  const handleAddInsuranceDoc = async () => {
    if (!roId) return flash(false, 'Vui lòng lưu RO trước.')
    if (!insDocCode.trim()) return flash(false, 'Nhập mã hồ sơ bảo hiểm.')
    await runAct(() => api.roCreateInsuranceAttachments({
      ROID: roId,
      Lst_Ser_InsuranceAttachment: [{
        Code: insDocCode.trim(),
        Name: insDocName.trim() || insDocCode.trim(),
        Note: insDocNote.trim() || null,
        MstAttachmentID: insDocCode.trim()
      }]
    }), 'Đã bổ sung tài liệu hồ sơ bảo hiểm.')
    setInsDocNote('')
  }

  const handleSaveReminder = () => {
    if (!remDate) return flash(false, 'Vui lòng nhập ngày nhắc bảo dưỡng tiếp theo.')
    const km = Number(remKm)
    if (!(km > 0)) return flash(false, 'Vui lòng nhập số km nhắc bảo dưỡng tiếp theo.')
    if (!remNote.trim()) return flash(false, 'Vui lòng nhập nội dung nhắc bảo dưỡng.')
    return runAct(() => api.roUpdateMaintance({
      roID: roId,
      reminderMaintanceDate: new Date(remDate).toISOString(),
      reminderMaintanceKm: km,
      workDoneSoon: remNote.trim()
    }), 'Đã lưu thông tin nhắc bảo dưỡng tiếp theo.')
  }

  const handleSaveVoucher = async () => {
    if (!roId) return
    if (!memberNo.trim()) return flash(false, 'Nhập mã hội viên trước khi áp dụng voucher.')
    await runAct(() => api.roMemberVoucherSave({
      ROID: roId,
      MemberNo: memberNo.trim(),
      Lst_Ser_RO_MemberVoucher: [{
        Check: '1',
        VoucherNo: voucherCode.trim() || `VC-${Date.now().toString().slice(-5)}`,
        PointVCTotal: Number(voucherPoints) || 100,
        PointVCRemain: Number(voucherPoints) || 100,
        PointVCLimit: Number(voucherPoints) || 100,
        PointVCUse: Number(voucherPoints) || 0,
        FlagActive: '1',
        FlagEdit: '1'
      }]
    }), 'Đã áp dụng điểm / voucher hội viên cho RO.')
  }

  const handleCreateDebit = async () => {
    if (!roId || !h?.cusID) return
    const amt = Number(debitAmount)
    if (!(amt > 0)) return flash(false, 'Số tiền ghi nợ phải lớn hơn 0.')
    await runAct(() => api.roDebitCreate({
      ROID: roId,
      CusID: h.cusID,
      DebitAmount: amt,
      DebitDate: debitDate,
      Note: debitNote.trim() || `Công nợ quyết toán RO ${h.roNo}`,
      DebitType: '1'
    }), 'Đã ghi nhận công nợ khách hàng.')
    setDebitNote('')
  }

  const handleCopyRo = async () => {
    setBusy(true)
    try {
      const r = await api.roCopy(roId)
      const newId = r?.data?.ser_RO?.roID
      flash(true, r?.message || 'Đã sao chép sang RO mới.')
      if (newId) navigate(`/repair-orders/${newId}`)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  const submitCancel = async () => {
    const reason = cancelReason.trim()
    if (!reason) return
    await runAct(() => api.roReject(roId, { rejectDate: new Date().toISOString(), rejectNote: reason }), 'Đã hủy Lệnh sửa chữa.')
    setCancelDlg(false)
    setCancelReason('')
  }

  const TABS = [
    { id: 1, label: '1. Tiếp nhận & Checklist' },
    { id: 2, label: `2. Công việc & KTV (${svcs.length})` },
    { id: 3, label: `3. Phụ tùng & Xuất kho (${parts.length})` },
    { id: 4, label: `4. Ảnh giám định & Bảo hiểm (${attachments.length})` },
    { id: 5, label: '5. Thanh toán, Công nợ & HĐĐT' },
    { id: 6, label: `6. Bảo hành & Nhật ký RO (${timeline?.histories?.length || 0})` }
  ]

  const roDisplayCode = isNew ? 'Tạo mới' : (h?.roNo || `RO #${roId}`)

  return (
    <div className="msv-fullpage">
      {/* Breadcrumb + Top Action Bar */}
      <div className="card" style={{ marginBottom: 14 }}>
        <div className="msv-fp-breadcrumb">
          <span>MiniService</span>
          <span>/</span>
          <span>Xưởng Dịch vụ</span>
          <span>/</span>
          <Link to="/repair-orders">Lệnh Sửa chữa</Link>
          <span>/</span>
          <strong className="mono">{roDisplayCode}</strong>
        </div>

        <div className="msv-fp-header">
          <div style={{ minWidth: 0 }}>
            <div className="row" style={{ gap: 10, alignItems: 'center', marginBottom: 4 }}>
              <button type="button" className="btn ghost sm" onClick={() => navigate('/repair-orders')}>
                ← Quay lại danh sách
              </button>
              <h1 className="msv-fp-title">
                {isNew ? 'Tiếp nhận xe & Lập Lệnh Sửa chữa mới' : `Lệnh Sửa chữa ${h?.roNo || `#${roId}`}`}
              </h1>
              {!isNew && h?.status && (
                <StatusBadge value={h.status} text={roStatusLabel(h.status, h.statusName)} />
              )}
            </div>
            <div className="muted">
              {form.plateNo ? (
                <>Biển số <b className="mono">{form.plateNo}</b> · VIN <span className="mono">{form.frameNo || '—'}</span> · Khách hàng <b>{form.cusName || '—'}</b> · Đại lý <span className="mono">{form.dealerCode}</span></>
              ) : (
                'Không gian làm việc 6-Tab: Tiếp nhận → Công việc & KTV → Phụ tùng & Xuất kho → Ảnh giám định → Thanh toán/HĐĐT → Bảo hành & Nhật ký'
              )}
            </div>
          </div>

          <div className="row no-print" style={{ gap: 6 }}>
            {canEdit && (
              <button type="button" className="btn sm" disabled={saving} onClick={handleSaveRo}>
                {saving ? 'Đang lưu...' : (isNew ? '✓ Lưu & Tạo Lệnh SC' : '✓ Lưu thay đổi')}
              </button>
            )}
            {!isNew && (
              <>
                <button type="button" className="btn ghost sm" onClick={handleOpenPdfA4}>
                  <Icon name="printer" size={14} /> In Phiếu / Lệnh SC A4
                </button>
                <button type="button" className="btn ghost sm" onClick={handleExportExcel}>
                  <Icon name="order" size={14} /> Xuất Excel
                </button>
                <button type="button" className="btn gray sm" disabled={busy} onClick={handleCopyRo}>
                  ⎘ Sao chép RO
                </button>
              </>
            )}
          </div>
        </div>

        {/* 10-Stage Workflow Stepper (stacked clean layout, zero label overlap) */}
        <div className="no-print" style={{ marginTop: 12 }}>
          {isRejected ? (
            <div className="flash err" style={{ marginBottom: 8 }}>
              <span>Lệnh sửa chữa này đã bị hủy ({h?.rejectNote || 'Không có ghi chú'}).</span>
            </div>
          ) : (() => {
            const curStageIdx = roStage10Index(st, hasBayAssigned, hasPartsIssued)
            return (
              <div className="msv-stepper-10" role="list" aria-label="Tiến trình 10 bước Lệnh sửa chữa">
                {RO_10_STAGES.map((label, idx) => {
                  const stateCls = idx < curStageIdx ? 'done' : idx === curStageIdx ? 'active' : ''
                  return (
                    <div key={idx} className={`msv-s10-node ${stateCls}`} role="listitem">
                      {idx > 0 && <span className={`msv-s10-line left ${idx <= curStageIdx ? 'done' : ''}`} />}
                      {idx < RO_10_STAGES.length - 1 && <span className={`msv-s10-line right ${idx < curStageIdx ? 'done' : ''}`} />}
                      <div className="msv-s10-dot">{idx < curStageIdx ? '✓' : idx + 1}</div>
                      <div className="msv-s10-label">{label}</div>
                    </div>
                  )
                })}
              </div>
            )
          })()}
        </div>

        {/* State Transition Action Bar */}
        {!isNew && h && (
          <div className="workflow-actions-bar no-print" style={{ marginBottom: 0 }}>
            <div className="workflow-actions-group">
              <strong style={{ fontSize: 12, color: 'var(--text-secondary)', marginRight: 4 }}>Chuyển trạng thái:</strong>
              {isQuotePhase && (
                <>
                  <button type="button" className="btn sm" disabled={busy} onClick={() => runAct(() => api.roCreateRo(roId), 'Đã duyệt báo giá & lập Lệnh sửa chữa (HRO)')}>
                    ▶ Duyệt Báo giá &amp; Lập Lệnh SC
                  </button>
                  {st !== 'W4P' && (
                    <button type="button" className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToWait4Part(roId), 'Đã chuyển trạng thái Chờ phụ tùng (W4P)')}>
                      ⏳ Chờ phụ tùng
                    </button>
                  )}
                  {st !== 'NORE' && (
                    <button type="button" className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToResponding(roId), 'Đã chuyển trạng thái Chờ KH phản hồi (NORE)')}>
                      📵 Chờ KH phản hồi
                    </button>
                  )}
                </>
              )}

              {st === 'HRO' && (
                <>
                  <button type="button" className="btn sm" disabled={busy} onClick={() => runAct(startWorkshopRepair, 'Đã phân công khoang/KTV và bắt đầu sửa chữa (INGA)')}>
                    🔧 Phân công khoang &amp; Bắt đầu sửa
                  </button>
                  <button type="button" className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToWait4Part(roId), 'Đã chuyển Chờ phụ tùng')}>
                    ⏳ Chờ phụ tùng
                  </button>
                </>
              )}

              {(st === 'INGA' || st === 'RPR') && (
                <>
                  <button type="button" className="btn ghost sm" onClick={() => setActiveTab(2)}>
                    ✓ Xác nhận công việc hoàn thành ({completedSvcCount}/{svcs.length})
                  </button>
                  <button type="button" className="btn gray sm" disabled={busy} onClick={() => runAct(() => api.roToWait4Part(roId), 'Đã chuyển Chờ phụ tùng')}>
                    ⏳ Chờ phụ tùng
                  </button>
                </>
              )}

              {st === 'RPRD' && (
                <button
                  type="button"
                  className="btn sm"
                  disabled={busy || !allQcChecked}
                  title={allQcChecked ? 'Hoàn tất kiểm tra chất lượng cuối' : 'Tích chọn Đạt QC ở Tab 2 Công việc & KTV trước'}
                  onClick={() => runAct(() => api.roCheckEnd(roId), 'Đã hoàn tất kiểm tra chất lượng (CEND)')}
                >
                  ✓ Hoàn tất Kiểm tra QC
                </button>
              )}

              {st === 'CEND' && (
                <button type="button" className="btn success sm" onClick={() => setActiveTab(5)}>
                  ₫ Vào Tab 5 Quyết toán &amp; Thanh toán
                </button>
              )}

              {st === 'PAID' && (
                <button type="button" className="btn success sm" disabled={busy} onClick={() => runAct(() => api.roFinish(roId), 'Đã bàn giao xe & hoàn tất Lệnh sửa chữa (FNS)')}>
                  ★ Bàn giao xe &amp; Hoàn tất
                </button>
              )}

              {isFinished && <span className="badge success">✓ Đã bàn giao xe &amp; Hoàn tất</span>}
            </div>

            <div className="workflow-actions-group">
              {hasParts && !h.stockOutOrderID && !isRejected && !isFinished && (
                <button type="button" className="btn ghost sm" disabled={busy} onClick={() => runAct(() => api.roStockOutOrder(roId), 'Đã tạo Phiếu YC Xuất kho phụ tùng')}>
                  📦 Tạo YC Xuất kho
                </button>
              )}
              {h.stockOutOrderID && (
                <button
                  type="button"
                  className="link-chip"
                  onClick={() => navigate(`/inventory-stock?tab=stockout&stockOutOrderId=${encodeURIComponent(h.stockOutOrderID)}`)}
                >
                  Lệnh XK #{h.stockOutOrderID} →
                </button>
              )}
              {canCancel && (
                <button type="button" className="btn danger sm" disabled={busy} onClick={() => { setCancelReason(''); setCancelDlg(true) }}>
                  × Hủy phiếu SC
                </button>
              )}
            </div>
          </div>
        )}
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      {/* 4 KPI Cards */}
      <div className="kpi-grid" style={{ gridTemplateColumns: 'repeat(4, minmax(0, 1fr))' }}>
        <div className="kpi" onClick={() => setActiveTab(2)}>
          <div className="kpi-top">
            <span className="kpi-label">Tổng tiền công</span>
            <span className="kpi-icon"><Icon name="wrench" size={16} /></span>
          </div>
          <div className="kpi-val">{fmtMoney(calc.laborAfter)}</div>
          <div className="kpi-sub">
            <span>{svcs.length} hạng mục công việc</span>
            <span className="delta-up">Xong {completedSvcCount}/{svcs.length}</span>
          </div>
        </div>

        <div className="kpi" onClick={() => setActiveTab(3)}>
          <div className="kpi-top">
            <span className="kpi-label">Tổng phụ tùng</span>
            <span className="kpi-icon"><Icon name="warehouse" size={16} /></span>
          </div>
          <div className="kpi-val">{fmtMoney(calc.partAfter)}</div>
          <div className="kpi-sub">
            <span>{parts.length} dòng vật tư / PT</span>
            <span>{h?.stockOutOrderID ? `XK #${h.stockOutOrderID}` : 'Chưa tạo XK'}</span>
          </div>
        </div>

        <div className="kpi" onClick={() => setActiveTab(5)}>
          <div className="kpi-top">
            <span className="kpi-label">Tổng thanh toán</span>
            <span className="kpi-icon"><Icon name="finance" size={16} /></span>
          </div>
          <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtMoney(s?.totalAfterVat ?? calc.totalAfter)}</div>
          <div className="kpi-sub">
            <span>KH trả: <b>{fmtMoney(s?.customerPayment ?? calc.cusTotal)}</b></span>
            <span>VAT: {fmtMoney(calc.totalVat)}</span>
          </div>
        </div>

        <div className="kpi" onClick={() => setActiveTab(6)}>
          <div className="kpi-top">
            <span className="kpi-label">Trạng thái QC &amp; Tiến độ</span>
            <span className="kpi-icon"><Icon name="shield" size={16} /></span>
          </div>
          <div className="kpi-val" style={{ fontSize: 18 }}>
            {roStatusLabel(st, h?.statusName)}
          </div>
          <div className="kpi-sub">
            <span>{timeline?.eInvoice?.code ? `HĐĐT: ${timeline.eInvoice.code}` : 'HĐĐT: Chưa phát hành'}</span>
            <span>{attachments.length} ảnh</span>
          </div>
        </div>
      </div>

      {/* 6 Structured Full-Width Tabs */}
      <div className="card">
        <div className="msv-fp-tabs" role="tablist" aria-label="6 phân vùng nghiệp vụ Lệnh sửa chữa">
          {TABS.map(t => (
            <button
              key={t.id}
              type="button"
              role="tab"
              aria-selected={activeTab === t.id}
              className={`msv-fp-tab${activeTab === t.id ? ' active' : ''}`}
              onClick={() => setActiveTab(t.id)}
            >
              {t.label}
            </button>
          ))}
        </div>

        {loading ? (
          <div className="muted center" style={{ padding: 32 }}>Đang tải toàn bộ hồ sơ Lệnh sửa chữa...</div>
        ) : (
          <>
            {/* TAB 1: TIẾP NHẬN & CHECKLIST */}
            {activeTab === 1 && (
              <div className="msv-tab-pane">
                {form.appNo && (
                  <div className="flash ok" style={{ marginBottom: 14 }}>
                    <span>Đang tiếp nhận xe <b>{form.plateNo}</b> của khách <b>{form.cusName}</b> từ lịch hẹn <b className="mono">{form.appNo}</b>.</span>
                  </div>
                )}

                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Thông tin Khách hàng, Xe &amp; Thời gian tiếp nhận</span>
                  {canEdit && (
                    <button type="button" className="btn sm" disabled={saving} onClick={handleSaveRo}>
                      {saving ? 'Đang lưu...' : '✓ Lưu thông tin RO'}
                    </button>
                  )}
                </div>

                <div className="form-grid">
                  <PickerField
                    label="Khách hàng & Xe"
                    type="customerCar"
                    required
                    value={form.carID}
                    readOnly={!canEdit}
                    onChange={v => setForm({ ...form, carID: v })}
                    onPickRow={row => setForm(f => ({
                      ...f,
                      carID: String(getPropCI(row, 'carID') ?? f.carID),
                      cusID: String(getPropCI(row, 'cusID') ?? f.cusID),
                      cusName: getPropCI(row, 'cusName') || f.cusName,
                      plateNo: getPropCI(row, 'plateNo') || f.plateNo,
                      frameNo: getPropCI(row, 'frameNo') || f.frameNo,
                      modelID: getPropCI(row, 'modelID') || getPropCI(row, 'modelName') || f.modelID,
                      modelName: getPropCI(row, 'modelName') || f.modelName,
                      dealerCode: getPropCI(row, 'dealerCode') || f.dealerCode,
                      km: getPropCI(row, 'currentKm') || f.km
                    }))}
                  />
                  <div>
                    <label>Biển số / Chủ xe</label>
                    <input readOnly value={form.plateNo ? `${form.plateNo} · ${form.cusName} (${form.modelName || form.modelID})` : 'Chưa chọn xe'} />
                  </div>
                  <div>
                    <label>Số khung (VIN) *</label>
                    <input disabled={!canEdit} value={form.frameNo} onChange={e => setForm({ ...form, frameNo: e.target.value })} placeholder="VD: RLHXXAC001" />
                  </div>
                  <PickerField label="Đại lý tiếp nhận" type="dealer" value={form.dealerCode} readOnly={!canEdit} onChange={v => setForm({ ...form, dealerCode: v })} />
                  <div>
                    <label>Số ODO (Km hiện tại) *</label>
                    <input type="number" disabled={!canEdit} value={form.km} onChange={e => setForm({ ...form, km: e.target.value })} />
                  </div>
                  <div>
                    <label>Thời gian vào xưởng *</label>
                    <input type="datetime-local" disabled={!canEdit} value={form.checkInDate} onChange={e => setForm({ ...form, checkInDate: e.target.value })} />
                  </div>
                  <div>
                    <label>Dự kiến giao xe *</label>
                    <input type="datetime-local" disabled={!canEdit} value={form.planedDeliveryDate} onChange={e => setForm({ ...form, planedDeliveryDate: e.target.value })} />
                  </div>
                  <div>
                    <label>Số phiếu tiếp nhận (Reception FNo)</label>
                    <input disabled={!canEdit} value={form.receptionFNo} onChange={e => setForm({ ...form, receptionFNo: e.target.value })} placeholder="VD: PTN-2026-001" />
                  </div>
                  <div>
                    <label>Cố vấn dịch vụ (Advisor)</label>
                    <input disabled={!canEdit} value={form.assistant} onChange={e => setForm({ ...form, assistant: e.target.value })} placeholder="Họ tên cố vấn dịch vụ" />
                  </div>
                  <div>
                    <label>SĐT Cố vấn dịch vụ</label>
                    <input disabled={!canEdit} value={form.advisoryPhone} onChange={e => setForm({ ...form, advisoryPhone: e.target.value })} placeholder="090..." />
                  </div>
                  <div>
                    <label>Loại Lệnh sửa chữa</label>
                    <select disabled={!canEdit} value={form.roType} onChange={e => setForm({ ...form, roType: e.target.value })}>
                      <option value="">Thường (Dịch vụ / Bảo dưỡng / Sửa chữa)</option>
                      <option value="PDI">PDI (Kiểm tra xe mới trước giao)</option>
                    </select>
                  </div>
                  <div>
                    <label>Đơn vị Bảo hiểm (nếu có)</label>
                    <input disabled={!canEdit} value={form.insName} onChange={e => setForm({ ...form, insName: e.target.value })} placeholder="VD: Bảo Việt / PVI / PJICO" />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Yêu cầu / Mô tả triệu chứng của khách hàng</label>
                    <textarea rows={2} disabled={!canEdit} value={form.cusRequest} onChange={e => setForm({ ...form, cusRequest: e.target.value })} />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Tình trạng thực tế xe khi tiếp nhận</label>
                    <input disabled={!canEdit} value={form.carStatus} onChange={e => setForm({ ...form, carStatus: e.target.value })} />
                  </div>
                </div>

                {/* Điều phối Khoang SC & Cập nhật ngày hứa giao */}
                <div className="section-h">
                  <span>Điều phối Khoang sửa chữa &amp; Cam kết giao xe</span>
                </div>
                <div className="filter-bar">
                  <div className="f-item">
                    <label>Khoang sửa chữa (SerCavity)</label>
                    <select value={selCavityId} onChange={e => setSelCavityId(e.target.value)}>
                      <option value="">-- Chọn khoang xưởng --</option>
                      {cavities.map(c => (
                        <option key={c.cavityID || c.id} value={c.cavityID || c.id}>
                          {c.cavityNo} — {c.cavityName} ({c.cavityType})
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="f-item">
                    <label>Kỹ thuật viên phụ trách (SerEngineer)</label>
                    <select value={selEngineerId} onChange={e => setSelEngineerId(e.target.value)}>
                      <option value="">-- Chọn kỹ thuật viên --</option>
                      {engineers.map(en => (
                        <option key={en.engineerID || en.id} value={en.engineerID || en.id}>
                          {en.engineerNo} — {en.engineerName} ({en.typeEngineer || 'KTV'})
                        </option>
                      ))}
                    </select>
                  </div>
                  {!isNew && (
                    <div className="f-item" style={{ minWidth: 220 }}>
                      <label>Lý do điều chỉnh giờ hứa giao (nếu đổi)</label>
                      <input value={deliveryReason} onChange={e => setDeliveryReason(e.target.value)} placeholder="VD: Bổ sung hạng mục phanh..." />
                    </div>
                  )}
                  {!isNew && (
                    <button type="button" className="btn ghost sm" disabled={busy || !deliveryReason.trim()} onClick={handleUpdatePromisedDelivery}>
                      Cập nhật giờ hứa giao
                    </button>
                  )}
                  {st === 'HRO' && (
                    <button type="button" className="btn sm" disabled={busy} onClick={() => runAct(startWorkshopRepair, 'Đã phân công khoang/KTV và bắt đầu sửa chữa (INGA)')}>
                      🔧 Giao khoang &amp; Bắt đầu sửa
                    </button>
                  )}
                </div>

                {/* Reception & Fuel Checklist */}
                <div className="section-h">
                  <span>Checklist Tiếp nhận &amp; Mức nhiên liệu</span>
                </div>
                <div className="msv-checklist-panel">
                  <div className="msv-fuel-row">
                    <span className="muted" style={{ fontWeight: 700 }}>Mức nhiên liệu:</span>
                    {FUEL_LEVELS.map(fl => (
                      <button
                        key={fl.code}
                        type="button"
                        className={`btn xs ${fuelLevel === fl.code ? '' : 'ghost'}`}
                        onClick={() => setFuelLevel(fl.code)}
                      >
                        {fl.label}
                      </button>
                    ))}
                    <label className="msv-check-chip" style={{ marginLeft: 'auto' }}>
                      <input
                        type="checkbox"
                        checked={form.cusWaiting === '1'}
                        disabled={!canEdit}
                        onChange={e => setForm({ ...form, cusWaiting: e.target.checked ? '1' : '0' })}
                      />
                      <span>Khách ngồi chờ lấy xe</span>
                    </label>
                    <label className="msv-check-chip">
                      <input
                        type="checkbox"
                        checked={form.carWashRequested === '1'}
                        disabled={!canEdit}
                        onChange={e => setForm({ ...form, carWashRequested: e.target.checked ? '1' : '0' })}
                      />
                      <span>Yêu cầu rửa xe miễn phí</span>
                    </label>
                  </div>
                  <div className="msv-checklist-grid">
                    {CHECKLIST_ITEMS.map(ci => (
                      <label key={ci.key} className="msv-check-item">
                        <input
                          type="checkbox"
                          checked={Boolean(checklist[ci.key])}
                          onChange={e => setChecklist(prev => ({ ...prev, [ci.key]: e.target.checked }))}
                        />
                        <span>{ci.label}</span>
                      </label>
                    ))}
                  </div>
                </div>
              </div>
            )}

            {/* TAB 2: CÔNG VIỆC & KTV */}
            {activeTab === 2 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Danh mục Công việc sửa chữa &amp; Phân công KTV ({svcs.length} dòng)</span>
                  <div className="row">
                    {canEdit && (
                      <>
                        <button type="button" className="btn ghost sm" onClick={() => setPicker({ kind: 'svc', multi: true })}>+ Chọn từ Danh mục Công việc</button>
                        <button type="button" className="btn gray sm" onClick={() => setSvcs([...svcs, emptySvcLine()])}>+ Thêm dòng công việc</button>
                        <button type="button" className="btn sm" disabled={saving} onClick={handleSaveRo}>{saving ? 'Đang lưu...' : '✓ Lưu danh sách công việc'}</button>
                      </>
                    )}
                  </div>
                </div>

                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th style={{ width: 135 }}>Mã CV</th>
                        <th>Tên công việc *</th>
                        <th style={{ width: 78 }}>Giờ TC</th>
                        <th style={{ width: 170 }}>KTV thực hiện</th>
                        <th style={{ width: 92 }}>Loại SC</th>
                        <th style={{ width: 120 }}>Đối tượng</th>
                        <th style={{ width: 115 }}>Đơn giá</th>
                        <th style={{ width: 66 }}>VAT%</th>
                        <th className="right" style={{ width: 120 }}>Sau VAT</th>
                        <th style={{ width: 130 }}>Tiến độ / QC</th>
                        {canEdit && <th style={{ width: 38 }}></th>}
                      </tr>
                    </thead>
                    <tbody>
                      {svcs.length === 0 && (
                        <tr><td colSpan={canEdit ? 11 : 10} className="center muted" style={{ padding: 18 }}>Chưa có công việc nào — bấm "+ Chọn từ Danh mục Công việc".</td></tr>
                      )}
                      {svcs.map((l, i) => {
                        const after = (Number(l.price) || 0) * (Number(l.factor) || 1) * (1 + (Number(l.vat) || 0) / 100)
                        return (
                          <tr key={l.itemID || `svc-${i}`}>
                            <td>
                              {canEdit ? (
                                <div className="picker-box">
                                  <input value={l.serCode} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, serCode: e.target.value } : x))} />
                                  <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'svc', multi: false, rowIdx: i })}>…</button>
                                </div>
                              ) : <span className="mono">{l.serCode}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input value={l.serName} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, serName: e.target.value } : x))} />
                              ) : l.serName}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" step="0.1" min="0.1" value={l.stdManHour ?? 1} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, stdManHour: e.target.value, actManHour: e.target.value } : x))} />
                              ) : <span className="mono">{l.stdManHour ?? 1}h</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <select
                                  value={l.engineerID || ''}
                                  onChange={e => {
                                    const eng = engineers.find(en => String(en.engineerID || en.id) === e.target.value)
                                    setSvcs(p => p.map((x, j) => j === i ? {
                                      ...x,
                                      engineerID: e.target.value,
                                      engineerName: eng ? (eng.engineerName || eng.engineerNo) : ''
                                    } : x))
                                  }}
                                >
                                  <option value="">-- KTV chung --</option>
                                  {engineers.map(en => (
                                    <option key={en.engineerID || en.id} value={en.engineerID || en.id}>
                                      {en.engineerName || en.engineerNo}
                                    </option>
                                  ))}
                                </select>
                              ) : (l.engineerName || timeline?.technician || '—')}
                            </td>
                            <td>
                              {canEdit ? (
                                <select value={l.roType} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, roType: e.target.value } : x))}>
                                  <option value="BDD">BDD</option><option value="SCC">SCC</option><option value="SCD">SCD</option>
                                  <option value="SCS">SCS</option><option value="SPK">SPK</option><option value="PDI">PDI</option>
                                </select>
                              ) : l.roType}
                            </td>
                            <td>
                              {canEdit ? (
                                <select value={l.expenseType} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, expenseType: e.target.value } : x))}>
                                  <option value="ROREPAIR">Khách hàng</option>
                                  <option value="ROINSURANCE">Bảo hiểm</option>
                                  <option value="ROWARRANTY">Bảo hành</option>
                                  <option value="LOCAL">Nội bộ</option>
                                </select>
                              ) : (EXPENSE_LABELS[l.expenseType] || l.expenseType)}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" value={l.price} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} />
                              ) : <span className="mono">{fmtMoney(l.price)}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" value={l.vat} onChange={e => setSvcs(p => p.map((x, j) => j === i ? { ...x, vat: e.target.value } : x))} />
                              ) : `${l.vat}%`}
                            </td>
                            <td className="right mono"><b>{fmtMoney(after)}</b></td>
                            <td>
                              {l.status === '1' ? (
                                <span className="badge success">✓ Đã xong</span>
                              ) : (canConfirmItems && l.itemID ? (
                                <button
                                  type="button"
                                  className="btn ghost xs"
                                  disabled={busy}
                                  onClick={() => runAct(() => api.roServiceItemsOk(roId, [{ itemID: l.itemID, status: '1', result: 'OK' }]), `Đã xác nhận hoàn thành "${l.serName}"`)}
                                >
                                  ✓ Xác nhận xong
                                </button>
                              ) : (
                                <span className="muted">Chờ TH</span>
                              ))}
                              {st === 'RPRD' && l.itemID && (
                                <label style={{ display: 'inline-flex', gap: 4, alignItems: 'center', marginTop: 4 }}>
                                  <input
                                    type="checkbox"
                                    checked={Boolean(qcChecked[l.itemID])}
                                    onChange={e => setQcChecked(prev => ({ ...prev, [l.itemID]: e.target.checked }))}
                                  />
                                  <span>Đạt QC</span>
                                </label>
                              )}
                            </td>
                            {canEdit && (
                              <td>
                                <button type="button" className="btn danger xs" onClick={() => setSvcs(p => p.filter((_, j) => j !== i))}>×</button>
                              </td>
                            )}
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>

                <div className="summary-bar">
                  <div className="sb-item"><span className="sb-k">Tổng giờ công TC</span><span className="sb-v">{svcs.reduce((a, b) => a + (Number(b.stdManHour) || 0), 0).toFixed(1)} giờ</span></div>
                  <div className="sb-item"><span className="sb-k">Tiền công trước VAT</span><span className="sb-v">{fmtMoney(calc.laborBefore)}</span></div>
                  <div className="sb-item"><span className="sb-k">VAT Công việc</span><span className="sb-v">{fmtMoney(calc.laborVat)}</span></div>
                  <div className="sb-item"><span className="sb-k">Tổng tiền công sau VAT</span><span className="sb-v" style={{ color: 'var(--brand)' }}>{fmtMoney(calc.laborAfter)}</span></div>
                </div>
              </div>
            )}

            {/* TAB 3: PHỤ TÙNG & XUẤT KHO */}
            {activeTab === 3 && (
              <div className="msv-tab-pane">
                <div className="workflow-actions-bar" style={{ marginBottom: 14 }}>
                  <div>
                    <strong>Liên kết Kho Phụ tùng &amp; Phiếu Yêu cầu Xuất kho:</strong>{' '}
                    {h?.stockOutOrderID ? (
                      <span className="badge success">Đã tạo Lệnh Xuất kho #{h.stockOutOrderID}</span>
                    ) : (
                      <span className="muted">{isNew ? 'Lưu RO để tạo phiếu yêu cầu xuất kho phụ tùng.' : 'Chưa phát sinh phiếu yêu cầu xuất kho cho RO này.'}</span>
                    )}
                  </div>
                  <div className="row">
                    {h?.stockOutOrderID && (
                      <button
                        type="button"
                        className="btn ghost sm"
                        onClick={() => navigate(`/inventory-stock?tab=stockout&stockOutOrderId=${encodeURIComponent(h.stockOutOrderID)}`)}
                      >
                        📦 Mở Phiếu Xuất kho #{h.stockOutOrderID} →
                      </button>
                    )}
                    {!isNew && hasParts && !h?.stockOutOrderID && !isRejected && !isFinished && (
                      <button type="button" className="btn sm" disabled={busy} onClick={() => runAct(() => api.roStockOutOrder(roId), 'Đã tạo Phiếu YC Xuất kho phụ tùng')}>
                        + Tạo Phiếu YC Xuất kho
                      </button>
                    )}
                  </div>
                </div>

                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Danh mục Phụ tùng xuất xưởng ({parts.length} dòng)</span>
                  <div className="row">
                    {canEdit && (
                      <>
                        <button type="button" className="btn ghost sm" onClick={() => setPicker({ kind: 'part', multi: true })}>+ Chọn nhiều Phụ tùng</button>
                        <button type="button" className="btn gray sm" onClick={() => setParts([...parts, emptyPartLine()])}>+ Thêm dòng PT</button>
                        <button type="button" className="btn sm" disabled={saving} onClick={handleSaveRo}>{saving ? 'Đang lưu...' : '✓ Lưu danh sách PT'}</button>
                      </>
                    )}
                  </div>
                </div>

                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th style={{ width: 150 }}>Mã PT</th>
                        <th>Tên phụ tùng *</th>
                        <th style={{ width: 95 }}>Tồn khả dụng</th>
                        <th style={{ width: 78 }}>SL</th>
                        <th style={{ width: 120 }}>Đơn giá</th>
                        <th style={{ width: 68 }}>VAT%</th>
                        <th style={{ width: 125 }}>Đối tượng</th>
                        <th className="center" style={{ width: 48 }}>PTC</th>
                        <th className="right" style={{ width: 125 }}>Sau VAT</th>
                        {canEdit && <th style={{ width: 38 }}></th>}
                      </tr>
                    </thead>
                    <tbody>
                      {parts.length === 0 && (
                        <tr><td colSpan={canEdit ? 10 : 9} className="center muted" style={{ padding: 18 }}>Chưa có phụ tùng — bấm "+ Chọn nhiều Phụ tùng" để thêm nhanh.</td></tr>
                      )}
                      {parts.map((p, i) => {
                        const after = (Number(p.quantity) || 0) * (Number(p.price) || 0) * (1 + (Number(p.vat) || 0) / 100)
                        const avail = stockMap[String(p.partCode || '').toUpperCase()] ?? stockMap[`id:${p.partID}`] ?? p.inventoryQuantity
                        const isLowStock = avail !== null && avail !== undefined && Number(avail) < Number(p.quantity || 1)
                        return (
                          <tr key={p.itemID || `part-${i}`}>
                            <td>
                              {canEdit ? (
                                <div className="picker-box">
                                  <input value={p.partCode} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, partCode: e.target.value } : x))} placeholder="Mã PT" />
                                  <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'part', multi: false, rowIdx: i })}>…</button>
                                </div>
                              ) : <span className="mono">{p.partCode}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input value={p.vieName} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, vieName: e.target.value } : x))} placeholder="Tên phụ tùng" />
                              ) : p.vieName}
                            </td>
                            <td>
                              {avail !== null && avail !== undefined ? (
                                <span className={`badge ${isLowStock ? 'warning' : 'success'}`}>
                                  {fmtNum(avail)} {p.unit || ''}
                                </span>
                              ) : <span className="muted">—</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" step="0.01" min="0.01" value={p.quantity} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, quantity: e.target.value } : x))} />
                              ) : <span className="mono">{p.quantity}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" value={p.price} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} />
                              ) : <span className="mono">{fmtMoney(p.price)}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" value={p.vat} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, vat: e.target.value } : x))} />
                              ) : `${p.vat}%`}
                            </td>
                            <td>
                              {canEdit ? (
                                <select value={p.expenseType} onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, expenseType: e.target.value } : x))}>
                                  <option value="ROREPAIR">Khách hàng</option>
                                  <option value="ROINSURANCE">Bảo hiểm</option>
                                  <option value="ROWARRANTY">Bảo hành</option>
                                  <option value="LOCAL">Nội bộ</option>
                                </select>
                              ) : (EXPENSE_LABELS[p.expenseType] || p.expenseType)}
                            </td>
                            <td className="center">
                              <input
                                type="checkbox"
                                disabled={!canEdit}
                                checked={p.flagPTC === '1'}
                                onChange={e => setParts(prev => prev.map((x, j) => j === i ? { ...x, flagPTC: e.target.checked ? '1' : '0' } : x))}
                              />
                            </td>
                            <td className="right mono"><b>{fmtMoney(after)}</b></td>
                            {canEdit && (
                              <td>
                                <button type="button" className="btn danger xs" onClick={() => setParts(prev => prev.filter((_, j) => j !== i))}>×</button>
                              </td>
                            )}
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>

                <div className="summary-bar">
                  <div className="sb-item"><span className="sb-k">Tiền phụ tùng trước VAT</span><span className="sb-v">{fmtMoney(calc.partBefore)}</span></div>
                  <div className="sb-item"><span className="sb-k">VAT Phụ tùng</span><span className="sb-v">{fmtMoney(calc.partVat)}</span></div>
                  <div className="sb-item"><span className="sb-k">Tổng phụ tùng sau VAT</span><span className="sb-v" style={{ color: 'var(--brand)' }}>{fmtMoney(calc.partAfter)}</span></div>
                </div>
              </div>
            )}

            {/* TAB 4: ẢNH GIÁM ĐỊNH & BẢO HIỂM */}
            {activeTab === 4 && (
              <div className="msv-tab-pane">
                {isNew ? (
                  <div className="flash err">Vui lòng lưu Lệnh sửa chữa ở Tab 1 trước khi tải lên ảnh giám định &amp; hồ sơ bảo hiểm.</div>
                ) : (
                  <>
                    <div className="section-h" style={{ marginTop: 4 }}>
                      <span>Thư viện Ảnh giám định &amp; Tiếp nhận ({attachments.length} ảnh — nhấp vào ảnh để phóng to)</span>
                    </div>

                    <div className="filter-bar">
                      <div className="f-item" style={{ minWidth: 180 }}>
                        <label>Chọn tệp ảnh từ máy (JPG/PNG)</label>
                        <input ref={photoInputRef} type="file" accept="image/*" onChange={handlePickPhotoFile} />
                      </div>
                      <div className="f-item">
                        <label>Tên tệp ảnh *</label>
                        <input value={photoName} onChange={e => setPhotoName(e.target.value)} placeholder="VD: giam_dinh_dau_xe.jpg" />
                      </div>
                      <div className="f-item">
                        <label>Phân loại ảnh</label>
                        <select value={photoType} onChange={e => setPhotoType(e.target.value)}>
                          {Object.entries(ATTACHMENT_TYPE_LABELS).map(([k, lbl]) => (
                            <option key={k} value={k}>{lbl}</option>
                          ))}
                        </select>
                      </div>
                      <div className="f-item">
                        <label>Ghi chú giám định</label>
                        <input value={photoRemark} onChange={e => setPhotoRemark(e.target.value)} placeholder="Vị trí trầy xước / hư hỏng..." />
                      </div>
                      <label className="msv-check-chip" style={{ alignSelf: 'center', marginTop: 14 }}>
                        <input type="checkbox" checked={photoFlagHmc} onChange={e => setPhotoFlagHmc(e.target.checked)} />
                        <span>Gửi Hãng (HMC)</span>
                      </label>
                      <button type="button" className="btn sm" disabled={uploadingPhoto} onClick={handleUploadAttachment}>
                        {uploadingPhoto ? 'Đang tải lên...' : '+ Tải ảnh lên RO'}
                      </button>
                    </div>

                    {attachments.length === 0 ? (
                      <div className="muted center" style={{ padding: 26, border: '1px dashed var(--border-strong)', borderRadius: 10 }}>
                        Chưa có ảnh giám định nào được lưu cho RO #{roId}. Chọn tệp ảnh ở thanh trên để tải lên và xem phóng to.
                      </div>
                    ) : (
                      <div className="msv-photo-grid">
                        {attachments.map(att => {
                          const src = resolveAttachmentImageSrc(att)
                          const typeLabel = ATTACHMENT_TYPE_LABELS[String(att.attachmentType || '').toUpperCase()] || att.attachmentType || 'Ảnh RO'
                          return (
                            <div key={att.id} className="msv-photo-card">
                              <div className="msv-photo-thumb">
                                <img
                                  src={src}
                                  alt={att.imageName || typeLabel}
                                  data-zoomable="1"
                                  data-zoom-title={`${typeLabel} — ${att.imageName}`}
                                  data-zoom-subtitle={att.remark || `RO ${h?.roNo || `#${roId}`} · ${fmtDateTime(att.createdDate)}`}
                                />
                                <span className="msv-photo-badge">{typeLabel}</span>
                              </div>
                              <div className="msv-photo-meta">
                                <div className="mono" style={{ fontWeight: 700, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }} title={att.imageName}>
                                  {att.imageName}
                                </div>
                                <div className="muted" style={{ fontSize: 11.5 }}>{att.remark || '—'}</div>
                                <div className="row" style={{ justifyContent: 'space-between', marginTop: 6 }}>
                                  <span className={`badge ${att.flagHMC === '1' ? 'info' : 'dark'}`}>
                                    {att.flagHMC === '1' ? 'Gửi HMC' : 'Nội bộ'}
                                  </span>
                                  <button type="button" className="btn danger xs" disabled={busy} onClick={() => handleRemoveAttachment(att)}>
                                    Xóa
                                  </button>
                                </div>
                              </div>
                            </div>
                          )
                        })}
                      </div>
                    )}

                    {/* Hồ sơ Bảo hiểm RO (Ser_InsuranceAttachment) */}
                    <div className="section-h">
                      <span>Hồ sơ Tài liệu Bảo hiểm ({insAttachments?.items?.length || 0})</span>
                      {form.insName && <span className="badge info">Đơn vị BH: {form.insName}</span>}
                    </div>
                    <div className="dl">
                      <div className="dl-item"><span className="k">Đơn vị bảo hiểm</span><span className="v">{insAttachments?.insName || form.insName || 'Không áp dụng'}</span></div>
                      <div className="dl-item"><span className="k">Miễn thường bảo hiểm</span><span className="v mono">{fmtMoney(form.insuranceMienThuong)}</span></div>
                      <div className="dl-item"><span className="k">Chế tài bảo hiểm</span><span className="v mono">{fmtMoney(form.insuranceCheTai)}</span></div>
                      <div className="dl-item"><span className="k">Tổng phần bảo hiểm chi trả</span><span className="v mono" style={{ color: 'var(--info)' }}>{fmtMoney(calc.insTotal)}</span></div>
                    </div>
                    <div className="filter-bar">
                      <div className="f-item"><label>Mã tài liệu BH *</label><input value={insDocCode} onChange={e => setInsDocCode(e.target.value)} /></div>
                      <div className="f-item"><label>Tên tài liệu bảo hiểm</label><input value={insDocName} onChange={e => setInsDocName(e.target.value)} /></div>
                      <div className="f-item"><label>Ghi chú</label><input value={insDocNote} onChange={e => setInsDocNote(e.target.value)} placeholder="Số hồ sơ bồi thường..." /></div>
                      <button type="button" className="btn sm" disabled={busy} onClick={handleAddInsuranceDoc}>+ Lưu hồ sơ BH</button>
                    </div>
                    <div className="table-wrap" data-no-row-detail="true">
                      <table>
                        <thead><tr><th>Mã TL</th><th>Tên tài liệu bảo hiểm</th><th>Ghi chú</th><th>Người tạo</th><th>Ngày tạo</th></tr></thead>
                        <tbody>
                          {(insAttachments?.items || []).length === 0 && (
                            <tr><td colSpan={5} className="center muted">Chưa có tài liệu bảo hiểm đính kèm.</td></tr>
                          )}
                          {(insAttachments?.items || []).map(it => (
                            <tr key={it.insuranceAttachmentID}>
                              <td className="mono"><b>{it.code}</b></td>
                              <td>{it.name}</td>
                              <td>{it.note || '—'}</td>
                              <td className="mono">{it.createdBy || '—'}</td>
                              <td className="mono">{fmtDateTime(it.createdDate)}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </>
                )}
              </div>
            )}

            {/* TAB 5: THANH TOÁN, CÔNG NỢ & HĐĐT */}
            {activeTab === 5 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Tổng hợp Quyết toán &amp; Phân bổ chi phí</span>
                  {!isNew && (
                    <div className="row">
                      <button type="button" className="btn ghost sm" onClick={handleOpenPdfA4}>
                        <Icon name="printer" size={14} /> Xem / In Phiếu Quyết toán A4
                      </button>
                      {(st === 'PAID' || st === 'FNS') && !timeline?.eInvoice?.code && (
                        <button type="button" className="btn sm" disabled={busy} onClick={() => runAct(() => api.roIssueEInvoice(roId), 'Đã phát hành hóa đơn điện tử MiniTVAN!')}>
                          🧾 Phát hành HĐĐT MiniTVAN
                        </button>
                      )}
                    </div>
                  )}
                </div>

                <div className="dl">
                  <div className="dl-item"><span className="k">Tiền công sau VAT</span><span className="v mono">{fmtMoney(calc.laborAfter)}</span></div>
                  <div className="dl-item"><span className="k">Tiền phụ tùng sau VAT</span><span className="v mono">{fmtMoney(calc.partAfter)}</span></div>
                  <div className="dl-item"><span className="k">Tổng thuế VAT</span><span className="v mono">{fmtMoney(calc.totalVat)}</span></div>
                  <div className="dl-item"><span className="k">Khách hàng thanh toán</span><span className="v mono" style={{ color: 'var(--brand)' }}>{fmtMoney(s?.customerPayment ?? calc.cusTotal)}</span></div>
                  <div className="dl-item"><span className="k">Bảo hiểm thanh toán</span><span className="v mono">{fmtMoney(calc.insTotal)}</span></div>
                  <div className="dl-item"><span className="k">Bảo hành / Nội bộ</span><span className="v mono">{fmtMoney(calc.warTotal + calc.localTotal)}</span></div>
                  <div className="dl-item"><span className="k">Giảm giá khác / Thẻ hội viên</span><span className="v mono">{fmtMoney((Number(discOther) || 0) + (Number(amtFromMc) || 0))}</span></div>
                  <div className="dl-item">
                    <span className="k">Hóa đơn điện tử (MiniTVAN)</span>
                    <span className="v">
                      {timeline?.eInvoice?.code ? (
                        <><span className="mono">{timeline.eInvoice.code}</span> <StatusBadge value={timeline.eInvoice.status} /></>
                      ) : <span className="muted">{timeline?.eInvoice?.status || 'Chưa phát hành'}</span>}
                    </span>
                  </div>
                </div>

                {/* Voucher & Chiết khấu + Nhắc bảo dưỡng + Thu ngân */}
                {!isNew && (
                  <>
                    <div className="section-h">
                      <span>Voucher Hội viên, Giảm giá &amp; Nhắc bảo dưỡng định kỳ</span>
                    </div>
                    <div className="filter-bar">
                      <div className="f-item"><label>Mã Hội viên (MemberNo)</label><input value={memberNo} onChange={e => setMemberNo(e.target.value)} placeholder="VD: HV-2026-001" /></div>
                      <div className="f-item"><label>Mã Voucher</label><input value={voucherCode} onChange={e => setVoucherCode(e.target.value)} placeholder="VC-..." /></div>
                      <div className="f-item"><label>Điểm áp dụng</label><input type="number" min="0" value={voucherPoints} onChange={e => setVoucherPoints(e.target.value)} /></div>
                      <button type="button" className="btn ghost sm" disabled={busy || !memberNo.trim()} onClick={handleSaveVoucher}>
                        Áp dụng Voucher
                      </button>
                    </div>

                    <div className="filter-bar">
                      <div className="f-item"><label>Giảm giá khác (đ)</label><input type="number" min="0" value={discOther} onChange={e => setDiscOther(e.target.value)} /></div>
                      <div className="f-item"><label>Trừ thẻ hội viên (đ)</label><input type="number" min="0" value={amtFromMc} onChange={e => setAmtFromMc(e.target.value)} /></div>
                      <div className="f-item"><label>Ngày nhắc bảo dưỡng tiếp *</label><input type="date" value={remDate} onChange={e => setRemDate(e.target.value)} /></div>
                      <div className="f-item"><label>Số KM nhắc bảo dưỡng *</label><input type="number" min="0" value={remKm} onChange={e => setRemKm(e.target.value)} placeholder={`Hiện tại: ${h?.km || 0} km`} /></div>
                      <div className="f-item" style={{ minWidth: 220 }}><label>Nội dung nhắc bảo dưỡng *</label><input value={remNote} onChange={e => setRemNote(e.target.value)} placeholder="VD: Bảo dưỡng định kỳ 40.000 km" /></div>
                      <button type="button" className="btn ghost sm" disabled={busy} onClick={handleSaveReminder}>
                        📅 Lưu nhắc bảo dưỡng
                      </button>
                      {st === 'CEND' && (
                        <button
                          type="button"
                          className="btn success sm"
                          disabled={busy || !hasReminder}
                          title={hasReminder ? 'Quyết toán và thu tiền' : 'Lưu nhắc bảo dưỡng trước khi quyết toán'}
                          onClick={() => runAct(() => api.roPaid({
                            roID: roId,
                            amountDiscountOther: Number(discOther) || 0,
                            amountFromMC: Number(amtFromMc) || 0
                          }), 'Đã quyết toán & thu tiền (PAID)!')}
                        >
                          ₫ Quyết toán &amp; Thanh toán
                        </button>
                      )}
                    </div>

                    {/* Công nợ khách hàng (Ser_CusDebit) */}
                    <div className="section-h">
                      <span>Công nợ Khách hàng (Ser_CusDebit)</span>
                      {debitData?.defaultDebitAmount !== undefined && (
                        <span className="muted">Hạn mức ghi nợ tối đa: <b className="mono">{fmtMoney(debitData.defaultDebitAmount)}</b></span>
                      )}
                    </div>
                    {['CEND', 'PAID', 'FNS'].includes(st) ? (
                      <>
                        <div className="filter-bar">
                          <div className="f-item"><label>Số tiền ghi nợ (đ)</label><input type="number" min="0" value={debitAmount} onChange={e => setDebitAmount(e.target.value)} /></div>
                          <div className="f-item"><label>Ngày ghi nợ</label><input type="date" value={debitDate} onChange={e => setDebitDate(e.target.value)} /></div>
                          <div className="f-item" style={{ minWidth: 220 }}><label>Ghi chú công nợ</label><input value={debitNote} onChange={e => setDebitNote(e.target.value)} placeholder="Hẹn thanh toán sau..." /></div>
                          <button type="button" className="btn sm" disabled={busy} onClick={handleCreateDebit}>+ Tạo phiếu ghi nợ</button>
                        </div>
                        <div className="table-wrap" data-no-row-detail="true">
                          <table>
                            <thead><tr><th>ID</th><th>Ngày ghi nợ</th><th className="right">Số tiền nợ</th><th>Ghi chú</th><th>Thao tác</th></tr></thead>
                            <tbody>
                              {(debitData?.debits || []).length === 0 && (
                                <tr><td colSpan={5} className="center muted">Chưa phát sinh công nợ khách hàng cho RO này.</td></tr>
                              )}
                              {(debitData?.debits || []).map(dbItem => (
                                <tr key={dbItem.cusDebitID}>
                                  <td className="mono">{dbItem.cusDebitID}</td>
                                  <td className="mono">{fmtDate(dbItem.debitDate)}</td>
                                  <td className="right mono"><b>{fmtMoney(dbItem.debitAmount)}</b></td>
                                  <td>{dbItem.note || '—'}</td>
                                  <td>
                                    <button type="button" className="btn danger xs" disabled={busy} onClick={() => runAct(() => api.roDebitDelete(dbItem.cusDebitID), 'Đã xóa bản ghi công nợ.')}>
                                      Xóa
                                    </button>
                                  </td>
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                      </>
                    ) : (
                      <div className="muted" style={{ padding: '8px 0' }}>
                        Ghi nhận công nợ khả dụng khi RO đạt trạng thái <b>Kiểm tra chất lượng (CEND)</b>, <b>Đã thanh toán (PAID)</b> hoặc <b>Hoàn tất (FNS)</b>.
                      </div>
                    )}
                  </>
                )}
              </div>
            )}

            {/* TAB 6: BẢO HÀNH & NHẬT KÝ RO */}
            {activeTab === 6 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Hồ sơ Báo cáo Bảo hành liên kết</span>
                  {!isNew && (
                    <button
                      type="button"
                      className="btn sm"
                      onClick={() => navigate(`/warranty/new?roId=${roId}`)}
                    >
                      + Lập Báo cáo Bảo hành từ RO này
                    </button>
                  )}
                </div>

                {linkedWarranty?.header || linkedWarranty?.ser_ROWarrantyReport ? (() => {
                  const wh = linkedWarranty.header || linkedWarranty.ser_ROWarrantyReport
                  return (
                    <div className="workflow-actions-bar" style={{ marginBottom: 16 }}>
                      <div>
                        <div style={{ fontWeight: 700 }}>
                          Báo cáo Bảo hành <span className="mono">{wh.rowNo}</span>{' '}
                          <StatusBadge value={wh.warrantyStatus} text={warStatusLabel(wh.warrantyStatus)} />
                        </div>
                        <div className="muted">
                          Loại BH: {wh.rowTypeName || wh.rowTypeCode} · Mã lỗi: {wh.errorCodePN}/{wh.errorCodeCD} · Tổng tiền BH: <b>{fmtMoney(wh.totalAmount)}</b>
                        </div>
                      </div>
                      <button type="button" className="btn ghost sm" onClick={() => navigate(`/warranty/${wh.rowID}`)}>
                        Mở Hồ sơ Bảo hành →
                      </button>
                    </div>
                  )
                })() : (
                  <div className="muted" style={{ padding: '10px 14px', background: 'var(--surface-subtle)', borderRadius: 8, border: '1px solid var(--border)', marginBottom: 16 }}>
                    Chưa có Báo cáo Bảo hành nào gắn với Lệnh sửa chữa này.
                  </div>
                )}

                <div className="section-h">
                  <span>Nhật ký Điều phối &amp; Chuyển trạng thái (SerROHistory · {timeline?.histories?.length || 0} mốc)</span>
                </div>
                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th>Thời gian</th>
                        <th>Trạng thái</th>
                        <th>Người thực hiện</th>
                        <th>Ghi chú nghiệp vụ</th>
                      </tr>
                    </thead>
                    <tbody>
                      {(timeline?.histories || []).length === 0 && (
                        <tr><td colSpan={4} className="center muted" style={{ padding: 18 }}>Chưa có lịch sử chuyển trạng thái.</td></tr>
                      )}
                      {(timeline?.histories || []).map(hs => (
                        <tr key={hs.id}>
                          <td className="mono">{fmtDateTime(hs.logLUDateTime)}</td>
                          <td><StatusBadge value={hs.status} text={roStatusLabel(hs.status)} /></td>
                          <td className="mono">{hs.logLUBy || '—'}</td>
                          <td>{hs.note || '—'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            )}
          </>
        )}
      </div>

      {/* Picker Modal for Services / Parts */}
      {picker && (
        <PopupPickerModal
          type={picker.kind === 'svc' ? 'service' : 'part'}
          multi={picker.multi}
          onClose={() => setPicker(null)}
          onSelect={(sel) => {
            const arr = Array.isArray(sel) ? sel : [sel]
            if (picker.kind === 'svc') {
              const mapped = arr.map(r => ({
                itemID: null,
                serCode: getPropCI(r, 'serCode') || '',
                serName: getPropCI(r, 'serName') || '',
                stdManHour: Number(getPropCI(r, 'stdManHour') ?? 1),
                actManHour: Number(getPropCI(r, 'stdManHour') ?? 1),
                engineerID: '',
                engineerName: '',
                price: Number(getPropCI(r, 'price') ?? 500000),
                vat: Number(getPropCI(r, 'vat') ?? 10),
                factor: 1,
                roType: getPropCI(r, 'roType') || 'BDD',
                expenseType: 'ROREPAIR',
                status: '0'
              }))
              if (picker.multi) setSvcs(prev => [...prev, ...mapped])
              else setSvcs(prev => prev.map((x, j) => j === picker.rowIdx ? { ...x, ...mapped[0], itemID: x.itemID } : x))
            } else {
              const mapped = arr.map(r => ({
                itemID: null,
                partID: getPropCI(r, 'partID') || '',
                partCode: getPropCI(r, 'partCode') || '',
                vieName: getPropCI(r, 'vieName') || '',
                unit: getPropCI(r, 'unit') || 'Cái',
                quantity: 1,
                inventoryQuantity: getPropCI(r, 'quantity') ?? null,
                price: Number(getPropCI(r, 'price') ?? 0),
                vat: Number(getPropCI(r, 'vat') ?? 10),
                factor: 1,
                expenseType: 'ROREPAIR',
                flagPTC: '0'
              }))
              if (picker.multi) setParts(prev => [...prev, ...mapped])
              else setParts(prev => prev.map((x, j) => j === picker.rowIdx ? { ...x, ...mapped[0], itemID: x.itemID } : x))
            }
          }}
        />
      )}

      {/* Lightweight confirm dialog for RO cancellation */}
      {cancelDlg && (
        <Modal
          title="Hủy Lệnh sửa chữa"
          size="sm"
          onClose={() => setCancelDlg(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setCancelDlg(false)}>Không hủy</button>
              <button type="button" className="btn danger" disabled={busy || !cancelReason.trim()} onClick={submitCancel}>
                {busy ? 'Đang xử lý...' : 'Xác nhận hủy phiếu'}
              </button>
            </>
          }
        >
          <p style={{ marginTop: 0 }}>Bạn có chắc chắn muốn hủy Lệnh sửa chữa <b className="mono">{h?.roNo}</b>? Thao tác này không thể hoàn tác.</p>
          <label>Lý do hủy (bắt buộc) *</label>
          <textarea rows={3} value={cancelReason} onChange={e => setCancelReason(e.target.value)} placeholder="Nhập lý do hủy phiếu..." />
        </Modal>
      )}
    </div>
  )
}
