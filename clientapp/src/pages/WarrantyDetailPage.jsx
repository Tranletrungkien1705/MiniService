import { ServicePending } from '../components/serviceMotion.jsx'
/**
 * WarrantyDetailPage.jsx — Không gian làm việc Toàn trang 5-Tab cho Báo cáo Bảo hành Đại lý & NPP/HMC (Ser_ROWarrantyReport).
 * Route: /warranty/new và /warranty/:rowId
 */
import React, { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  api,
  lastApi,
  fmtDateTime,
  fmtMoney,
  getSession,
  warStatusLabel
} from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui'
import {
  ATTACHMENT_TYPE_LABELS,
  resolveAttachmentImageSrc,
  uploadMediaFile
} from '../utils/attachmentPreview'
import { MediaThumb } from '../components/MediaThumb'
import { IMAGE_ACCEPT } from '../vinacore-ui'

const WARRANTY_STEPS = [
  '1. Khởi tạo',
  '2. Gửi NPP thẩm định',
  '3. NPP xác nhận',
  '4. Duyệt / Hoàn lại',
  '5. Đồng bộ Hãng (HMC)'
]

function warrantyStepIdx(status = '', hmcSynced = false) {
  const s = String(status).toUpperCase()
  if (hmcSynced) return 4
  if (['ACCE', 'REVERT', 'REJ'].includes(s)) return 3
  if (s === 'CONF') return 2
  if (s === 'SENT') return 1
  return 0
}

const emptyWarSvc = () => ({
  itemID: null,
  serID: '',
  serCode: '',
  serName: '',
  rowSerType: 'CVC',
  stdManHour: 1,
  actManHour: 1,
  factor: 1,
  price: 0,
  vat: 10
})

const emptyWarPart = () => ({
  itemID: null,
  partID: '',
  partCode: '',
  vieName: '',
  rowPartType: 'PTTT',
  need: 1,
  quantity: 1,
  factor: 1,
  price: 0,
  vat: 10,
  partOrderType: 'OTHER',
  partOrderNo: ''
})

const PHOTO_CATEGORIES = [
  { key: 'ALL', label: 'Tất cả loại ảnh' },
  { key: 'BEFORE_REPAIR', label: 'Trước sửa chữa' },
  { key: 'WARRANTY_PART', label: 'Phụ tùng lỗi (BH)' },
  { key: 'VIN_ODO', label: 'Số khung (VIN) & ODO' },
  { key: 'AFTER_REPAIR', label: 'Sau sửa chữa' }
]

// Record owners require an independent request even when the same ID is selected again.
const FRESH_DETAIL = { cache: 'no-store' }

// Native IDs in these routes are positive Int32; never coerce a malformed lookup to another record.
const exactNativeId = value => {
  const raw = String(value ?? '')
  return /^[1-9]\d*$/.test(raw) && Number.isSafeInteger(Number(raw)) && Number(raw) <= 2147483647 ? raw : ''
}

export default function WarrantyDetailPage({ exportScreenKey }) {
  const { rowId: rowIdParam } = useParams()
  const isNew = !rowIdParam || rowIdParam === 'new'
  const rowId = isNew ? null : Number(rowIdParam)
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()

  const [activeTab, setActiveTab] = useState(1)
  const [loading, setLoading] = useState(!isNew)
  const selectionSequence = useRef(0)
  const [selection, setSelection] = useState({ id: '', status: 'idle' })
  const selectionRef = useRef(selection)
  const querySource = useRef(null)
  const mounted = useRef(true)
  const loadSequence = useRef(0)
  const exportReady = useRef(false)
  const exportScreen = useRef(exportScreenKey)
  exportScreen.current = exportScreenKey
  const draftRevision = useRef({ value: '', version: 0 })
  useLayoutEffect(() => {
    mounted.current = true
    return () => { mounted.current = false; loadSequence.current++; exportReady.current = false }
  }, [])
  const [loadError, setLoadError] = useState('')
  const [saving, setSaving] = useState(false)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [meta, setMeta] = useState({ warrantyTypes: [], errorCodesPN: [], errorCodesCD: [] })
  const [detail, setDetail] = useState(null)
  const [attachments, setAttachments] = useState([])
  const [photoFilter, setPhotoFilter] = useState('ALL')
  const [picker, setPicker] = useState(null)

  // Editable form state
  const [form, setForm] = useState({
    rowID: null,
    roID: searchParams.get('roId') || '',
    rowType: 'XM|A',
    errorCodePN: 'PN01',
    errorCodeCD: 'CD01',
    partIDError: '',
    cusRequest: '',
    carStatus: '',
    naturalCode: '',
    causeCode: '',
    userPhone: '',
    note: ''
  })
  const [svcItems, setSvcItems] = useState([])
  const [partItems, setPartItems] = useState([])

  // Tab 4 photo upload state
  const [newPhotoName, setNewPhotoName] = useState('')
  const [newPhotoType, setNewPhotoType] = useState('WARRANTY_PART')
  const [newPhotoRemark, setNewPhotoRemark] = useState('')
  const [newPhotoFile, setNewPhotoFile] = useState(null)
  const [photoProgress, setPhotoProgress] = useState(0)
  const [uploadingPhoto, setUploadingPhoto] = useState(false)
  const photoInputRef = useRef(null)

  const isHq = ['', 'HTC'].includes((getSession()?.dealerCode || '').toUpperCase())   // thẩm định là việc của Hãng, máy chủ trả 403 cho đại lý
  // Reject / Revert reason dialog
  const [reasonDlg, setReasonDlg] = useState(null) // null | 'reject' | 'REVERT'
  const [reasonText, setReasonText] = useState('')

  const flash = useCallback((ok, text) => {
    const m = { ok, text }
    setMsg(m)
    if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 5000)
  }, [])

  useEffect(() => {
    api.warMeta().then(d => {
      if (!d) return
      setMeta(d)
      if (isNew) {
        setForm(prev => ({
          ...prev,
          rowType: d.warrantyTypes?.[0] ? `${d.warrantyTypes[0].rowTypeCode}|${d.warrantyTypes[0].rowTypeDtlCode}` : prev.rowType,
          errorCodePN: d.errorCodesPN?.[0]?.errorCode || prev.errorCodePN,
          errorCodeCD: d.errorCodesCD?.[0]?.errorCode || prev.errorCodeCD
        }))
      }
    }).catch(e => flash(false, e?.message || 'Không tải được danh mục bảo hành.'))
  }, [isNew, flash])

  const loadExisting = useCallback(async (id) => {
    if (!mounted.current || id !== rowId || !id) return
    const sequence = ++loadSequence.current
    const current = () => mounted.current && loadSequence.current === sequence
    exportReady.current = false
    setLoading(true)
    setLoadError('')
    try {
      const d = await api.warGet(id, FRESH_DETAIL)
      if (!current()) return
      const h = d?.header || d?.ser_ROWarrantyReport
      if (String(h?.rowID) !== String(id)) throw new Error('record mismatch')
      setDetail(d)
      if (h) {
        setForm({
          rowID: h.rowID,
          roID: h.roID ? String(h.roID) : '',
          rowType: `${h.rowTypeCode || 'XM'}|${h.rowTypeDtlCode || 'A'}`,
          errorCodePN: h.errorCodePN || 'PN01',
          errorCodeCD: h.errorCodeCD || 'CD01',
          partIDError: h.partIDError ? String(h.partIDError) : '',
          cusRequest: h.cusRequest || '',
          carStatus: h.carStatus || '',
          naturalCode: h.naturalCode || '',
          causeCode: h.causeCode || '',
          userPhone: h.userPhone || '',
          note: h.note || ''
        })
        if (h.roID) {
          const atts = await api.roAttachments(h.roID, FRESH_DETAIL).catch(() => [])
          if (!current()) return
          setAttachments(Array.isArray(atts) ? atts : [])
        } else {
          setAttachments([])
        }
      }
      setSvcItems((d?.lst_Ser_ROWarrantyReportServiceItems || []).map(s => ({
        itemID: s.itemID,
        serID: s.serID || '',
        serCode: s.serCode || '',
        serName: s.serName || '',
        rowSerType: s.rowSerType === "CVP" ? "CVPSN" : (s.rowSerType || "CVC"),
        stdManHour: Number(s.stdManHour ?? 1),
        actManHour: Number(s.actManHour ?? 1),
        factor: Number(s.factor ?? 1),
        price: Number(s.price ?? 0),
        vat: Number(s.vat ?? 10)
      })))
      setPartItems((d?.lst_Ser_ROWarrantyReportPartItems || []).map(p => ({
        itemID: p.itemID,
        partID: p.partID || '',
        partCode: p.partCode || '',
        vieName: p.vieName || '',
        rowPartType: p.rowPartType || 'PTTT',
        need: Number(p.need ?? p.quantity ?? 1),
        quantity: Number(p.quantity ?? 1),
        factor: Number(p.factor ?? 1),
        price: Number(p.price ?? 0),
        vat: Number(p.vat ?? 10),
        partOrderType: p.partOrderType || 'OTHER',
        partOrderNo: p.partOrderNo || ''
      })))
    } catch (e) {
      if (!current()) return
      setDetail(null)
      setLoadError('Không xác nhận được hồ sơ Báo cáo Bảo hành yêu cầu. Vui lòng tải lại.')
    } finally {
      if (current()) setLoading(false)
    }
  }, [rowId])

  useEffect(() => {
    if (!isNew && rowId) {
      loadExisting(rowId)
    }
  }, [isNew, rowId, loadExisting])

  // Chọn lệnh xong thì lấy đúng các dòng bảo hành trên lệnh; hãng chỉ nhận những dòng này.
  const pickRo = useCallback(async (roID) => {
    if (!isNew || !mounted.current) return
    const id = exactNativeId(roID)
    const sequence = ++selectionSequence.current
    const current = () => mounted.current && selectionSequence.current === sequence
    const updateSelection = status => {
      if (!current()) return
      const next = { id, status }
      selectionRef.current = next
      setSelection(next)
    }
    // Source change clears old RO-bound lines immediately, not unrelated diagnostic input.
    exportReady.current = false
    setMsg(null)
    setPicker(null)
    setForm(f => ({ ...f, roID: id || '', partIDError: '' }))
    setSvcItems([])
    setPartItems([])
    updateSelection(id ? 'loading' : 'idle')
    if (!id) {
      if (roID) { updateSelection('error'); flash(false, 'Mã Lệnh sửa chữa không hợp lệ. Vui lòng chọn lại.') }
      return
    }
    try {
      const ro = await api.roGet(Number(id), FRESH_DETAIL)
      if (!current()) return
      const header = ro?.ser_RO || ro?.header
      if (exactNativeId(header?.roID) !== id) throw new Error('record mismatch')
      const st = String(header?.status || '').toUpperCase()
      const isWarranty = x => String(x.expenseType || '').toUpperCase() === 'ROWARRANTY'
      const svcs = (ro?.lst_Ser_ROServiceItems || []).filter(isWarranty)
      const parts = (ro?.lst_Ser_ROPartItems || []).filter(isWarranty)
      if (!['CEND', 'PAID', 'FNS'].includes(st)) {
        updateSelection('error'); return flash(false, 'Lệnh này chưa qua kiểm tra cuối nên chưa lập được báo cáo bảo hành.')
      }
      if (svcs.length + parts.length === 0) {
        updateSelection('error'); return flash(false, 'Lệnh này không có dòng nào thuộc diện bảo hành hãng.')
      }
      setSvcItems(svcs.map((s, i) => ({
        itemID: null, serID: String(s.serID || s.serCode || s.itemID || ''), serCode: s.serCode || '', serName: s.serName || '',
        rowSerType: i === 0 ? 'CVC' : 'CVPSN', stdManHour: Number(s.stdManHour ?? 1), actManHour: Number(s.actManHour ?? 1),
        factor: Number(s.factor ?? 1), price: Number(s.price ?? 0), vat: Number(s.vat ?? 0)
      })))
      setPartItems(parts.map((p, i) => ({
        itemID: null, partID: p.partID || '', partCode: p.partCode || '', vieName: p.vieName || p.partName || '',
        rowPartType: i === 0 ? 'PTC' : 'PTTT', need: Number(p.need ?? p.quantity ?? 1), quantity: Number(p.quantity ?? 1),
        factor: Number(p.factor ?? 1), price: Number(p.price ?? 0), vat: Number(p.vat ?? 0), partOrderType: 'OTHER', partOrderNo: ''
      })))
      updateSelection('ready')
    } catch (e) {
      if (!current()) return
      updateSelection('error')
      flash(false, 'Không xác nhận được Lệnh sửa chữa yêu cầu. Vui lòng chọn lại.')
    }
  }, [isNew, flash])

  // A removed or changed native RO query invalidates only the previous query source.
  const roIdParam = searchParams.get('roId')
  useLayoutEffect(() => {
    if (!isNew) return
    const previous = querySource.current
    querySource.current = roIdParam
    if (roIdParam !== null || previous !== null) pickRo(roIdParam)
  }, [isNew, roIdParam, pickRo])

  const h = detail?.header || detail?.ser_ROWarrantyReport
  const wst = String(h?.warrantyStatus || (isNew ? 'PEND' : '')).toUpperCase()
  const recordReady = !loading && !loadError && String(h?.rowID) === String(rowId)
  const selectionReady = selection.status === 'ready' && selection.id === exactNativeId(form.roID)
  const canExport = isNew ? selectionReady : recordReady
  exportReady.current = canExport
  const canEdit = isNew ? selectionReady : (recordReady && ['PEND', 'REVERT', ''].includes(wst))
  const draftSnap = JSON.stringify([form, svcItems, partItems])
  useLayoutEffect(() => {
    if (draftRevision.current.value !== draftSnap) draftRevision.current = { value: draftSnap, version: draftRevision.current.version + 1 }
  }, [draftSnap])

  const calc = useMemo(() => {
    const svcTotal = svcItems.reduce((sum, s) => sum + (Number(s.price) || 0) * (Number(s.factor) || 1) * (1 + (Number(s.vat) || 0) / 100), 0)
    const partTotal = partItems.reduce((sum, p) => sum + (Number(p.quantity) || 0) * (Number(p.price) || 0) * (Number(p.factor) || 1) * (1 + (Number(p.vat) || 0) / 100), 0)
    return { svcTotal, partTotal, grandTotal: svcTotal + partTotal }
  }, [svcItems, partItems])

  const buildRequestPayload = () => {
    const [rowTypeCode, rowTypeDtlCode] = (form.rowType || 'XM|A').split('|')
    const partErr = Number(form.partIDError || 0)
    const nowIso = new Date().toISOString()
    return {
      Ser_ROWarrantyReport: {
        ROWID: h?.rowID || undefined,
        ROID: Number(form.roID),
        ROWTypeCode: rowTypeCode,
        ROWTypeDtlCode: rowTypeDtlCode,
        ErrorCodePN: form.errorCodePN,
        ErrorCodeCD: form.errorCodeCD,
        CusRequest: form.cusRequest.trim(),
        CarStatus: form.carStatus.trim(),
        PartIDError: partErr > 0 ? partErr : null,
        NaturalCode: form.naturalCode.trim() || null,
        CauseCode: form.causeCode.trim() || null,
        StartDate: h?.startDate || nowIso,
        FinishedDate: h?.finishedDate || nowIso,
        UserPhone: form.userPhone.trim(),
        Note: form.note.trim() || null
      },
      Lst_Ser_ROWarrantyReportServiceItems: svcItems.map(s => ({
        ItemID: s.itemID || undefined,
        SerID: s.serID,
        SerCode: s.serCode,
        SerName: s.serName,
        StdManHour: Number(s.stdManHour) || 1,
        ActManHour: Number(s.actManHour) || 1,
        Factor: Number(s.factor) || 1,
        Price: Number(s.price) || 0,
        VAT: Number(s.vat) || 0,
        ROWSerType: s.rowSerType || 'CVC'
      })),
      Lst_Ser_ROWarrantyReportPartItems: partItems.filter(p => Number(p.partID) > 0).map(p => ({
        ItemID: p.itemID || undefined,
        PartID: Number(p.partID),
        PartCode: p.partCode || undefined,
        VieName: p.vieName || undefined,
        Need: Number(p.need) || Number(p.quantity) || 1,
        Quantity: Number(p.quantity) || 1,
        Factor: Number(p.factor) || 1,
        Price: Number(p.price) || 0,
        VAT: Number(p.vat) || 0,
        ROWPartType: p.rowPartType || 'PTTT',
        PartOrderType: p.partOrderType || 'OTHER',
        PartOrderNo: p.partOrderNo || null
      }))
    }
  }

  const handleSave = async () => {
    if (!mounted.current || (isNew ? selectionRef.current.status !== 'ready' || selectionRef.current.id !== exactNativeId(form.roID) : !recordReady)) return
    if (!form.roID) {
      setActiveTab(1)
      return flash(false, 'Vui lòng chọn Lệnh sửa chữa (RO ở trạng thái RPRD/CEND/PAID/FNS).')
    }
    const revision = draftRevision.current.version
    const source = selectionSequence.current
    const current = () => mounted.current && (!isNew || (draftRevision.current.version === revision && selectionSequence.current === source))
    setSaving(true)
    try {
      const payload = buildRequestPayload()
      const res = isNew ? await api.warCreate(payload) : await api.warUpdate(payload)
      if (!current()) {
        if (mounted.current) flash(false, 'Hồ sơ đã thay đổi trong khi chờ phản hồi. Kiểm tra danh sách trước khi lưu tiếp.')
        return
      }
      const saved = res?.data?.header || res?.data?.ser_ROWarrantyReport
      if (isNew && !exactNativeId(saved?.rowID)) return flash(false, 'Chưa nhận được mã hồ sơ đã lưu. Kiểm tra danh sách trước khi tiếp tục.')
      flash(true, res?.message || 'Đã lưu Báo cáo Bảo hành thành công!')
      if (isNew && saved?.rowID) {
        navigate(`/warranty/${saved.rowID}`, { replace: true })
      } else if (rowId) {
        await loadExisting(rowId)
      }
    } catch (e) {
      if (current()) flash(false, e.message || 'Lưu Báo cáo Bảo hành thất bại.')
    } finally {
      if (mounted.current) setSaving(false)
    }
  }

  const sendNpp = async () => {
    if (!h) return
    setBusy(true)
    try {
      const payload = buildRequestPayload()
      payload.Ser_ROWarrantyReport.FlagReadySend = '1'
      payload.Ser_ROWarrantyReport.Note = payload.Ser_ROWarrantyReport.Note || 'Gửi NPP thẩm định'
      const r = await api.warSentNpp(payload)
      flash(true, r?.message || 'Đã gửi Báo cáo Bảo hành lên Nhà phân phối!')
      await loadExisting(h.rowID)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  const nppAct = async (action, note = '') => {
    if (!h) return
    setBusy(true)
    try {
      let r
      if (action === 'confirm') r = await api.warNppConfirm(h.rowID, { note: note || undefined })
      else if (action === 'reject') r = await api.warNppReject(h.rowID, { note })
      else r = await api.warNppAcceptRevert({ Ser_ROWarrantyReport: { ROWID: h.rowID, WarrantyStatus: action, Note: note || null } })
      flash(true, r?.message || 'Đã cập nhật trạng thái thẩm định bảo hành!')
      setReasonDlg(null)
      setReasonText('')
      await loadExisting(h.rowID)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  const sendHmc = async () => {
    if (!h) return
    setBusy(true)
    try {
      const r = await api.warSendHmc(h.rowID)
      flash(true, r?.message || 'Đã đồng bộ Báo cáo Bảo hành sang Hãng (HMC)!')
      await loadExisting(h.rowID)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  const handlePickPhotoFile = (e) => {
    const file = e.target.files?.[0] || null
    setNewPhotoFile(file)
    if (file && !newPhotoName.trim()) setNewPhotoName(file.name)
  }

  const addEvidencePhoto = async () => {
    const targetRoId = h?.roID || Number(form.roID)
    if (!targetRoId) return flash(false, 'Cần gắn Lệnh RO hợp lệ trước khi tải ảnh chứng từ bảo hành.')
    if (!newPhotoFile) return flash(false, 'Hãy chọn tệp ảnh trước.')
    const finalName = newPhotoName.trim() || newPhotoFile.name
    setUploadingPhoto(true)
    try {
      const saved = await uploadMediaFile(newPhotoFile, finalName, setPhotoProgress)
      await api.roUploadAttachments({
        ROID: targetRoId,
        Lst_Ser_ROAttachment: [{
          ImageName: finalName,
          ImagePath: saved.url,
          AttachmentType: newPhotoType,
          ROWPTCode: form.errorCodePN || 'BH',
          FlagHMC: '1',
          Remark: newPhotoRemark.trim() || `Ảnh chứng từ BCBH ${h?.rowNo || ''}`
        }]
      })
      setNewPhotoName('')
      setNewPhotoRemark('')
      setNewPhotoFile(null)
      if (photoInputRef.current) photoInputRef.current.value = ''
      flash(true, `Đã tải ảnh chứng từ "${finalName}" vào hồ sơ bảo hành!`)
      const atts = await api.roAttachments(targetRoId, FRESH_DETAIL).catch(() => [])
      setAttachments(Array.isArray(atts) ? atts : [])
    } catch (e) {
      flash(false, e.message)
    } finally {
      setUploadingPhoto(false)
      setPhotoProgress(0)
    }
  }

  const toggleFlagHmc = async (att) => {
    try {
      const next = att.flagHMC === '1' ? '0' : '1'
      await api.warUpdateAttachmentFlagHmc({ Lst_Ser_ROAttachment: [{ ID: att.id, FlagHMC: next }] })
      await api.warUpdateAttachmentType({ Lst_Ser_ROAttachment: [{ ID: att.id, AttachmentType: att.attachmentType || 'WARRANTY_PART', ROWPTCode: h?.errorCodePN || 'BH' }] })
      flash(true, next === '1' ? 'Đã đánh dấu gửi Hãng (HMC)!' : 'Đã bỏ đánh dấu gửi Hãng!')
      if (h?.rowID) await loadExisting(h.rowID)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const handleExportPdf = useCallback(async () => {
    const revision = draftRevision.current.version
    const load = loadSequence.current
    const selected = selectionSequence.current
    const screen = exportScreenKey
    const current = () => mounted.current && exportReady.current && exportScreen.current === screen && loadSequence.current === load && selectionSequence.current === selected && draftRevision.current.version === revision
    if (!current()) return false
    const payload = {
      title: `Báo cáo Bảo hành ${h?.rowNo || 'Mới'} — RO ${h?.roNo || form.roID}`,
      sheetName: 'BaoCaoBaoHanh',
      fileName: `BCBH_${h?.rowNo || rowId || 'new'}`,
      columns: ['Hạng mục', 'Mã', 'Tên chi tiết', 'Loại', 'SL / Giờ', 'Đơn giá', 'Thành tiền'],
      rows: [
        ...svcItems.map(s => ['Công việc BH', s.serCode, s.serName, s.rowSerType, s.stdManHour, fmtMoney(s.price), fmtMoney((Number(s.price) || 0) * (Number(s.factor) || 1) * (1 + (Number(s.vat) || 0) / 100))]),
        ...partItems.map(p => ['Phụ tùng BH', p.partCode, p.vieName, p.rowPartType, p.quantity, fmtMoney(p.price), fmtMoney((Number(p.quantity) || 0) * (Number(p.price) || 0) * (1 + (Number(p.vat) || 0) / 100))])
      ]
    }
    // Same native table-render request as exportTablePdf, but never open a result for an obsolete owner.
    try {
      const url = '/api/v1/export/table.pdf'
      lastApi.path = 'POST ' + url
      const headers = { 'Content-Type': 'application/json' }
      const token = getSession()?.token
      if (token) headers.Authorization = 'Bearer ' + token
      const res = await fetch(url, { method: 'POST', credentials: 'same-origin', headers, body: JSON.stringify({
        title: payload.title, sheetName: payload.sheetName, columns: payload.columns, rows: payload.rows
      }), _vcRefreshRetried: true, redirect: 'error' })
      if (!current()) return false
      if (!res.ok) throw new Error('Không thể tạo tệp PDF từ hồ sơ hiện tại.')
      const blob = await res.blob()
      const magic = await blob.slice(0, 5).text()
      if (!current()) return false
      if (magic !== '%PDF-') throw new Error('Máy chủ chưa trả tệp PDF hợp lệ.')
      const disposition = res.headers.get('Content-Disposition')
      const name = /filename="?([^";]+)"?/i.exec(disposition || '')?.[1]?.trim()
      openVinaPdfPreview(blob, payload.title, /\.pdf$/i.test(name || '') ? name : payload.fileName + '.pdf')
      return true
    } catch (e) {
      if (current()) flash(false, 'Không thể tạo tệp PDF từ hồ sơ hiện tại.')
      return false
    }
  }, [exportScreenKey, h?.rowNo, h?.roNo, form.roID, rowId, svcItems, partItems, flash])

  const warExport = useMemo(() => ({
    screenKey: exportScreenKey,
    title: isNew ? 'Lập Báo cáo Bảo hành mới' : `Báo cáo Bảo hành ${h?.rowNo || `#${rowId}`}`,
    fileNameBase: `MiniService-BCBH-${h?.rowNo || rowId || 'new'}`,
    onExportExcel: null,
    onExportPdf: handleExportPdf
  }), [exportScreenKey, isNew, h?.rowNo, rowId, handleExportPdf])
  useVinaPageExport(canExport ? warExport : null, [warExport])

  const filteredAttachments = useMemo(() => {
    if (photoFilter === 'ALL') return attachments
    return attachments.filter(a => String(a.attachmentType || '').toUpperCase() === photoFilter)
  }, [attachments, photoFilter])

  const TABS = [
    { id: 1, label: '1. Thông tin lỗi & RO' },
    { id: 2, label: `2. Công việc BH (${svcItems.length})` },
    { id: 3, label: `3. Phụ tùng BH & RMA (${partItems.length})` },
    { id: 4, label: `4. Ảnh chứng từ theo loại (${attachments.length})` },
    { id: 5, label: `5. Lịch sử thẩm định NPP/HMC (${detail?.lst_Ser_ROWarrantyReportTransaction?.length || 0})` }
  ]

  if (!isNew && loading) return (
    <div className="card center" role="status" aria-live="polite" style={{ padding: 32 }}>
      <ServicePending compact announce={false} label="Đang tải hồ sơ Báo cáo Bảo hành..." />
      <button type="button" className="btn gray" onClick={() => navigate('/warranty')}>Về danh sách</button>
    </div>
  )
  if (!isNew && !recordReady) return (
    <div className="card center" style={{ padding: 32 }}>
      <h2 className="card-title">Không mở được Báo cáo Bảo hành</h2>
      <p className="muted" role="alert">{loadError || 'Chưa xác nhận được hồ sơ yêu cầu.'}</p>
      <div className="row" style={{ justifyContent: 'center' }}>
        <button type="button" className="btn gray" onClick={() => navigate('/warranty')}>Về danh sách</button>
        <button type="button" className="btn" onClick={() => loadExisting(rowId)}>Tải lại</button>
      </div>
    </div>
  )

  return (
    <div className="msv-fullpage">
      {/* Header + Breadcrumb + Workflow */}
      <div className="card" style={{ marginBottom: 14 }}>
        <div className="msv-fp-breadcrumb">
          <span>MiniService</span>
          <span>/</span>
          <span>Kiểm tra chất lượng &amp; Bảo hành</span>
          <span>/</span>
          <Link to="/warranty">Báo cáo Bảo hành</Link>
          <span>/</span>
          <strong className="mono">{isNew ? 'Tạo mới' : (h?.rowNo || `#${rowId}`)}</strong>
        </div>

        <div className="msv-fp-header">
          <div style={{ minWidth: 0 }}>
            <div className="row" style={{ gap: 10, alignItems: 'center', marginBottom: 4 }}>
              <button type="button" className="btn ghost sm" onClick={() => navigate('/warranty')}>
                ← Quay lại danh sách
              </button>
              <h1 className="msv-fp-title">
                {isNew ? 'Lập Báo cáo Bảo hành mới' : `Báo cáo Bảo hành ${h?.rowNo || `#${rowId}`}`}
              </h1>
              {!isNew && h?.warrantyStatus && (
                <StatusBadge value={h.warrantyStatus} text={warStatusLabel(h.warrantyStatus)} />
              )}
            </div>
            <div className="muted">
              {h ? (
                <>RO <Link to={`/repair-orders/${h.roID}`} className="msv-code-link mono"><b>{h.roNo}</b></Link> · Biển số <b className="mono">{h.plateNo}</b> · VIN <span className="mono">{h.frameNo}</span> · Khách hàng <b>{h.cusName}</b></>
              ) : (
                'Hồ sơ 5-Tab: Thông tin lỗi & RO → Công việc BH → Phụ tùng BH & RMA → Ảnh chứng từ → Thẩm định NPP/HMC'
              )}
            </div>
          </div>

          <div className="row no-print" style={{ gap: 6 }}>
            {canEdit && (
              <button type="button" className="btn sm" disabled={saving} onClick={handleSave}>
                {saving ? 'Đang lưu...' : (isNew ? '✓ Tạo Báo cáo BH' : '✓ Lưu thay đổi')}
              </button>
            )}
            <button type="button" className="btn ghost sm" disabled={!canExport} onClick={handleExportPdf}>
              <Icon name="printer" size={14} /> In BCBH PDF A4
            </button>
            <Link className="btn ghost sm" to="/warranty">Excel danh sách BCBH</Link>
          </div>
        </div>

        <div style={{ marginTop: 12 }}>
          <WorkflowStepper steps={WARRANTY_STEPS} currentIdx={warrantyStepIdx(wst, h?.hmcApiStatus === '1')} />
        </div>

        {!isNew && h && (
          <div className="workflow-actions-bar no-print" style={{ marginBottom: 0 }}>
            <div className="workflow-actions-group">
              <strong style={{ fontSize: 12, color: 'var(--text-secondary)', marginRight: 4 }}>Thẩm định NPP/HMC:</strong>
              {(wst === 'PEND' || wst === 'REVERT' || !wst) && (
                <button type="button" className="btn sm" disabled={busy} onClick={sendNpp}>📤 Gửi NPP thẩm định</button>
              )}
              {isHq && wst === 'SENT' && (
                <>
                  <button type="button" className="btn sm" disabled={busy} onClick={() => nppAct('confirm')}>✓ NPP xác nhận tiếp nhận</button>
                  <button type="button" className="btn warning sm" disabled={busy} onClick={() => { setMsg(null); setReasonText(''); setReasonDlg('REVERT') }}>↺ Yêu cầu bổ sung</button>
                  <button type="button" className="btn danger sm" disabled={busy} onClick={() => { setMsg(null); setReasonText(''); setReasonDlg('reject') }}>× NPP từ chối</button>
                </>
              )}
              {!isHq && (wst === 'SENT' || wst === 'CONF') && <span className="badge info">Đang chờ nhà phân phối thẩm định</span>}
              {isHq && wst === 'CONF' && (
                <>
                  <button type="button" className="btn success sm" disabled={busy} onClick={() => nppAct('ACCE')}>★ Chấp nhận bồi thường</button>
                  <button type="button" className="btn danger sm" disabled={busy} onClick={() => { setMsg(null); setReasonText(''); setReasonDlg('reject') }}>× NPP từ chối</button>
                </>
              )}
              {isHq && wst === 'ACCE' && h.hmcApiStatus !== '1' && h.hmcApiStatus !== 'SENDING' && (
                <button type="button" className="btn sm" disabled={busy} onClick={sendHmc}>🏭 Đồng bộ Hãng (HMC)</button>
              )}
              {h.hmcApiStatus === '1' && <span className="badge info">🏭 Đã đồng bộ HMC ({h.clmRcptNo || 'Thành công'})</span>}
              {wst === 'ACCE' && <span className="badge success">★ Đã chấp nhận bồi thường</span>}
              {wst === 'REJ' && <span className="badge danger">× Đã từ chối bảo hành</span>}
            </div>
            {h.roID && (
              <button type="button" className="link-chip" onClick={() => navigate(`/repair-orders/${h.roID}`)}>
                Mở Lệnh RO #{h.roID} →
              </button>
            )}
          </div>
        )}
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      {/* 4 KPI Cards */}
      <div className="kpi-grid" style={{ gridTemplateColumns: 'repeat(4, minmax(0, 1fr))' }}>
        <div className="kpi" onClick={() => setActiveTab(2)}>
          <div className="kpi-top"><span className="kpi-label">Công việc Bảo hành</span><span className="kpi-icon"><Icon name="wrench" size={16} /></span></div>
          <div className="kpi-val">{fmtMoney(calc.svcTotal)}</div>
          <div className="kpi-sub"><span>{svcItems.length} hạng mục công</span></div>
        </div>
        <div className="kpi" onClick={() => setActiveTab(3)}>
          <div className="kpi-top"><span className="kpi-label">Phụ tùng BH &amp; RMA</span><span className="kpi-icon"><Icon name="warehouse" size={16} /></span></div>
          <div className="kpi-val">{fmtMoney(calc.partTotal)}</div>
          <div className="kpi-sub"><span>{partItems.length} dòng phụ tùng</span></div>
        </div>
        <div className="kpi" onClick={() => setActiveTab(1)}>
          <div className="kpi-top"><span className="kpi-label">Tổng yêu cầu bồi thường</span><span className="kpi-icon"><Icon name="finance" size={16} /></span></div>
          <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtMoney(h?.totalAmount ?? calc.grandTotal)}</div>
          <div className="kpi-sub"><span>Mã lỗi: {form.errorCodePN}/{form.errorCodeCD}</span></div>
        </div>
        <div className="kpi" onClick={() => setActiveTab(4)}>
          <div className="kpi-top"><span className="kpi-label">Chứng từ &amp; Đồng bộ HMC</span><span className="kpi-icon"><Icon name="shield" size={16} /></span></div>
          <div className="kpi-val" style={{ fontSize: 18 }}>{h?.hmcApiStatus === '1' ? 'Đã gửi HMC' : warStatusLabel(wst)}</div>
          <div className="kpi-sub"><span>{attachments.length} ảnh chứng từ</span><span>{h?.clmRcptNo || 'Chờ cấp số'}</span></div>
        </div>
      </div>

      {/* 5 Structured Full-Width Tabs */}
      <div className="card">
        <div className="msv-fp-tabs" role="tablist" aria-label="5 phân vùng nghiệp vụ Báo cáo Bảo hành">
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
          <ServicePending label="Đang tải hồ sơ Báo cáo Bảo hành..." />
        ) : (
          <>
            {/* TAB 1: THÔNG TIN LỖI & RO */}
            {activeTab === 1 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Thông tin Lệnh sửa chữa nguồn &amp; Chẩn đoán lỗi bảo hành</span>
                  {canEdit && (
                    <button type="button" className="btn sm" disabled={saving} onClick={handleSave}>
                      {saving ? 'Đang lưu...' : (isNew ? '✓ Tạo Báo cáo BH' : '✓ Lưu thông tin')}
                    </button>
                  )}
                </div>

                <div className="form-grid">
                  <PickerField
                    label="Lệnh sửa chữa (RO)"
                    type="ro"
                    required
                    readOnly={!isNew}
                    value={form.roID}
                    onChange={v => pickRo(v)}
                  />
                  {isNew && !selectionReady && (
                    <p className="muted" role="status" style={{ gridColumn: '1 / -1' }}>
                      {selection.status === 'loading' ? 'Đang xác nhận Lệnh sửa chữa và các dòng bảo hành...' : 'Chọn Lệnh sửa chữa hợp lệ để nạp các dòng bảo hành trước khi lưu.'}
                    </p>
                  )}
                  <div>
                    <label>Loại Bảo hành</label>
                    <select disabled={!canEdit} value={form.rowType} onChange={e => setForm({ ...form, rowType: e.target.value })}>
                      {(meta.warrantyTypes || []).map((w, i) => (
                        <option key={i} value={`${w.rowTypeCode}|${w.rowTypeDtlCode}`}>{w.rowTypeName} ({w.rowTypeDtlName})</option>
                      ))}
                      {(!meta.warrantyTypes || meta.warrantyTypes.length === 0) && <option value="XM|A">Bảo hành xe mới (AVN)</option>}
                      {meta.warrantyTypes && meta.warrantyTypes.length > 0 && form.rowType && !meta.warrantyTypes.some(w => `${w.rowTypeCode}|${w.rowTypeDtlCode}` === form.rowType) && (
                        <option value={form.rowType}>{form.rowType}</option>
                      )}
                    </select>
                  </div>
                  <div>
                    <label>Mã lỗi Phàn nàn (PN)</label>
                    <select disabled={!canEdit} value={form.errorCodePN} onChange={e => setForm({ ...form, errorCodePN: e.target.value })}>
                      {(meta.errorCodesPN || []).map(x => (
                        <option key={x.errorCode} value={x.errorCode}>{x.errorCode} — {x.errorName}</option>
                      ))}
                      {(!meta.errorCodesPN || meta.errorCodesPN.length === 0) && <option value="PN01">PN01</option>}
                      {meta.errorCodesPN && meta.errorCodesPN.length > 0 && form.errorCodePN && !meta.errorCodesPN.some(x => x.errorCode === form.errorCodePN) && (
                        <option value={form.errorCodePN}>{form.errorCodePN}</option>
                      )}
                    </select>
                  </div>
                  <div>
                    <label>Mã lỗi Chẩn đoán (CD)</label>
                    <select disabled={!canEdit} value={form.errorCodeCD} onChange={e => setForm({ ...form, errorCodeCD: e.target.value })}>
                      {(meta.errorCodesCD || []).map(x => (
                        <option key={x.errorCode} value={x.errorCode}>{x.errorCode} — {x.errorName}</option>
                      ))}
                      {(!meta.errorCodesCD || meta.errorCodesCD.length === 0) && <option value="CD01">CD01</option>}
                      {meta.errorCodesCD && meta.errorCodesCD.length > 0 && form.errorCodeCD && !meta.errorCodesCD.some(x => x.errorCode === form.errorCodeCD) && (
                        <option value={form.errorCodeCD}>{form.errorCodeCD}</option>
                      )}
                    </select>
                  </div>
                  <PickerField
                    label="Phụ tùng gây lỗi chính"
                    type="part"
                    readOnly={!canEdit}
                    value={form.partIDError}
                    onChange={v => setForm({ ...form, partIDError: v })}
                    onPickRow={r => setForm(p => ({ ...p, partIDError: String(getPropCI(r, 'partID') ?? '') }))}
                  />
                  <div>
                    <label>SĐT cán bộ bảo hành</label>
                    <input disabled={!canEdit} value={form.userPhone} onChange={e => setForm({ ...form, userPhone: e.target.value })} />
                  </div>
                  <div>
                    <label>Mã hiện tượng (Natural Code)</label>
                    <input disabled={!canEdit} value={form.naturalCode} onChange={e => setForm({ ...form, naturalCode: e.target.value })} placeholder="VD: N01" />
                  </div>
                  <div>
                    <label>Mã nguyên nhân (Cause Code)</label>
                    <input disabled={!canEdit} value={form.causeCode} onChange={e => setForm({ ...form, causeCode: e.target.value })} placeholder="VD: C01" />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Phàn nàn / Yêu cầu khách hàng *</label>
                    <textarea rows={2} disabled={!canEdit} value={form.cusRequest} onChange={e => setForm({ ...form, cusRequest: e.target.value })} />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Tình trạng kiểm tra &amp; Kết luận kỹ thuật *</label>
                    <input disabled={!canEdit} value={form.carStatus} onChange={e => setForm({ ...form, carStatus: e.target.value })} />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Ghi chú gửi NPP / Hãng</label>
                    <input disabled={!canEdit} value={form.note} onChange={e => setForm({ ...form, note: e.target.value })} placeholder="Ghi chú hồ sơ bảo hành..." />
                  </div>
                </div>
              </div>
            )}

            {/* TAB 2: CÔNG VIỆC BH */}
            {activeTab === 2 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Danh mục Công việc Bảo hành ({svcItems.length} dòng)</span>
                  {canEdit && (
                    <div className="row">
                      <button type="button" className="btn ghost sm" onClick={() => setPicker({ kind: 'svc', multi: true })}>+ Chọn Công việc</button>
                      <button type="button" className="btn gray sm" onClick={() => setSvcItems([...svcItems, emptyWarSvc()])}>+ Thêm dòng</button>
                      <button type="button" className="btn sm" disabled={saving} onClick={handleSave}>✓ Lưu công việc BH</button>
                    </div>
                  )}
                </div>
                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th style={{ width: 120 }}>Mã CV</th>
                        <th>Tên công việc BH</th>
                        <th style={{ width: 95 }}>Loại CV</th>
                        <th style={{ width: 85 }}>Giờ TC</th>
                        <th style={{ width: 85 }}>Giờ TT</th>
                        <th style={{ width: 120 }}>Đơn giá</th>
                        <th style={{ width: 70 }}>VAT%</th>
                        <th className="right" style={{ width: 125 }}>Thành tiền</th>
                        {canEdit && <th style={{ width: 38 }}></th>}
                      </tr>
                    </thead>
                    <tbody>
                      {svcItems.length === 0 && (
                        <tr><td colSpan={canEdit ? 9 : 8} className="center muted">Chưa có công việc bảo hành.</td></tr>
                      )}
                      {svcItems.map((s, i) => {
                        const amount = (Number(s.price) || 0) * (Number(s.factor) || 1) * (1 + (Number(s.vat) || 0) / 100)
                        return (
                          <tr key={s.itemID || `ws-${i}`}>
                            <td>
                              {canEdit ? (
                                <input value={s.serCode} onChange={e => setSvcItems(prev => prev.map((x, j) => j === i ? { ...x, serCode: e.target.value } : x))} />
                              ) : <span className="mono">{s.serCode}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input value={s.serName} onChange={e => setSvcItems(prev => prev.map((x, j) => j === i ? { ...x, serName: e.target.value } : x))} />
                              ) : s.serName}
                            </td>
                            <td>
                              {canEdit ? (
                                <select value={s.rowSerType} onChange={e => setSvcItems(prev => prev.map((x, j) => j === i ? { ...x, rowSerType: e.target.value } : x))}>
                                  <option value="CVC">CV Chính</option>
                                  <option value="CVPSN">CV phát sinh</option>
                                </select>
                              ) : s.rowSerType}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" step="0.1" value={s.stdManHour} onChange={e => setSvcItems(prev => prev.map((x, j) => j === i ? { ...x, stdManHour: e.target.value } : x))} />
                              ) : <span className="mono">{s.stdManHour}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" step="0.1" value={s.actManHour} onChange={e => setSvcItems(prev => prev.map((x, j) => j === i ? { ...x, actManHour: e.target.value } : x))} />
                              ) : <span className="mono">{s.actManHour}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" value={s.price} onChange={e => setSvcItems(prev => prev.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} />
                              ) : <span className="mono">{fmtMoney(s.price)}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" value={s.vat} onChange={e => setSvcItems(prev => prev.map((x, j) => j === i ? { ...x, vat: e.target.value } : x))} />
                              ) : `${s.vat}%`}
                            </td>
                            <td className="right mono"><b>{fmtMoney(amount)}</b></td>
                            {canEdit && (
                              <td><button type="button" className="btn danger xs" onClick={() => setSvcItems(prev => prev.filter((_, j) => j !== i))}>×</button></td>
                            )}
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>
              </div>
            )}

            {/* TAB 3: PHỤ TÙNG BH & RMA */}
            {activeTab === 3 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Phụ tùng bảo hành ({partItems.length} dòng)</span>
                  {canEdit && (
                    <div className="row">
                      <button type="button" className="btn ghost sm" onClick={() => setPicker({ kind: 'part', multi: true })}>+ Chọn Phụ tùng</button>
                      <button type="button" className="btn gray sm" onClick={() => setPartItems([...partItems, emptyWarPart()])}>+ Thêm dòng PT</button>
                      <button type="button" className="btn sm" disabled={saving} onClick={handleSave}>✓ Lưu phụ tùng BH</button>
                    </div>
                  )}
                </div>
                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th style={{ width: 130 }}>Mã PT</th>
                        <th>Tên phụ tùng BH</th>
                        <th style={{ width: 95 }}>Loại PT</th>
                        <th style={{ width: 120 }}>Nguồn gốc</th>
                        <th style={{ width: 130 }}>Số đơn hàng</th>
                        <th style={{ width: 70 }}>SL</th>
                        <th style={{ width: 115 }}>Đơn giá</th>
                        <th className="right" style={{ width: 125 }}>Thành tiền</th>
                        {canEdit && <th style={{ width: 38 }}></th>}
                      </tr>
                    </thead>
                    <tbody>
                      {partItems.length === 0 && (
                        <tr><td colSpan={canEdit ? 9 : 8} className="center muted">Chưa có phụ tùng bảo hành — bấm "+ Chọn Phụ tùng".</td></tr>
                      )}
                      {partItems.map((p, i) => {
                        const amount = (Number(p.quantity) || 0) * (Number(p.price) || 0) * (1 + (Number(p.vat) || 0) / 100)
                        return (
                          <tr key={p.itemID || `wp-${i}`}>
                            <td>
                              {canEdit ? (
                                <div className="picker-box">
                                  <input value={p.partCode} onChange={e => setPartItems(prev => prev.map((x, j) => j === i ? { ...x, partCode: e.target.value } : x))} />
                                  <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'part', multi: false, rowIdx: i })}>…</button>
                                </div>
                              ) : <span className="mono">{p.partCode}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input value={p.vieName} onChange={e => setPartItems(prev => prev.map((x, j) => j === i ? { ...x, vieName: e.target.value } : x))} />
                              ) : p.vieName}
                            </td>
                            <td>
                              {canEdit ? (
                                <select value={p.rowPartType} onChange={e => setPartItems(prev => prev.map((x, j) => j === i ? { ...x, rowPartType: e.target.value } : x))}>
                                  <option value="PTTT">PT Thay thế</option>
                                  <option value="PTC">PT chính</option>
                                  <option value="VTP">Vật tư phụ</option>
                                </select>
                              ) : p.rowPartType}
                            </td>
                            <td>
                              {canEdit ? (
                                <select value={p.partOrderType} onChange={e => setPartItems(prev => prev.map((x, j) => j === i ? { ...x, partOrderType: e.target.value } : x))}>
                                  <option value="OTHER">Nguồn khác</option>
                                  <option value="TST">Đơn hàng TST</option>
                                </select>
                              ) : (p.partOrderType || 'OTHER')}
                            </td>
                            <td>
                              {canEdit ? (
                                <input value={p.partOrderNo || ''} onChange={e => setPartItems(prev => prev.map((x, j) => j === i ? { ...x, partOrderNo: e.target.value } : x))} placeholder={p.partOrderType === 'TST' ? 'Số đơn hàng TST *' : ''} />
                              ) : <span className="mono">{p.partOrderNo || '—'}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" step="0.01" min="0.01" value={p.quantity} onChange={e => setPartItems(prev => prev.map((x, j) => j === i ? { ...x, quantity: e.target.value, need: e.target.value } : x))} />
                              ) : <span className="mono">{p.quantity}</span>}
                            </td>
                            <td>
                              {canEdit ? (
                                <input type="number" value={p.price} onChange={e => setPartItems(prev => prev.map((x, j) => j === i ? { ...x, price: e.target.value } : x))} />
                              ) : <span className="mono">{fmtMoney(p.price)}</span>}
                            </td>
                            <td className="right mono"><b>{fmtMoney(amount)}</b></td>
                            {canEdit && (
                              <td><button type="button" className="btn danger xs" onClick={() => setPartItems(prev => prev.filter((_, j) => j !== i))}>×</button></td>
                            )}
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>
              </div>
            )}

            {/* TAB 4: ẢNH CHỨNG TỪ THEO LOẠI (CLICKABLE ZOOM) */}
            {activeTab === 4 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Ảnh chứng từ Bảo hành theo phân loại ({filteredAttachments.length}/{attachments.length} ảnh — nhấp để phóng to)</span>
                  <div className="row">
                    {PHOTO_CATEGORIES.map(c => (
                      <button
                        key={c.key}
                        type="button"
                        className={`btn xs ${photoFilter === c.key ? '' : 'ghost'}`}
                        onClick={() => setPhotoFilter(c.key)}
                      >
                        {c.label}
                      </button>
                    ))}
                  </div>
                </div>

                <div className="filter-bar">
                  <div className="f-item" style={{ minWidth: 180 }}>
                    <label>Chọn tệp ảnh từ máy (JPG/PNG)</label>
                    <input ref={photoInputRef} type="file" accept={IMAGE_ACCEPT} onChange={handlePickPhotoFile} />
                  </div>
                  <div className="f-item">
                    <label>Tên tệp ảnh *</label>
                    <input value={newPhotoName} onChange={e => setNewPhotoName(e.target.value)} placeholder="VD: pt_loi_bom_xang.jpg" />
                  </div>
                  <div className="f-item">
                    <label>Phân loại chứng từ</label>
                    <select value={newPhotoType} onChange={e => setNewPhotoType(e.target.value)}>
                      <option value="BEFORE_REPAIR">Trước sửa chữa</option>
                      <option value="WARRANTY_PART">Phụ tùng lỗi (BH)</option>
                      <option value="VIN_ODO">Số khung (VIN) &amp; ODO</option>
                      <option value="AFTER_REPAIR">Sau sửa chữa</option>
                    </select>
                  </div>
                  <div className="f-item">
                    <label>Ghi chú chứng từ</label>
                    <input value={newPhotoRemark} onChange={e => setNewPhotoRemark(e.target.value)} placeholder="Mô tả chi tiết lỗi..." />
                  </div>
                  <button type="button" className="btn sm" disabled={uploadingPhoto} onClick={addEvidencePhoto}>
                    {uploadingPhoto ? `Đang tải ${photoProgress}%` : '+ Thêm ảnh chứng từ'}
                  </button>
                </div>

                {filteredAttachments.length === 0 ? (
                  <div className="muted center" style={{ padding: 26, border: '1px dashed var(--border-strong)', borderRadius: 10 }}>
                    Chưa có tệp ảnh chứng từ nào thuộc nhóm này.
                  </div>
                ) : (
                  <div className="msv-photo-grid">
                    {filteredAttachments.map(att => {
                      const src = resolveAttachmentImageSrc(att)
                      const typeLabel = ATTACHMENT_TYPE_LABELS[String(att.attachmentType || '').toUpperCase()] || att.attachmentType || 'Chứng từ BH'
                      return (
                        <div key={att.id} className="msv-photo-card">
                          <div className="msv-photo-thumb">
                            <MediaThumb
                              fill
                              src={src}
                              alt={att.imageName || typeLabel}
                              data-zoomable="1"
                              data-zoom-title={`${typeLabel} — ${att.imageName}`}
                              data-zoom-subtitle={att.remark || `BCBH ${h?.rowNo || ''}`}
                            />
                            <span className="msv-photo-badge">{typeLabel}</span>
                          </div>
                          <div className="msv-photo-meta">
                            <div className="mono" style={{ fontWeight: 700, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }} title={att.imageName}>
                              {att.imageName}
                            </div>
                            <div className="muted" style={{ fontSize: 11.5 }}>{att.remark || '—'}</div>
                            <div className="row" style={{ justifyContent: 'space-between', marginTop: 6 }}>
                              <StatusBadge value={att.flagHMC === '1' ? '3' : '0'} text={att.flagHMC === '1' ? 'Gửi HMC' : 'Nội bộ'} />
                              <button type="button" className="btn ghost xs" onClick={() => toggleFlagHmc(att)}>
                                {att.flagHMC === '1' ? 'Bỏ gửi HMC' : 'Gửi HMC'}
                              </button>
                            </div>
                          </div>
                        </div>
                      )
                    })}
                  </div>
                )}
              </div>
            )}

            {/* TAB 5: LỊCH SỬ THẨM ĐỊNH NPP/HMC */}
            {activeTab === 5 && (
              <div className="msv-tab-pane">
                <div className="section-h" style={{ marginTop: 4 }}>
                  <span>Trạng thái Đồng bộ Hãng (HMC) &amp; Nhật ký Thẩm định NPP</span>
                </div>
                <div className="dl">
                  <div className="dl-item"><span className="k">Trạng thái hiện tại</span><span className="v"><StatusBadge value={wst} text={warStatusLabel(wst)} /></span></div>
                  <div className="dl-item"><span className="k">Số tiếp nhận HMC (ClmRcptNo)</span><span className="v mono">{h?.clmRcptNo || 'Chưa cấp số'}</span></div>
                  <div className="dl-item"><span className="k">Trạng thái API HMC</span><span className="v">{h?.hmcApiStatus === '1' ? 'Đã gửi thành công' : ({ '2': 'Gửi lỗi, cần gửi lại', SENDING: 'Đang gửi', PENDING_HMC: 'Chờ gửi (chưa cấu hình kết nối hãng)' }[h?.hmcApiStatus] || 'Chưa gửi')}</span></div>
                  <div className="dl-item"><span className="k">Thời điểm đồng bộ HMC</span><span className="v mono">{fmtDateTime(h?.syncHMCDateTime)}</span></div>
                </div>

                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th>Thời gian</th>
                        <th>Trạng thái</th>
                        <th>Người thẩm định / Xử lý</th>
                        <th>Ghi chú thẩm định</th>
                      </tr>
                    </thead>
                    <tbody>
                      {(detail?.lst_Ser_ROWarrantyReportTransaction || []).length === 0 && (
                        <tr><td colSpan={4} className="center muted" style={{ padding: 18 }}>Chưa có lịch sử thẩm định NPP/HMC.</td></tr>
                      )}
                      {(detail?.lst_Ser_ROWarrantyReportTransaction || []).map((t, i) => (
                        <tr key={t.rowrTransactionID || i}>
                          <td className="mono">{fmtDateTime(t.createdDate)}</td>
                          <td><StatusBadge value={t.currentStatus} text={warStatusLabel(t.currentStatus)} /></td>
                          <td className="mono">{t.creator || '—'}</td>
                          <td>{t.note || '—'}</td>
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

      {/* Picker Modal */}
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
                serID: String(getPropCI(r, 'serID') || ''),
                serCode: getPropCI(r, 'serCode') || '',
                serName: getPropCI(r, 'serName') || '',
                rowSerType: 'CVC',
                stdManHour: Number(getPropCI(r, 'stdManHour') ?? 1),
                actManHour: Number(getPropCI(r, 'stdManHour') ?? 1),
                factor: 1,
                price: Number(getPropCI(r, 'price') ?? 0),
                vat: Number(getPropCI(r, 'vat') ?? 10)
              }))
              setSvcItems(prev => [...prev, ...mapped])
            } else {
              const mapped = arr.map(r => ({
                itemID: null,
                partID: getPropCI(r, 'partID') || '',
                partCode: getPropCI(r, 'partCode') || '',
                vieName: getPropCI(r, 'vieName') || '',
                rowPartType: 'PTTT',
                need: 1,
                quantity: 1,
                factor: 1,
                price: Number(getPropCI(r, 'price') ?? 0),
                vat: Number(getPropCI(r, 'vat') ?? 10),
                partOrderType: 'OTHER',
                partOrderNo: ''
              }))
              if (picker.multi) setPartItems(prev => [...prev, ...mapped])
              else setPartItems(prev => prev.map((x, j) => j === picker.rowIdx ? { ...x, ...mapped[0], itemID: x.itemID } : x))
            }
          }}
        />
      )}

      {/* Lightweight reject/revert reason dialog */}
      {reasonDlg && (
        <Modal
          title={reasonDlg === 'reject' ? 'Từ chối Báo cáo Bảo hành' : 'Yêu cầu bổ sung hồ sơ bảo hành'}
          size="sm"
          onClose={() => setReasonDlg(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setReasonDlg(null)}>Đóng</button>
              <button
                type="button"
                className={`btn ${reasonDlg === 'reject' ? 'danger' : ''}`}
                disabled={busy || !reasonText.trim()}
                onClick={() => nppAct(reasonDlg, reasonText.trim())}
              >
                {busy ? 'Đang xử lý...' : 'Xác nhận'}
              </button>
            </>
          }
        >
          <label>Lý do (bắt buộc) *</label>
          <textarea rows={3} value={reasonText} onChange={e => setReasonText(e.target.value)} placeholder="Nhập lý do thẩm định..." />
        </Modal>
      )}
    </div>
  )
}
