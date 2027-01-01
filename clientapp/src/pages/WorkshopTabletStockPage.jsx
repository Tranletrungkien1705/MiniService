import { ServicePending } from '../components/serviceMotion.jsx'
/**
 * WorkshopTabletStockPage.jsx — Điều hành Workshop Tablet & Cân đối Tồn kho Phụ tùng (SerInvStockBalance + WSCarSvTab).
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, downloadExportFile, exportTablePdf, exportTableXlsx, fmtDate, fmtMoney, getSession } from '../api'
import { useConfirm, Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'
import WorkshopTabletWorkspace from './WorkshopTabletWorkspace'
import './workshop-tablet-workspace.css'
import { tabletSessionKey, tabletQueueParams, tabletQueueScope, sameTabletScope, validTabletQueue, canonicalRoIdentity, sameRo, makeTabletCommand, commandMatchesRow, rememberUncertain, uncertainFor, clearUncertain, reconciliationOrders } from '../tabletRoSafety.js'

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
  const [searchParams, setSearchParams] = useSearchParams()
  const qSection = searchParams.get('section')
  const section = ['stock', 'tablet', 'tab-reports'].includes(qSection) ? qSection : 'stock'
  const setSection = next => {
    const params = new URLSearchParams(searchParams)
    params.set('section', next)
    setSearchParams(params)
  }
  const [msg, setMsg] = useState(null)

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

  // === 2. Workshop Tablet RO Queue: applied filters, exact request scope, explicit commands ===
  const [roQuery, setRoQuery] = useState({keyword:'', status:'', page:1, pageSize:15})
  const [roFilters, setRoFilters] = useState({keyword:'', status:''})  // draft only
  const [roRevision, refreshRo] = useState(0)
  const [roSnapshot, setRoSnapshot] = useState(null)
  const [roRequest, setRoRequest] = useState({key:'', phase:'pending'})
  const [roCommand, setRoCommand] = useState(null)
  const [roStageDraft, setRoStageDraft] = useState({})
  const [roPosting, setRoPosting] = useState(false)
  const [roReview, setRoReview] = useState(null)
  const [rptDetail, setRptDetail] = useState(null)
  const roLock = useRef(false), roMounted = useRef(true), roLive = useRef(null)
  const sessionKey = tabletSessionKey(sess)
  const roParams = tabletQueueParams(sess, roQuery)
  const roScope = JSON.stringify([section, sessionKey, roParams])
  const roKey = roScope + '|' + roRevision
  const pageLocation = window.location.pathname + window.location.search
  const roData = section === 'tablet' && roSnapshot?.scope === roScope ? roSnapshot.data : null
  const roPhase = roRequest.key === roKey ? roRequest.phase : 'pending'
  const roReady = !!roData && roPhase === 'ready'
  const canonicalScope = tabletQueueScope(roData,sess)
  const roDraftMatches = roFilters.keyword.trim() === roQuery.keyword && roFilters.status === roQuery.status
  const roEnabled = roReady && roDraftMatches && sess?.authenticated === true && !roPosting
  const roRows = roData?.items || [], roTotal = roData?.total || 0
  const roPage = roQuery.page, roPageSize = roQuery.pageSize
  roLive.current = {key:roKey, data:roData, where:pageLocation, sessionKey, ready:roReady, draftMatches:roDraftMatches, command:roCommand}
  const atTablet = () => window.location.pathname === '/workshop-tablet-stock' &&
    (window.location.pathname + window.location.search) === pageLocation &&
    tabletSessionKey(getSession()) === sessionKey && section === 'tablet'
  const applyRoFilters = (filters = roFilters) => {
    setRoCommand(null)
    setRoQuery(q => ({...q, keyword:filters.keyword.trim(), status:filters.status, page:1}))
    refreshRo(n => n + 1)
  }
  const setRoPage = page => { setRoCommand(null); setRoQuery(q => ({...q,page})) }
  const setRoPageSize = pageSize => { setRoCommand(null); setRoQuery(q => ({...q,pageSize,page:1})) }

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
    roMounted.current = true
    return () => { roMounted.current = false }
  }, [])
  useEffect(() => {
    let current = true
    setRoRequest({key:roKey, phase:'pending'})
    if (section !== 'tablet') return
    api.tabRoQueue(roParams).then(result => {
      if(!current) return
      if(!validTabletQueue(result,roParams,sess)) throw new Error('Dữ liệu RO không khớp bộ lọc.')
      setRoSnapshot({scope:roScope, data:result})
      setRoRequest({key:roKey, phase:'ready'})
    }).catch(e => {if(current)setRoRequest({key:roKey,phase:'error',reason:e.message})})
    return () => {current=false}
  }, [roKey])
  useEffect(() => { setRoCommand(null);setRoStageDraft({});setRoReview(null) }, [roKey])

  useEffect(() => {
    if (section === 'tab-reports') {
      loadTabReport(rptSlug, rptType)
      loadTabAssets()
    }
  }, [section, rptSlug, rptType])

  const matchesView = (key, data) => {
    const live = roLive.current
    return roMounted.current && atTablet() && live?.where === pageLocation && live.sessionKey === sessionKey &&
      live.key === key && live.data === data && live.ready && live.draftMatches
  }
  const openRoCommand = (row, kind, target) => {
    if(!roEnabled || roLock.current || !matchesView(roKey,roData)) return
    const identity = canonicalRoIdentity(row)
    const command = makeTabletCommand(row,kind,target)
    if(!identity || !command || !canonicalScope || uncertainFor(row,canonicalScope) || (canonicalScope.dealerCode!==null && identity.dealerCode !== canonicalScope.dealerCode)) {
      flash(false,'Lệnh hoặc bước không còn hợp lệ. Hãy tải lại danh sách.');return
    }
    setRoCommand({...command,key:roKey,data:roData,note:kind==='pause'&&command.target==='0'?'Tiếp tục từ Workshop Tablet':''})
  }
  const runRoCommand = async () => {
    const cmd = roCommand
    if(!cmd || !roEnabled || roLock.current || !matchesView(cmd.key,cmd.data) || uncertainFor(cmd.identity,canonicalScope)) return
    roLock.current=true; setRoPosting(true)
    let posted=false
    try {
      // A confirmation may have been open for a long time. Refresh the exact scope before any write.
      const fresh = await api.tabRoQueue(roParams)
      const row = fresh?.items?.find(r => sameRo(r,cmd.identity))
      if(!matchesView(cmd.key,cmd.data) || roLive.current.command !== cmd || !validTabletQueue(fresh,roParams,sess) ||
          !sameTabletScope(fresh,cmd.data,sess) || !commandMatchesRow(cmd,row)) throw new Error('Lệnh, trạng thái hoặc phạm vi đã thay đổi. Hãy chọn lại từ danh sách mới.')
      posted=true
      let result
      if(cmd.kind==='pause') result=await api.tabUpdateFlagPause({...cmd.identity,flagPause:cmd.target,note:cmd.note})
      else if(cmd.kind==='stage') result=await api.tabUpdateStatus({...cmd.identity,status:cmd.target})
      else result=await api.tabRequisitionCreate({...cmd.identity,description:`Yêu cầu xuất kho Tablet cho RO ${cmd.identity.roNo}`})
      if(result?.ok!==true) throw Object.assign(new Error('Chưa nhận được xác nhận kết quả.'),{uncertain:true})
      if(roMounted.current && atTablet()) flash(true,result.message || 'Máy chủ đã xác nhận. Đang tải lại danh sách RO.')
    } catch(e) {
      if(posted && e.uncertain)rememberUncertain(cmd,tabletQueueScope(cmd.data,sess))
      if(roMounted.current && atTablet()) flash(false,posted && e.uncertain ?
        'Chưa rõ kết quả. Đã khóa thao tác trên đúng RO này; chọn Kiểm tra kết quả. Không tự gửi lại.' : e.message)
    } finally {
      if(roMounted.current){
        if(roLive.current) roLive.current.ready=false
        setRoCommand(null);setRoPosting(false);refreshRo(n=>n+1)
      }
      roLock.current=false
    }
  }
  const inspectUncertain = async row => {
    const unresolved=uncertainFor(row,canonicalScope), key=roKey, data=roData
    if(!unresolved || !roEnabled || roLock.current || !matchesView(key,data))return
    roLock.current=true;setRoPosting(true)
    try {
      const fresh=await api.tabRoQueue(roParams)
      const current=fresh?.items?.find(x=>sameRo(x,unresolved.identity))
      if(!matchesView(key,data) || !validTabletQueue(fresh,roParams,sess) ||
          !sameTabletScope(fresh,data,sess) || !current) throw new Error('Chưa đối chiếu được đúng RO. Hãy tìm lại mã RO trong bộ lọc hiện tại.')
      let canAcknowledge=true, result='Trạng thái hiện tại: '+current.status+'; tạm dừng: '+(current.flagPause==='1'?'Có':current.flagPause==='0'?'Không':'Chưa rõ')+'. Đây là dữ liệu hiện tại, không khẳng định tác vụ trước đã thực hiện.'
      if(unresolved.kind==='requisition'){
        const observed=await api.tabRoRequisitions(unresolved.identity)
        if(!matchesView(key,data))throw new Error('Phạm vi đã thay đổi trong lúc kiểm tra.')
        const lookup=reconciliationOrders(observed,unresolved.identity)
        if(!lookup)throw new Error('Không xác minh được dữ liệu lệnh xuất kho của đúng RO; vẫn giữ khóa.')
        canAcknowledge=lookup.open.length>0
        result=canAcknowledge?'Đã xác minh lệnh xuất kho đang mở của đúng RO: '+lookup.open.map(o=>o.number).join(', ')+'. Không gửi lại; chưa xác định lệnh nào phát sinh từ lần gửi bị gián đoạn.':
          'Chưa thấy lệnh xuất kho đang mở của đúng RO. Không đủ căn cứ kết luận lần gửi trước; giữ khóa và đối chiếu với kho.'
      } else if(!['0','1'].includes(current.flagPause)) canAcknowledge=false
      setRoReview({key,data,identity:unresolved.identity,scope:canonicalScope,canAcknowledge,result,settled:false})
    } catch(e){if(roMounted.current&&atTablet())flash(false,e.message)}
    finally{if(roMounted.current)setRoPosting(false);roLock.current=false}
  }
  const acknowledgeReview = () => {
    const x=roReview
    if(!x?.canAcknowledge || !x.settled || roLock.current || !matchesView(x.key,x.data) || !uncertainFor(x.identity,x.scope))return
    clearUncertain(x.identity,x.scope);setRoReview(null)
    refreshRo(n=>n+1)
  }
  const allowRoExport = () => roEnabled && !roLock.current && matchesView(roKey,roData)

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
    if(window.location.pathname+window.location.search!==pageLocation) throw new Error('Màn hình đã thay đổi. Hãy xuất lại từ màn hình hiện tại.')
    try {
      if (section === 'stock') {
        await downloadExportFile('/ser-inv-stock-balance/export-xlsx', {
          dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode,
          ...sbFilters
        }, 'TonKhoKhaDung-StockBalance.xlsx')
        return
      }
      if (section === 'tablet') {
        if(!allowRoExport()) throw new Error('Danh sách RO chưa sẵn sàng. Hãy tải lại trước khi xuất.')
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
        return true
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
      if(section==='tablet')throw e
      flash(false, e.message)
    }
  }

  const handleExportActivePdf = async () => {
    if(window.location.pathname+window.location.search!==pageLocation) throw new Error('Màn hình đã thay đổi. Hãy xuất lại từ màn hình hiện tại.')
    try {
      if (section === 'stock') {
        await downloadExportFile('/ser-inv-stock-balance/export-pdf', {
          dealerCode: sess?.dealerCode === 'HTC' ? '' : sess?.dealerCode,
          ...sbFilters
        }, 'TonKhoKhaDung-StockBalance.pdf')
        return
      }
      if (section === 'tablet') {
        if(!allowRoExport()) throw new Error('Danh sách RO chưa sẵn sàng. Hãy tải lại trước khi xuất.')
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
        return true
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
      if(section==='tablet')throw e
      flash(false, e.message)
    }
  }

  const wtsExport = useMemo(() => {
    if(section==='tablet' && !roEnabled) return null
    const labelMap = {
      stock: 'Tồn Kho Khả Dụng',
      tablet: 'Điều hành Xưởng trên Tablet',
      'tab-reports': `Báo cáo Workshop Tablet (${rptSlug})`
    }
    return {
      screenKey: section==='tablet' ? 'msv-tablet:'+pageLocation : '',
      title: labelMap[section] || 'Workshop Tablet & Tồn kho',
      fileNameBase: section === 'stock' ? 'TonKhoKhaDung-StockBalance' : section === 'tablet' ? 'WorkshopTablet-RO' : `Tablet-${rptSlug}`,
      onExportExcel: handleExportActiveXlsx,
      onExportPdf: handleExportActivePdf
    }
  }, [section, sbFilters, roRows, rptSlug, rptRows, roEnabled, roKey, roData, pageLocation])
  useVinaPageExport(wtsExport, [wtsExport])

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
      <div className={section==='tablet' ? 'card msv-tablet-route' : 'card'}>
        <div className="card-header">
          <div>
            <h2 className="card-title">
              {section==='tablet' ? 'Điều hành xưởng' : 'Điều hành Xưởng & Tồn Kho Khả Dụng'}
            </h2>
            <div className="muted">
              {section==='tablet' ? 'Theo dõi lệnh sửa chữa và xác nhận thao tác trên từng RO.' : 'Điều hành tạm dừng/tiếp tục Lệnh sửa chữa trên Tablet, báo cáo doanh thu chi nhánh/cố vấn dịch vụ và cân đối tồn kho phụ tùng khả dụng.'}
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
            {section==='tablet' ? '1. Tồn kho' : '1. Tồn kho & Khả dụng'}
          </button>
          <button type="button" className={`tab-btn ${section === 'tablet' ? 'active' : ''}`} onClick={() => setSection('tablet')}>
            {section==='tablet' ? '2. Điều hành Xưởng' : '2. Điều hành Xưởng (Tạm dừng / Chuyển bước Lệnh sửa chữa)'}
          </button>
          <button type="button" className={`tab-btn ${section === 'tab-reports' ? 'active' : ''}`} onClick={() => setSection('tab-reports')}>
            {section==='tablet' ? '3. Báo cáo' : '3. Báo cáo & Dữ liệu Xưởng'}
          </button>
        </div>

        {section!=='tablet' && <Flash msg={msg} onClose={() => setMsg(null)} />}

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
              <button type="button" className="btn sm" data-suite-action="read" onClick={() => { setSbPage(1); loadStockBalance(1, sbPageSize, sbFilters) }}>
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
                  {sbLoading && <tr><td colSpan={15} className="service-pending-cell"><ServicePending compact label="Đang tải dữ liệu tồn kho..." /></td></tr>}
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
          <WorkshopTabletWorkspace
            scopeKey={roScope} canonicalScope={canonicalScope} phase={roPhase} error={roRequest.reason}
            rows={roRows} total={roTotal} page={roPage} pageSize={roPageSize}
            filters={roFilters} onFilters={setRoFilters} onApply={applyRoFilters}
            onRetry={()=>refreshRo(n=>n+1)} onPage={setRoPage} onPageSize={setRoPageSize}
            ready={roReady} draftMatches={roDraftMatches} enabled={roEnabled} posting={roPosting}
            allowSelect={()=>matchesView(roKey,roData) && !roPosting}
            stageDraft={roStageDraft} onStage={(id,value)=>setRoStageDraft(d=>({...d,[id]:value}))}
            onCommand={openRoCommand} onInspectUncertain={inspectUncertain}
            commandActive={!!roCommand || !!roReview} message={msg} onDismissMessage={()=>setMsg(null)}
          />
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
              <button type="button" className="btn sm" data-suite-action="read" onClick={() => loadTabReport(rptSlug, rptType)}>Tải báo cáo Tablet</button>
            </div>

            <div className="table-wrap" style={{ marginBottom: 14 }}>
              <table>
                <thead>
                  <tr>
                    {(rptRows.length > 0 ? Object.keys(rptRows[0]) : ['Kết quả']).map(c => <th key={c}>{c}</th>)}
                  </tr>
                </thead>
                <tbody>
                  {rptLoading && <tr><td colSpan={6} className="service-pending-cell"><ServicePending compact label="Đang tổng hợp báo cáo Tablet..." /></td></tr>}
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

      {roCommand && section==='tablet' && roCommand.key===roKey && (
        <Modal size="msw-confirm" title={roCommand.label+' — '+roCommand.identity.roNo}
          onClose={()=>{if(!roLock.current)setRoCommand(null)}}
          footer={<>
            <button type="button" className="btn gray" disabled={roPosting} onClick={()=>setRoCommand(null)}>Hủy</button>
            <button type="button" className="btn warning" disabled={roPosting || !roEnabled || roLock.current} onClick={runRoCommand}>
              {roPosting?'Đang kiểm tra / xử lý…':'Xác nhận '+roCommand.label}
            </button>
          </>}>
          <div className="form-grid">
            <div><label>Số RO / ID</label><b>{roCommand.identity.roNo} / {roCommand.identity.roID}</b></div>
            <div><label>Đại lý</label><b>{roCommand.identity.dealerCode}</b></div>
            <div><label>Trạng thái hiện tại</label><b>{roCommand.status}</b></div>
            <div><label>Tạm dừng hiện tại</label><b>{roCommand.flagPause==='1'?'Có':'Không'}</b></div>
            {roCommand.kind==='stage' && <div><label>Bước mới</label><b>{roCommand.label} ({roCommand.target})</b></div>}
            {roCommand.kind==='pause' && <div><label>Lý do / ghi chú</label><input value={roCommand.note} disabled={roPosting} onChange={e=>setRoCommand(c=>({...c,note:e.target.value}))}/></div>}
            {roCommand.kind==='requisition' && <p>Tạo yêu cầu xuất kho cho đúng lệnh này; chưa đồng nghĩa đã xuất hàng.</p>}
          </div>
        </Modal>
      )}
      {roReview && section==='tablet' && roReview.key===roKey && (
        <Modal size="msw-confirm" title={'Đối chiếu kết quả — '+roReview.identity.roNo} onClose={()=>setRoReview(null)}
          footer={<><button type="button" className="btn gray" onClick={()=>setRoReview(null)}>Đóng</button>
            <button type="button" className="btn" disabled={!roReview.canAcknowledge || !roReview.settled || !roEnabled} onClick={acknowledgeReview}>Đã kiểm tra, bỏ khóa</button></>}>
          <p>{roReview.result}</p>
          <p className="muted">Chỉ đối chiếu dữ liệu, không thực hiện lại thao tác. Nếu lần gửi trước còn đang xử lý hoặc chưa được người phụ trách xác minh, hãy giữ khóa.</p>
          {roReview.canAcknowledge && <label style={{display:'flex',alignItems:'center',gap:8}}>
            <input type="checkbox" checked={roReview.settled} onChange={e=>setRoReview(r=>({...r,settled:e.target.checked}))}/>
            Tôi đã xác minh lần gửi trước không còn đang xử lý.
          </label>}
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
