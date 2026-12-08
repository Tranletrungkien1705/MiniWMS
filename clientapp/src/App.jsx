/**
 * App.jsx — Khung ứng dụng 2 tầng SkyCIC WMS Pro.
 * - Top Navbar Emerald (56px) với 5 phân hệ cấp 1 + Ctrl+K + Cổng Khách hàng + Tài khoản.
 * - Left Sub-Sidebar trắng sạch (236px, thu gọn 58px) chỉ hiển thị menu con của phân hệ đang chọn.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api, downloadExportFile } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { Flash, Modal } from './components/UiKit'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { VinaConsentCheckbox, VinaCopilotDrawer, submitVinaConsent } from './vinacore-ui/index.js'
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
 * Hộp thoại đăng nhập tài khoản vận hành kho.
 * @param {{ onClose: ()=>void, onLoggedIn: (u:any)=>void }} props
 * @returns {JSX.Element}
 */
function LoginModal({ onClose, onLoggedIn }) {
  const [userCode, setUserCode] = useState('kien.nguyen@hyundai.vn')
  const [password, setPassword] = useState('Skycic@123')
  const [tier1, setTier1] = useState(true)
  const [tier2, setTier2] = useState(true)
  const [consentErr, setConsentErr] = useState(false)
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!tier1) {
      setConsentErr(true)
      setErr('Vui lòng xác nhận đồng thuận lưu trữ thông tin cá nhân Mức 1 (NĐ 13/2023/NĐ-CP).')
      return
    }
    setConsentErr(false)
    setBusy(true)
    try {
      const res = await api.login({ userCodeLogin: userCode.trim(), passwordLogin: password, rememberMe: true })
      const rawData = res.data || res
      const u = { ...rawData, roles: res.roles || rawData.roles || ['Thủ kho'] }
      await submitVinaConsent('', {
        userId: u.userCode || userCode.trim(),
        email: u.email || u.eMail || (userCode.includes('@') ? userCode.trim() : `${userCode.trim()}@miniwms.local`),
        fullName: u.userName || u.userCode || userCode.trim(),
        role: (u.roles || [])[0] || 'Thủ kho',
        systemCode: 'MiniWMS',
        consentProfileAndLogin: tier1,
        consentPreferencesAndAiHistory: tier2
      }).catch(() => {})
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
          <button type="submit" form="wms-login-form" className="btn" disabled={busy || !tier1}>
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
        <div style={{ marginBottom: 10 }}>
          <VinaConsentCheckbox
            consentProfileAndLogin={tier1}
            consentPreferencesAndAiHistory={tier2}
            onChangeTier1={setTier1}
            onChangeTier2={setTier2}
            showError={consentErr}
          />
        </div>
        <div className="muted" style={{ fontSize: 12 }}>
          Tài khoản demo: <span className="mono">kien.nguyen@hyundai.vn</span> (Admin) / <span className="mono">lan.tran@hyundai.vn</span> (Thủ kho) · Mật khẩu: <span className="mono">Skycic@123</span>
        </div>
      </form>
    </Modal>
  )
}

function ConsentModal({ user, onClose }) {
  const [tier1, setTier1] = useState(true)
  const [tier2, setTier2] = useState(true)
  const [email, setEmail] = useState(user?.eMail || user?.userCode || 'thukho@miniwms.vn')
  const [fullName, setFullName] = useState(user?.userName || 'Nhân viên kho MiniWMS')
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const save = async (e) => {
    e.preventDefault(); setMsg(null); setBusy(true)
    try {
      const saved = await submitVinaConsent('', {
        userId: user?.userCode || email.trim(),
        email: email.trim(),
        fullName: fullName.trim(),
        role: (user?.roles || [])[0] || 'Thủ kho',
        systemCode: 'MiniWMS',
        consentProfileAndLogin: tier1,
        consentPreferencesAndAiHistory: tier2
      })
      setMsg({ ok: true, text: `Đã lưu đồng thuận NĐ 13/2023 (phiên bản ${saved.policyVersion || '2026.1'}).` })
    } catch (ex) {
      setMsg({ ok: false, text: ex.message })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title="Quyền riêng tư & Đồng thuận Dữ liệu (NĐ 13/2023)"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="wms-consent-form" className="btn" disabled={busy || !tier1}>
            {busy ? 'Đang lưu...' : 'Lưu xác nhận'}
          </button>
        </>
      }
    >
      <form id="wms-consent-form" onSubmit={save}>
        {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}
        <div className="form-grid" style={{ marginBottom: 10 }}>
          <div><label>Họ và tên *</label><input value={fullName} onChange={e => setFullName(e.target.value)} required /></div>
          <div><label>Email *</label><input type="email" value={email} onChange={e => setEmail(e.target.value)} required /></div>
        </div>
        <VinaConsentCheckbox
          consentProfileAndLogin={tier1}
          consentPreferencesAndAiHistory={tier2}
          onChangeTier1={setTier1}
          onChangeTier2={setTier2}
          showError={!tier1}
        />
      </form>
    </Modal>
  )
}

function Shell() {
  const [navQuery, setNavQuery] = useState('')
  const [collapsed, setCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [cmdOpen, setCmdOpen] = useState(false)
  const [user, setUser] = useState(() => {
    try { return JSON.parse(localStorage.getItem('miniwms_user') || 'null') } catch { return null }
  })
  const [showLogin, setShowLogin] = useState(false)
  const [showConsent, setShowConsent] = useState(false)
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
    return loc.pathname === p && !activeTabObj.items.some(x => x.to === `${loc.pathname}${loc.search}`)
  }

  const findTabForPath = (pathname) => {
    const full = `${pathname}${loc.search || ''}`
    const hitExact = topTabs.find(t => t.items.some(it => it.to === full))
    if (hitExact) return hitExact.key
    const hit = topTabs.find(t => t.items.some(it => it.to.split('?')[0] === pathname))
    return hit ? hit.key : 'overview'
  }

  const [activeTab, setActiveTab] = useState(() => findTabForPath(loc.pathname))

  useEffect(() => {
    setMobileNavOpen(false)
    const current = topTabs.find(t => t.key === activeTab)
    const full = `${loc.pathname}${loc.search || ''}`
    const inCurrent = current?.items.some(it => it.to === full || it.to.split('?')[0] === loc.pathname)
    if (!inCurrent) {
      setActiveTab(findTabForPath(loc.pathname))
    }
  }, [loc.pathname, loc.search, topTabs])

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      }
      if (e.key === 'Escape') {
        setCmdOpen(false)
        setMobileNavOpen(false)
      }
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
    const full = `${loc.pathname}${loc.search || ''}`
    const hit = activeTabObj.items.find(it => it.to === full) || activeTabObj.items.find(it => it.to.split('?')[0] === loc.pathname)
    if (hit) return { group: activeTabObj.label, label: hit.label }
    for (const t of topTabs) {
      const anyHit = t.items.find(it => it.to === full) || t.items.find(it => it.to.split('?')[0] === loc.pathname)
      if (anyHit) return { group: t.label, label: anyHit.label }
    }
    return { group: 'SkyCIC WMS Pro', label: 'Tổng quan Điều hành' }
  }, [loc.pathname, loc.search, activeTabObj, topTabs])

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
    setMobileNavOpen(false)
    if (!tab.items.some(it => it.to === loc.pathname)) {
      nav(tab.defaultTo)
    }
  }

  const logout = () => {
    localStorage.removeItem('miniwms_user')
    setUser(null)
    fetch('/api/v1/account/logout', { method: 'POST', credentials: 'same-origin' }).catch(() => {})
  }

  let lastSection = ''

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
        <Link to="/" className="wms-brand" onClick={() => { setActiveTab('overview'); setMobileNavOpen(false) }}>
          <div className="wms-brand-mark">SW</div>
          <div>
            <div className="wms-brand-name">SkyCIC WMS Pro</div>
            <div className="wms-brand-sub">Quản trị Kho Vận Doanh nghiệp</div>
          </div>
        </Link>

        <nav className="wms-top-tabs" aria-label="Phân hệ chính">
          {topTabs.map(tab => (
            <button
              key={tab.key}
              type="button"
              className={`wms-top-tab ${activeTabObj.key === tab.key ? 'active' : ''}`}
              onClick={() => handleSelectTopTab(tab)}
            >
              <Icon name={tab.icon} size={15} />
              <span>{tab.label}</span>
            </button>
          ))}
        </nav>

        <div className="wms-top-right">
          <button type="button" className="wms-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="wms-kbd">Ctrl+K</span>
          </button>
          <a
            href="https://minisso.onrender.com/customer"
            target="_blank"
            rel="noopener noreferrer"
            className="wms-top-btn"
          >
            <Icon name="users" size={14} />
            <span>Cổng Khách hàng</span>
          </a>
          {user ? (
            <button type="button" className="wms-top-btn" onClick={logout} title={`${user.userName || user.userCode} — Nhấn để đăng xuất`}>
              <span>{user.userName || user.userCode}</span>
              <span className="wms-kbd">Thoát</span>
            </button>
          ) : (
            <button type="button" className="wms-top-btn" onClick={() => setShowLogin(true)}>
              Đăng nhập
            </button>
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
            <span className="wms-sidebar-title">{activeTabObj.label}</span>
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
              placeholder="Lọc nhanh mục..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="wms-subnav" aria-label="Chức năng phân hệ">
            {visibleSubItems.length === 0 && (
              <div className="muted center" style={{ padding: '14px 8px' }}>Không tìm thấy mục phù hợp.</div>
            )}
            {visibleSubItems.map(it => {
              const showSection = it.section && it.section !== lastSection
              if (it.section) lastSection = it.section
              return (
                <React.Fragment key={it.to}>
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
          </nav>

          <div className="wms-sidebar-foot">
            <button
              type="button"
              onClick={() => { setShowConsent(true); setMobileNavOpen(false) }}
              style={{ background: 'none', border: 'none', padding: 0, color: 'var(--brand)', fontWeight: 600, fontSize: 12, cursor: 'pointer' }}
            >
              Quyền riêng tư NĐ 13/2023
            </button>
            <span>{activeTabObj.items.length} mục</span>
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
                onClick={() => downloadExportFile('/api/v1/export/inventory.xlsx', 'MiniWMS-TonKho-TongHop.xlsx').catch(e => alert(e.message))}
              >
                <Icon name="order" size={14} /> Xuất Excel (.xlsx)
              </button>
              <button
                type="button"
                className="btn ghost sm"
                onClick={() => downloadExportFile('/api/v1/export/inventory.pdf', 'MiniWMS-TonKho-TongHop.pdf').catch(e => alert(e.message))}
              >
                <Icon name="printer" size={14} /> In / Tải PDF
              </button>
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
      {showConsent && <ConsentModal user={user} onClose={() => setShowConsent(false)} />}
      <VinaCopilotDrawer
        key={user?.userCode || 'guest'}
        botName="WmsCopilot"
        providerLabel="Gemini 3.5 Flash"
        roleLabel={user ? (user.roles?.join(', ') || 'Thủ kho') : 'Guest (Đăng nhập để dùng đầy đủ)'}
        welcomeMessage="Xin chào! Tôi là WmsCopilot (Gemini 3.5 Flash AI v1.2.0) — trợ lý Thủ kho & QL Kho vận SkyCIC WMS Pro. Bạn có thể hỏi tồn FEFO, cảnh báo min-stock, tìm mẫu in InvF_TempPrint hoặc tạo nháp phiếu nhập kho."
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
  )
}
