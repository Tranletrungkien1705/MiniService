import { ServicePending } from './components/serviceMotion.jsx'
import { useSuiteChrome } from './components/suiteMotion.jsx'
/**
 * App.jsx — Khung ứng dụng VinaCore Service Pro — SkyCS Horizontal Priority+ Topbar (VinaSkyTopbar) + Full-Width 100% & MiniSSO.
 */
import React, { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import {
  BarChart3,
  Calendar,
  Car,
  ClipboardList,
  CreditCard,
  FileSpreadsheet,
  FolderKanban,
  Layers,
  LayoutDashboard,
  LogOut,
  Printer,
  Search,
  Settings,
  ShieldCheck,
  UserCircle2,
  Users,
  Warehouse,
  Wrench
} from 'lucide-react'
import { CommandPalette } from './components/EnterprisePrimitives'
import { setSession as persistApiSession } from './api'
import { setSsoOrigin, ssoUrl } from './vinacore-ui/config/ssoOrigin'
import { Flash, Modal } from './components/UiKit'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import DashboardPage from './pages/DashboardPage'
import RepairOrdersPage from './pages/RepairOrdersPage'
import RepairOrderDetailPage from './pages/RepairOrderDetailPage'
import InventoryStockPage from './pages/InventoryStockPage'
import AppointmentsPage from './pages/AppointmentsPage'
import CustomersCarsPage from './pages/CustomersCarsPage'
import WarrantyPage from './pages/WarrantyPage'
import WarrantyDetailPage from './pages/WarrantyDetailPage'
import GenericModulePage from './pages/GenericModulePage'
import { statusBoardView, statusBoardCurrent } from './pages/ServiceStatusBoard'
import ReportsHubPage from './pages/ReportsHubPage'
import WorkshopBiPage from './pages/WorkshopBiPage'
import WorkshopTabletStockPage from './pages/WorkshopTabletStockPage'
import RecallCampaignPage from './pages/RecallCampaignPage'
import BayGanttWarrantyPage from './pages/BayGanttWarrantyPage'
import './vinacore-ui/styles/vinacore-responsive.css'
import {
  VinaNotifBell,
  VinaRowDetailHost,
  VinaLanguageSwitcher,
  VinaCopilotDrawer,
  VinaConsentCheckbox,
  VinaPageExportProvider,
  submitVinaConsent,
  useVinaPageExportContext,
  validateVinaConsentState
} from './vinacore-ui'
import { VinaSkyTopbar } from './vinacore-ui/components/VinaSkyTopbar.jsx'

const IC = { size: 18, strokeWidth: 1.85, 'aria-hidden': true }

const NAV_ICON_MAP = {
  dashboard: LayoutDashboard,
  calendar: Calendar,
  users: Users,
  order: ClipboardList,
  wrench: Wrench,
  warehouse: Warehouse,
  layers: Layers,
  shield: ShieldCheck,
  finance: CreditCard,
  chart: BarChart3,
  car: Car,
  settings: Settings,
  printer: Printer,
  search: Search,
  folder: FolderKanban,
  file: FileSpreadsheet
}

function NavIcon({ name, size = 18 }) {
  const Comp = NAV_ICON_MAP[name] || Settings
  return <Comp size={size} strokeWidth={1.85} aria-hidden="true" style={{ flexShrink: 0 }} />
}

const OVERVIEW_TIERS = [
  {
    id: 'intake',
    tier: 'Tiếp nhận & Báo giá',
    items: [
      { to: '/', label: 'Tổng quan xưởng', end: true },
      { to: '/appointments', label: 'Đặt hẹn dịch vụ' },
      { to: '/customers-cars', label: 'Hồ sơ khách hàng & xe' },
      { to: '/repair-orders', label: 'Lệnh sửa chữa & Báo giá' },
    ],
  },
  {
    id: 'workshop',
    tier: 'Khoang & Phụ tùng',
    items: [
      { to: '/bay-warranty', label: 'Điều độ Khoang & Bảo hành Hãng' },
      { to: '/workshop-tablet-stock?section=tablet', label: 'Phân công khoang sửa chữa' },
      { to: '/catalog/ser-assignment-work', label: 'Giao việc cho kỹ thuật viên' },
      { to: '/inventory-stock', label: 'Nhập / xuất / tồn kho phụ tùng' },
      { to: '/workshop-tablet-stock?section=stock', label: 'Tồn kho khả dụng' },
      { to: '/catalog/ser-mst-part', label: 'Danh mục phụ tùng' },
    ],
  },
  {
    id: 'qc',
    tier: 'Bảo hành & Thu ngân',
    items: [
      { to: '/warranty', label: 'Kiểm tra chất lượng & Bảo hành' },
      { to: '/recalls', label: 'Chiến dịch Triệu hồi (Recall)' },
      { to: '/catalog/ser-payment', label: 'Quyết toán & Thu ngân' },
      { to: '/catalog/ser-cus-debit-payment', label: 'Công nợ & Thanh toán khách hàng' },
    ],
  },
  {
    id: 'care',
    tier: 'Giao xe & Thống kê',
    items: [
      { to: '/catalog/ser-customer-care-72h', label: 'Chăm sóc khách hàng sau 72 giờ' },
      { to: '/workshop-bi', label: 'Thống kê công suất xưởng' },
      { to: '/reports', label: `Trung tâm báo cáo (${REPORTS_CATALOG.length})` },
    ],
  },
]

function matchLinkActive(loc, to) {
  const [p, q] = to.split('?')
  if (q) return loc.pathname === p && loc.search === `?${q}`
  if (p === '/') return loc.pathname === '/'
  if (p === '/repair-orders' && loc.pathname.startsWith('/repair-orders/')) return true
  if (p === '/warranty' && loc.pathname.startsWith('/warranty/')) return true
  return loc.pathname === p && (!loc.search || !OVERVIEW_TIERS.some(t => t.items.some(i => i.to === `${loc.pathname}${loc.search}`)))
}

// Distinguish the native create and detail owners; do not remount a draft for an unrelated query.
function serviceDetailOwner(pathname) {
  const match = /^\/(repair-orders|warranty)\/([^/]+)\/?$/i.exec(pathname)
  if (!match) return null
  const family = match[1].toLowerCase()
  const value = match[2]
  const isNew = value.toLowerCase() === 'new'
  const valid = isNew || (/^[1-9]\d*$/.test(value) && Number.isSafeInteger(Number(value)) && Number(value) <= 2147483647)
  return { family, valid, identity: family + ':' + (isNew ? 'new' : value) }
}

function ServiceDetailRoute({ Page, family }) {
  const loc = useLocation()
  const owner = serviceDetailOwner(loc.pathname)
  if (!owner?.valid || owner.family !== family) return (
    <div className="card center" style={{ padding: 32 }} role="alert">
      <h2 className="card-title">Đường dẫn hồ sơ không hợp lệ</h2>
      <NavLink className="btn gray" to={'/' + family}>Về danh sách</NavLink>
    </div>
  )
  return <Page key={owner.identity} exportScreenKey={'msv-detail:' + owner.identity + ':' + loc.key} />
}

const SERVICE_MOBILE_COPILOT_CSS = '@media (max-width:640px) { .vc-copilot-fab { display:none; } }';

function Shell({ session, onStartSsoLogin, onLogout, flashMsg, onClearFlash, flash }) {
  const serviceChrome = useSuiteChrome()
  const mobileCopilotRef = useRef(null)
  const copilotLauncherControl = useRef(null)
  const [mobileCopilotBlocked, setMobileCopilotBlocked] = useState(false)
  useLayoutEffect(() => {
    const shell = serviceChrome.current
    if (!shell) return undefined
    // Observe actual native denial presentation, not a second permission policy.
    const sync = () => setMobileCopilotBlocked(Boolean(shell.querySelector(':scope > .vrbac-403-overlay')))
    sync()
    const denialObserver = typeof MutationObserver === 'function' ? new MutationObserver(sync) : null
    denialObserver?.observe(shell, { childList: true })
    return () => denialObserver?.disconnect()
  }, [serviceChrome])
  const loc = useLocation()
  const navigate = useNavigate()
  const { exportConfig } = useVinaPageExportContext()

  const [cmdOpen, setCmdOpen] = useState(false)
  const [exportBusy, setExportBusy] = useState('')
  const [sessionModalOpen, setSessionModalOpen] = useState(false)
  const [consentOpen, setConsentOpen] = useState(false)
  const [consentVal, setConsentVal] = useState({
    consentProfileAndLogin: false,
    consentPreferencesAndAiHistory: true
  })
  const [consentMsg, setConsentMsg] = useState(null)
  const [consentBusy, setConsentBusy] = useState(false)

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
        setSessionModalOpen(false)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  const sortedCatalogItems = useMemo(() => {
    const isMaster = (m) => m.id.startsWith('mst-') || m.id.startsWith('ser-mst-')
    return [...CATALOG_REGISTRY]
      .sort((a, b) => {
        const ma = isMaster(a) ? 0 : 1
        const mb = isMaster(b) ? 0 : 1
        if (ma !== mb) return ma - mb
        return a.title.localeCompare(b.title, 'vi')
      })
      .map(m => ({
        id: `cat-${m.id}`,
        to: `/catalog/${m.id}`,
        label: m.title,
        badge: m.code,
      }))
  }, [])

  const paletteItems = useMemo(() => {
    const core = [
      { label: 'Tổng quan Xưởng & Khoang sửa chữa', group: 'Tổng quan', path: '/' },
      { label: 'Lệnh sửa chữa', group: 'Xưởng & Lệnh sửa chữa', path: '/repair-orders' },
      { label: 'Đặt hẹn dịch vụ', group: 'Xưởng & Lệnh sửa chữa', path: '/appointments' },
      { label: 'Khách hàng & Xe', group: 'Xưởng & Lệnh sửa chữa', path: '/customers-cars' },
      { label: 'Nhập/Xuất kho phụ tùng', group: 'Kho phụ tùng & Bảo hành', path: '/inventory-stock' },
      { label: 'Điều độ Khoang & Bảo hành Hãng', group: 'Kho phụ tùng & Bảo hành', path: '/bay-warranty' },
      { label: 'Phân công khoang & Tồn kho khả dụng', group: 'Kho phụ tùng & Bảo hành', path: '/workshop-tablet-stock' },
      { label: 'Danh mục phụ tùng', group: 'Kho phụ tùng & Bảo hành', path: '/catalog/ser-mst-part' },
      { label: 'Báo cáo bảo hành', group: 'Kho phụ tùng & Bảo hành', path: '/warranty' },
      { label: 'Chiến dịch Triệu hồi (Recall) & Khóa RO', group: 'Kho phụ tùng & Bảo hành', path: '/recalls' },
      { label: 'Thống kê công suất xưởng & hiệu suất kỹ thuật viên', group: 'Báo cáo', path: '/workshop-bi' },
      { label: `Trung tâm Báo cáo (${REPORTS_CATALOG.length})`, group: 'Báo cáo', path: '/reports' },
    ]
    const mods = CATALOG_REGISTRY.map(m => ({ label: m.title, group: m.group, path: `/catalog/${m.id}` }))
    const rpts = REPORTS_CATALOG.map(r => ({ label: `${r.title} (${r.code})`, group: 'Báo cáo dịch vụ', path: `/reports?rpt=${r.id}` }))
    return [...core, ...mods, ...rpts]
  }, [])

  const breadcrumb = useMemo(() => {
    const p = loc.pathname
    if (p === '/') return { group: 'Tổng quan', title: 'Tổng quan xưởng & khoang sửa chữa' }
    if (p === '/repair-orders') return { group: 'Xưởng & Lệnh sửa chữa', title: 'Lệnh sửa chữa & Báo giá xưởng' }
    if (p === '/repair-orders/new') return { group: 'Xưởng & Lệnh sửa chữa', title: 'Tạo Lệnh sửa chữa mới' }
    if (p.startsWith('/repair-orders/')) return { group: 'Xưởng & Lệnh sửa chữa', title: `Chi tiết Lệnh SC #${p.replace('/repair-orders/', '')}` }
    if (p === '/appointments') return { group: 'Xưởng & Lệnh sửa chữa', title: 'Đặt hẹn dịch vụ' }
    if (p === '/customers-cars') return { group: 'Xưởng & Lệnh sửa chữa', title: 'Khách hàng & Xe' }
    if (p === '/inventory-stock') return { group: 'Kho phụ tùng & Bảo hành', title: 'Nhập/Xuất kho phụ tùng' }
    if (p === '/workshop-tablet-stock') return { group: 'Kho phụ tùng & Bảo hành', title: 'Phân công khoang & Tồn kho khả dụng' }
    if (p === '/warranty') return { group: 'Kho phụ tùng & Bảo hành', title: 'Báo cáo bảo hành' }
    if (p === '/warranty/new') return { group: 'Kho phụ tùng & Bảo hành', title: 'Lập Báo cáo bảo hành mới' }
    if (p.startsWith('/warranty/')) return { group: 'Kho phụ tùng & Bảo hành', title: `Chi tiết BCBH #${p.replace('/warranty/', '')}` }
    if (p === '/bay-warranty') return { group: 'Khoang & Phụ tùng', title: 'Điều độ Khoang & Bảo hành Hãng' }
    if (p === '/recalls') return { group: 'Bảo hành & Thu ngân', title: 'Chiến dịch Triệu hồi (Recall) & Khóa RO' }
    if (p === '/workshop-bi') return { group: 'Báo cáo', title: 'Thống kê công suất xưởng & hiệu suất kỹ thuật viên' }
    if (p === '/reports') {
      const sp = new URLSearchParams(loc.search)
      const rptId = sp.get('rpt')
      const rpt = rptId ? REPORTS_CATALOG.find(x => x.id === rptId) : null
      return {
        group: `Báo cáo (${REPORTS_CATALOG.length})`,
        title: rpt ? `${rpt.title} (${rpt.code})` : `Trung tâm ${REPORTS_CATALOG.length} báo cáo dịch vụ`
      }
    }
    if (p.startsWith('/catalog/')) {
      const id = p.replace('/catalog/', '')
      const m = CATALOG_REGISTRY.find(x => x.id === id)
      if (m) return { group: m.group, title: m.title }
    }
    return { group: 'Phân hệ', title: p }
  }, [loc.pathname, loc.search])

  const currentRptId = new URLSearchParams(loc.search).get('rpt')

  const topbarGroups = useMemo(() => {
    const coreGroups = OVERVIEW_TIERS.map(group => ({
      id: group.id,
      label: group.tier,
      items: group.items.map(it => ({
        id: it.to,
        label: it.label,
        to: it.to,
        end: it.end,
        active: matchLinkActive(loc, it.to),
      })),
    }))
    const catalogGroup = {
      id: 'catalog',
      label: 'Danh mục & Phân hệ',
      items: sortedCatalogItems.map(it => ({
        ...it,
        active: loc.pathname === it.to,
      })),
    }
    const reportsGroup = {
      id: 'reports',
      label: 'Báo cáo',
      items: [
        {
          id: '/reports',
          label: `Tất cả ${REPORTS_CATALOG.length} báo cáo`,
          to: '/reports',
          active: loc.pathname === '/reports' && !currentRptId,
        },
        ...REPORTS_CATALOG.map(r => ({
          id: `rpt-${r.id}`,
          label: r.title,
          to: `/reports?rpt=${r.id}`,
          badge: r.code,
          active: loc.pathname === '/reports' && currentRptId === r.id,
        })),
      ],
    }
    return [...coreGroups, catalogGroup, reportsGroup]
  }, [loc, sortedCatalogItems, currentRptId])

  // Chỉ hiển thị xuất tệp khi màn hình hiện tại thật sự đăng ký export (không fallback toàn cục)
  const detailOwner = serviceDetailOwner(loc.pathname)
  const previousDetailExport = exportConfig?.screenKey?.startsWith('msv-detail:')
  const detailOwnerReady = detailOwner || previousDetailExport
    ? Boolean(detailOwner?.valid && exportConfig?.screenKey === 'msv-detail:' + detailOwner.identity + ':' + loc.key)
    : true
  const statusBoard = statusBoardView(loc.pathname, loc.search, loc.hash)
  useEffect(() => { if (statusBoard) setConsentOpen(false) }, [statusBoard])
  const hasExport = !statusBoard && detailOwnerReady && loc.pathname !== '/' && !!(exportConfig?.onExportExcel || exportConfig?.onExportPdf)
  const activeExportTitle = (detailOwnerReady && exportConfig?.title) || breadcrumb.title
  const tabletWorkspace = loc.pathname === '/workshop-tablet-stock' && new URLSearchParams(loc.search).get('section') === 'tablet'
  const tabletOwnerReady = !tabletWorkspace || exportConfig?.screenKey === 'msv-tablet:' + loc.pathname + loc.search

  const handleExport = async (kind) => {
    const fn = kind === 'xlsx' ? exportConfig?.onExportExcel : exportConfig?.onExportPdf
    if (statusBoard || statusBoardCurrent() || exportBusy || !fn || !tabletOwnerReady || !detailOwnerReady) return
    setExportBusy(kind)
    try {
      const complete = await fn()
      if (statusBoardCurrent()) return
      if (detailOwner && complete === false) return
      if (tabletWorkspace && complete !== true) throw new Error('Danh sách RO đã thay đổi; chưa xuất dữ liệu.')
      flash(true, `Đã xuất ${kind === 'xlsx' ? 'Excel (.xlsx)' : 'PDF (.pdf)'} cho màn hình: ${exportConfig?.title || breadcrumb.title}.`)
    } catch (e) {
      flash(false, e?.message || 'Xuất tệp thất bại.')
    } finally {
      setExportBusy('')
    }
  }

  const ssoPortalUrl = session?.ssoPortalUrl || '#'

  return (
    <div className={'vsky-shell msv-shell'+(tabletWorkspace?' msv-tablet-shell':'')} data-service-motion-root="" data-suite-motion-root={tabletWorkspace?undefined:''} ref={serviceChrome}>
      {!statusBoard && <VinaRowDetailHost />}
      <VinaSkyTopbar
        brandName="VinaCore"
        brandSub="Service Pro"
        brandMark="SV"
        brandIcon={<Wrench size={16} strokeWidth={2} aria-hidden="true" />}
        onBrandClick={() => navigate('/')}
        groups={topbarGroups}
        onNavigate={(item) => { if (item?.to) navigate(item.to) }}
        showAppSwitcher={true}
        showMediaHub={!statusBoard}
        rightSlot={
          <>
            {!statusBoard && <button type="button" ref={mobileCopilotRef} className="msv-top-btn msv-mobile-copilot"
              data-suite-action="copilot" aria-label="Mở WorkshopCopilot (Alt+C)" aria-haspopup="dialog"
              title="Trợ lý AI Hành động (Alt+C)" disabled={mobileCopilotBlocked}
              onClick={event => {
                // Same native closed-shadow drawer; never open through the native denial overlay.
                if (!serviceChrome.current || serviceChrome.current.querySelector(':scope > .vrbac-403-overlay')) return
                copilotLauncherControl.current?.openFrom(event.currentTarget)
              }}>
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 3l1.9 5.1L19 10l-5.1 1.9L12 17l-1.9-5.1L5 10l5.1-1.9L12 3zM19 16l.8 2.2L22 19l-2.2.8L19 22l-.8-2.2L16 19l2.2-.8L19 16z" /></svg>
            </button>}
            <button
              type="button"
              className="msv-top-btn msv-search-trigger" data-suite-action="search"
              onClick={() => setCmdOpen(true)}
              title="Tìm nhanh phân hệ & báo cáo (Ctrl+K)"
              aria-label="Tìm nhanh phân hệ & báo cáo"
            >
              <Search size={16} strokeWidth={1.85} aria-hidden="true" />
              <span className="msv-kbd">Ctrl+K</span>
            </button>

            <VinaNotifBell />
            <VinaLanguageSwitcher />

            {session?.authenticated ? (
              <div className="msv-sso-pill">
                <button
                  type="button"
                  className="msv-sso-user-btn" data-suite-action="account"
                  onClick={() => setSessionModalOpen(true)}
                  title={session.email || session.name || 'Tài khoản'}
                >
                  <UserCircle2 size={16} strokeWidth={1.85} aria-hidden="true" />
                  {session.tenant && <span className="msv-sso-tenant">{session.tenant}</span>}
                  <span className="msv-sso-name">{session.name || session.email || 'Tài khoản'}</span>
                </button>
                <button type="button" className="msv-sso-logout" onClick={onLogout} aria-label="Đăng xuất">
                  <LogOut size={15} strokeWidth={1.85} aria-hidden="true" />
                  <span className="msv-logout-label">Đăng xuất</span>
                </button>
              </div>
            ) : (
              <button type="button" className="msv-top-btn sso" onClick={onStartSsoLogin}>MiniSSO</button>
            )}
          </>
        }
      />

      <main className="vsky-main">
        <div className="msv-subbar">
          <div className="breadcrumb">
            <span>{breadcrumb.group}</span>
            <span>/</span>
            <strong>{tabletWorkspace ? 'Điều hành xưởng' : activeExportTitle}</strong>
          </div>
          <div className="row">
            {(tabletWorkspace || (hasExport && exportConfig?.onExportExcel)) && (
              <button
                type="button"
                className="btn ghost xs no-print"
                disabled={!!exportBusy || !tabletOwnerReady || !detailOwnerReady || !exportConfig?.onExportExcel}
                onClick={() => handleExport('xlsx')}
                title={`Xuất Excel (.xlsx) · ${tabletWorkspace ? 'Điều hành xưởng' : activeExportTitle}`}
              >
                <NavIcon name="file" size={14} /> {exportBusy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
              </button>
            )}
            {(tabletWorkspace || (hasExport && exportConfig?.onExportPdf)) && (
              <button
                type="button"
                className="btn ghost xs no-print"
                disabled={!!exportBusy || !tabletOwnerReady || !detailOwnerReady || !exportConfig?.onExportPdf}
                onClick={() => handleExport('pdf')}
                title={`In / Tải PDF · ${tabletWorkspace ? 'Điều hành xưởng' : activeExportTitle}`}
              >
                <NavIcon name="printer" size={14} /> {exportBusy === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
              </button>
            )}
            <NavLink to="/appointments" className="btn ghost xs">
              <NavIcon name="calendar" size={14} /> Đặt hẹn
            </NavLink>
            <NavLink to="/repair-orders" className="btn ghost xs">
              <NavIcon name="order" size={14} /> Lệnh SC
            </NavLink>
            <NavLink to="/inventory-stock" className="btn ghost xs">
              <NavIcon name="warehouse" size={14} /> Kho PT
            </NavLink>
            {!statusBoard && <button type="button" className="btn ghost xs" onClick={() => { setConsentMsg(null); setConsentOpen(true) }}>
              Quyền riêng tư (NĐ 13)
            </button>}
          </div>
        </div>

        <div className="content-body">
          <Flash msg={flashMsg} onClose={onClearFlash} />
          <Outlet />
        </div>
      </main>

      {sessionModalOpen && (
        <Modal
          title="Tài khoản MiniSSO"
          size="sm"
          top
          onClose={() => setSessionModalOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setSessionModalOpen(false)}>Đóng</button>
              <a className="btn ghost sm" href={ssoPortalUrl} target="_blank" rel="noreferrer">Mở MiniSSO Portal</a>
              <button type="button" className="btn danger sm" onClick={onLogout}>Đăng xuất</button>
            </>
          }
        >
          <div className="dl" style={{ gridTemplateColumns: 'minmax(0,1fr)' }}>
            <div className="dl-item"><span className="k">Họ tên</span><span className="v">{session?.name || '—'}</span></div>
            <div className="dl-item"><span className="k">Email</span><span className="v mono">{session?.email || '—'}</span></div>
            {session?.tenant && <div className="dl-item"><span className="k">Đại lý / Đơn vị</span><span className="v mono">{session.tenant}</span></div>}
            <div className="dl-item"><span className="k">Vai trò</span><span className="v mono">{(session?.roles || []).join(', ') || 'Cố vấn dịch vụ'}</span></div>
          </div>
          <div className="row" style={{ marginTop: 10 }}>
            {!statusBoard && <button type="button" className="btn ghost sm" onClick={() => { setSessionModalOpen(false); setConsentMsg(null); setConsentOpen(true) }}>
              Cài đặt Quyền riêng tư (NĐ 13)
            </button>}
          </div>
        </Modal>
      )}

      {!statusBoard && consentOpen && (
        <Modal
          title="Cài đặt Quyền riêng tư & Đồng thuận NĐ 13/2023"
          top
          onClose={() => setConsentOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setConsentOpen(false)}>Đóng</button>
              <button
                type="button"
                className="btn sm"
                disabled={consentBusy || !consentVal.consentProfileAndLogin}
                onClick={async () => {
                  const check = validateVinaConsentState(consentVal.consentProfileAndLogin)
                  if (!check.valid) { setConsentMsg({ ok: false, text: check.message }); return }
                  setConsentBusy(true)
                  setConsentMsg(null)
                  try {
                    await submitVinaConsent('', {
                      userId: session?.email || 'workshop_user',
                      email: session?.email || 'service@miniservice.vn',
                      fullName: session?.name || 'Nhân sự Xưởng 3S',
                      role: (session?.roles && session.roles[0]) || 'ServiceAdvisor',
                      systemCode: 'MiniService',
                      consentProfileAndLogin: consentVal.consentProfileAndLogin,
                      consentPreferencesAndAiHistory: consentVal.consentPreferencesAndAiHistory
                    })
                    setConsentMsg({ ok: true, text: 'Đã cập nhật tùy chọn đồng thuận NĐ 13/2023 vào hệ thống.' })
                  } catch (ex) {
                    setConsentMsg({ ok: false, text: ex?.message || 'Lỗi lưu đồng thuận.' })
                  } finally {
                    setConsentBusy(false)
                  }
                }}
              >
                {consentBusy ? 'Đang lưu...' : 'Lưu tùy chọn'}
              </button>
            </>
          }
        >
          <div style={{ display: 'grid', gap: 12 }}>
            <p className="muted" style={{ margin: 0 }}>
              Đồng thuận lưu trữ lịch sử tư vấn WorkshopCopilot và tùy biến giao diện. (Đồng thuận tài khoản chính thực hiện khi đăng ký tại MiniSSO).
            </p>
            <Flash msg={consentMsg} onClose={() => setConsentMsg(null)} />
            <VinaConsentCheckbox
              consentProfileAndLogin={consentVal.consentProfileAndLogin}
              consentPreferencesAndAiHistory={consentVal.consentPreferencesAndAiHistory}
              onChange={setConsentVal}
            />
          </div>
        </Modal>
      )}

      {!statusBoard && <VinaCopilotDrawer
        botName="WorkshopCopilot"
        launcherCss={SERVICE_MOBILE_COPILOT_CSS}
        launcherControlRef={copilotLauncherControl}
        mobileLauncherRef={mobileCopilotRef}
        providerLabel="Gemini 3.5 Flash"
        roleLabel={(session?.roles && session.roles[0]) || 'Cố vấn dịch vụ'}
        ssoLoginUrl="/api/auth/sso/login"
        welcomeMessage="Xin chào! Tôi là WorkshopCopilot (Gemini 3.5 Flash AI) — hỗ trợ tra cứu RO theo biển số/VIN, kiểm tra tồn kho phụ tùng, lập nháp RO mới hoặc tạm dừng/tiếp tục RO."
        suggestedPrompts={[
          'Tra cứu lệnh sửa chữa biển số 30A-123.45',
          'Kiểm tra tồn kho phụ tùng lọc dầu',
          'Lập nháp lệnh sửa chữa mới cho xe 51G-678.90 bảo dưỡng 40.000km',
          'Tạm dừng lệnh sửa chữa ROSEED-001'
        ]}
      />}

      {cmdOpen && <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={paletteItems}
        onNavigate={(path) => navigate(path)}
      />}
    </div>
  )
}

export default function App() {
  const [session, setSession] = useState({
    authenticated: false,
    name: null,
    email: null,
    tenant: null,
    roles: [],
    ssoLoginUrl: '/api/auth/sso/login',
    ssoRegisterUrl: ssoUrl('/register'),
    ssoPortalUrl: ssoUrl('/portal'),
    checked: false
  })
  const [ssoError] = useState(() => new URLSearchParams(window.location.search).get('sso_error') || '')
  const loggingOut = useRef(false)
  const [flashMsg, setFlashMsg] = useState(null)

  const flash = useCallback((ok, text) => {
    const m = { ok, text }
    setFlashMsg(m)
    if (ok) {
      setTimeout(() => {
        setFlashMsg(cur => (cur === m ? null : cur))
      }, 4500)
    }
  }, [])

  const fetchSession = useCallback(async () => {
    try {
      const r = await fetch('/api/auth/session', { credentials: 'same-origin' })
      if (r.ok) {
        const data = await r.json()
        if (data?.ssoAuthority) setSsoOrigin(data.ssoAuthority)
        if (data?.authenticated) {
          // Tenant "VinaCore" là tổ chức mẹ, không phải mã đại lý: Admin xem phạm vi Hãng.
          const isHqAdmin = data.tenant === 'VinaCore' && (data.roles || []).includes('Admin')
          persistApiSession({ ...data, dealerCode: data.dealerCode || (isHqAdmin ? null : data.tenant) || null })
        } else {
          persistApiSession(null)
        }
        setSession(prev => ({ ...prev, ...data }))
      }
    } catch (err) {
      console.warn('[MiniService] Failed to fetch auth session:', err)
    }
    setSession(prev => ({ ...prev, checked: true }))
  }, [])

  useEffect(() => {
    const params = new URLSearchParams(window.location.search)
    if (params.has('sso_error')) {
      params.delete('sso_error')
      const clean = `${window.location.pathname}${params.toString() ? `?${params}` : ''}${window.location.hash}`
      window.history.replaceState({}, '', clean)
    }
    fetchSession()
  }, [fetchSession])

  const startSsoLogin = useCallback(() => {
    const returnTo = `${window.location.pathname}${window.location.search}${window.location.hash}`
    const base = session?.ssoLoginUrl || '/api/auth/sso/login'
    window.location.assign(`${base}?returnTo=${encodeURIComponent(returnTo)}`)
  }, [session?.ssoLoginUrl])

  const handleLogout = useCallback(async () => {
    let ssoLogoutUrl = null
    loggingOut.current = true
    try {
      const res = await fetch('/api/auth/logout', { method: 'POST', credentials: 'same-origin' })
      const data = await res.json().catch(() => ({}))
      ssoLogoutUrl = data?.ssoLogoutUrl || null
    } catch (err) {
      console.warn('[MiniService] Logout request failed:', err)
    }
    persistApiSession(null)
    setSession(prev => ({ ...prev, authenticated: false, name: null, email: null, tenant: null, roles: [] }))
    if (ssoLogoutUrl) window.location.assign(ssoLogoutUrl)
    else loggingOut.current = false
  }, [])

  const ssoRetrying = Boolean(
    ssoError &&
      (() => {
        try {
          return sessionStorage.getItem('vc_sso_retried') !== '1'
        } catch {
          return false
        }
      })()
  )

  // Mọi route SPA đều yêu cầu MiniSSO (không có route công khai)
  useEffect(() => {
    if (session.authenticated) {
      try {
        sessionStorage.removeItem('vc_sso_retried')
      } catch (err) {
        console.warn('[MiniService] sessionStorage unavailable:', err)
      }
      return
    }
    if (!session.checked || loggingOut.current) return
    if (!ssoError) {
      startSsoLogin()
      return
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try {
            sessionStorage.setItem('vc_sso_retried', '1')
          } catch (err) {
            console.warn('[MiniService] sessionStorage unavailable:', err)
          }
          startSsoLogin()
        }, 1200)
        return () => clearTimeout(t)
      }
    } catch (err) {
      console.warn('[MiniService] sessionStorage unavailable:', err)
    }
  }, [session.checked, session.authenticated, ssoError, startSsoLogin])

  if (!session.checked || (!session.authenticated && (!ssoError || ssoRetrying))) {
    return <ServicePending full scene="session" label="Đang đồng bộ phiên đăng nhập tập trung MiniSSO..." />
  }

  if (!session.authenticated) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', padding: 20 }}>
        <div style={{ background: '#fff', borderRadius: 16, padding: 28, width: '100%', maxWidth: 440, textAlign: 'center', display: 'grid', gap: 14 }}>
          <h2 style={{ margin: 0, fontSize: 20, fontWeight: 800 }}>VinaCore Service Pro</h2>
          <p className="muted" style={{ margin: 0 }}>
            Đăng nhập tập trung MiniSSO chưa hoàn tất ({ssoError}). Vui lòng thử lại.
          </p>
          <button type="button" className="btn" onClick={startSsoLogin}>Đăng nhập qua MiniSSO</button>
        </div>
      </div>
    )
  }

  return (
    <VinaPageExportProvider>
      <Routes>
        <Route
          element={
            <Shell
              session={session}
              onStartSsoLogin={startSsoLogin}
              onLogout={handleLogout}
              flashMsg={flashMsg}
              onClearFlash={() => setFlashMsg(null)}
              flash={flash}
            />
          }
        >
          <Route path="/" element={<DashboardPage />} />
          <Route path="/repair-orders" element={<RepairOrdersPage />} />
          <Route path="/repair-orders/new" element={<ServiceDetailRoute Page={RepairOrderDetailPage} family="repair-orders" />} />
          <Route path="/repair-orders/:roId" element={<ServiceDetailRoute Page={RepairOrderDetailPage} family="repair-orders" />} />
          <Route path="/inventory-stock" element={<InventoryStockPage />} />
          <Route path="/workshop-tablet-stock" element={<WorkshopTabletStockPage />} />
          <Route path="/appointments" element={<AppointmentsPage />} />
          <Route path="/customers-cars" element={<CustomersCarsPage />} />
          <Route path="/warranty" element={<WarrantyPage />} />
          <Route path="/warranty/new" element={<ServiceDetailRoute Page={WarrantyDetailPage} family="warranty" />} />
          <Route path="/warranty/:rowId" element={<ServiceDetailRoute Page={WarrantyDetailPage} family="warranty" />} />
          <Route path="/recalls" element={<RecallCampaignPage />} />
          <Route path="/bay-warranty" element={<BayGanttWarrantyPage />} />
          <Route path="/workshop-bi" element={<WorkshopBiPage />} />
          <Route path="/reports" element={<ReportsHubPage />} />
          <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
          <Route path="*" element={<DashboardPage />} />
        </Route>
      </Routes>
    </VinaPageExportProvider>
  )
}
