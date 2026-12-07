import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { apiFetch, exportTablePdf, exportTableXlsx, fmtNum } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { SCREENS_CATALOG_185 } from '../data/screensCatalog185'
import { Flash } from '../components/UiKit'
import { Icon } from '../components/EnterprisePrimitives'

const MASTER_HTML_MAP = {
  warehouses: '/screens/mst_inventory.html',
  'mst-inventories': '/screens/mst_inventory.html',
  'mst-products': '/screens/mst_product.html',
  'mst-customers': '/screens/mst_customer.html',
  'mst-units': '/screens/mst_product.html',
  'mst-brands': '/screens/mst_brand.html',
  'mst-product-groups': '/screens/mst_product.html',
  'inv-in-types': '/screens/mst_inventory.html',
  'inv-out-types': '/screens/mst_inventory.html',
  'inv-types': '/screens/mst_inventory.html',
  'inv-level-types': '/screens/mst_inventory.html',
  'mst-customer-groups': '/screens/mst_customer.html',
  'mst-customer-sources': '/screens/mst_customer.html',
  'column-config-groups': '/screens/mst_columnconfiggroup.html',
  'mst-user-map-inventory': '/screens/mst_inventory.html',
  'mst-areas': '/screens/mst_loaddata.html',
  'mst-provinces': '/screens/mst_loaddata.html',
  'mst-districts': '/screens/mst_loaddata.html',
  'mst-wards': '/screens/mst_loaddata.html',
  'mst-gov-id-types': '/screens/mst_loaddata.html',
  'mst-gov-tax-id': '/screens/mst_loaddata.html',
  'mst-nnt': '/screens/mst_loaddata.html',
  'sys-groups': '/screens/sys_admin.html',
  'sys-users': '/screens/sys_admin.html',
  'sys-access': '/screens/sys_admin.html',
  'notify-map': '/screens/sys_admin.html',
  'inventory-secrets': '/screens/sys_admin.html',
}

export default function AllScreensPage() {
  const nav = useNavigate()
  const [tab, setTab] = useState('masters')
  const [q, setQ] = useState('')
  const [folderFilter, setFolderFilter] = useState('')
  const [counts, setCounts] = useState({})
  const [err, setErr] = useState('')

  useEffect(() => {
    apiFetch('/master/catalog-summary')
      .then(res => setCounts(res?.counts || {}))
      .catch(e => setErr(e.message))
  }, [])

  const masters = useMemo(() => CATALOG_REGISTRY.filter(m => m.isMaster), [])
  const folders = useMemo(() => Array.from(new Set(SCREENS_CATALOG_185.map(x => x.folder))).sort(), [])

  const filteredMasters = useMemo(() => {
    const kw = q.trim().toLowerCase()
    if (!kw) return masters
    return masters.filter(m =>
      m.title.toLowerCase().includes(kw) ||
      m.code.toLowerCase().includes(kw) ||
      (m.legacySource || '').toLowerCase().includes(kw)
    )
  }, [masters, q])

  const filteredScreens = useMemo(() => {
    const kw = q.trim().toLowerCase()
    return SCREENS_CATALOG_185.filter(s => {
      if (folderFilter && s.folder !== folderFilter) return false
      if (!kw) return true
      return s.file.toLowerCase().includes(kw) ||
        s.folder.toLowerCase().includes(kw) ||
        s.category.toLowerCase().includes(kw) ||
        s.apiEndpoint.toLowerCase().includes(kw)
    })
  }, [q, folderFilter])

  const exportScreens = async (kind) => {
    const rows = filteredScreens.map((s, idx) => ({
      'STT': idx + 1,
      'Thư mục gốc': s.folder,
      'Tên file gốc': s.file,
      'Loại': s.type,
      'Phân hệ': s.category,
      'Trang HTML 1:1': s.htmlPage,
      'Tuyến SPA': s.spaRoute,
      'API kết nối': s.apiEndpoint,
      'Nguồn đối chiếu': s.provenance,
    }))
    const fn = kind === 'xlsx' ? exportTableXlsx : exportTablePdf
    try {
      await fn({
        title: 'Danh mục 185 Màn hình Chuyển đổi 1:1 — SkyCIC WMS Pro',
        subtitle: `Tổng số: ${rows.length} màn hình across ${folders.length} thư mục`,
        fileName: `danh-muc-185-man-hinh.${kind}`,
        rows
      })
    } catch (e) { setErr(e.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Trung tâm Danh mục Master &amp; Tất cả Màn hình 1:1</h1>
          <div className="muted">
            <b>{masters.length}</b> bảng Danh mục Master chuẩn · <b>{REPORTS_CATALOG.length}</b> báo cáo quản trị · <b>{SCREENS_CATALOG_185.length}</b> màn hình 1:1 across <b>{folders.length}</b> thư mục nghiệp vụ
          </div>
        </div>
        <div className="row">
          <a href="/screens/index.html" target="_blank" rel="noopener noreferrer" className="btn ghost sm">
            Mở Cổng HTML 1:1
          </a>
          <button type="button" className="btn ghost sm" onClick={() => exportScreens('xlsx')}>
            Xuất Excel (.xlsx)
          </button>
          <button type="button" className="btn ghost sm" onClick={() => exportScreens('pdf')}>
            In / Tải PDF
          </button>
        </div>
      </div>

      <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

      <div className="tabs" style={{ marginBottom: 14 }}>
        <button type="button" className={`tab ${tab === 'masters' ? 'active' : ''}`} onClick={() => setTab('masters')}>
          Danh mục Master ({masters.length} Bảng)
        </button>
        <button type="button" className={`tab ${tab === 'screens' ? 'active' : ''}`} onClick={() => setTab('screens')}>
          Tất cả 185 Màn hình 1:1 ({folders.length} Thư mục)
        </button>
        <button type="button" className={`tab ${tab === 'reports' ? 'active' : ''}`} onClick={() => setTab('reports')}>
          Báo cáo Quản trị ({REPORTS_CATALOG.length})
        </button>
      </div>

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Tìm kiếm nhanh</label>
          <input
            placeholder="Nhập mã bảng, tên màn hình, tên file .cshtml / .aspx, API..."
            value={q}
            onChange={e => setQ(e.target.value)}
          />
        </div>
        {tab === 'screens' && (
          <div className="f-item" style={{ minWidth: 220 }}>
            <label>Thư mục gốc ({folders.length})</label>
            <select value={folderFilter} onChange={e => setFolderFilter(e.target.value)}>
              <option value="">-- Tất cả {folders.length} thư mục --</option>
              {folders.map(f => <option key={f} value={f}>{f}</option>)}
            </select>
          </div>
        )}
      </div>

      {tab === 'masters' && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Mã Master</th>
                <th>Tên danh mục</th>
                <th>Nguồn .cshtml</th>
                <th>API Endpoint</th>
                <th className="right">Số bản ghi</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {filteredMasters.map((m, idx) => (
                <tr key={m.id}>
                  <td>{idx + 1}</td>
                  <td className="mono"><b>{m.code}</b></td>
                  <td>{m.title}</td>
                  <td className="mono muted">{m.legacySource || '—'}</td>
                  <td className="mono">{`/api/v1${m.listPath || m.path}`}</td>
                  <td className="right tnum"><b>{counts[m.id] !== undefined ? fmtNum(counts[m.id]) : '—'}</b></td>
                  <td>
                    <div className="row">
                      <button type="button" className="btn xs" onClick={() => nav(`/catalog/${m.id}`)}>Mở CRUD</button>
                      {MASTER_HTML_MAP[m.id] && (
                        <a href={MASTER_HTML_MAP[m.id]} target="_blank" rel="noopener noreferrer" className="btn ghost xs">
                          HTML 1:1
                        </a>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'screens' && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Thư mục</th>
                <th>Màn hình gốc</th>
                <th>Phân hệ</th>
                <th>API kết nối</th>
                <th>Mở trực tiếp</th>
              </tr>
            </thead>
            <tbody>
              {filteredScreens.map((s, idx) => (
                <tr key={`${s.folder}_${s.file}_${idx}`}>
                  <td>{idx + 1}</td>
                  <td className="mono"><b>{s.folder}</b></td>
                  <td className="mono">{s.provenance}</td>
                  <td><span className="pill">{s.category}</span></td>
                  <td className="mono">{s.apiEndpoint}</td>
                  <td>
                    <div className="row">
                      <button type="button" className="btn xs" onClick={() => nav(s.spaRoute)}>SPA</button>
                      <a href={s.htmlPage} target="_blank" rel="noopener noreferrer" className="btn ghost xs">
                        <Icon name="folder" size={12} /> HTML 1:1
                      </a>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'reports' && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Mã BC</th>
                <th>Tên báo cáo</th>
                <th>Nhóm</th>
                <th>API Endpoint</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {REPORTS_CATALOG.map((r, idx) => (
                <tr key={r.id}>
                  <td>{idx + 1}</td>
                  <td className="mono"><b>{r.code}</b></td>
                  <td>{r.title}</td>
                  <td><span className="pill">{r.category}</span></td>
                  <td className="mono">{`/api/v1${r.path}`}</td>
                  <td>
                    <div className="row">
                      <button type="button" className="btn xs" onClick={() => nav('/reports')}>Chạy trong SPA</button>
                      <a href="/screens/reports_inventory.html" target="_blank" rel="noopener noreferrer" className="btn ghost xs">
                        HTML 1:1
                      </a>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
