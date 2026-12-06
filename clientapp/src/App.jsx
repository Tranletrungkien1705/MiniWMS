/**
 * App.jsx — Khung ứng dụng điều hướng trung tâm SkyCIC WMS Pro.
 * Bao gồm: Sidebar phân hệ kèm Icon SVG, Topbar breadcrumb động,
 * Hộp tìm nhanh toàn cục Command Palette (Ctrl+K), và định tuyến toàn bộ phân hệ kho.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { Flash, Modal } from './components/UiKit'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import DashboardPage from './pages/DashboardPage'
import InvInPage from './pages/InvInPage'
import InvOutPage from './pages/InvOutPage'
import InvMoveOrdPage from './pages/InvMoveOrdPage'
import InvAuditPage from './pages/InvAuditPage'
import InventoryStockPage from './pages/InventoryStockPage'
import ReportsHubPage from './pages/ReportsHubPage'
import MediaLibraryPage from './pages/MediaLibraryPage'
import GenericModulePage from './pages/GenericModulePage'

const CORE_GROUPS = [
  {
    key: 'core',
    title: '1. Vận hành Kho Cốt lõi',
    items: [
      { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
      { to: '/inv-in', label: 'Phiếu Nhập kho', icon: 'in' },
      { to: '/inv-out', label: 'Phiếu Xuất kho', icon: 'out' },
      { to: '/move-ord', label: 'Điều chuyển kho', icon: 'truck' },
      { to: '/inv-audit', label: 'Kiểm kê định kỳ', icon: 'clipboard' },
      { to: '/stock', label: 'Tồn kho & Thẻ kho', icon: 'warehouse' },
      { to: '/media', label: 'Thư viện Chứng từ', icon: 'folder' },
      { to: '/reports', label: 'Báo cáo Quản trị', icon: 'chart', count: REPORTS_CATALOG.length },
    ]
  }
]

function groupIcon(title = '') {
  if (title.includes('Nghiệp vụ')) return 'layers'
  if (title.includes('Hàng hóa')) return 'warehouse'
  if (title.includes('Địa lý')) return 'settings'
  if (title.includes('Quản trị')) return 'shield'
  return 'order'
}

/**
 * Hộp thoại đăng nhập tài khoản vận hành kho (Sys_User).
 * @param {{ onClose: ()=>void, onLoggedIn: (u:any)=>void }} props
 * @returns {JSX.Element}
 */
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
      title="Đăng nhập Hệ thống SkyCIC WMS Pro"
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
          <label>Tài khoản (Email / Mã nhân viên)</label>
          <input value={userCode} onChange={e => setUserCode(e.target.value)} required autoFocus />
        </div>
        <div style={{ marginBottom: 10 }}>
          <label>Mật khẩu</label>
          <input type="password" value={password} onChange={e => setPassword(e.target.value)} required />
        </div>
        <div className="muted" style={{ fontSize: 12 }}>
          Tài khoản demo: <span className="mono">kien.nguyen@hyundai.vn</span> / <span className="mono">Skycic@123</span>
        </div>
      </form>
    </Modal>
  )
}

function Shell() {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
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
  const nav = useNavigate()

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      }
      if (e.key === 'Escape') setCmdOpen(false)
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
    return Array.from(map.entries()).map(([title, items]) => ({
      key: title,
      title,
      items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code, icon: groupIcon(title) }))
    }))
  }, [])

  const allNavItems = useMemo(() => {
    const list = []
    for (const g of [...CORE_GROUPS, ...dynamicGroups]) {
      for (const it of g.items) {
        list.push({ label: it.label, group: g.title, path: it.to, sub: it.sub })
      }
    }
    for (const r of REPORTS_CATALOG) {
      list.push({ label: `${r.title} (${r.code})`, group: 'Báo cáo Quản trị', path: '/reports' })
    }
    return list
  }, [dynamicGroups])

  const breadcrumb = useMemo(() => {
    const p = loc.pathname
    for (const g of [...CORE_GROUPS, ...dynamicGroups]) {
      const hit = g.items.find(it => it.to === p)
      if (hit) return { group: g.title, label: hit.label }
    }
    return { group: 'SkyCIC WMS Pro', label: 'Tổng quan Điều hành' }
  }, [loc.pathname, dynamicGroups])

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
          <div className="brand-mark">SW</div>
          <div className="brand-info">
            <div className="brand-title">SkyCIC WMS Pro</div>
            <div className="brand-sub">Quản trị Kho Vận Doanh nghiệp</div>
          </div>
        </div>
        <div className="sidebar-search">
          <input
            placeholder="Lọc nhanh phân hệ..."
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
                    <Icon name={it.icon || 'order'} size={15} />
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <a href="/Legacy">Giao diện Classic</a>
          {user ? (
            <button type="button" onClick={logout}>Đăng xuất</button>
          ) : (
            <button type="button" onClick={() => setShowLogin(true)}>Đăng nhập</button>
          )}
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <div className="breadcrumb">
              <span>{breadcrumb.group}</span>
              <span>/</span>
              <strong>{breadcrumb.label}</strong>
            </div>
          </div>
          <div className="topbar-right">
            <button type="button" className="cmd-trigger" onClick={() => setCmdOpen(true)}>
              <Icon name="search" size={14} />
              <span>Tìm nhanh chức năng...</span>
              <span className="kbd">Ctrl+K</span>
            </button>
            <NavLink to="/inv-in" className="btn ghost sm">+ Nhập kho</NavLink>
            <NavLink to="/inv-out" className="btn ghost sm">+ Xuất kho</NavLink>
            <NavLink to="/reports" className="btn sm">{REPORTS_CATALOG.length} Báo cáo</NavLink>
            {user ? (
              <span className="pill" title={user.userCode}>{user.userName || user.userCode}</span>
            ) : (
              <button type="button" className="btn gray sm" onClick={() => setShowLogin(true)}>Đăng nhập</button>
            )}
          </div>
        </header>
        <main className="content-body">
          <Outlet />
        </main>
      </div>

      <CommandPalette open={cmdOpen} onClose={() => setCmdOpen(false)} items={allNavItems} onNavigate={p => nav(p)} />
      {showLogin && <LoginModal onClose={() => setShowLogin(false)} onLoggedIn={setUser} />}
    </div>
  )
}

/**
 * Component gốc khai báo toàn bộ tuyến đường của SkyCIC WMS Pro.
 * @returns {JSX.Element}
 */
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
        <Route path="/media" element={<MediaLibraryPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
