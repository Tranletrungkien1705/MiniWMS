/**
 * App.jsx — Khung ứng dụng 2 tầng chuẩn eCore+ (SkyCIC WMS Pro).
 * - Top Navbar Emerald (56px) với 5 phân hệ cấp 1 + Ctrl+K + Cổng Khách hàng + Tài khoản.
 * - Left Sub-Sidebar trắng sạch (236px, thu gọn 58px) chỉ hiển thị menu con của phân hệ đang chọn.
 * - Giữ nguyên toàn bộ routes, modal đăng nhập và Command Palette.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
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

const INOUT_IDS = new Set(['inv-return-sup', 'inv-cus-return', 'inv-in-fg', 'inv-out-fg'])
const TRANSFER_IDS = new Set(['export-cross', 'cost-price-hist'])

function groupIcon(group = '', id = '') {
  if (id === 'warehouses' || id === 'mst-inventories') return 'warehouse'
  if (id === 'mst-products' || id === 'mst-product-groups') return 'layers'
  if (id === 'mst-customers' || id === 'sys-users' || id === 'sys-groups') return 'users'
  if (id === 'inv-in-types') return 'in'
  if (id === 'inv-out-types') return 'out'
  if (group.includes('Quản trị')) return 'shield'
  if (group.includes('Địa lý')) return 'settings'
  if (group.includes('Hàng hóa')) return 'warehouse'
  return 'layers'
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
  const [collapsed, setCollapsed] = useState(false)
  const [cmdOpen, setCmdOpen] = useState(false)
  const [user, setUser] = useState(() => {
    try { return JSON.parse(localStorage.getItem('miniwms_user') || 'null') } catch { return null }
  })
  const [showLogin, setShowLogin] = useState(false)
  const loc = useLocation()
  const nav = useNavigate()

  const topTabs = useMemo(() => {
    const byId = new Map(CATALOG_REGISTRY.map(m => [m.id, m]))
    const toItem = (m, overrideIcon) => ({
      to: `/catalog/${m.id}`,
      label: m.title,
      sub: m.code,
      icon: overrideIcon || groupIcon(m.group, m.id),
      section: m.group,
    })

    const inoutCatalog = ['inv-return-sup', 'inv-cus-return', 'inv-in-fg', 'inv-out-fg']
      .map(id => byId.get(id)).filter(Boolean)
      .map(m => toItem(m, m.id.includes('-in-') ? 'in' : m.id.includes('-out-') ? 'out' : 'layers'))

    const transferCatalog = ['export-cross', 'cost-price-hist']
      .map(id => byId.get(id)).filter(Boolean)
      .map(m => toItem(m, m.id === 'cost-price-hist' ? 'finance' : 'layers'))

    const masterCatalog = CATALOG_REGISTRY
      .filter(m => !INOUT_IDS.has(m.id) && !TRANSFER_IDS.has(m.id))
      .map(m => toItem(m))

    return [
      {
        key: 'overview',
        label: 'Tổng quan',
        icon: 'dashboard',
        defaultTo: '/',
        items: [
          { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true, section: 'Điều hành' },
          { to: '/stock', label: 'Tồn kho thực tế & Thẻ kho', icon: 'warehouse', section: 'Điều hành' },
        ]
      },
      {
        key: 'inout',
        label: 'Nhập & Xuất kho',
        icon: 'in',
        defaultTo: '/inv-in',
        items: [
          { to: '/inv-in', label: 'Phiếu Nhập kho', icon: 'in', section: 'Chứng từ chính' },
          { to: '/inv-out', label: 'Phiếu Xuất kho', icon: 'out', section: 'Chứng từ chính' },
          ...inoutCatalog.map(it => ({ ...it, section: 'Trả hàng & Thành phẩm' })),
        ]
      },
      {
        key: 'transfer',
        label: 'Điều chuyển & Kiểm kê',
        icon: 'truck',
        defaultTo: '/move-ord',
        items: [
          { to: '/move-ord', label: 'Chuyển kho nội bộ', icon: 'truck', section: 'Luân chuyển & Kiểm kê' },
          { to: '/inv-audit', label: 'Kiểm kê kho định kỳ', icon: 'clipboard', section: 'Luân chuyển & Kiểm kê' },
          ...transferCatalog.map(it => ({ ...it, section: 'Nghiệp vụ liên quan' })),
        ]
      },
      {
        key: 'catalog',
        label: 'Danh mục & Media',
        icon: 'layers',
        defaultTo: '/catalog/warehouses',
        items: [
          { to: '/media', label: 'Thư viện Media & Chứng từ', icon: 'folder', section: 'Media & Lưu trữ' },
          ...masterCatalog,
        ]
      },
      {
        key: 'reports',
        label: `Báo cáo (${REPORTS_CATALOG.length})`,
        icon: 'chart',
        defaultTo: '/reports',
        items: [
          { to: '/reports', label: `Trung tâm ${REPORTS_CATALOG.length} Báo cáo (Rpt_*)`, icon: 'chart', count: REPORTS_CATALOG.length, section: 'Báo cáo Quản trị' },
          { to: '/stock', label: 'Tồn kho & Thẻ kho', icon: 'warehouse', section: 'Báo cáo Quản trị' },
        ]
      }
    ]
  }, [])

  const findTabForPath = (pathname) => {
    const hit = topTabs.find(t => t.items.some(it => it.to === pathname))
    return hit ? hit.key : 'overview'
  }

  const [activeTab, setActiveTab] = useState(() => findTabForPath(loc.pathname))

  useEffect(() => {
    const current = topTabs.find(t => t.key === activeTab)
    const inCurrent = current?.items.some(it => it.to === loc.pathname)
    if (!inCurrent) {
      setActiveTab(findTabForPath(loc.pathname))
    }
  }, [loc.pathname, topTabs])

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

  const activeTabObj = useMemo(
    () => topTabs.find(t => t.key === activeTab) || topTabs[0],
    [topTabs, activeTab]
  )

  const allNavItems = useMemo(() => {
    const list = []
    const seen = new Set()
    for (const t of topTabs) {
      for (const it of t.items) {
        if (seen.has(it.to)) continue
        seen.add(it.to)
        list.push({ label: it.label, group: t.label, path: it.to, sub: it.sub })
      }
    }
    for (const r of REPORTS_CATALOG) {
      list.push({ label: `${r.title} (${r.code})`, group: `Báo cáo (${REPORTS_CATALOG.length})`, path: '/reports' })
    }
    return list
  }, [topTabs])

  const breadcrumb = useMemo(() => {
    const hit = activeTabObj.items.find(it => it.to === loc.pathname)
    if (hit) return { group: activeTabObj.label, label: hit.label }
    for (const t of topTabs) {
      const anyHit = t.items.find(it => it.to === loc.pathname)
      if (anyHit) return { group: t.label, label: anyHit.label }
    }
    return { group: 'SkyCIC WMS Pro', label: 'Tổng quan Điều hành' }
  }, [loc.pathname, activeTabObj, topTabs])

  const visibleSubItems = useMemo(() => {
    const q = navQuery.trim().toLowerCase()
    if (!q) return activeTabObj.items
    return activeTabObj.items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }, [activeTabObj, navQuery])

  const handleSelectTopTab = (tab) => {
    setActiveTab(tab.key)
    setNavQuery('')
    if (!tab.items.some(it => it.to === loc.pathname)) {
      nav(tab.defaultTo)
    }
  }

  const logout = () => {
    localStorage.removeItem('miniwms_user')
    setUser(null)
  }

  let lastSection = ''

  return (
    <div className="ecore-shell">
      <header className="ecore-topbar">
        <Link to="/" className="ecore-brand" onClick={() => setActiveTab('overview')}>
          <div className="ecore-brand-mark">SW</div>
          <div>
            <div className="ecore-brand-name">SkyCIC WMS Pro</div>
            <div className="ecore-brand-sub">Emerald Logistics Cloud</div>
          </div>
        </Link>

        <nav className="ecore-top-tabs" aria-label="Phân hệ chính">
          {topTabs.map(tab => (
            <button
              key={tab.key}
              type="button"
              className={`ecore-top-tab ${activeTabObj.key === tab.key ? 'active' : ''}`}
              onClick={() => handleSelectTopTab(tab)}
            >
              <Icon name={tab.icon} size={15} />
              <span>{tab.label}</span>
            </button>
          ))}
        </nav>

        <div className="ecore-top-right">
          <button type="button" className="ecore-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="ecore-kbd">Ctrl+K</span>
          </button>
          <a
            href="https://minisso.onrender.com/customer"
            target="_blank"
            rel="noopener noreferrer"
            className="ecore-top-btn"
          >
            <Icon name="users" size={14} />
            <span>Cổng Khách hàng</span>
          </a>
          {user ? (
            <button type="button" className="ecore-top-btn" onClick={logout} title={`${user.userName || user.userCode} — Nhấn để đăng xuất`}>
              <span>{user.userName || user.userCode}</span>
              <span className="ecore-kbd">Thoát</span>
            </button>
          ) : (
            <button type="button" className="ecore-top-btn" onClick={() => setShowLogin(true)}>
              Đăng nhập
            </button>
          )}
        </div>
      </header>

      <div className="ecore-body">
        <aside className={`ecore-sidebar ${collapsed ? 'collapsed' : ''}`}>
          <div className="ecore-sidebar-head">
            <span className="ecore-sidebar-title">{activeTabObj.label}</span>
            <button
              type="button"
              className="ecore-collapse-btn"
              onClick={() => setCollapsed(v => !v)}
              title={collapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
              aria-label={collapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
            >
              {collapsed ? '»' : '«'}
            </button>
          </div>

          <div className="ecore-sidebar-search">
            <input
              placeholder="Lọc nhanh mục..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="ecore-subnav" aria-label="Chức năng phân hệ">
            {visibleSubItems.length === 0 && (
              <div className="muted center" style={{ padding: '14px 8px' }}>Không tìm thấy mục phù hợp.</div>
            )}
            {visibleSubItems.map(it => {
              const showSection = it.section && it.section !== lastSection && activeTabObj.items.length > 5
              if (it.section) lastSection = it.section
              return (
                <React.Fragment key={it.to}>
                  {showSection && <div className="ecore-subnav-group">{it.section}</div>}
                  <NavLink
                    to={it.to}
                    end={it.end}
                    title={it.label}
                    className={({ isActive }) => `ecore-sublink ${isActive ? 'active' : ''}`}
                  >
                    <Icon name={it.icon || 'order'} size={15} />
                    <span className="ecore-sublink-label">{it.label}</span>
                    {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                  </NavLink>
                </React.Fragment>
              )
            })}
          </nav>

          <div className="ecore-sidebar-foot">
            <a href="/Legacy">Giao diện Classic</a>
            <span>{activeTabObj.items.length} mục</span>
          </div>
        </aside>

        <div className="ecore-main">
          <div className="ecore-subbar">
            <div className="breadcrumb">
              <span>{breadcrumb.group}</span>
              <span>/</span>
              <strong>{breadcrumb.label}</strong>
            </div>
            <div className="row">
              <NavLink to="/inv-in" className="btn ghost sm">+ Nhập kho</NavLink>
              <NavLink to="/inv-out" className="btn ghost sm">+ Xuất kho</NavLink>
              <NavLink to="/reports" className="btn sm">{REPORTS_CATALOG.length} Báo cáo</NavLink>
            </div>
          </div>

          <main className="content-body">
            <Outlet />
          </main>
        </div>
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
