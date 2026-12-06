/**
 * App.jsx — Khung ứng dụng chính Hyundai Service Workshop Pro.
 * Bao gồm: Cổng đăng nhập đại lý, Sidebar điều hướng 168+ phân hệ & báo cáo,
 * Topbar cố định kèm Breadcrumb trực tiếp và Command Palette (Ctrl+K).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { getSession, lastApi, setSession } from './api'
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

const CORE_GROUPS = [
  {
    key: 'core',
    title: '1. Nghiệp vụ Xưởng Cốt lõi',
    items: [
      { to: '/', label: 'Tổng quan Xưởng', icon: 'dashboard', end: true },
      { to: '/repair-orders', label: 'Lệnh sửa chữa (Ser_RO)', icon: 'order' },
      { to: '/inventory-stock', label: 'Kho & Phụ tùng', icon: 'warehouse' },
      { to: '/appointments', label: 'Đặt hẹn Dịch vụ', icon: 'calendar' },
      { to: '/customers-cars', label: 'Khách hàng & Xe', icon: 'car' },
      { to: '/warranty', label: 'Bảo hành Chính hãng', icon: 'shield' },
      { to: '/reports', label: 'Trung tâm Báo cáo', icon: 'chart', count: REPORTS_CATALOG.length },
    ]
  }
]

/**
 * Chọn biểu tượng SVG phù hợp theo nhóm phân hệ.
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
  const [dealerCode, setDealerCode] = useState('VNN054')
  const [role, setRole] = useState('admin')

  const submit = (e) => {
    e.preventDefault()
    const sess = {
      userName: userName.trim() || 'kien',
      dealerCode: dealerCode.trim() || 'VNN054',
      role,
      loginAt: new Date().toISOString()
    }
    setSession(sess)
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
        <form onSubmit={submit} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div>
            <label>Tên đăng nhập / Nhân viên *</label>
            <input required value={userName} onChange={e => setUserName(e.target.value)} placeholder="kien" />
          </div>
          <PickerField label="Đại lý làm việc (DealerCode)" type="dealer" required value={dealerCode} onChange={setDealerCode} />
          <div>
            <label>Vai trò nghiệp vụ</label>
            <select value={role} onChange={e => setRole(e.target.value)}>
              <option value="admin">Quản trị xưởng / Cố vấn dịch vụ (Admin)</option>
              <option value="dealer">Cố vấn dịch vụ Đại lý (DL)</option>
              <option value="hq">Nhà phân phối / Hãng (HQ)</option>
            </select>
          </div>
          <button type="submit" className="btn" style={{ marginTop: 6, padding: '10px 14px', fontSize: 14 }}>
            Vào hệ thống Xưởng Dịch vụ →
          </button>
        </form>
      </div>
    </div>
  )
}

/**
 * Khung giao diện điều hướng chính (Sidebar + Topbar + Breadcrumb + CommandPalette).
 * @param {{ sess: object, onLogout: () => void }} props
 */
function Shell({ sess, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [openGroups, setOpenGroups] = useState({
    core: true,
    '2. Lệnh sửa chữa & Xưởng (RO)': true,
    '3. Phụ tùng & Kho xưởng': true,
    '4. Bảo hành · Chiến dịch · PDI': false,
    '5. Đặt hẹn · Khách hàng · CSKH': false,
    '6. Tài chính · Công nợ · Bảo hiểm': false,
    '7. Danh mục Hệ thống (Mst / Map / File)': false,
  })
  const [apiText, setApiText] = useState(lastApi.path)
  const loc = useLocation()
  const navigate = useNavigate()

  useEffect(() => {
    const t = setInterval(() => setApiText(lastApi.path), 600)
    return () => clearInterval(t)
  }, [])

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

  const dynamicGroups = useMemo(() => {
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    return Array.from(map.entries())
      .sort((a, b) => a[0].localeCompare(b[0]))
      .map(([title, items]) => ({
        key: title,
        title,
        icon: iconForGroup(title),
        items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code, icon: iconForGroup(title) }))
      }))
  }, [])

  // Tập hợp toàn bộ 168+ màn hình & báo cáo cho Command Palette (Ctrl+K)
  const paletteItems = useMemo(() => {
    const core = CORE_GROUPS[0].items.map(it => ({ label: it.label, group: 'Nghiệp vụ cốt lõi', path: it.to }))
    const mods = CATALOG_REGISTRY.map(m => ({ label: `${m.title}`, group: m.group, path: `/catalog/${m.id}` }))
    const rpts = REPORTS_CATALOG.map(r => ({ label: `${r.title} (${r.code})`, group: 'Báo cáo phân tích', path: `/reports?rpt=${r.id}` }))
    return [...core, ...mods, ...rpts]
  }, [])

  // Breadcrumb trực tiếp theo đường dẫn hiện hành
  const breadcrumb = useMemo(() => {
    const p = loc.pathname
    if (p === '/') return { group: 'Tổng quan', title: 'Bảng điều hành Xưởng Dịch vụ' }
    if (p === '/repair-orders') return { group: 'Nghiệp vụ Xưởng', title: 'Lệnh sửa chữa & Báo giá (Ser_RO)' }
    if (p === '/inventory-stock') return { group: 'Kho & Phụ tùng', title: 'Nhập / Xuất kho & Tồn kho Phụ tùng' }
    if (p === '/appointments') return { group: 'Đặt hẹn & Tiếp nhận', title: 'Lịch hẹn Dịch vụ & Khoang sửa chữa' }
    if (p === '/customers-cars') return { group: 'Khách hàng & Xe', title: 'Hồ sơ Khách hàng & Phương tiện' }
    if (p === '/warranty') return { group: 'Bảo hành', title: 'Báo cáo Bảo hành Đại lý & NPP' }
    if (p === '/reports') return { group: 'Phân tích & Thống kê', title: `Trung tâm Báo cáo (${REPORTS_CATALOG.length})` }
    if (p.startsWith('/catalog/')) {
      const id = p.replace('/catalog/', '')
      const m = CATALOG_REGISTRY.find(x => x.id === id)
      if (m) return { group: m.group, title: m.title }
    }
    return { group: 'Phân hệ', title: p }
  }, [loc.pathname])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it => it.label.toLowerCase().includes(q) || (it.sub || '').toLowerCase().includes(q) || it.to.toLowerCase().includes(q))
  }

  const toggleGroup = (k) => setOpenGroups(p => ({ ...p, [k]: !p[k] }))
  const totalScreens = CATALOG_REGISTRY.length + REPORTS_CATALOG.length + CORE_GROUPS[0].items.length

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <div className="brand-mark">H</div>
          <div className="brand-info">
            <div className="brand-title">Hyundai Service Pro</div>
            <div className="brand-sub">Quản trị Xưởng Dịch vụ 3S</div>
          </div>
        </div>
        <div className="sidebar-search">
          <input
            placeholder={`Lọc nhanh (${totalScreens} màn hình)...`}
            value={navQuery}
            onChange={e => setNavQuery(e.target.value)}
          />
        </div>
        <nav className="sidebar-nav">
          {[...CORE_GROUPS, ...dynamicGroups].map(g => {
            const visible = filterItems(g.items)
            if (visible.length === 0) return null
            const isOpen = q ? true : Boolean(openGroups[g.key])
            return (
              <div key={g.key} className="nav-group">
                <button type="button" className="nav-group-btn" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </button>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <Icon name={it.icon || 'layers'} size={15} />
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <a href="/ser-ro.html" target="_blank" rel="noreferrer">Mẫu phiếu RO</a>
          <a href="/swagger" target="_blank" rel="noreferrer">API Docs</a>
          <button type="button" onClick={onLogout}>Đăng xuất</button>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <div className="breadcrumb">
              <span>{breadcrumb.group}</span>
              <span>/</span>
              <strong>{breadcrumb.title}</strong>
            </div>
            <span className="pill">{sess.userName} · {sess.dealerCode}</span>
          </div>
          <div className="topbar-right">
            <button type="button" className="cmd-trigger" onClick={() => setCmdOpen(true)} title="Tìm nhanh phân hệ & báo cáo (Ctrl+K)">
              <Icon name="search" size={14} />
              <span>Tìm nhanh...</span>
              <span className="kbd">Ctrl+K</span>
            </button>
            <span className="muted mono" style={{ fontSize: 11, maxWidth: 150, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }} title={apiText}>
              {apiText}
            </span>
            <NavLink to="/repair-orders" className="btn ghost sm">
              <Icon name="order" size={14} /> Lệnh SC
            </NavLink>
            <NavLink to="/inventory-stock" className="btn ghost sm">
              <Icon name="warehouse" size={14} /> Kho PT
            </NavLink>
            <NavLink to="/reports" className="btn sm">
              <Icon name="chart" size={14} /> {REPORTS_CATALOG.length} Báo cáo
            </NavLink>
          </div>
        </header>
        <main className="content-body">
          <Outlet />
        </main>
      </div>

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

  return (
    <Routes>
      <Route element={<Shell sess={sess} onLogout={() => { setSession(null); setSess(null) }} />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/repair-orders" element={<RepairOrdersPage />} />
        <Route path="/inventory-stock" element={<InventoryStockPage />} />
        <Route path="/appointments" element={<AppointmentsPage />} />
        <Route path="/customers-cars" element={<CustomersCarsPage />} />
        <Route path="/warranty" element={<WarrantyPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
