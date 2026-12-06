import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation } from 'react-router-dom'
import { getSession, lastApi, setSession } from './api'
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
    title: '1. Nghiệp vụ Xưởng Cốt lõi (Đa dòng & Popup)',
    items: [
      { to: '/', label: 'Tổng quan Xưởng (Dashboard)', end: true },
      { to: '/repair-orders', label: 'Lệnh sửa chữa (Ser_RO)' },
      { to: '/inventory-stock', label: 'Nhập / Xuất kho & Phụ tùng' },
      { to: '/appointments', label: 'Đặt hẹn Dịch vụ (Ser_App)' },
      { to: '/customers-cars', label: 'Khách hàng & Xe (CustomerCar)' },
      { to: '/warranty', label: 'Bảo hành (WarrantyReport)' },
      { to: '/reports', label: 'Trung tâm Báo cáo (SerRpt*)', count: REPORTS_CATALOG.length },
    ]
  }
]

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
        <div className="row" style={{ marginBottom: 10 }}>
          <span className="pill">MiniService React SPA</span>
          <span className="pill" style={{ background: '#dcfce7', color: '#166534' }}>162+ Phân hệ &amp; Báo cáo</span>
        </div>
        <h2>Đăng nhập Cổng Xưởng Dịch vụ</h2>
        <p className="muted" style={{ marginTop: 0, marginBottom: 18 }}>
          Chọn tài khoản vận hành và Mã Đại lý làm việc để vào hệ thống quản trị sửa chữa ô tô.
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
              <option value="admin">Quản trị xưởng / CVDV (Admin)</option>
              <option value="dealer">Cố vấn dịch vụ Đại lý (DL)</option>
              <option value="hq">Nhà phân phối / Hãng (HQ)</option>
            </select>
          </div>
          <button type="submit" className="btn" style={{ marginTop: 6, padding: '10px 14px', fontSize: 14 }}>
            Đăng nhập vào hệ thống →
          </button>
        </form>
      </div>
    </div>
  )
}

function Shell({ sess, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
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

  useEffect(() => {
    const t = setInterval(() => setApiText(lastApi.path), 500)
    return () => clearInterval(t)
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
        items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code }))
      }))
  }, [])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it => it.label.toLowerCase().includes(q) || (it.sub || '').toLowerCase().includes(q) || it.to.toLowerCase().includes(q))
  }

  const toggleGroup = (k) => setOpenGroups(p => ({ ...p, [k]: !p[k] }))

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <h1>MiniService</h1>
          <span>React SPA</span>
        </div>
        <div className="sidebar-search">
          <input
            placeholder={`Tìm nhanh (${CATALOG_REGISTRY.length + REPORTS_CATALOG.length + 6} màn)...`}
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
              <div key={g.key}>
                <div className="nav-group-title" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </div>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="cnt">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <a href="/ser-ro.html" target="_blank" rel="noreferrer">UI 1:1 Cũ</a>
          <a href="/swagger" target="_blank" rel="noreferrer">Swagger</a>
          <button type="button" onClick={onLogout}>Đăng xuất</button>
        </div>
      </aside>

      <div className="main-col">
        <header className="topbar">
          <div className="topbar-title">
            <span>Quản trị Xưởng Dịch vụ Ô tô MiniService</span>
            <span className="pill">{sess.userName} · {sess.dealerCode}</span>
            <span className="pill" style={{ background: '#f1f5f9', color: '#475569' }}>{loc.pathname}</span>
          </div>
          <div className="topbar-actions">
            <span className="muted mono" style={{ fontSize: 11.5, maxWidth: 260, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }} title={apiText}>
              {apiText}
            </span>
            <NavLink to="/repair-orders" className="btn ghost sm">+ Lệnh SC (RO)</NavLink>
            <NavLink to="/inventory-stock" className="btn ghost sm">Nhập/Xuất kho</NavLink>
            <NavLink to="/reports" className="btn sm">{REPORTS_CATALOG.length} Báo cáo</NavLink>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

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
