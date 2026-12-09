/**
 * App.jsx — Khung ứng dụng Single Collapsible Sidebar của SkyCIC WMS Pro.
 * - Top Navbar Emerald (56px) gọn sạch với Breadcrumb Ngữ cảnh + Ctrl+K + Đăng nhập MiniSSO.
 * - Single Left Sidebar trắng sạch (256px, thu gọn 58px) chứa toàn bộ nhóm nghiệp vụ & Master + Mobile Drawer.
 * - Một cặp nút Xuất Excel (.xlsx) & In / Tải PDF theo ngữ cảnh màn hình hiện tại (VinaPageExportContext).
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { Flash, Modal } from './components/UiKit'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { VinaCopilotDrawer, VinaPageExportProvider, useVinaPageExportContext } from './vinacore-ui/index.js'
import DashboardPage from './pages/DashboardPage'
import InvInPage from './pages/InvInPage'
import InvOutPage from './pages/InvOutPage'
import InvMoveOrdPage from './pages/InvMoveOrdPage'
import InvAuditPage from './pages/InvAuditPage'
import InventoryStockPage from './pages/InventoryStockPage'
import ReportsHubPage from './pages/ReportsHubPage'
import MediaLibraryPage from './pages/MediaLibraryPage'
import GenericModulePage from './pages/GenericModulePage'
import AllScreensPage from './pages/AllScreensPage'
import WmsExecutionPage from './pages/WmsExecutionPage'
import InvFTempPrintPage from './pages/InvFTempPrintPage'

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
 * Hộp thoại đăng nhập (ưu tiên MiniSSO tập trung, kèm tùy chọn tài khoản demo nội bộ — không chứa NĐ 13).
 * @param {{ session: any, onStartSsoLogin: ()=>void, onClose: ()=>void, onLoggedIn: (u:any)=>void }} props
 * @returns {JSX.Element}
 */
function LoginModal({ session, onStartSsoLogin, onClose, onLoggedIn }) {
  const [userCode, setUserCode] = useState('kien.nguyen@hyundai.vn')
  const [password, setPassword] = useState('Skycic@123')
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')

  const ssoRegisterUrl = session?.ssoRegisterUrl || 'https://minisso.onrender.com/register'

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    setBusy(true)
    try {
      const res = await api.login({ userCodeLogin: userCode.trim(), passwordLogin: password, rememberMe: true })
      const rawData = res.data || res
      const u = { ...rawData, roles: res.roles || rawData.roles || ['Thủ kho'] }
      localStorage.setItem('miniwms_user', JSON.stringify(u))
      onLoggedIn(u)
      onClose()
    } catch (ex) { setErr(ex.message) }
    finally { setBusy(false) }
  }

  return (
    <Modal
      title="Đăng nhập SkyCIC WMS Pro"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="wms-login-form" className="btn ghost" disabled={busy}>
            {busy ? 'Đang xác thực...' : 'Đăng nhập tài khoản nội bộ'}
          </button>
        </>
      }
    >
      <div style={{ padding: '12px 14px', borderRadius: 10, background: 'var(--brand-soft)', border: '1px solid var(--brand-border)', marginBottom: 14 }}>
        <div style={{ fontWeight: 700, fontSize: 13.5, color: 'var(--brand)', marginBottom: 6 }}>
          Đăng nhập Tập trung Hệ sinh thái VinaCore (MiniSSO OIDC)
        </div>
        <div className="muted" style={{ marginBottom: 10 }}>
          Khuyến nghị sử dụng tài khoản MiniSSO để đồng bộ phiên và quyền hạn trên toàn bộ 39 ứng dụng.
        </div>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
          <button type="button" className="btn sm" onClick={onStartSsoLogin}>
            Đăng nhập tập trung qua MiniSSO
          </button>
          <a href={ssoRegisterUrl} className="btn ghost sm" style={{ textDecoration: 'none' }}>
            Đăng ký tài khoản mới
          </a>
        </div>
      </div>

      <form id="wms-login-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div style={{ marginBottom: 10 }}>
          <label>Tài khoản nội bộ (Email / Mã nhân viên)</label>
          <input value={userCode} onChange={e => setUserCode(e.target.value)} required autoFocus />
        </div>
        <div style={{ marginBottom: 10 }}>
          <label>Mật khẩu</label>
          <input type="password" value={password} onChange={e => setPassword(e.target.value)} required />
        </div>
        <div className="muted" style={{ fontSize: 12 }}>
          Tài khoản demo nội bộ: <span className="mono">kien.nguyen@hyundai.vn</span> (Admin) / <span className="mono">lan.tran@hyundai.vn</span> (Thủ kho) · Mật khẩu: <span className="mono">Skycic@123</span>
        </div>
      </form>
    </Modal>
  )
}

function SessionModal({ session, onClose, onLogout }) {
  const ssoAuthority = session?.ssoAuthority || 'https://minisso.onrender.com'
  return (
    <Modal
      title="Tài khoản & Tổ chức (MiniSSO Tập trung)"
      onClose={onClose}
      footer={
        <>
          <a href={`${ssoAuthority}/privacy-consent`} target="_blank" rel="noreferrer" className="btn ghost sm" style={{ textDecoration: 'none' }}>
            Quản trị tài khoản &amp; NĐ 13
          </a>
          <button type="button" className="btn danger sm" onClick={() => { onClose(); onLogout() }}>
            Đăng xuất SSO
          </button>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </>
      }
    >
      <div className="dl">
        <div className="dl-item"><span className="k">Tổ chức (Tenant)</span><span className="v"><b>{session?.tenant || 'VinaCore'}</b></span></div>
        <div className="dl-item"><span className="k">Người dùng</span><span className="v">{session?.name || '—'}</span></div>
        <div className="dl-item"><span className="k">Email</span><span className="v">{session?.email || '—'}</span></div>
        <div className="dl-item"><span className="k">Vai trò</span><span className="v mono">{(session?.roles || []).join(', ') || 'User'}</span></div>
      </div>
    </Modal>
  )
}

function Shell() {
  const [navQuery, setNavQuery] = useState('')
  const [collapsed, setCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [closedGroups, setClosedGroups] = useState({})
  const [cmdOpen, setCmdOpen] = useState(false)
  const [session, setSession] = useState({
    authenticated: false,
    checked: false,
    name: null,
    email: null,
    tenant: null,
    roles: [],
    ssoAuthority: 'https://minisso.onrender.com',
    ssoLoginUrl: '/api/auth/sso/login',
    ssoRegisterUrl: 'https://minisso.onrender.com/register',
    ssoPortalUrl: 'https://minisso.onrender.com/portal',
  })
  const [user, setUser] = useState(() => {
    try { return JSON.parse(localStorage.getItem('miniwms_user') || 'null') } catch { return null }
  })
  const [showLogin, setShowLogin] = useState(false)
  const [showSessionModal, setShowSessionModal] = useState(false)
  const [flashMsg, setFlashMsg] = useState(null)
  const [exportBusy, setExportBusy] = useState('')
  const { exportConfig } = useVinaPageExportContext()
  const loc = useLocation()
  const nav = useNavigate()

  const flash = useCallback((ok, text) => {
    setFlashMsg({ ok, text })
    setTimeout(() => setFlashMsg(cur => (cur?.text === text ? null : cur)), 5500)
  }, [])

  const startSsoLogin = useCallback(() => {
    const returnTo = `${window.location.pathname}${window.location.search}${window.location.hash}`
    const base = session?.ssoLoginUrl || '/api/auth/sso/login'
    window.location.assign(`${base}?returnTo=${encodeURIComponent(returnTo)}`)
  }, [session?.ssoLoginUrl])

  useEffect(() => {
    const params = new URLSearchParams(window.location.search)
    const ssoErr = params.get('sso_error')
    if (ssoErr) {
      flash(false, `Đăng nhập tập trung MiniSSO chưa hoàn tất (${ssoErr}). Vui lòng bấm Đăng nhập MiniSSO để thử lại.`)
      params.delete('sso_error')
      const clean = `${window.location.pathname}${params.toString() ? `?${params}` : ''}${window.location.hash}`
      window.history.replaceState({}, '', clean)
    }
  }, [flash])

  useEffect(() => {
    fetch('/api/auth/session', { credentials: 'same-origin' })
      .then(r => (r.ok ? r.json() : null))
      .then(data => {
        if (data) setSession(prev => ({ ...prev, ...data, checked: true }))
        else setSession(prev => ({ ...prev, checked: true }))
      })
      .catch(() => setSession(prev => ({ ...prev, checked: true })))
  }, [])

  const navGroups = useMemo(() => {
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
        label: 'Luồng Kho (4 Tầng)',
        icon: 'dashboard',
        defaultTo: '/',
        items: [
          { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true, section: 'Tầng 1 · Đầu vào PO & Nhập kho (B1–B2)' },
          { to: '/inv-in', label: 'B1. Kế hoạch PO & Phiếu Nhập', icon: 'in', section: 'Tầng 1 · Đầu vào PO & Nhập kho (B1–B2)' },
          { to: '/execution?tab=putaway', label: 'B2. KCS & Cất hàng Bin Putaway', icon: 'warehouse', section: 'Tầng 1 · Đầu vào PO & Nhập kho (B1–B2)' },
          { to: '/catalog/inv-return-sup', label: 'Trả hàng Nhà cung cấp', icon: 'out', section: 'Tầng 1 · Đầu vào PO & Nhập kho (B1–B2)' },

          { to: '/stock', label: 'B3. Tồn kho Thực tế & Thẻ kho', icon: 'warehouse', section: 'Tầng 2 · FEFO, Chuyển kho & Wave (B3–B4)' },
          { to: '/execution?tab=fefo', label: 'B3. Phân bổ FEFO & Giữ chỗ', icon: 'layers', section: 'Tầng 2 · FEFO, Chuyển kho & Wave (B3–B4)' },
          { to: '/move-ord', label: 'B3. Lệnh Chuyển kho Nội bộ', icon: 'truck', section: 'Tầng 2 · FEFO, Chuyển kho & Wave (B3–B4)' },
          { to: '/execution?tab=wave', label: 'B4. Wave Soạn & Lấy hàng', icon: 'order', section: 'Tầng 2 · FEFO, Chuyển kho & Wave (B3–B4)' },

          { to: '/inv-out', label: 'B5. Đóng gói Carton & Xuất kho', icon: 'out', section: 'Tầng 3 · Xuất kho, Kiểm kê & Giá vốn (B5–B6)' },
          { to: '/inv-audit', label: 'B6. Kiểm kê Kho Định kỳ', icon: 'clipboard', section: 'Tầng 3 · Xuất kho, Kiểm kê & Giá vốn (B5–B6)' },
          { to: '/execution?tab=cycle', label: 'B6. Duyệt Chênh lệch Cycle-Count', icon: 'shield', section: 'Tầng 3 · Xuất kho, Kiểm kê & Giá vốn (B5–B6)' },
          { to: '/catalog/cost-price-hist', label: 'B6. Định giá vốn Bình quân', icon: 'finance', section: 'Tầng 3 · Xuất kho, Kiểm kê & Giá vốn (B5–B6)' },
          { to: '/inv-temp-print', label: 'Mẫu in Kho (InvF_TempPrint)', icon: 'printer', section: 'Tầng 3 · Xuất kho, Kiểm kê & Giá vốn (B5–B6)' },

          { to: '/reports', label: `B7. ${REPORTS_CATALOG.length} Báo cáo NXT`, icon: 'chart', count: REPORTS_CATALOG.length, section: 'Tầng 4 · Báo cáo BI & Master (B7)' },
          { to: '/execution?tab=bi', label: 'B7. BI Tuổi tồn & ABC-XYZ', icon: 'finance', section: 'Tầng 4 · Báo cáo BI & Master (B7)' },
          { to: '/catalog/mst-products', label: 'Danh mục Master Hàng hóa', icon: 'layers', section: 'Tầng 4 · Báo cáo BI & Master (B7)' },
          { to: '/all-screens', label: 'Tất cả Màn hình 1:1', icon: 'layers', count: 185, section: 'Tầng 4 · Báo cáo BI & Master (B7)' },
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
          { to: '/inv-temp-print', label: 'Mẫu in Kho (InvF_TempPrint)', icon: 'printer', section: 'Mẫu in & Máy chủ' },
          ...inoutCatalog.map(it => ({ ...it, section: 'Trả hàng & Thành phẩm' })),
        ]
      },
      {
        key: 'transfer',
        label: 'Điều hành & Kiểm kê',
        icon: 'truck',
        defaultTo: '/execution',
        items: [
          { to: '/execution', label: 'FEFO, Putaway, Cycle & Wave', icon: 'truck', section: 'Thực thi Kho Enterprise' },
          { to: '/move-ord', label: 'Chuyển kho nội bộ', icon: 'truck', section: 'Luân chuyển & Kiểm kê' },
          { to: '/inv-audit', label: 'Kiểm kê kho định kỳ', icon: 'clipboard', section: 'Luân chuyển & Kiểm kê' },
          { to: '/inv-temp-print', label: 'Mẫu in & Máy chủ Server', icon: 'printer', section: 'In ấn & Đồng bộ' },
          ...transferCatalog.map(it => ({ ...it, section: 'Nghiệp vụ liên quan' })),
        ]
      },
      {
        key: 'catalog',
        label: 'Danh mục Master',
        icon: 'layers',
        defaultTo: '/catalog/mst-products',
        items: [
          { to: '/all-screens', label: 'Tất cả Màn hình 1:1', icon: 'layers', count: 185, section: 'Tổng hợp 1:1 & Media' },
          { to: '/media', label: 'Thư viện Media & Chứng từ', icon: 'folder', section: 'Tổng hợp 1:1 & Media' },
          ...masterCatalog,
        ]
      },
      {
        key: 'reports',
        label: `Báo cáo (${REPORTS_CATALOG.length})`,
        icon: 'chart',
        defaultTo: '/reports',
        items: [
          { to: '/reports', label: `Trung tâm ${REPORTS_CATALOG.length} Báo cáo`, icon: 'chart', count: REPORTS_CATALOG.length, section: 'Báo cáo Quản trị' },
          { to: '/execution', label: 'BI Tuổi tồn FEFO & Vòng quay', icon: 'finance', section: 'Báo cáo Quản trị' },
          { to: '/stock', label: 'Tồn kho & Thẻ kho', icon: 'warehouse', section: 'Báo cáo Quản trị' },
        ]
      }
    ]
  }, [])

  const matchesItem = (it) => {
    const [p, qStr] = it.to.split('?')
    if (qStr) return loc.pathname === p && loc.search === `?${qStr}`
    if (p === '/') return loc.pathname === '/'
    return loc.pathname === p && !navGroups.some(g => g.items.some(x => x.to === `${loc.pathname}${loc.search}`))
  }

  useEffect(() => {
    setMobileNavOpen(false)
  }, [loc.pathname, loc.search])

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      }
      if (e.key === 'Escape') {
        setCmdOpen(false)
        setMobileNavOpen(false)
        setShowSessionModal(false)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  const allNavItems = useMemo(() => {
    const list = []
    const seen = new Set()
    for (const g of navGroups) {
      for (const it of g.items) {
        if (seen.has(it.to)) continue
        seen.add(it.to)
        list.push({ label: it.label, group: g.label, path: it.to, sub: it.sub })
      }
    }
    for (const r of REPORTS_CATALOG) {
      list.push({ label: `${r.title} (${r.code})`, group: `Báo cáo (${REPORTS_CATALOG.length})`, path: '/reports' })
    }
    return list
  }, [navGroups])

  const breadcrumb = useMemo(() => {
    const full = `${loc.pathname}${loc.search || ''}`
    for (const g of navGroups) {
      const hit = g.items.find(it => it.to === full) || g.items.find(it => it.to.split('?')[0] === loc.pathname)
      if (hit) return { group: g.label, label: hit.label }
    }
    return { group: 'SkyCIC WMS Pro', label: 'Tổng quan Điều hành' }
  }, [loc.pathname, loc.search, navGroups])

  const totalSidebarItems = useMemo(
    () => navGroups.reduce((s, g) => s + g.items.length, 0),
    [navGroups]
  )

  const handleLogout = async () => {
    localStorage.removeItem('miniwms_user')
    setUser(null)
    fetch('/api/v1/account/logout', { method: 'POST', credentials: 'same-origin' }).catch(() => {})
    let ssoLogoutUrl = null
    if (session?.authenticated) {
      try {
        const res = await fetch('/api/auth/logout', { method: 'POST', credentials: 'same-origin' })
        const data = await res.json().catch(() => ({}))
        ssoLogoutUrl = data?.ssoLogoutUrl || null
      } catch {}
    }
    setSession(prev => ({ ...prev, authenticated: false, checked: true, name: null, email: null, tenant: null, roles: [] }))
    if (ssoLogoutUrl) {
      window.location.assign(ssoLogoutUrl)
    } else {
      flash(true, 'Đã đăng xuất khỏi phiên làm việc.')
    }
  }

  const handleScreenExport = async (kind) => {
    if (exportBusy) return
    const handler = kind === 'xlsx' ? exportConfig?.onExportExcel : exportConfig?.onExportPdf
    if (!handler) {
      flash(false, `Màn hình "${breadcrumb.label}" chưa sẵn sàng xuất ${kind.toUpperCase()}. Vui lòng thử lại sau giây lát.`)
      return
    }
    setExportBusy(kind)
    try {
      await handler()
      flash(true, `Đã xuất ${kind === 'xlsx' ? 'Excel (.xlsx)' : 'PDF (.pdf)'} cho màn hình: ${exportConfig?.title || breadcrumb.label}.`)
    } catch (e) {
      flash(false, e?.message || 'Xuất tệp thất bại.')
    } finally {
      setExportBusy('')
    }
  }

  const toggleGroup = (key) => {
    setClosedGroups(prev => ({ ...prev, [key]: !prev[key] }))
  }

  const activeUserLabel = session?.authenticated
    ? `${session.tenant ? `[${session.tenant}] ` : ''}${session.name || session.email || 'Tài khoản'}`
    : (user ? (user.userName || user.userCode) : null)

  const activeRoleLabel = session?.authenticated
    ? ((session.roles || []).join(', ') || 'Thủ kho')
    : (user ? (user.roles?.join(', ') || 'Thủ kho') : 'Guest (Đăng nhập để dùng đầy đủ)')

  const ssoPortalUrl = session?.ssoPortalUrl || 'https://minisso.onrender.com/portal'

  return (
    <div className="wms-shell">
      <header className="wms-topbar">
        <button
          type="button"
          className="vc-hamburger-btn"
          onClick={() => setMobileNavOpen(v => !v)}
          aria-label="Mở menu điều hướng"
          aria-expanded={mobileNavOpen}
        >
          ☰
        </button>
        <Link to="/" className="wms-brand" onClick={() => setMobileNavOpen(false)}>
          <div className="wms-brand-mark">SW</div>
          <div>
            <div className="wms-brand-name">SkyCIC WMS Pro</div>
            <div className="wms-brand-sub">Quản trị Kho Vận Doanh nghiệp</div>
          </div>
        </Link>

        <div className="wms-top-context">
          <span className="wms-top-crumb-group">{breadcrumb.group}</span>
          <span style={{ color: 'rgba(255,255,255,0.45)' }}>/</span>
          <span className="wms-top-crumb-label">{breadcrumb.label}</span>
        </div>

        <div className="wms-top-right">
          <button type="button" className="wms-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="wms-kbd">Ctrl+K</span>
          </button>
          <a
            href={ssoPortalUrl}
            target="_blank"
            rel="noopener noreferrer"
            className="wms-top-btn"
          >
            <Icon name="users" size={14} />
            <span>Cổng VinaCore</span>
          </a>
          {activeUserLabel ? (
            <>
              <button
                type="button"
                className="wms-top-btn"
                onClick={() => (session?.authenticated ? setShowSessionModal(true) : setShowLogin(true))}
                title={activeUserLabel}
              >
                <span>{activeUserLabel}</span>
              </button>
              <button type="button" className="wms-top-btn" onClick={handleLogout}>
                <span>Đăng xuất</span>
              </button>
            </>
          ) : (
            <>
              <button type="button" className="wms-top-btn" onClick={startSsoLogin}>
                <span>Đăng nhập MiniSSO</span>
              </button>
              <button type="button" className="wms-top-btn" onClick={() => setShowLogin(true)}>
                <span>Demo</span>
              </button>
            </>
          )}
        </div>
      </header>

      <div className="wms-body">
        {mobileNavOpen && (
          <div
            className="mobile-nav-backdrop vc-mobile-backdrop"
            onClick={() => setMobileNavOpen(false)}
            aria-hidden="true"
          />
        )}
        <aside className={`wms-sidebar ${collapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`}>
          <div className="wms-sidebar-head">
            <span className="wms-sidebar-title">Điều hướng Kho &amp; Master</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                className="wms-collapse-btn"
                onClick={() => setCollapsed(v => !v)}
                title={collapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
                aria-label={collapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
              >
                {collapsed ? '»' : '«'}
              </button>
              <button
                type="button"
                className="vc-sidebar-close"
                onClick={() => setMobileNavOpen(false)}
                aria-label="Đóng menu"
                style={{ background: '#f1f5f9', color: '#0f172a', border: '1px solid var(--border)' }}
              >
                ✕
              </button>
            </div>
          </div>

          <div className="wms-sidebar-search">
            <input
              placeholder="Lọc màn hình & Master..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="wms-subnav" aria-label="Điều hướng toàn hệ thống">
            {navGroups.map(group => {
              const kw = navQuery.trim().toLowerCase()
              const visibleItems = kw
                ? group.items.filter(it =>
                    it.label.toLowerCase().includes(kw) ||
                    (it.sub || '').toLowerCase().includes(kw) ||
                    it.to.toLowerCase().includes(kw) ||
                    group.label.toLowerCase().includes(kw)
                  )
                : group.items
              if (visibleItems.length === 0) return null
              const isOpen = kw ? true : !closedGroups[group.key]
              let groupLastSection = ''
              return (
                <div key={group.key}>
                  <button
                    type="button"
                    className="wms-sidebar-group-btn"
                    onClick={() => toggleGroup(group.key)}
                    aria-expanded={isOpen}
                  >
                    <span>{group.label} ({visibleItems.length})</span>
                    <span>{isOpen ? '▾' : '▸'}</span>
                  </button>
                  {(isOpen || collapsed) && visibleItems.map(it => {
                    const showSection = it.section && it.section !== groupLastSection && !collapsed
                    if (it.section) groupLastSection = it.section
                    return (
                      <React.Fragment key={`${group.key}::${it.to}`}>
                        {showSection && <div className="wms-subnav-group">{it.section}</div>}
                        <NavLink
                          to={it.to}
                          end={it.end}
                          title={it.label}
                          onClick={() => setMobileNavOpen(false)}
                          className={() => `wms-sublink ${matchesItem(it) ? 'active' : ''}`}
                        >
                          <Icon name={it.icon || 'order'} size={15} />
                          <span className="wms-sublink-label">{it.label}</span>
                          {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                        </NavLink>
                      </React.Fragment>
                    )
                  })}
                </div>
              )
            })}
            {navQuery.trim() && navGroups.every(g => !g.items.some(it =>
              it.label.toLowerCase().includes(navQuery.trim().toLowerCase()) ||
              (it.sub || '').toLowerCase().includes(navQuery.trim().toLowerCase())
            )) && (
              <div className="muted center" style={{ padding: '14px 8px' }}>Không tìm thấy mục phù hợp.</div>
            )}
          </nav>

          <div className="wms-sidebar-foot">
            <a href={ssoPortalUrl} target="_blank" rel="noreferrer" style={{ color: 'var(--brand)', fontWeight: 600 }}>
              ← Cổng 39 App
            </a>
            <span>{totalSidebarItems} màn hình</span>
          </div>
        </aside>

        <div className="wms-main">
          <div className="wms-subbar">
            <div className="breadcrumb">
              <span>{breadcrumb.group}</span>
              <span>/</span>
              <strong>{breadcrumb.label}</strong>
            </div>
            <div className="row">
              <button
                type="button"
                className="btn ghost sm"
                disabled={!!exportBusy || !exportConfig?.onExportExcel}
                title={`Xuất Excel (.xlsx) · ${exportConfig?.title || breadcrumb.label}`}
                onClick={() => handleScreenExport('xlsx')}
              >
                <Icon name="order" size={14} /> {exportBusy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
              </button>
              <button
                type="button"
                className="btn ghost sm"
                disabled={!!exportBusy || !exportConfig?.onExportPdf}
                title={`In / Tải PDF · ${exportConfig?.title || breadcrumb.label}`}
                onClick={() => handleScreenExport('pdf')}
              >
                <Icon name="printer" size={14} /> {exportBusy === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
              </button>
              <NavLink to="/inv-in" className="btn ghost sm">+ Nhập kho</NavLink>
              <NavLink to="/inv-out" className="btn ghost sm">+ Xuất kho</NavLink>
              <NavLink to="/reports" className="btn sm">{REPORTS_CATALOG.length} Báo cáo</NavLink>
            </div>
          </div>

          <main className="content-body">
            {flashMsg && <Flash msg={flashMsg} onClose={() => setFlashMsg(null)} />}
            <Outlet />
          </main>
        </div>
      </div>

      <CommandPalette open={cmdOpen} onClose={() => setCmdOpen(false)} items={allNavItems} onNavigate={p => nav(p)} />
      {showLogin && <LoginModal session={session} onStartSsoLogin={startSsoLogin} onClose={() => setShowLogin(false)} onLoggedIn={setUser} />}
      {showSessionModal && <SessionModal session={session} onClose={() => setShowSessionModal(false)} onLogout={handleLogout} />}
      <VinaCopilotDrawer
        key={session?.email || user?.userCode || 'guest'}
        botName="WmsCopilot"
        providerLabel="Gemini 3.5 Flash"
        roleLabel={activeRoleLabel}
        ssoLoginUrl="/api/auth/sso/login"
        welcomeMessage="Xin chào! Tôi là WmsCopilot — trợ lý Thủ kho & QL Kho vận SkyCIC WMS Pro. Bạn có thể hỏi tồn FEFO, cảnh báo min-stock, tìm mẫu in InvF_TempPrint hoặc tạo nháp phiếu nhập kho."
        suggestedPrompts={[
          'Tìm mẫu in phiếu xuất InvF_TempPrint',
          'Kiểm tra tồn kho FEFO sắp hết hạn',
          'Cảnh báo hàng tồn thấp dưới định mức',
          'Tạo phiếu nhập kho nháp 10 cái lọc dầu'
        ]}
      />
    </div>
  )
}

/**
 * Component gốc khai báo toàn bộ tuyến đường của SkyCIC WMS Pro.
 * @returns {JSX.Element}
 */
export default function App() {
  return (
    <VinaPageExportProvider>
      <Routes>
        <Route element={<Shell />}>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/inv-in" element={<InvInPage />} />
          <Route path="/inv-out" element={<InvOutPage />} />
          <Route path="/move-ord" element={<InvMoveOrdPage />} />
          <Route path="/inv-audit" element={<InvAuditPage />} />
          <Route path="/stock" element={<InventoryStockPage />} />
          <Route path="/execution" element={<WmsExecutionPage />} />
          <Route path="/media" element={<MediaLibraryPage />} />
          <Route path="/inv-temp-print" element={<InvFTempPrintPage />} />
          <Route path="/reports" element={<ReportsHubPage />} />
          <Route path="/all-screens" element={<AllScreensPage />} />
          <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
          <Route path="*" element={<DashboardPage />} />
        </Route>
      </Routes>
    </VinaPageExportProvider>
  )
}
