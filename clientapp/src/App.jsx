/**
 * App.jsx — Khung ứng dụng Hyundai Service Workshop Pro — VinaCore UI/UX Pro Max 1-Sidebar + Topbar Hub & MiniSSO.
 */
import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import {
  BarChart3,
  Calendar,
  Car,
  ChevronDown,
  ChevronRight,
  ClipboardList,
  CreditCard,
  FileSpreadsheet,
  FolderKanban,
  Layers,
  LayoutDashboard,
  LogOut,
  Menu,
  PanelLeftClose,
  PanelLeftOpen,
  Printer,
  Search,
  Settings,
  ShieldCheck,
  UserCircle2,
  Users,
  Warehouse,
  Wrench,
  X
} from 'lucide-react'
import { CommandPalette } from './components/EnterprisePrimitives'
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
import ReportsHubPage from './pages/ReportsHubPage'
import WorkshopBiPage from './pages/WorkshopBiPage'
import WorkshopTabletStockPage from './pages/WorkshopTabletStockPage'
import './vinacore-ui/styles/vinacore-responsive.css'
import {
  VinaAppSwitcherButton,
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
    tier: 'Tiếp nhận & Báo giá',
    icon: 'order',
    items: [
      { to: '/', label: 'Tổng quan xưởng', icon: 'dashboard', end: true },
      { to: '/appointments', label: 'Đặt hẹn dịch vụ', icon: 'calendar' },
      { to: '/customers-cars', label: 'Hồ sơ khách hàng & xe', icon: 'users' },
      { to: '/repair-orders', label: 'Lệnh sửa chữa & Báo giá', icon: 'order' },
    ],
  },
  {
    tier: 'Điều phối & Kho phụ tùng',
    icon: 'wrench',
    items: [
      { to: '/workshop-tablet-stock?section=tablet', label: 'Phân công khoang sửa chữa', icon: 'wrench' },
      { to: '/catalog/ser-assignment-work', label: 'Giao việc cho kỹ thuật viên', icon: 'users' },
      { to: '/inventory-stock', label: 'Nhập / xuất / tồn kho phụ tùng', icon: 'warehouse' },
      { to: '/workshop-tablet-stock?section=stock', label: 'Tồn kho khả dụng', icon: 'warehouse' },
      { to: '/catalog/ser-mst-part', label: 'Danh mục phụ tùng', icon: 'layers' },
    ],
  },
  {
    tier: 'Kiểm tra chất lượng & Thanh toán',
    icon: 'shield',
    items: [
      { to: '/warranty', label: 'Kiểm tra chất lượng & Bảo hành', icon: 'shield' },
      { to: '/catalog/ser-payment', label: 'Quyết toán & Thu ngân', icon: 'finance' },
      { to: '/catalog/ser-cus-debit-payment', label: 'Công nợ & Thanh toán khách hàng', icon: 'finance' },
    ],
  },
  {
    tier: 'Giao xe, Chăm sóc & Thống kê',
    icon: 'chart',
    items: [
      { to: '/catalog/ser-customer-care-72h', label: 'Chăm sóc khách hàng sau 72 giờ', icon: 'users' },
      { to: '/workshop-bi', label: 'Thống kê công suất xưởng', icon: 'chart' },
      { to: '/reports', label: `Trung tâm báo cáo (${REPORTS_CATALOG.length})`, icon: 'chart' },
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

function iconForGroup(groupTitle = '') {
  const g = groupTitle.toLowerCase()
  if (g.includes('lệnh sửa chữa') || g.includes('xưởng')) return 'wrench'
  if (g.includes('phụ tùng') || g.includes('kho')) return 'warehouse'
  if (g.includes('bảo hành') || g.includes('pdi')) return 'shield'
  if (g.includes('đặt hẹn') || g.includes('khách hàng')) return 'users'
  if (g.includes('tài chính') || g.includes('bảo hiểm')) return 'finance'
  return 'settings'
}

function Shell({ session, onStartSsoLogin, onLogout, flashMsg, onClearFlash, flash }) {
  const loc = useLocation()
  const navigate = useNavigate()
  const { exportConfig } = useVinaPageExportContext()

  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [openGroups, setOpenGroups] = useState(() => {
    return {} // mặc định đóng tất cả nhóm khi mới vào
  })
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [navQuery, setNavQuery] = useState('')
  const [catalogOpen, setCatalogOpen] = useState(false)
  const [reportsOpen, setReportsOpen] = useState(false)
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
    setMobileNavOpen(false)
    if (loc.pathname.startsWith('/catalog/')) setCatalogOpen(true)
    if (loc.pathname === '/reports') setReportsOpen(true)
  }, [loc.pathname])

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

  const catalogGroups = useMemo(() => {
    const masterItems = CATALOG_REGISTRY
      .filter(m => m.id.startsWith('mst-') || m.id.startsWith('ser-mst-'))
      .map(m => ({
        to: `/catalog/${m.id}`,
        label: m.title,
        code: m.code,
        icon: 'settings',
      }))
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    const grouped = Array.from(map.entries())
      .sort((a, b) => a[0].localeCompare(b[0]))
      .map(([title, items]) => ({
        title,
        icon: iconForGroup(title),
        items: items.map(m => ({
          to: `/catalog/${m.id}`,
          label: m.title,
          code: m.code,
          icon: iconForGroup(title),
        }))
      }))
    return [
      { title: 'Danh mục dùng chung', icon: 'settings', items: masterItems },
      ...grouped
    ]
  }, [])

  const paletteItems = useMemo(() => {
    const core = [
      { label: 'Tổng quan Xưởng & Khoang sửa chữa', group: 'Tổng quan', path: '/' },
      { label: 'Lệnh sửa chữa', group: 'Xưởng & Lệnh sửa chữa', path: '/repair-orders' },
      { label: 'Đặt hẹn dịch vụ', group: 'Xưởng & Lệnh sửa chữa', path: '/appointments' },
      { label: 'Khách hàng & Xe', group: 'Xưởng & Lệnh sửa chữa', path: '/customers-cars' },
      { label: 'Nhập/Xuất kho phụ tùng', group: 'Kho phụ tùng & Bảo hành', path: '/inventory-stock' },
      { label: 'Phân công khoang & Tồn kho khả dụng', group: 'Kho phụ tùng & Bảo hành', path: '/workshop-tablet-stock' },
      { label: 'Danh mục phụ tùng', group: 'Kho phụ tùng & Bảo hành', path: '/catalog/ser-mst-part' },
      { label: 'Báo cáo bảo hành', group: 'Kho phụ tùng & Bảo hành', path: '/warranty' },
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

  const q = navQuery.trim().toLowerCase()
  const currentRptId = new URLSearchParams(loc.search).get('rpt')

  const filteredTiers = useMemo(() => {
    if (!q) return OVERVIEW_TIERS
    return OVERVIEW_TIERS
      .map(t => ({ ...t, items: t.items.filter(i => i.label.toLowerCase().includes(q)) }))
      .filter(t => t.items.length > 0)
  }, [q])

  const filteredCatalogGroups = useMemo(() => {
    if (!q) return catalogGroups
    return catalogGroups
      .map(g => ({
        ...g,
        items: g.items.filter(it =>
          it.label.toLowerCase().includes(q) ||
          it.code.toLowerCase().includes(q) ||
          it.to.toLowerCase().includes(q)
        )
      }))
      .filter(g => g.items.length > 0)
  }, [catalogGroups, q])

  const filteredReports = useMemo(() => {
    if (!q) return REPORTS_CATALOG
    return REPORTS_CATALOG.filter(r =>
      r.title.toLowerCase().includes(q) ||
      r.code.toLowerCase().includes(q) ||
      r.id.toLowerCase().includes(q)
    )
  }, [q])

  const firstNav = useRef(true)
  useEffect(() => {
    if (firstNav.current) { firstNav.current = false; return } // lần vào đầu: giữ đóng hết
    setOpenGroups(prev => {
      const next = { ...prev }
      for (const t of OVERVIEW_TIERS) {
        if (t.items.some(i => matchLinkActive(loc, i.to))) next[`tier:${t.tier}`] = true
      }
      for (const g of catalogGroups) {
        if (g.items.some(i => i.to === loc.pathname)) next[`cat:${g.title}`] = true
      }
      return next
    })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [loc.pathname, loc.search, catalogGroups])

  const toggleGroup = (key) => setOpenGroups(p => ({ ...p, [key]: !p[key] }))
  const isGroupOpen = (key) => !!q || !!openGroups[key]

  // Chỉ hiển thị xuất tệp khi màn hình hiện tại thật sự đăng ký export (không fallback toàn cục)
  const hasExport = loc.pathname !== '/' && !!(exportConfig?.onExportExcel || exportConfig?.onExportPdf)

  const handleExport = async (kind) => {
    const fn = kind === 'xlsx' ? exportConfig?.onExportExcel : exportConfig?.onExportPdf
    if (exportBusy || !fn) return
    setExportBusy(kind)
    try {
      await fn()
      flash(true, `Đã xuất ${kind === 'xlsx' ? 'Excel (.xlsx)' : 'PDF (.pdf)'} cho màn hình: ${exportConfig?.title || breadcrumb.title}.`)
    } catch (e) {
      flash(false, e?.message || 'Xuất tệp thất bại.')
    } finally {
      setExportBusy('')
    }
  }

  const ssoPortalUrl = session?.ssoPortalUrl || '#'
  const showCatalogTree = q ? filteredCatalogGroups.length > 0 : catalogOpen
  const showReportsTree = q ? filteredReports.length > 0 : reportsOpen

  return (
    <div className="msv-shell">
      <VinaRowDetailHost />
      <header className="msv-topbar">
        <div className="msv-topbar-left">
          <button
            type="button"
            className="msv-mobile-toggle"
            onClick={() => setMobileNavOpen(o => !o)}
            aria-label="Mở menu điều hướng"
            aria-expanded={mobileNavOpen}
          >
            <Menu {...IC} />
          </button>
          <button
            type="button"
            className="msv-desktop-toggle"
            onClick={() => setSidebarCollapsed(v => !v)}
            title={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
            aria-label={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
            aria-pressed={sidebarCollapsed}
          >
            {sidebarCollapsed ? <PanelLeftOpen {...IC} /> : <PanelLeftClose {...IC} />}
          </button>
          <VinaAppSwitcherButton />
          <NavLink to="/" className="msv-brand">
            <div className="msv-brand-mark">
              <Wrench size={18} strokeWidth={1.85} aria-hidden="true" />
            </div>
            <div className="msv-brand-copy">
              <div className="msv-brand-name">VinaCore Service Pro</div>
              <div className="msv-brand-sub">Quản trị Xưởng Dịch vụ 3S</div>
            </div>
          </NavLink>
        </div>

        <div className="msv-top-context" aria-label="Màn hình hiện tại">
          <span className="msv-top-crumb-group">{breadcrumb.group}</span>
          <span className="msv-top-crumb-sep">/</span>
          <strong className="msv-top-crumb-page">{exportConfig?.title || breadcrumb.title}</strong>
        </div>

        <div className="msv-top-right">
          <button
            type="button"
            className="msv-top-btn msv-search-trigger"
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
                className="msv-sso-user-btn"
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
          ) : null}
        </div>
      </header>

      <div className="msv-body">
        {mobileNavOpen && <div className="mobile-nav-backdrop" onClick={() => setMobileNavOpen(false)} />}
        <aside className={`msv-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`} aria-label="Điều hướng Xưởng 3S">
          <div className="msv-sidebar-head">
            <div className="msv-sidebar-title">Điều hướng Xưởng 3S</div>
            <button
              type="button"
              className="msv-sidebar-close"
              aria-label="Đóng menu"
              onClick={() => setMobileNavOpen(false)}
            >
              <X {...IC} />
            </button>
          </div>

          <div className="msv-sidebar-search">
            <input
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
              placeholder={`Tìm ${CATALOG_REGISTRY.length + REPORTS_CATALOG.length + 7} màn hình...`}
              aria-label="Lọc nhanh menu"
            />
          </div>

          <nav
            className="msv-subnav"
            aria-label="Menu điều hướng duy nhất"
            onClick={(e) => { if (e.target.closest('a.msv-sublink')) setMobileNavOpen(false) }}
          >
            {filteredTiers.map(group => {
              const key = `tier:${group.tier}`
              const isOpen = isGroupOpen(key)
              return (
                <div key={group.tier} className="msv-nav-group">
                  <button
                    type="button"
                    className="msv-group-btn"
                    aria-expanded={isOpen}
                    onClick={() => toggleGroup(key)}
                  >
                    <span className="msv-group-label">
                      <NavIcon name={group.icon} size={18} />
                      <span>{group.tier}</span>
                    </span>
                    <Chev open={isOpen} />
                  </button>
                  {isOpen && group.items.map(it => (
                    <NavLink
                      key={it.to}
                      to={it.to}
                      end={it.end}
                      className={() => `msv-sublink ${matchLinkActive(loc, it.to) ? 'active' : ''}`}
                      title={it.label}
                    >
                      <NavIcon name={it.icon} size={18} />
                      <span className="msv-sublink-text">{it.label}</span>
                    </NavLink>
                  ))}
                </div>
              )
            })}

            <button
              type="button"
              className="msv-sidebar-section-toggle"
              aria-expanded={showCatalogTree}
              onClick={() => setCatalogOpen(v => !v)}
            >
              <span className="msv-group-label">
                <NavIcon name="folder" size={18} />
                <span>Danh mục & Phân hệ ({CATALOG_REGISTRY.length})</span>
              </span>
              <Chev open={showCatalogTree} />
            </button>
            {showCatalogTree && filteredCatalogGroups.map(g => {
              const key = `cat:${g.title}`
              const isOpen = isGroupOpen(key)
              return (
                <div key={g.title} className="msv-nav-group">
                  <button
                    type="button"
                    className="msv-group-btn"
                    aria-expanded={isOpen}
                    onClick={() => toggleGroup(key)}
                  >
                    <span className="msv-group-label">
                      <NavIcon name={g.icon} size={18} />
                      <span>{g.title} ({g.items.length})</span>
                    </span>
                    <Chev open={isOpen} />
                  </button>
                  {isOpen && g.items.map(it => (
                    <NavLink
                      key={it.to}
                      to={it.to}
                      className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`}
                      title={`${it.label} (${it.code})`}
                    >
                      <NavIcon name={it.icon} size={18} />
                      <span className="msv-sublink-text">{it.label}</span>
                    </NavLink>
                  ))}
                </div>
              )
            })}

            <button
              type="button"
              className="msv-sidebar-section-toggle"
              aria-expanded={showReportsTree}
              onClick={() => setReportsOpen(v => !v)}
            >
              <span className="msv-group-label">
                <NavIcon name="chart" size={18} />
                <span>Trung tâm Báo cáo ({REPORTS_CATALOG.length})</span>
              </span>
              <Chev open={showReportsTree} />
            </button>
            {showReportsTree && (
              <div>
                <NavLink
                  to="/reports"
                  end
                  className={() => `msv-sublink ${loc.pathname === '/reports' && !currentRptId ? 'active' : ''}`}
                >
                  <NavIcon name="chart" size={18} />
                  <span className="msv-sublink-text">Tất cả {REPORTS_CATALOG.length} báo cáo</span>
                </NavLink>
                {filteredReports.map((r, i) => (
                  <NavLink
                    key={r.id}
                    to={`/reports?rpt=${r.id}`}
                    className={() => `msv-sublink ${loc.pathname === '/reports' && currentRptId === r.id ? 'active' : ''}`}
                    title={`${r.title} (${r.code})`}
                  >
                    <NavIcon name={RPT_ICONS[i % RPT_ICONS.length]} size={18} />
                    <span className="msv-sublink-text">{r.title}</span>
                  </NavLink>
                ))}
              </div>
            )}
          </nav>

          <div className="msv-sidebar-foot">
            <button type="button" onClick={() => { setConsentMsg(null); setConsentOpen(true); setMobileNavOpen(false) }}>
              Quyền riêng tư (NĐ 13)
            </button>
            {session?.authenticated ? (
              <button type="button" onClick={onLogout}>Đăng xuất</button>
            ) : (
              <button type="button" onClick={onStartSsoLogin}>MiniSSO</button>
            )}
          </div>
        </aside>

        <div className="msv-main">
          <div className="msv-subbar">
            <div className="breadcrumb">
              <span>{breadcrumb.group}</span>
              <span>/</span>
              <strong>{breadcrumb.title}</strong>
            </div>
            <div className="row">
              {hasExport && exportConfig?.onExportExcel && (
                <button
                  type="button"
                  className="btn ghost xs"
                  disabled={!!exportBusy}
                  onClick={() => handleExport('xlsx')}
                  title={`Xuất Excel (.xlsx) · ${exportConfig?.title || breadcrumb.title}`}
                >
                  <NavIcon name="file" size={14} /> {exportBusy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
                </button>
              )}
              {hasExport && exportConfig?.onExportPdf && (
                <button
                  type="button"
                  className="btn ghost xs"
                  disabled={!!exportBusy}
                  onClick={() => handleExport('pdf')}
                  title={`In / Tải PDF · ${exportConfig?.title || breadcrumb.title}`}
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
            </div>
          </div>

          <main className="content-body">
            <Flash msg={flashMsg} onClose={onClearFlash} />
            <Outlet />
          </main>
        </div>
      </div>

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
            <button type="button" className="btn ghost sm" onClick={() => { setSessionModalOpen(false); setConsentMsg(null); setConsentOpen(true) }}>
              Cài đặt Quyền riêng tư (NĐ 13)
            </button>
          </div>
        </Modal>
      )}

      {consentOpen && (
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

      <VinaCopilotDrawer
        botName="WorkshopCopilot"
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
      />

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={paletteItems}
        onNavigate={(path) => navigate(path)}
      />
    </div>
  )
}

const RPT_ICONS = ['order', 'chart', 'finance', 'layers', 'wrench', 'car', 'warehouse', 'users']
const Chev = ({ open }) => (
  <span className="msv-chev" aria-hidden="true">
    {open ? <ChevronDown size={16} strokeWidth={1.85} /> : <ChevronRight size={16} strokeWidth={1.85} />}
  </span>
)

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
    setFlashMsg({ ok, text })
    if (ok) {
      setTimeout(() => {
        setFlashMsg(cur => (cur?.text === text ? null : cur))
      }, 4500)
    }
  }, [])

  const fetchSession = useCallback(async () => {
    try {
      const r = await fetch('/api/auth/session', { credentials: 'same-origin' })
      if (r.ok) {
        const data = await r.json()
        if (data?.ssoAuthority) setSsoOrigin(data.ssoAuthority)
        setSession(prev => ({ ...prev, ...data }))
      }
    } catch {}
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
    } catch {}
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
      try { sessionStorage.removeItem('vc_sso_retried') } catch {}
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
          try { sessionStorage.setItem('vc_sso_retried', '1') } catch {}
          startSsoLogin()
        }, 1200)
        return () => clearTimeout(t)
      }
    } catch {}
  }, [session.checked, session.authenticated, ssoError, startSsoLogin])

  if (!session.checked || (!session.authenticated && (!ssoError || ssoRetrying))) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', color: '#e2e8f0', padding: 20, textAlign: 'center', fontSize: 15, fontWeight: 600 }}>
        Đang đồng bộ phiên đăng nhập tập trung MiniSSO...
      </div>
    )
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
          <Route path="/repair-orders/new" element={<RepairOrderDetailPage />} />
          <Route path="/repair-orders/:roId" element={<RepairOrderDetailPage />} />
          <Route path="/inventory-stock" element={<InventoryStockPage />} />
          <Route path="/workshop-tablet-stock" element={<WorkshopTabletStockPage />} />
          <Route path="/appointments" element={<AppointmentsPage />} />
          <Route path="/customers-cars" element={<CustomersCarsPage />} />
          <Route path="/warranty" element={<WarrantyPage />} />
          <Route path="/warranty/new" element={<WarrantyDetailPage />} />
          <Route path="/warranty/:rowId" element={<WarrantyDetailPage />} />
          <Route path="/workshop-bi" element={<WorkshopBiPage />} />
          <Route path="/reports" element={<ReportsHubPage />} />
          <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
          <Route path="*" element={<DashboardPage />} />
        </Route>
      </Routes>
    </VinaPageExportProvider>
  )
}
