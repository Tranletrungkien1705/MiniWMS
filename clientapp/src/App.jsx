import React, { useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { Flash, Modal } from './components/UiKit'
import DashboardPage from './pages/DashboardPage'
import InvInPage from './pages/InvInPage'
import InvOutPage from './pages/InvOutPage'
import InvMoveOrdPage from './pages/InvMoveOrdPage'
import InvAuditPage from './pages/InvAuditPage'
import InventoryStockPage from './pages/InventoryStockPage'
import ReportsHubPage from './pages/ReportsHubPage'
import GenericModulePage from './pages/GenericModulePage'

const CORE_GROUPS = [
  {
    key: 'core',
    title: '1. Nghiệp vụ Kho Cốt lõi (Đa dòng & Popup)',
    items: [
      { to: '/', label: 'Tổng quan WMS', end: true },
      { to: '/inv-in', label: 'Phiếu Nhập kho (InvIn)' },
      { to: '/inv-out', label: 'Phiếu Xuất kho (InvOut)' },
      { to: '/move-ord', label: 'Chuyển kho (InvMoveOrd)' },
      { to: '/inv-audit', label: 'Kiểm kê kho (InvAudit)' },
      { to: '/stock', label: 'Tồn kho & Thẻ kho' },
      { to: '/reports', label: 'Trung tâm Báo cáo (Rpt*)', count: REPORTS_CATALOG.length },
    ]
  }
]

function LoginModal({ onClose, onLoggedIn }) {
  const [userCode, setUserCode] = useState('kien.nguyen@hyundai.vn')
  const [password, setPassword] = useState('Skycic@123')
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setBusy(true)
    try {
      const res = await api.login({ userCodeLogin: userCode.trim(), passwordLogin: password, rememberMe: true })
      const u = res.data || res
      localStorage.setItem('miniwms_user', JSON.stringify(u))
      onLoggedIn(u)
      onClose()
    } catch (ex) { setErr(ex.message) }
    finally { setBusy(false) }
  }

  return (
    <Modal
      title="Đăng nhập Hệ thống MiniWMS (Sys_User)"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="wms-login-form" className="btn" disabled={busy}>
            {busy ? 'Đang xác thực...' : 'Đăng nhập'}
          </button>
        </>
      }
    >
      <form id="wms-login-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div style={{ marginBottom: 10 }}>
          <label>Tài khoản (UserCode / Email)</label>
          <input value={userCode} onChange={e => setUserCode(e.target.value)} required autoFocus />
        </div>
        <div style={{ marginBottom: 10 }}>
          <label>Mật khẩu</label>
          <input type="password" value={password} onChange={e => setPassword(e.target.value)} required />
        </div>
        <div className="muted" style={{ fontSize: 12 }}>
          Tài khoản mặc định: <span className="mono">kien.nguyen@hyundai.vn</span> / <span className="mono">Skycic@123</span>
        </div>
      </form>
    </Modal>
  )
}

function Shell() {
  const [navQuery, setNavQuery] = useState('')
  const [openGroups, setOpenGroups] = useState({
    core: true,
    '2. Nghiệp vụ Kho mở rộng': true,
    '3. Danh mục Kho & Hàng hóa': true,
    '4. Danh mục Địa lý & Hệ thống': false,
    '5. Quản trị & Phân quyền (Sys)': false,
  })
  const [user, setUser] = useState(() => {
    try { return JSON.parse(localStorage.getItem('miniwms_user') || 'null') } catch { return null }
  })
  const [showLogin, setShowLogin] = useState(false)
  const loc = useLocation()

  const dynamicGroups = useMemo(() => {
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    return Array.from(map.entries()).map(([title, items]) => ({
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

  const logout = () => {
    localStorage.removeItem('miniwms_user')
    setUser(null)
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <h1>MiniWMS</h1>
          <span>React SPA</span>
        </div>
        <div className="sidebar-search">
          <input
            placeholder="Tìm nhanh phân hệ WMS..."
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
          <a href="/Legacy">Chế độ Razor cũ</a>
          {user ? (
            <button type="button" onClick={logout}>Đăng xuất</button>
          ) : (
            <button type="button" onClick={() => setShowLogin(true)}>Đăng nhập</button>
          )}
        </div>
      </aside>

      <div className="main-col">
        <header className="topbar">
          <div className="topbar-title">
            <span>Hệ thống Quản trị Kho Thông minh MiniWMS</span>
            <span className="pill">{loc.pathname}</span>
          </div>
          <div className="topbar-actions">
            <NavLink to="/inv-in" className="btn ghost sm">+ Nhập kho</NavLink>
            <NavLink to="/inv-out" className="btn ghost sm">+ Xuất kho</NavLink>
            <NavLink to="/stock" className="btn ghost sm">Tồn kho</NavLink>
            <NavLink to="/reports" className="btn sm">{REPORTS_CATALOG.length} Báo cáo</NavLink>
            {user ? (
              <span className="pill" title={user.userCode}>👤 {user.userName || user.userCode}</span>
            ) : (
              <button type="button" className="btn gray sm" onClick={() => setShowLogin(true)}>Đăng nhập</button>
            )}
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>

      {showLogin && <LoginModal onClose={() => setShowLogin(false)} onLoggedIn={setUser} />}
    </div>
  )
}

export default function App() {
  return (
    <Routes>
      <Route element={<Shell />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/inv-in" element={<InvInPage />} />
        <Route path="/inv-out" element={<InvOutPage />} />
        <Route path="/move-ord" element={<InvMoveOrdPage />} />
        <Route path="/inv-audit" element={<InvAuditPage />} />
        <Route path="/stock" element={<InventoryStockPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
