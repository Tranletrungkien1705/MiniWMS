import { WmsPending, WmsMotionFrame } from './components/wmsMotion.jsx'
/**
 * App.jsx — Khung ứng dụng VinaCore WMS Pro theo chuẩn SkyCS Horizontal Priority+ Topbar (VinaSkyTopbar) & Full-Width 100%.
 * - Thanh điều hướng ngang SkyCS với Priority+ ResizeObserver, Mega-Dropdown phẳng & Mobile Drawer.
 * - Một cặp nút Xuất Excel (.xlsx) & In / Tải PDF theo ngữ cảnh màn hình hiện tại (VinaPageExportContext).
 */
import React, { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import {
  BarChart3,
  FileSpreadsheet,
  LayoutGrid,
  LogOut,
  Plus,
  Printer,
  Search,
  User,
  Warehouse
} from 'lucide-react'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { Flash, Modal } from './components/UiKit'
import { CommandPalette } from './components/EnterprisePrimitives'
import {
  VinaNotifBell,
  VinaRowDetailHost,
  VinaLanguageSwitcher,
  VinaCopilotDrawer,
  VinaPageExportProvider,
  useVinaPageExportContext
} from './vinacore-ui/index.js'
import { VinaSkyTopbar } from './vinacore-ui/components/VinaSkyTopbar.jsx'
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
import CycleCountFefoPage from './pages/CycleCountFefoPage'
import InvFTempPrintPage from './pages/InvFTempPrintPage'
import WarehouseDocDetailPage, { warehouseDocOwner, warehouseDocHashOwner, warehouseDocExportKey } from './pages/WarehouseDocDetailPage'
import ApprovalMatrixPage from './pages/ApprovalMatrixPage'
import ReplenishmentPlannerPage from './pages/ReplenishmentPlannerPage'
import LotGenealogyPage from './pages/LotGenealogyPage'
import AuditInspectorPage from './pages/AuditInspectorPage'

// The visible opener is in the real native header flow; the same drawer stays closed-shadow.
const WMS_INLINE_COPILOT_CSS = '.vc-copilot-fab { display:none !important; }'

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
  if (/^\/(inv-in|inv-out|inv-audit|inv-move|move-ord)(\/|$)/.test(pathname)) return true
  return ['/stock', '/reports', '/all-screens', '/inv-temp-print', '/approval-matrix', '/replenishment', '/genealogy', '/mock-recall', '/audit-trail'].includes(pathname)
}

function SessionModal({ session, onClose, onLogout }) {
  const ssoAuthority = session?.ssoAuthority || ''
  const [consentPending, setConsentPending] = useState(false)
  useEffect(() => {
    if (!ssoAuthority) return
    let alive = true
    fetch(`${ssoAuthority}/api/v1/consent/status`, { credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .then(d => {
        if (!alive || !d) return
        const accepted = d.accepted === true || d.hasConsent === true || d.status === 'accepted'
        setConsentPending(!accepted)
      })
      .catch(() => {})
    return () => { alive = false }
  }, [ssoAuthority])
  return (
    <Modal
      title="Tài khoản & Tổ chức"
      onClose={onClose}
      footer={
        <>
          {ssoAuthority && consentPending && (
            <a href={`${ssoAuthority}/privacy-consent`} target="_blank" rel="noreferrer" className="btn ghost sm" style={{ textDecoration: 'none' }}>
              Xác nhận đồng ý xử lý dữ liệu (NĐ 13)
            </a>
          )}
          <button type="button" className="btn danger sm" onClick={() => { onClose(); onLogout() }}>
            Đăng xuất SSO
          </button>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </>
      }
    >
      <div className="dl">
        <div className="dl-item"><span className="k">Tổ chức</span><span className="v"><b>{session?.tenant || 'VinaCore'}</b></span></div>
        <div className="dl-item"><span className="k">Người dùng</span><span className="v">{session?.name || '—'}</span></div>
        <div className="dl-item"><span className="k">Email</span><span className="v">{session?.email || '—'}</span></div>
        <div className="dl-item"><span className="k">Vai trò</span><span className="v mono">{(session?.roles || []).join(', ') || 'User'}</span></div>
      </div>
      {session?.ssoPortalUrl && (
        <div className="row" style={{ marginTop: 8 }}>
          <a href={session.ssoPortalUrl} target="_blank" rel="noreferrer" className="btn ghost xs" style={{ textDecoration: 'none' }}>
            <LayoutGrid size={14} strokeWidth={1.85} aria-hidden="true" /> Cổng Ứng dụng
          </a>
        </div>
      )}
    </Modal>
  )
}

function Shell() {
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
    ssoAuthority: '',
    ssoLoginUrl: '/api/auth/sso/login',
    ssoRegisterUrl: '',
    ssoPortalUrl: '',
  })
  const [showSessionModal, setShowSessionModal] = useState(false)
  const [flashMsg, setFlashMsg] = useState(null)
  const [exportBusy, setExportBusy] = useState('')
  const { exportConfig } = useVinaPageExportContext()
  const loc = useLocation()
  const nav = useNavigate()
  const inlineCopilotRef = useRef(null)
  const copilotLauncherControl = useRef(null)
  const [inlineCopilotBlocked, setInlineCopilotBlocked] = useState(false)
  useLayoutEffect(() => {
    const shell = inlineCopilotRef.current?.closest('.wms-motion-shell')
    if (!shell) return undefined
    // Follow the existing native denial overlay, not a new permission policy.
    const sync = () => setInlineCopilotBlocked(Boolean(shell.querySelector(':scope > .vrbac-403-overlay')))
    sync()
    const observer = typeof MutationObserver === 'function' ? new MutationObserver(sync) : null
    observer?.observe(shell, { childList: true })
    return () => observer?.disconnect()
  }, [session.authenticated, session.checked])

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

  useEffect(() => {
    if (session.authenticated) {
      try {
        sessionStorage.removeItem('vc_sso_retried')
      } catch (err) {
        console.debug('[SSO] sessionStorage removeItem skipped:', err?.message || err)
      }
      return
    }
    if (!session.checked) return
    if (!ssoError) {
      startSsoLogin()
      return
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try {
            sessionStorage.setItem('vc_sso_retried', '1')
          } catch (err) {
            console.debug('[SSO] sessionStorage setItem skipped:', err?.message || err)
          }
          startSsoLogin()
        }, 1200)
        return () => clearTimeout(t)
      }
    } catch (err) {
      console.debug('[SSO] sessionStorage unavailable:', err?.message || err)
    }
  }, [session.checked, session.authenticated, ssoError, startSsoLogin])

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
        label: 'Quy trình kho',
        icon: 'dashboard',
        defaultTo: '/',
        items: [
          { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true, section: 'Bước 1 · Nhập kho' },
          { to: '/inv-in', label: 'Kế hoạch mua hàng & Phiếu nhập', icon: 'in', section: 'Bước 1 · Nhập kho' },
          { to: '/replenishment', label: 'Hoạch định Bổ sung tồn kho', icon: 'layers', section: 'Bước 1 · Nhập kho' },
          { to: '/execution?tab=putaway', label: 'Kiểm tra chất lượng & Cất hàng lên kệ', icon: 'warehouse', section: 'Bước 1 · Nhập kho' },
          { to: '/catalog/inv-return-sup', label: 'Trả hàng Nhà cung cấp', icon: 'out', section: 'Bước 1 · Nhập kho' },

          { to: '/stock', label: 'Tồn kho thực tế & Thẻ kho', icon: 'warehouse', section: 'Bước 2 · Tồn kho, chuyển kho & lấy hàng' },
          { to: '/execution?tab=fefo', label: 'Phân bổ hàng theo hạn dùng & Giữ chỗ', icon: 'layers', section: 'Bước 2 · Tồn kho, chuyển kho & lấy hàng' },
          { to: '/move-ord', label: 'Lệnh chuyển kho nội bộ', icon: 'truck', section: 'Bước 2 · Tồn kho, chuyển kho & lấy hàng' },
          { to: '/execution?tab=wave', label: 'Phiếu lấy hàng gộp & Soạn hàng', icon: 'order', section: 'Bước 2 · Tồn kho, chuyển kho & lấy hàng' },

          { to: '/inv-out', label: 'Đóng gói & Xuất kho', icon: 'out', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/inv-audit', label: 'Kiểm kê kho định kỳ', icon: 'clipboard', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/cycle-count-fefo', label: 'Kiểm kê mù ABC & Xuất kho FEFO theo Hạn dùng', icon: 'clipboard', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/genealogy', label: 'Phả hệ Lô hàng & Mô phỏng Thu hồi', icon: 'layers', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/audit-trail', label: 'Nhật ký Kiểm toán & Field Diff', icon: 'shield', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/execution?tab=cycle', label: 'Duyệt chênh lệch kiểm kê', icon: 'shield', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/approval-matrix', label: 'Ma trận & Hộp thư Phê duyệt', icon: 'shield', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/catalog/cost-price-hist', label: 'Giá vốn bình quân', icon: 'finance', section: 'Bước 3 · Xuất kho & kiểm kê' },
          { to: '/inv-temp-print', label: 'Thiết kế Mẫu in Kho', icon: 'printer', section: 'Bước 3 · Xuất kho & kiểm kê' },

          { to: '/reports', label: `${REPORTS_CATALOG.length} Báo cáo nhập-xuất-tồn`, icon: 'chart', count: REPORTS_CATALOG.length, section: 'Bước 4 · Báo cáo & danh mục' },
          { to: '/execution?tab=bi', label: 'Phân tích tuổi tồn & nhóm hàng', icon: 'finance', section: 'Bước 4 · Báo cáo & danh mục' },
          { to: '/catalog/mst-products', label: 'Danh mục Hàng hóa', icon: 'layers', section: 'Bước 4 · Báo cáo & danh mục' },
          { to: '/all-screens', label: 'Tất cả màn hình', icon: 'layers', count: 185, section: 'Bước 4 · Báo cáo & danh mục' },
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
          { to: '/inv-temp-print', label: 'Thiết kế Mẫu in Kho', icon: 'printer', section: 'Mẫu in & Máy chủ' },
          ...inoutCatalog.map(it => ({ ...it, section: 'Trả hàng & Thành phẩm' })),
        ]
      },
      {
        key: 'transfer',
        label: 'Điều hành & Kiểm kê',
        icon: 'truck',
        defaultTo: '/execution',
        items: [
          { to: '/execution', label: 'Xuất theo hạn dùng, Cất hàng lên kệ, Kiểm kê & Lấy hàng gộp', icon: 'truck', section: 'Thực thi kho' },
          { to: '/cycle-count-fefo', label: 'Kiểm kê mù ABC & Xuất kho FEFO Bin Picking', icon: 'clipboard', section: 'Thực thi kho' },
          { to: '/genealogy', label: 'Phả hệ Lô hàng Đa chặng', icon: 'layers', section: 'Thực thi kho' },
          { to: '/mock-recall', label: 'Mô phỏng Thu hồi & Cách ly Kho', icon: 'shield', section: 'Thực thi kho' },
          { to: '/move-ord', label: 'Chuyển kho nội bộ', icon: 'truck', section: 'Luân chuyển & Kiểm kê' },
          { to: '/inv-audit', label: 'Kiểm kê kho định kỳ', icon: 'clipboard', section: 'Luân chuyển & Kiểm kê' },
          { to: '/audit-trail', label: 'Thanh tra Nhật ký Audit Diff', icon: 'shield', section: 'Luân chuyển & Kiểm kê' },
          { to: '/replenishment', label: 'Hoạch định Bổ sung tồn kho', icon: 'layers', section: 'Luân chuyển & Kiểm kê' },
          { to: '/approval-matrix', label: 'Ma trận & Hộp thư Phê duyệt', icon: 'shield', section: 'Luân chuyển & Kiểm kê' },
          { to: '/inv-temp-print', label: 'Mẫu in & Máy chủ in', icon: 'printer', section: 'In ấn & Đồng bộ' },
          ...transferCatalog.map(it => ({ ...it, section: 'Nghiệp vụ liên quan' })),
        ]
      },
      {
        key: 'catalog',
        label: 'Danh mục dùng chung',
        icon: 'layers',
        defaultTo: '/catalog/mst-products',
        items: [
          { to: '/all-screens', label: 'Tất cả màn hình', icon: 'layers', count: 185, section: 'Tổng hợp 1:1 & Media' },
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
    if (p === '/move-ord' && loc.pathname.startsWith('/inv-move/')) return true
    if (['/inv-in', '/inv-out', '/inv-audit', '/move-ord'].includes(p) && loc.pathname.startsWith(`${p}/`)) return true
    return loc.pathname === p && !navGroups.some(g => g.items.some(x => x.to === `${loc.pathname}${loc.search}`))
  }

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      }
      if (e.key === 'Escape') {
        setCmdOpen(false)
        setShowSessionModal(false)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  const skyGroups = useMemo(
    () =>
      navGroups.map(g => ({
        id: g.key,
        label: g.label,
        items: g.items.map(it => ({
          id: `${g.key}::${it.to}`,
          label: it.label,
          to: it.to,
          end: it.end,
          badge: it.count,
          active: matchesItem(it),
        })),
      })),
    [navGroups, loc.pathname, loc.search]
  )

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
    if (loc.pathname === '/inv-in/new') return { group: 'Nhập & Xuất kho', label: 'Tạo Phiếu Nhập kho', key: 'inout' }
    if (loc.pathname.startsWith('/inv-in/')) return { group: 'Nhập & Xuất kho', label: 'Chi tiết Phiếu Nhập kho', key: 'inout' }
    if (loc.pathname === '/inv-out/new') return { group: 'Nhập & Xuất kho', label: 'Tạo Phiếu Xuất kho', key: 'inout' }
    if (loc.pathname.startsWith('/inv-out/')) return { group: 'Nhập & Xuất kho', label: 'Chi tiết Phiếu Xuất kho', key: 'inout' }
    if (loc.pathname === '/inv-audit/new') return { group: 'Điều hành & Kiểm kê', label: 'Tạo Phiếu Kiểm kê kho', key: 'transfer' }
    if (loc.pathname.startsWith('/inv-audit/')) return { group: 'Điều hành & Kiểm kê', label: 'Chi tiết Phiếu Kiểm kê', key: 'transfer' }
    if (loc.pathname === '/inv-move/new' || loc.pathname === '/move-ord/new') return { group: 'Điều hành & Kiểm kê', label: 'Tạo Lệnh Điều chuyển kho', key: 'transfer' }
    if (loc.pathname.startsWith('/inv-move/') || loc.pathname.startsWith('/move-ord/')) return { group: 'Điều hành & Kiểm kê', label: 'Chi tiết Lệnh Điều chuyển', key: 'transfer' }
    for (const g of navGroups) {
      const hit = g.items.find(it => it.to === full) || g.items.find(it => it.to.split('?')[0] === loc.pathname)
      if (hit) return { group: g.label, label: hit.label, key: g.key }
    }
    return { group: 'VinaCore WMS Pro', label: 'Tổng quan Điều hành', key: 'overview' }
  }, [loc.pathname, loc.search, navGroups])

  const handleLogout = async () => {
    localStorage.removeItem('miniwms_user')
    fetch('/api/v1/account/logout', { method: 'POST', credentials: 'same-origin' }).catch(() => {})
    let ssoLogoutUrl = null
    if (session?.authenticated) {
      try {
        const res = await fetch('/api/auth/logout', { method: 'POST', credentials: 'same-origin' })
        const data = await res.json().catch(() => ({}))
        ssoLogoutUrl = data?.ssoLogoutUrl || null
      } catch (err) {
        console.warn('[Auth] Logout warning:', err?.message || err)
      }
    }
    if (ssoLogoutUrl) {
      window.location.assign(ssoLogoutUrl)
      return
    }
    setSession(prev => ({ ...prev, authenticated: false, checked: true, name: null, email: null, tenant: null, roles: [] }))
  }

  const savedImportExportRoute = /^\/inv-in\/(\d+)$/.exec(loc.pathname)
  const documentExportRoute = warehouseDocOwner(loc.pathname)
  const documentExportConfig = typeof exportConfig?.screenKey === 'string' && (exportConfig.screenKey.startsWith('warehouse-doc:') || /^inv-in:\d+$/.test(exportConfig.screenKey))
  const documentExportOwnerReady = documentExportRoute ? (documentExportRoute.valid && exportConfig?.screenKey === warehouseDocExportKey(documentExportRoute, loc.key)) : !documentExportConfig
  const importExportOwnerReady = (!savedImportExportRoute || exportConfig?.screenKey === 'inv-in:' + savedImportExportRoute[1]) && documentExportOwnerReady
  const handleScreenExport = async (kind) => {
    if (exportBusy) return
    const ownedImport = savedImportExportRoute
    const liveOwner = warehouseDocHashOwner(window.location.hash)
    if ((documentExportRoute || liveOwner || documentExportConfig) && (!documentExportRoute?.valid || !liveOwner?.valid || liveOwner.rawKey !== documentExportRoute.rawKey || !documentExportOwnerReady)) { flash(false, 'Chứng từ chưa sẵn sàng xuất dữ liệu.'); return }
    if (ownedImport && !importExportOwnerReady) { flash(false, 'Phiếu nhập chưa sẵn sàng xuất dữ liệu.'); return }
    const handler = kind === 'xlsx' ? exportConfig?.onExportExcel : exportConfig?.onExportPdf
    if (!handler) {
      flash(false, `Màn hình "${breadcrumb.label}" chưa sẵn sàng xuất ${kind.toUpperCase()}. Vui lòng thử lại sau giây lát.`)
      return
    }
    setExportBusy(kind)
    try {
      const completed = await handler()
      if (ownedImport && completed !== true) throw new Error('Phiếu nhập đã thay đổi; chưa xuất dữ liệu.')
      flash(true, `Đã xuất ${kind === 'xlsx' ? 'Excel (.xlsx)' : 'PDF (.pdf)'} cho màn hình: ${exportConfig?.title || breadcrumb.label}.`)
    } catch (e) {
      flash(false, e?.message || 'Xuất tệp thất bại.')
    } finally {
      setExportBusy('')
    }
  }

  const activeUserLabel = session?.authenticated
    ? `${session.tenant ? `[${session.tenant}] ` : ''}${session.name || session.email || 'Tài khoản'}`
    : null

  const activeRoleLabel = session?.authenticated
    ? ((session.roles || []).join(', ') || 'Thủ kho')
    : 'Guest'

  if (!session.checked || (!session.authenticated && (!ssoError || ssoRetrying))) {
    return <WmsPending full scene="session" label="Đang đồng bộ phiên đăng nhập tập trung MiniSSO..." />
  }

  if (!session.authenticated) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', padding: 24 }}>
        <div className="card" style={{ maxWidth: 420, width: '100%', textAlign: 'center', marginBottom: 0 }}>
          <h2 className="card-title" style={{ marginBottom: 8 }}>VinaCore WMS Pro</h2>
          <div className="muted" style={{ marginBottom: 14 }}>
            Đăng nhập tập trung MiniSSO chưa hoàn tất ({ssoError}). Vui lòng thử lại.
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', justifyContent: 'center', alignItems: 'center' }}>
            <button type="button" className="btn" onClick={startSsoLogin}>Đăng nhập qua MiniSSO</button>
          </div>
        </div>
      </div>
    )
  }

  const rightSlot = (
    <>
      <button type="button" className="wms-top-btn wms-search-btn" data-suite-action="search" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)" aria-label="Tìm nhanh chức năng">
        <Search size={16} strokeWidth={1.85} aria-hidden="true" />
        <span className="wms-btn-label">Tìm nhanh</span>
        <span className="wms-kbd">Ctrl+K</span>
      </button>
      <VinaNotifBell />
      <VinaLanguageSwitcher />
      <button
        type="button"
        className="wms-top-btn wms-user-btn" data-suite-action="account"
        onClick={() => setShowSessionModal(true)}
        title={activeUserLabel}
        aria-label={activeUserLabel}
      >
        <User size={16} strokeWidth={1.85} aria-hidden="true" />
        <span className="wms-user-label">{activeUserLabel}</span>
      </button>
      <button type="button" className="wms-top-btn wms-logout-btn" onClick={handleLogout} title="Đăng xuất" aria-label="Đăng xuất">
        <LogOut size={16} strokeWidth={1.85} aria-hidden="true" />
        <span className="wms-btn-label">Đăng xuất</span>
      </button>
      <button type="button" ref={inlineCopilotRef} className="wms-top-btn wms-copilot-btn" data-suite-action="copilot"
        aria-label="Mở WmsCopilot (Alt+C)" aria-haspopup="dialog" title="Trợ lý AI Hành động (Alt+C)"
        disabled={inlineCopilotBlocked} onClick={event => {
          const shell = event.currentTarget.closest('.wms-motion-shell')
          if (!shell || shell.querySelector(':scope > .vrbac-403-overlay')) return
          copilotLauncherControl.current?.openFrom(event.currentTarget)
        }}>
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 3l1.9 5.1L19 10l-5.1 1.9L12 17l-1.9-5.1L5 10l5.1-1.9L12 3zM19 16l.8 2.2L22 19l-2.2.8L19 22l-.8-2.2L16 19l2.2-.8L19 16z" /></svg>
        <span className="wms-copilot-label">WmsCopilot</span>
      </button>
    </>
  )

  return (
    <WmsMotionFrame>
      <VinaSkyTopbar
        brandName="MiniWMS"
        brandSub="Pro"
        brandMark="WM"
        brandIcon={<Warehouse size={16} strokeWidth={2} aria-hidden="true" />}
        onBrandClick={() => nav('/')}
        groups={skyGroups}
        activePath={loc.pathname}
        onNavigate={(item) => {
          if (item?.to) nav(item.to)
        }}
        showAppSwitcher={true}
        rightSlot={rightSlot}
      />

      <main className="vsky-main">
        <div className="wms-subbar">
          <div className="breadcrumb">
            <span>{breadcrumb.group}</span>
            <span>/</span>
            <strong>{breadcrumb.label}</strong>
          </div>
          <div className="row">
            {isExportScreen(loc.pathname) && (exportConfig?.onExportExcel || savedImportExportRoute) && (
              <button
                type="button"
                className="btn ghost sm"
                disabled={!!exportBusy || !importExportOwnerReady || !exportConfig?.onExportExcel}
                title={`Xuất Excel (.xlsx) · ${exportConfig?.title || breadcrumb.label}`}
                onClick={() => handleScreenExport('xlsx')}
              >
                <FileSpreadsheet size={16} strokeWidth={1.85} aria-hidden="true" /> {exportBusy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
              </button>
            )}
            {isExportScreen(loc.pathname) && (exportConfig?.onExportPdf || savedImportExportRoute) && (
              <button
                type="button"
                className="btn ghost sm"
                disabled={!!exportBusy || !importExportOwnerReady || !exportConfig?.onExportPdf}
                title={`In / Tải PDF · ${exportConfig?.title || breadcrumb.label}`}
                onClick={() => handleScreenExport('pdf')}
              >
                <Printer size={16} strokeWidth={1.85} aria-hidden="true" /> {exportBusy === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
              </button>
            )}
            <NavLink to="/inv-in" className="btn ghost sm"><Plus size={15} strokeWidth={1.85} aria-hidden="true" /> Nhập kho</NavLink>
            <NavLink to="/inv-out" className="btn ghost sm"><Plus size={15} strokeWidth={1.85} aria-hidden="true" /> Xuất kho</NavLink>
            <NavLink to="/approval-matrix" className="btn ghost sm">Hộp thư Duyệt</NavLink>
            <NavLink to="/reports" className="btn sm"><BarChart3 size={15} strokeWidth={1.85} aria-hidden="true" /> {REPORTS_CATALOG.length} Báo cáo</NavLink>
          </div>
        </div>

        <div className="content-body">
          {flashMsg && <Flash msg={flashMsg} onClose={() => setFlashMsg(null)} />}
          <Outlet />
        </div>
      </main>

      <CommandPalette open={cmdOpen} onClose={() => setCmdOpen(false)} items={allNavItems} onNavigate={p => nav(p)} />
      {showSessionModal && <SessionModal session={session} onClose={() => setShowSessionModal(false)} onLogout={handleLogout} />}
      <VinaCopilotDrawer
        key={session?.email || 'guest'}
        botName="WmsCopilot"
        launcherCss={WMS_INLINE_COPILOT_CSS}
        inlineLauncherRef={inlineCopilotRef}
        launcherControlRef={copilotLauncherControl}
        providerLabel="Gemini 3.5 Flash"
        roleLabel={activeRoleLabel}
        ssoLoginUrl="/api/auth/sso/login"
        welcomeMessage="Xin chào! Tôi là WmsCopilot — trợ lý Thủ kho & QL Kho vận VinaCore WMS Pro. Bạn có thể hỏi tồn kho theo hạn dùng, cảnh báo min-stock, tìm mẫu in InvF_TempPrint hoặc tạo nháp phiếu nhập kho."
        suggestedPrompts={[
          'Tìm mẫu in phiếu xuất InvF_TempPrint',
          'Kiểm tra tồn kho sắp hết hạn',
          'Cảnh báo hàng tồn thấp dưới định mức',
          'Tạo phiếu nhập kho nháp 10 cái lọc dầu'
        ]}
      />
    </WmsMotionFrame>
  )
}

/**
 * Component gốc khai báo toàn bộ tuyến đường của VinaCore WMS Pro.
 * @returns {JSX.Element}
 */
export default function App() {
  return (
    <VinaPageExportProvider>
      <VinaRowDetailHost />
      <Routes>
        <Route element={<Shell />}>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/inv-in" element={<InvInPage />} />
          <Route path="/inv-in/new" element={<WarehouseDocDetailPage docType="inv-in" />} />
          <Route path="/inv-in/:id" element={<WarehouseDocDetailPage docType="inv-in" />} />
          <Route path="/inv-out" element={<InvOutPage />} />
          <Route path="/inv-out/new" element={<WarehouseDocDetailPage docType="inv-out" />} />
          <Route path="/inv-out/:id" element={<WarehouseDocDetailPage docType="inv-out" />} />
          <Route path="/move-ord" element={<InvMoveOrdPage />} />
          <Route path="/move-ord/new" element={<WarehouseDocDetailPage docType="inv-move" />} />
          <Route path="/move-ord/:id" element={<WarehouseDocDetailPage docType="inv-move" />} />
          <Route path="/inv-move" element={<InvMoveOrdPage />} />
          <Route path="/inv-move/new" element={<WarehouseDocDetailPage docType="inv-move" />} />
          <Route path="/inv-move/:id" element={<WarehouseDocDetailPage docType="inv-move" />} />
          <Route path="/inv-audit" element={<InvAuditPage />} />
          <Route path="/inv-audit/new" element={<WarehouseDocDetailPage docType="inv-audit" />} />
          <Route path="/inv-audit/:id" element={<WarehouseDocDetailPage docType="inv-audit" />} />
          <Route path="/stock" element={<InventoryStockPage />} />
          <Route path="/execution" element={<WmsExecutionPage />} />
          <Route path="/cycle-count-fefo" element={<CycleCountFefoPage />} />
          <Route path="/approval-matrix" element={<ApprovalMatrixPage />} />
          <Route path="/replenishment" element={<ReplenishmentPlannerPage />} />
          <Route path="/genealogy" element={<LotGenealogyPage />} />
          <Route path="/mock-recall" element={<LotGenealogyPage />} />
          <Route path="/audit-trail" element={<AuditInspectorPage />} />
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
