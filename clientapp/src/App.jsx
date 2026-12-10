/**
 * App.jsx — Khung ứng dụng Single Collapsible Sidebar của SkyCIC WMS Pro.
 * - Top Navbar Emerald (56px) gọn sạch với Breadcrumb Ngữ cảnh + Ctrl+K + Đăng nhập MiniSSO.
 * - Single Left Sidebar trắng sạch (256px, thu gọn 58px) chứa toàn bộ nhóm nghiệp vụ & Master + Mobile Drawer.
 * - Một cặp nút Xuất Excel (.xlsx) & In / Tải PDF theo ngữ cảnh màn hình hiện tại (VinaPageExportContext).
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { Flash, Modal } from './components/UiKit'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { VinaAppRail, VinaCopilotDrawer, VinaPageExportProvider, useVinaPageExportContext } from './vinacore-ui/index.js'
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
 * Chỉ các màn hình dạng bảng / báo cáo / chứng từ mới được hiển thị nút Xuất Excel / PDF.
 * @param {string} pathname
 * @returns {boolean}
 */
function isExportScreen(pathname) {
  if (pathname.startsWith('/catalog/')) return true
  return ['/inv-in', '/inv-out', '/move-ord', '/inv-audit', '/stock', '/reports', '/all-screens'].includes(pathname)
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
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [openGroups, setOpenGroups] = useState({ overview: true })
  const [ssoError, setSsoError] = useState(() => {
    try { return new URLSearchParams(window.location.search).get('sso_error') || '' } catch { return '' }
  })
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
      setSsoError(ssoErr)
      params.delete('sso_error')
      const clean = `${window.location.pathname}${params.toString() ? `?${params}` : ''}${window.location.hash}`
      window.history.replaceState({}, '', clean)
    }
  }, [])

  useEffect(() => {
    if (session.checked && !session.authenticated && !ssoError) {
      const base = session?.ssoLoginUrl || '/api/auth/sso/login'
      window.location.assign(`${base}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search)}`)
    }
  }, [session.checked, session.authenticated, session.ssoLoginUrl, ssoError])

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
          { to: '/execution?tab=putaway', label: 'B2. Kiểm tra chất lượng đầu vào & Cất hàng lên kệ', icon: 'warehouse', section: 'Tầng 1 · Đầu vào PO & Nhập kho (B1–B2)' },
          { to: '/catalog/inv-return-sup', label: 'Trả hàng Nhà cung cấp', icon: 'out', section: 'Tầng 1 · Đầu vào PO & Nhập kho (B1–B2)' },

          { to: '/stock', label: 'B3. Tồn kho Thực tế & Thẻ kho', icon: 'warehouse', section: 'Tầng 2 · Hết hạn trước xuất trước, Chuyển kho & Phiếu lấy hàng gộp (B3–B4)' },
          { to: '/execution?tab=fefo', label: 'B3. Phân bổ Hết hạn trước xuất trước & Giữ chỗ', icon: 'layers', section: 'Tầng 2 · Hết hạn trước xuất trước, Chuyển kho & Phiếu lấy hàng gộp (B3–B4)' },
          { to: '/move-ord', label: 'B3. Lệnh Chuyển kho Nội bộ', icon: 'truck', section: 'Tầng 2 · Hết hạn trước xuất trước, Chuyển kho & Phiếu lấy hàng gộp (B3–B4)' },
          { to: '/execution?tab=wave', label: 'B4. Phiếu lấy hàng gộp & Soạn hàng', icon: 'order', section: 'Tầng 2 · Hết hạn trước xuất trước, Chuyển kho & Phiếu lấy hàng gộp (B3–B4)' },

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
          { to: '/execution', label: 'Hết hạn trước xuất trước, Cất hàng lên kệ, Kiểm kê & Phiếu lấy hàng gộp', icon: 'truck', section: 'Thực thi Kho Enterprise' },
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
          { to: '/execution', label: 'Phân tích Tuổi tồn & Vòng quay', icon: 'finance', section: 'Báo cáo Quản trị' },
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
      if (hit) return { group: g.label, label: hit.label, key: g.key }
    }
    return { group: 'SkyCIC WMS Pro', label: 'Tổng quan Điều hành', key: 'overview' }
  }, [loc.pathname, loc.search, navGroups])

  useEffect(() => {
    setOpenGroups(prev => (prev[breadcrumb.key] ? prev : { ...prev, [breadcrumb.key]: true }))
  }, [breadcrumb.key, loc.pathname, loc.search])

  const totalSidebarItems = useMemo(
    () => navGroups.reduce((s, g) => s + g.items.length, 0),
    [navGroups]
  )

  const handleLogout = async () => {
    localStorage.removeItem('miniwms_user')
    fetch('/api/v1/account/logout', { method: 'POST', credentials: 'same-origin' }).catch(() => {})
    let ssoLogoutUrl = null
    if (session?.authenticated) {
      try {
        const res = await fetch('/api/auth/logout', { method: 'POST', credentials: 'same-origin' })
        const data = await res.json().catch(() => ({}))
        ssoLogoutUrl = data?.ssoLogoutUrl || null
      } catch {}
    }
    if (ssoLogoutUrl) {
      window.location.assign(ssoLogoutUrl)
      return
    }
    setSession(prev => ({ ...prev, authenticated: false, checked: true, name: null, email: null, tenant: null, roles: [] }))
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
    setOpenGroups(prev => ({ ...prev, [key]: !prev[key] }))
  }

  const activeUserLabel = session?.authenticated
    ? `${session.tenant ? `[${session.tenant}] ` : ''}${session.name || session.email || 'Tài khoản'}`
    : null

  const activeRoleLabel = session?.authenticated
    ? ((session.roles || []).join(', ') || 'Thủ kho')
    : 'Guest'

  const ssoPortalUrl = session?.ssoPortalUrl || 'https://minisso.onrender.com/portal'
  const ssoRegisterUrl = session?.ssoRegisterUrl || 'https://minisso.onrender.com/register'

  if (!session.checked || (!session.authenticated && !ssoError)) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', color: '#e2e8f0', padding: 24, textAlign: 'center' }}>
        <div style={{ fontSize: 15, fontWeight: 600 }}>Đang đồng bộ phiên đăng nhập tập trung MiniSSO...</div>
      </div>
    )
  }

  if (!session.authenticated) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', padding: 24 }}>
        <div className="card" style={{ maxWidth: 420, width: '100%', textAlign: 'center', marginBottom: 0 }}>
          <h2 className="card-title" style={{ marginBottom: 8 }}>SkyCIC WMS Pro</h2>
          <div className="muted" style={{ marginBottom: 14 }}>
            Đăng nhập tập trung MiniSSO chưa hoàn tất ({ssoError}). Vui lòng thử lại.
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', justifyContent: 'center', alignItems: 'center' }}>
            <button type="button" className="btn" onClick={startSsoLogin}>Đăng nhập tập trung qua MiniSSO</button>
            <a href={ssoRegisterUrl} className="btn ghost" style={{ textDecoration: 'none' }}>Đăng ký tài khoản mới</a>
          </div>
        </div>
      </div>
    )
  }

  return (
    <div style={{ display: 'flex', minHeight: '100vh', width: '100%' }}>
      <VinaAppRail activeKey="WMS" />
    <div className={`wms-shell ${sidebarCollapsed ? 'sidebar-collapsed' : ''}`} style={{ flex: 1, minWidth: 0 }}>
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
        <button
          type="button"
          className="wms-top-btn wms-sidebar-toggle"
          onClick={() => setSidebarCollapsed(v => !v)}
          title={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
          aria-label={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
          aria-pressed={sidebarCollapsed}
        >
          {sidebarCollapsed ? '☰' : '⇄'}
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
          <span style={{ color: '#94a3b8' }}>/</span>
          <span className="wms-top-crumb-label">{breadcrumb.label}</span>
        </div>

        <div className="wms-top-right">
          <button type="button" className="wms-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="wms-kbd">Ctrl+K</span>
          </button>
          <button
            type="button"
            className="wms-top-btn"
            onClick={() => setShowSessionModal(true)}
            title={activeUserLabel}
          >
            <span>{activeUserLabel}</span>
          </button>
          <button type="button" className="wms-top-btn" onClick={handleLogout}>
            <span>Đăng xuất</span>
          </button>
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
        <aside className={`wms-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`}>
          <div className="wms-sidebar-head">
            <span className="wms-sidebar-title">Điều hướng Kho &amp; Master</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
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
              const isOpen = kw ? true : !!openGroups[group.key]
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
                  {isOpen && visibleItems.map(it => {
                    const showSection = it.section && it.section !== groupLastSection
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
              {isExportScreen(loc.pathname) && exportConfig?.onExportExcel && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={!!exportBusy}
                  title={`Xuất Excel (.xlsx) · ${exportConfig?.title || breadcrumb.label}`}
                  onClick={() => handleScreenExport('xlsx')}
                >
                  <Icon name="order" size={14} /> {exportBusy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
                </button>
              )}
              {isExportScreen(loc.pathname) && exportConfig?.onExportPdf && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={!!exportBusy}
                  title={`In / Tải PDF · ${exportConfig?.title || breadcrumb.label}`}
                  onClick={() => handleScreenExport('pdf')}
                >
                  <Icon name="printer" size={14} /> {exportBusy === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
                </button>
              )}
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
      {showSessionModal && <SessionModal session={session} onClose={() => setShowSessionModal(false)} onLogout={handleLogout} />}
      <VinaCopilotDrawer
        key={session?.email || 'guest'}
        botName="WmsCopilot"
        providerLabel="Gemini 3.5 Flash"
        roleLabel={activeRoleLabel}
        ssoLoginUrl="/api/auth/sso/login"
        welcomeMessage="Xin chào! Tôi là WmsCopilot — trợ lý Thủ kho & QL Kho vận SkyCIC WMS Pro. Bạn có thể hỏi tồn kho theo hạn dùng, cảnh báo min-stock, tìm mẫu in InvF_TempPrint hoặc tạo nháp phiếu nhập kho."
        suggestedPrompts={[
          'Tìm mẫu in phiếu xuất InvF_TempPrint',
          'Kiểm tra tồn kho sắp hết hạn',
          'Cảnh báo hàng tồn thấp dưới định mức',
          'Tạo phiếu nhập kho nháp 10 cái lọc dầu'
        ]}
      />
    </div>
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
