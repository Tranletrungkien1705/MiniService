/**
 * App.jsx — Khung ứng dụng Hyundai Service Workshop Pro — Giao diện 2 cấp.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { downloadExportFile, getSession, setSession } from './api'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { PickerField } from './components/UiKit'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import DashboardPage from './pages/DashboardPage'
import RepairOrdersPage from './pages/RepairOrdersPage'
import InventoryStockPage from './pages/InventoryStockPage'
import AppointmentsPage from './pages/AppointmentsPage'
import CustomersCarsPage from './pages/CustomersCarsPage'
import WarrantyPage from './pages/WarrantyPage'
import GenericModulePage from './pages/GenericModulePage'
import ReportsHubPage from './pages/ReportsHubPage'
import WorkshopBiPage from './pages/WorkshopBiPage'
import WorkshopTabletStockPage from './pages/WorkshopTabletStockPage'
import './vinacore-ui/styles/vinacore-responsive.css'
import { VinaCopilotDrawer, VinaConsentCheckbox, submitVinaConsent } from './vinacore-ui'

const TOP_TABS = [
  { key: 'overview', label: 'Luồng 3S (4 Tầng)', icon: 'dashboard', defaultTo: '/' },
  { key: 'workshop', label: 'Xưởng & Lệnh SC', icon: 'order', defaultTo: '/repair-orders' },
  { key: 'inventory', label: 'Kho PT & Bảo hành', icon: 'warehouse', defaultTo: '/inventory-stock' },
  { key: 'catalog', label: `Danh mục Master (${CATALOG_REGISTRY.length})`, icon: 'layers', defaultTo: `/catalog/${CATALOG_REGISTRY[0]?.id || 'ser-mst-part'}` },
  { key: 'reports', label: `Báo cáo (${REPORTS_CATALOG.length})`, icon: 'chart', defaultTo: '/reports' },
]

const OVERVIEW_TIERS = [
  {
    tier: 'Tầng 1 · Tiếp nhận & Báo giá (B1–B2)',
    items: [
      { to: '/', label: 'Tổng quan Xưởng 3S', icon: 'dashboard', end: true },
      { to: '/appointments', label: 'B1. Đặt hẹn Dịch vụ', icon: 'calendar' },
      { to: '/customers-cars', label: 'B1. Hồ sơ Khách & Xe', icon: 'users' },
      { to: '/repair-orders', label: 'B2. Mở Lệnh SC (RO) & Báo giá', icon: 'order' },
    ],
  },
  {
    tier: 'Tầng 2 · Điều phối & Kho PT (B3–B4)',
    items: [
      { to: '/workshop-tablet-stock?section=tablet', label: 'B3. Phân công Khoang & Tablet', icon: 'wrench' },
      { to: '/catalog/ser-assignment-work', label: 'B3. Lệnh Giao việc KTV', icon: 'users' },
      { to: '/inventory-stock?tab=stockout', label: 'B4. Xuất Phụ tùng Xưởng', icon: 'warehouse' },
      { to: '/catalog/ser-mst-part', label: 'B4. Danh mục Phụ tùng', icon: 'layers' },
    ],
  },
  {
    tier: 'Tầng 3 · KCS QC & Quyết toán (B5–B6)',
    items: [
      { to: '/warranty', label: 'B5. QC & Bảo hành NPP/HMC', icon: 'shield' },
      { to: '/catalog/ser-payment', label: 'B6. Quyết toán & Thu ngân RO', icon: 'finance' },
      { to: '/catalog/ser-cus-debit-payment', label: 'B6. Công nợ & Thanh toán KH', icon: 'finance' },
    ],
  },
  {
    tier: 'Tầng 4 · Giao xe, CSKH & BI (B7)',
    items: [
      { to: '/catalog/ser-customer-care-72h', label: 'B7. Chăm sóc Khách hàng 72h', icon: 'users' },
      { to: '/workshop-bi', label: 'B7. BI Công suất Xưởng & KTV', icon: 'chart' },
      { to: '/reports', label: `B7. Trung tâm Báo cáo (${REPORTS_CATALOG.length})`, icon: 'chart' },
      { to: `/catalog/${CATALOG_REGISTRY[0]?.id || 'ser-mst-part'}`, label: `Danh mục Master (${CATALOG_REGISTRY.length})`, icon: 'settings' },
    ],
  },
]

const OVERVIEW_PATH_SET = new Set(OVERVIEW_TIERS.flatMap(t => t.items.map(i => i.to.split('?')[0])))

function matchOverviewLink(loc, to) {
  const [p, q] = to.split('?')
  if (q) return loc.pathname === p && loc.search === `?${q}`
  if (p === '/') return loc.pathname === '/'
  return loc.pathname === p && (!loc.search || !OVERVIEW_TIERS.some(t => t.items.some(i => i.to === `${loc.pathname}${loc.search}`)))
}

/**
 * Suy ra Top Tab tương ứng với đường dẫn hiện hành.
 * @param {string} pathname
 * @param {string} prevTab
 * @returns {string}
 */
function inferTopTab(pathname, prevTab = 'overview') {
  if (pathname === '/') return 'overview'
  if (['/repair-orders', '/appointments', '/customers-cars'].includes(pathname)) return 'workshop'
  if (['/inventory-stock', '/warranty', '/workshop-tablet-stock'].includes(pathname)) return 'inventory'
  if (pathname === '/catalog/ser-mst-part' && prevTab === 'inventory') return 'inventory'
  if (pathname.startsWith('/catalog/')) return 'catalog'
  if (pathname.startsWith('/reports') || pathname === '/workshop-bi') return 'reports'
  return 'overview'
}

/**
 * Chọn biểu tượng SVG phù hợp theo nhóm phân hệ danh mục.
 * @param {string} groupTitle
 * @returns {string}
 */
function iconForGroup(groupTitle = '') {
  const g = groupTitle.toLowerCase()
  if (g.includes('lệnh sửa chữa') || g.includes('xưởng')) return 'wrench'
  if (g.includes('phụ tùng') || g.includes('kho')) return 'warehouse'
  if (g.includes('bảo hành') || g.includes('pdi')) return 'shield'
  if (g.includes('đặt hẹn') || g.includes('khách hàng')) return 'users'
  if (g.includes('tài chính') || g.includes('bảo hiểm')) return 'finance'
  return 'settings'
}

/**
 * Màn hình đăng nhập & chọn chi nhánh đại lý làm việc.
 * @param {{ onLogin: (sess: object) => void }} props
 */
function LoginScreen({ onLogin }) {
  const [userName, setUserName] = useState('kien')
  const [email, setEmail] = useState('kien@miniservice.vn')
  const [dealerCode, setDealerCode] = useState('VNN054')
  const [role, setRole] = useState('admin')
  const [consent, setConsent] = useState({ consentProfileAndLogin: false, consentPreferencesAndAiHistory: false })
  const [showConsentError, setShowConsentError] = useState(false)
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault()
    if (!consent.consentProfileAndLogin) {
      setShowConsentError(true)
      return
    }
    setBusy(true); setErr('')
    const uName = userName.trim() || 'kien'
    const dCode = dealerCode.trim() || 'VNN054'
    const uEmail = email.trim() || `${uName.toLowerCase().replace(/\s+/g, '')}@miniservice.vn`
    try {
      await fetch('/api/v1/auth/session', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'same-origin',
        body: JSON.stringify({
          userName: uName,
          email: uEmail,
          dealerCode: dCode,
          role,
          consentProfileAndLogin: consent.consentProfileAndLogin,
          consentPreferencesAndAiHistory: consent.consentPreferencesAndAiHistory
        })
      })
    } catch { /* fallback offline session */ }

    const sess = {
      userName: uName,
      email: uEmail,
      dealerCode: dCode,
      role,
      consentPreferencesAndAiHistory: consent.consentPreferencesAndAiHistory,
      loginAt: new Date().toISOString()
    }
    setSession(sess)
    setBusy(false)
    onLogin(sess)
  }

  return (
    <div className="login-shell">
      <div className="login-card">
        <div className="row" style={{ marginBottom: 14, justifyContent: 'space-between' }}>
          <span className="pill">Hyundai Service Workshop Pro</span>
          <span className="badge success">{CATALOG_REGISTRY.length + REPORTS_CATALOG.length + 6} Phân hệ &amp; Báo cáo</span>
        </div>
        <h2>Đăng nhập Cổng Xưởng Dịch vụ 3S</h2>
        <p className="muted" style={{ marginTop: 0, marginBottom: 18 }}>
          Chọn tài khoản vận hành và mã Đại lý để truy cập hệ thống quản trị sửa chữa, phụ tùng &amp; bảo hành.
        </p>
        {err && <div className="flash err" role="alert"><span>{err}</span></div>}
        <form onSubmit={submit} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div>
            <label>Tên đăng nhập / Nhân viên *</label>
            <input required value={userName} onChange={e => setUserName(e.target.value)} placeholder="kien" />
          </div>
          <div>
            <label>Email công việc *</label>
            <input type="email" required value={email} onChange={e => setEmail(e.target.value)} placeholder="kien@miniservice.vn" />
          </div>
          <PickerField label="Đại lý làm việc" type="dealer" required value={dealerCode} onChange={setDealerCode} />
          <div>
            <label>Vai trò nghiệp vụ</label>
            <select value={role} onChange={e => setRole(e.target.value)}>
              <option value="admin">Quản trị xưởng / Admin</option>
              <option value="dealer">Cố vấn dịch vụ Đại lý (CVDV)</option>
              <option value="foreman">Quản đốc xưởng</option>
              <option value="ktv">Kỹ thuật viên (KTV)</option>
              <option value="hq">Nhà phân phối / Hãng (HQ)</option>
            </select>
          </div>
          <VinaConsentCheckbox
            consentProfileAndLogin={consent.consentProfileAndLogin}
            consentPreferencesAndAiHistory={consent.consentPreferencesAndAiHistory}
            onChange={(next) => { setConsent(next); if (next.consentProfileAndLogin) setShowConsentError(false) }}
            showError={showConsentError}
            disabled={busy}
          />
          <button
            type="submit"
            className="btn"
            style={{ marginTop: 6, padding: '10px 14px', fontSize: 14 }}
            disabled={busy || !consent.consentProfileAndLogin}
          >
            {busy ? 'Đang xác thực...' : 'Vào hệ thống Xưởng Dịch vụ →'}
          </button>
        </form>
      </div>
    </div>
  )
}

/**
 * Khung giao diện 2 cấp (Top Navbar + Sub-Sidebar + Breadcrumb + Workspace + CommandPalette).
 * @param {{ sess: object, onLogout: () => void }} props
 */
function Shell({ sess, onLogout }) {
  const loc = useLocation()
  const navigate = useNavigate()

  const [activeTab, setActiveTab] = useState(() => inferTopTab(loc.pathname))
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [consentOpen, setConsentOpen] = useState(false)
  const [consentVal, setConsentVal] = useState({
    consentProfileAndLogin: true,
    consentPreferencesAndAiHistory: Boolean(sess?.consentPreferencesAndAiHistory)
  })
  const [consentMsg, setConsentMsg] = useState('')

  useEffect(() => {
    setActiveTab(prev => {
      if (prev === 'overview' && OVERVIEW_PATH_SET.has(loc.pathname)) return 'overview'
      return inferTopTab(loc.pathname, prev)
    })
    setMobileNavOpen(false)
  }, [loc.pathname])

  // Phím tắt toàn cục Ctrl+K / Cmd+K mở Command Palette
  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  // Nhóm 110 phân hệ danh mục theo group + ghim mục Danh mục Master (Mst_*) rõ ràng ở đầu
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
      { title: 'Danh mục Master (Mst_*)', icon: 'settings', items: masterItems },
      ...grouped
    ]
  }, [])

  // Tập hợp toàn bộ 168+ màn hình & báo cáo cho Command Palette (Ctrl+K)
  const paletteItems = useMemo(() => {
    const core = [
      { label: 'Tổng quan Xưởng & Khoang sửa chữa', group: 'Tổng quan', path: '/' },
      { label: 'Lệnh sửa chữa (RO)', group: 'Xưởng & Lệnh sửa chữa', path: '/repair-orders' },
      { label: 'Đặt hẹn dịch vụ', group: 'Xưởng & Lệnh sửa chữa', path: '/appointments' },
      { label: 'Khách hàng & Xe', group: 'Xưởng & Lệnh sửa chữa', path: '/customers-cars' },
      { label: 'Nhập/Xuất kho phụ tùng', group: 'Kho phụ tùng & Bảo hành', path: '/inventory-stock' },
      { label: 'Workshop Tablet & Tồn kho khả dụng', group: 'Kho phụ tùng & Bảo hành', path: '/workshop-tablet-stock' },
      { label: 'Danh mục phụ tùng', group: 'Kho phụ tùng & Bảo hành', path: '/catalog/ser-mst-part' },
      { label: 'Báo cáo bảo hành NPP', group: 'Kho phụ tùng & Bảo hành', path: '/warranty' },
      { label: 'BI Công suất Xưởng & Hiệu suất KTV', group: 'Báo cáo', path: '/workshop-bi' },
      { label: `Trung tâm Báo cáo (${REPORTS_CATALOG.length})`, group: 'Báo cáo', path: '/reports' },
    ]
    const mods = CATALOG_REGISTRY.map(m => ({ label: m.title, group: m.group, path: `/catalog/${m.id}` }))
    const rpts = REPORTS_CATALOG.map(r => ({ label: `${r.title} (${r.code})`, group: 'Báo cáo dịch vụ', path: `/reports?rpt=${r.id}` }))
    return [...core, ...mods, ...rpts]
  }, [])

  // Breadcrumb trực tiếp theo đường dẫn hiện hành
  const breadcrumb = useMemo(() => {
    const p = loc.pathname
    if (p === '/') return { group: 'Tổng quan', title: 'Dashboard Xưởng & Khoang sửa chữa' }
    if (p === '/repair-orders') return { group: 'Xưởng & Lệnh sửa chữa', title: 'Lệnh sửa chữa & Báo giá xưởng' }
    if (p === '/appointments') return { group: 'Xưởng & Lệnh sửa chữa', title: 'Đặt hẹn dịch vụ' }
    if (p === '/customers-cars') return { group: 'Xưởng & Lệnh sửa chữa', title: 'Khách hàng & Xe' }
    if (p === '/inventory-stock') return { group: 'Kho phụ tùng & Bảo hành', title: 'Nhập/Xuất kho phụ tùng' }
    if (p === '/workshop-tablet-stock') return { group: 'Kho phụ tùng & Bảo hành', title: 'Workshop Tablet & Tồn kho khả dụng' }
    if (p === '/warranty') return { group: 'Kho phụ tùng & Bảo hành', title: 'Báo cáo bảo hành NPP' }
    if (p === '/workshop-bi') return { group: 'Báo cáo', title: 'BI Công suất Xưởng & Hiệu suất KTV' }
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

  const handleTabClick = (tab) => {
    setActiveTab(tab.key)
    setNavQuery('')
    if (inferTopTab(loc.pathname, tab.key) !== tab.key) {
      navigate(tab.defaultTo)
    }
  }

  const q = navQuery.trim().toLowerCase()
  const activeTabMeta = TOP_TABS.find(t => t.key === activeTab) || TOP_TABS[0]
  const currentRptId = new URLSearchParams(loc.search).get('rpt')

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

  return (
    <div className="msv-shell">
      {/* 1. Solid Blue-Steel Top Navbar (56px) */}
      <header className="msv-topbar">
        <div className="row" style={{ gap: 8, flexWrap: 'nowrap', flexShrink: 0 }}>
          <button
            type="button"
            className="msv-mobile-toggle"
            onClick={() => setMobileNavOpen(o => !o)}
            aria-label="Mở menu điều hướng"
          >
            ☰
          </button>
          <NavLink to="/" className="msv-brand" onClick={() => setActiveTab('overview')}>
            <div className="msv-brand-mark">H</div>
            <div>
              <div className="msv-brand-name">Hyundai Service Pro</div>
              <div className="msv-brand-sub">Quản trị Xưởng Dịch vụ 3S</div>
            </div>
          </NavLink>
        </div>

        <nav className="msv-top-tabs" aria-label="Phân hệ chính">
          {TOP_TABS.map(tab => (
            <button
              key={tab.key}
              type="button"
              className={`msv-top-tab ${activeTab === tab.key ? 'active' : ''}`}
              onClick={() => handleTabClick(tab)}
            >
              <Icon name={tab.icon} size={15} />
              <span>{tab.label}</span>
            </button>
          ))}
        </nav>

        <div className="msv-top-right">
          <button
            type="button"
            className="msv-top-btn"
            onClick={() => setCmdOpen(true)}
            title="Tìm nhanh phân hệ & báo cáo (Ctrl+K)"
          >
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="msv-kbd">Ctrl+K</span>
          </button>

          <NavLink
            to="/customers-cars"
            className="msv-top-btn"
            title="Tra cứu hồ sơ Khách hàng & Xe"
          >
            <Icon name="users" size={14} />
            <span>Khách &amp; Xe</span>
          </NavLink>

          <div className="msv-dealer-badge" title={`Nhân viên: ${sess.userName} · Đại lý: ${sess.dealerCode}`}>
            <span>Đại lý: <b>{sess.dealerCode}</b></span>
            <span style={{ opacity: 0.7 }}>·</span>
            <span>{sess.userName}</span>
          </div>
        </div>
      </header>

      {/* 2. Body: White Collapsible Left Sub-Sidebar + Workspace */}
      <div className="msv-body">
        {mobileNavOpen && <div className="mobile-nav-backdrop" onClick={() => setMobileNavOpen(false)} />}
        <aside className={`msv-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`}>
          <div className="msv-sidebar-head">
            <div className="msv-sidebar-title">{activeTabMeta.label}</div>
            <button
              type="button"
              className="msv-collapse-btn"
              onClick={() => setSidebarCollapsed(v => !v)}
              title={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
              aria-label="Thu gọn hoặc mở rộng thanh điều hướng"
            >
              {sidebarCollapsed ? '»' : '«'}
            </button>
          </div>

          {(activeTab === 'catalog' || activeTab === 'reports') && (
            <div className="msv-sidebar-search">
              <input
                value={navQuery}
                onChange={e => setNavQuery(e.target.value)}
                placeholder={activeTab === 'catalog'
                  ? `Tìm trong ${CATALOG_REGISTRY.length} danh mục...`
                  : `Tìm trong ${REPORTS_CATALOG.length} báo cáo...`}
              />
            </div>
          )}

          <nav
            className="msv-subnav"
            aria-label="Điều hướng phân hệ con"
            onClick={(e) => { if (e.target.closest('a.msv-sublink')) setMobileNavOpen(false) }}
          >
            {activeTab === 'overview' && (
              <>
                {OVERVIEW_TIERS.map(group => (
                  <div key={group.tier}>
                    <div className="msv-subgroup-label">{group.tier}</div>
                    {group.items.map(it => (
                      <NavLink
                        key={it.to}
                        to={it.to}
                        end={it.end}
                        className={() => `msv-sublink ${matchOverviewLink(loc, it.to) ? 'active' : ''}`}
                        title={it.label}
                      >
                        <Icon name={it.icon} size={15} />
                        <span className="msv-sublink-text">{it.label}</span>
                      </NavLink>
                    ))}
                  </div>
                ))}
              </>
            )}

            {activeTab === 'workshop' && (
              <>
                <NavLink to="/repair-orders" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Lệnh sửa chữa RO">
                  <Icon name="order" size={16} />
                  <span className="msv-sublink-text">Lệnh sửa chữa RO</span>
                </NavLink>
                <NavLink to="/appointments" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Đặt hẹn dịch vụ">
                  <Icon name="calendar" size={16} />
                  <span className="msv-sublink-text">Đặt hẹn dịch vụ</span>
                </NavLink>
                <NavLink to="/customers-cars" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Khách hàng & Xe">
                  <Icon name="car" size={16} />
                  <span className="msv-sublink-text">Khách hàng &amp; Xe</span>
                </NavLink>
                <NavLink to="/workshop-tablet-stock" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Workshop Tablet & Tồn kho khả dụng">
                  <Icon name="warehouse" size={16} />
                  <span className="msv-sublink-text">Workshop Tablet &amp; Tồn kho</span>
                </NavLink>
              </>
            )}

            {activeTab === 'inventory' && (
              <>
                <NavLink to="/inventory-stock" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Nhập/Xuất kho phụ tùng">
                  <Icon name="warehouse" size={16} />
                  <span className="msv-sublink-text">Nhập/Xuất kho phụ tùng</span>
                </NavLink>
                <NavLink to="/workshop-tablet-stock" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Workshop Tablet & Tồn kho khả dụng">
                  <Icon name="order" size={16} />
                  <span className="msv-sublink-text">Workshop Tablet &amp; Tồn kho</span>
                </NavLink>
                <NavLink to="/catalog/ser-mst-part" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Danh mục phụ tùng">
                  <Icon name="wrench" size={16} />
                  <span className="msv-sublink-text">Danh mục phụ tùng</span>
                </NavLink>
                <NavLink to="/warranty" className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`} title="Báo cáo bảo hành NPP">
                  <Icon name="shield" size={16} />
                  <span className="msv-sublink-text">Báo cáo bảo hành NPP</span>
                </NavLink>
              </>
            )}

            {activeTab === 'catalog' && (
              <>
                {filteredCatalogGroups.length === 0 && (
                  <div className="muted center" style={{ padding: 14 }}>Không tìm thấy phân hệ phù hợp.</div>
                )}
                {filteredCatalogGroups.map(g => (
                  <div key={g.title}>
                    <div className="msv-subgroup-label">{g.title} ({g.items.length})</div>
                    {g.items.map(it => (
                      <NavLink
                        key={it.to}
                        to={it.to}
                        className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`}
                        title={`${it.label} (${it.code})`}
                      >
                        <Icon name={it.icon} size={15} />
                        <span className="msv-sublink-text">{it.label}</span>
                      </NavLink>
                    ))}
                  </div>
                ))}
              </>
            )}

            {activeTab === 'reports' && (
              <>
                <NavLink
                  to="/workshop-bi"
                  className={({ isActive }) => `msv-sublink ${isActive ? 'active' : ''}`}
                  title="BI Công suất Xưởng & Hiệu suất KTV"
                >
                  <Icon name="wrench" size={16} />
                  <span className="msv-sublink-text">BI Công suất Xưởng &amp; KTV</span>
                </NavLink>
                <NavLink
                  to="/reports"
                  end
                  className={() => `msv-sublink ${loc.pathname === '/reports' && !currentRptId ? 'active' : ''}`}
                  title="Trung tâm 52 báo cáo dịch vụ"
                >
                  <Icon name="chart" size={16} />
                  <span className="msv-sublink-text">Trung tâm Báo cáo ({REPORTS_CATALOG.length})</span>
                </NavLink>
                <div className="msv-subgroup-label">Danh sách báo cáo ({filteredReports.length})</div>
                {filteredReports.length === 0 && (
                  <div className="muted center" style={{ padding: 14 }}>Không tìm thấy báo cáo phù hợp.</div>
                )}
                {filteredReports.map(r => (
                  <NavLink
                    key={r.id}
                    to={`/reports?rpt=${r.id}`}
                    className={() => `msv-sublink ${loc.pathname === '/reports' && currentRptId === r.id ? 'active' : ''}`}
                    title={`${r.title} (${r.code})`}
                  >
                    <Icon name="order" size={15} />
                    <span className="msv-sublink-text">{r.title}</span>
                  </NavLink>
                ))}
              </>
            )}
          </nav>

          <div className="msv-sidebar-foot">
            <NavLink to="/repair-orders">Phiếu RO</NavLink>
            <button type="button" onClick={onLogout}>Đăng xuất</button>
          </div>
        </aside>

        {/* 3. Main Content Area */}
        <div className="msv-main">
          <div className="msv-subbar">
            <div className="breadcrumb">
              <span>{breadcrumb.group}</span>
              <span>/</span>
              <strong>{breadcrumb.title}</strong>
            </div>
            <div className="row">
              <button
                type="button"
                className="btn ghost xs"
                onClick={() => downloadExportFile('/export/ro.xlsx', { dealerCode: sess.dealerCode }, 'MiniService-LenhSuaChua.xlsx').catch(e => alert(e.message))}
              >
                <Icon name="order" size={13} /> Xuất Excel (.xlsx)
              </button>
              <button
                type="button"
                className="btn ghost xs"
                onClick={() => downloadExportFile('/export/service.pdf', { dealerCode: sess.dealerCode }, 'MiniService-BaoCao-TongHop.pdf').catch(e => alert(e.message))}
              >
                <Icon name="printer" size={13} /> In / Tải PDF
              </button>
              <NavLink to="/appointments" className="btn ghost xs">
                <Icon name="calendar" size={13} /> Đặt hẹn
              </NavLink>
              <NavLink to="/repair-orders" className="btn ghost xs">
                <Icon name="order" size={13} /> Lệnh SC
              </NavLink>
              <NavLink to="/inventory-stock" className="btn ghost xs">
                <Icon name="warehouse" size={13} /> Kho PT
              </NavLink>
              <button
                type="button"
                className="btn ghost xs"
                onClick={() => { setConsentMsg(''); setConsentOpen(true) }}
              >
                <Icon name="shield" size={13} /> NĐ 13/2023
              </button>
            </div>
          </div>

          <main className="content-body">
            <Outlet />
          </main>
        </div>
      </div>

      {consentOpen && (
        <div className="modal-bg top" onClick={() => setConsentOpen(false)}>
          <div className="modal" role="dialog" aria-modal="true" aria-label="Đồng thuận dữ liệu cá nhân NĐ 13/2023" onClick={e => e.stopPropagation()}>
            <div className="modal-head">
              <h2>Quản lý Đồng thuận Dữ liệu Cá nhân (NĐ 13/2023)</h2>
              <button type="button" className="btn gray sm" onClick={() => setConsentOpen(false)}>Đóng</button>
            </div>
            <div className="modal-body" style={{ display: 'grid', gap: 12 }}>
              <div className="muted">
                Tài khoản: <strong>{sess.userName}</strong> ({sess.email || `${sess.userName}@miniservice.vn`}) · Đại lý <strong>{sess.dealerCode}</strong>
              </div>
              {consentMsg && <div className="flash ok" role="status"><span>{consentMsg}</span></div>}
              <VinaConsentCheckbox
                consentProfileAndLogin={consentVal.consentProfileAndLogin}
                consentPreferencesAndAiHistory={consentVal.consentPreferencesAndAiHistory}
                onChange={setConsentVal}
              />
            </div>
            <div className="modal-foot">
              <button type="button" className="btn gray sm" onClick={() => setConsentOpen(false)}>Đóng</button>
              <button
                type="button"
                className="btn sm"
                disabled={!consentVal.consentProfileAndLogin}
                onClick={async () => {
                  try {
                    await submitVinaConsent('', {
                      userId: sess.userName,
                      email: sess.email || `${sess.userName}@miniservice.vn`,
                      fullName: sess.userName,
                      role: sess.role,
                      systemCode: 'MiniService',
                      consentProfileAndLogin: consentVal.consentProfileAndLogin,
                      consentPreferencesAndAiHistory: consentVal.consentPreferencesAndAiHistory
                    })
                    setConsentMsg('Đã cập nhật đồng thuận NĐ 13/2023 vào cơ sở dữ liệu.')
                  } catch (ex) {
                    setConsentMsg(ex?.message || 'Lỗi lưu đồng thuận.')
                  }
                }}
              >
                Lưu đồng thuận
              </button>
            </div>
          </div>
        </div>
      )}

      <VinaCopilotDrawer
        key={`${sess.userName}:${sess.role}`}
        botName="WorkshopCopilot"
        providerLabel="Gemini 3.5 Flash"
        roleLabel={sess.role === 'admin' ? 'Admin' : sess.role === 'foreman' ? 'Quản đốc' : sess.role === 'ktv' ? 'KTV' : 'Cố vấn dịch vụ'}
        welcomeMessage="Xin chào! Tôi là WorkshopCopilot (Gemini 3.5 Flash AI v1.2.0) — hỗ trợ tra cứu RO theo biển số/VIN, kiểm tra tồn kho phụ tùng, lập nháp RO mới hoặc tạm dừng/tiếp tục RO."
        suggestedPrompts={[
          'Tra cứu RO biển số 30A-123.45',
          'Kiểm tra tồn kho phụ tùng lọc dầu',
          'Lập nháp RO mới cho xe 51G-678.90 bảo dưỡng 40.000km',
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

/**
 * Root router của ứng dụng Hyundai Service Workshop Pro.
 */
export default function App() {
  const [sess, setSess] = useState(() => getSession())

  if (!sess) {
    return <LoginScreen onLogin={setSess} />
  }

  const handleLogout = () => {
    fetch('/api/v1/auth/logout', { method: 'POST', credentials: 'same-origin' }).catch(() => {})
    setSession(null)
    setSess(null)
  }

  return (
    <Routes>
      <Route element={<Shell sess={sess} onLogout={handleLogout} />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/repair-orders" element={<RepairOrdersPage />} />
        <Route path="/inventory-stock" element={<InventoryStockPage />} />
        <Route path="/workshop-tablet-stock" element={<WorkshopTabletStockPage />} />
        <Route path="/appointments" element={<AppointmentsPage />} />
        <Route path="/customers-cars" element={<CustomersCarsPage />} />
        <Route path="/warranty" element={<WarrantyPage />} />
        <Route path="/workshop-bi" element={<WorkshopBiPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
