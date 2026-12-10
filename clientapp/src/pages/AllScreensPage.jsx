import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { apiFetch, exportTablePdf, exportTableXlsx, fmtNum } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { SCREENS_CATALOG_185 } from '../data/screensCatalog185'
import { Flash, Pager } from '../components/UiKit'
import { Icon } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function AllScreensPage() {
  const nav = useNavigate()
  const [tab, setTab] = useState('masters')
  const [q, setQ] = useState('')
  const [folderFilter, setFolderFilter] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [counts, setCounts] = useState({})
  const [err, setErr] = useState('')

  useEffect(() => {
    apiFetch('/master/catalog-summary')
      .then(res => setCounts(res?.counts || {}))
      .catch(e => setErr(e.message))
  }, [])

  useEffect(() => { setPage(1) }, [tab, q, folderFilter])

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

  const filteredReports = useMemo(() => {
    const kw = q.trim().toLowerCase()
    if (!kw) return REPORTS_CATALOG
    return REPORTS_CATALOG.filter(r =>
      r.code.toLowerCase().includes(kw) ||
      r.title.toLowerCase().includes(kw) ||
      r.category.toLowerCase().includes(kw)
    )
  }, [q])

  const pagedMasters = filteredMasters.slice((page - 1) * pageSize, page * pageSize)
  const pagedScreens = filteredScreens.slice((page - 1) * pageSize, page * pageSize)
  const pagedReports = filteredReports.slice((page - 1) * pageSize, page * pageSize)

  const exportActiveTab = async (kind) => {
    const fn = kind === 'xlsx' ? exportTableXlsx : exportTablePdf
    if (tab === 'masters') {
      const rows = filteredMasters.map((m, idx) => ({
        'STT': idx + 1,
        'Mã Master': m.code,
        'Tên danh mục': m.title,
        'Nguồn đối chiếu': m.legacySource || '—',
        'API Endpoint': `/api/v1${m.listPath || m.path}`,
        'Số bản ghi': counts[m.id] ?? 0
      }))
      await fn({
        title: `Danh mục ${masters.length} Bảng Master — SkyCIC WMS Pro`,
        subtitle: `Tổng số bảng Master: ${rows.length}`,
        fileName: `danh-muc-master-wms.${kind}`,
        rows
      })
      return
    }
    if (tab === 'reports') {
      const rows = filteredReports.map((r, idx) => ({
        'STT': idx + 1,
        'Mã BC': r.code,
        'Tên báo cáo': r.title,
        'Nhóm': r.category || '',
        'API Endpoint': `/api/v1${r.path}`
      }))
      await fn({
        title: `Danh mục ${REPORTS_CATALOG.length} Báo cáo Quản trị WMS`,
        subtitle: `Tổng số báo cáo: ${rows.length}`,
        fileName: `danh-muc-bao-cao-wms.${kind}`,
        rows
      })
      return
    }
    const rows = filteredScreens.map((s, idx) => ({
      'STT': idx + 1,
      'Thư mục gốc': s.folder,
      'Tên file gốc': s.file,
      'Mã nghiệp vụ': s.moduleCode || s.folder,
      'Phân hệ': s.category,
      'Cột dữ liệu WMS': Array.isArray(s.columns) ? s.columns.join(', ') : '',
      'Tuyến React SPA': s.spaRoute,
      'API kết nối': s.apiEndpoint,
      'Nguồn đối chiếu': s.provenance,
    }))
    await fn({
      title: `Danh mục ${SCREENS_CATALOG_185.length} Màn hình Chuyển đổi 1:1 — SkyCIC WMS Pro`,
      subtitle: `Tổng số: ${rows.length} màn hình across ${folders.length} thư mục`,
      fileName: `danh-muc-185-man-hinh.${kind}`,
      rows
    })
  }

  useVinaPageExport({
    title: tab === 'masters'
      ? `Danh mục Master (${masters.length} bảng)`
      : (tab === 'reports' ? `Báo cáo Quản trị (${REPORTS_CATALOG.length})` : `${SCREENS_CATALOG_185.length} Màn hình 1:1`),
    onExportExcel: () => exportActiveTab('xlsx'),
    onExportPdf: () => exportActiveTab('pdf')
  }, [tab, filteredMasters, filteredScreens, filteredReports, counts])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Trung tâm Danh mục Master &amp; Tất cả Màn hình 1:1</h1>
          <div className="muted">
            <b>{masters.length}</b> bảng Danh mục Master chuẩn · <b>{REPORTS_CATALOG.length}</b> báo cáo quản trị · <b>{SCREENS_CATALOG_185.length}</b> màn hình 1:1 thuần React SPA across <b>{folders.length}</b> phân hệ
          </div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => nav('/execution')}>
            <Icon name="truck" size={14} /> Điều hành Hết hạn trước xuất trước / Phiếu lấy hàng gộp
          </button>
        </div>
      </div>

      <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

      <div className="tabs" style={{ marginBottom: 14 }}>
        <button type="button" className={`tab-btn ${tab === 'masters' ? 'active' : ''}`} onClick={() => setTab('masters')}>
          Danh mục Master ({masters.length} Bảng)
        </button>
        <button type="button" className={`tab-btn ${tab === 'screens' ? 'active' : ''}`} onClick={() => setTab('screens')}>
          Tất cả {SCREENS_CATALOG_185.length} Màn hình 1:1 ({folders.length} Thư mục)
        </button>
        <button type="button" className={`tab-btn ${tab === 'reports' ? 'active' : ''}`} onClick={() => setTab('reports')}>
          Báo cáo Quản trị ({REPORTS_CATALOG.length})
        </button>
      </div>

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Tìm kiếm nhanh</label>
          <input
            placeholder="Nhập mã bảng, tên màn hình, phân hệ, API..."
            value={q}
            onChange={e => setQ(e.target.value)}
          />
        </div>
        {tab === 'screens' && (
          <div className="f-item" style={{ minWidth: 220 }}>
            <label>Phân hệ gốc ({folders.length})</label>
            <select value={folderFilter} onChange={e => setFolderFilter(e.target.value)}>
              <option value="">-- Tất cả {folders.length} phân hệ --</option>
              {folders.map(f => <option key={f} value={f}>{f}</option>)}
            </select>
          </div>
        )}
      </div>

      {tab === 'masters' && (
        <>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>STT</th>
                  <th>Mã Master</th>
                  <th>Tên danh mục</th>
                  <th>Nguồn đối chiếu</th>
                  <th>API Endpoint</th>
                  <th className="right">Số bản ghi</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {pagedMasters.map((m, idx) => (
                  <tr key={m.id} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => nav(`/catalog/${m.id}`)} onDoubleClick={() => nav(`/catalog/${m.id}`)}>
                    <td>{(page - 1) * pageSize + idx + 1}</td>
                    <td className="mono"><b>{m.code}</b></td>
                    <td>{m.title}</td>
                    <td className="mono muted">{m.legacySource || '—'}</td>
                    <td className="mono">{`/api/v1${m.listPath || m.path}`}</td>
                    <td className="right tnum"><b>{counts[m.id] !== undefined ? fmtNum(counts[m.id]) : '—'}</b></td>
                    <td onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs" onClick={() => nav(`/catalog/${m.id}`)}>Mở CRUD React</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager
            page={page}
            pageSize={pageSize}
            total={filteredMasters.length}
            onPage={setPage}
            onPageSize={ps => { setPageSize(ps); setPage(1) }}
          />
        </>
      )}

      {tab === 'screens' && (
        <>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>STT</th>
                  <th>Phân hệ</th>
                  <th>Màn hình gốc</th>
                  <th>Nhóm nghiệp vụ</th>
                  <th>Cột nghiệp vụ WMS</th>
                  <th>Tuyến React SPA</th>
                  <th>API kết nối</th>
                  <th>Mở trực tiếp</th>
                </tr>
              </thead>
              <tbody>
                {pagedScreens.map((s, idx) => (
                  <tr key={`${s.folder}_${s.file}_${idx}`} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => nav(s.spaRoute)} onDoubleClick={() => nav(s.spaRoute)}>
                    <td>{(page - 1) * pageSize + idx + 1}</td>
                    <td className="mono"><b>{s.folder}</b></td>
                    <td className="mono">{s.provenance}</td>
                    <td><span className="pill">{s.category}</span></td>
                    <td style={{ fontSize: 12 }}>{Array.isArray(s.columns) ? s.columns.join(' · ') : '—'}</td>
                    <td className="mono">{s.spaRoute}</td>
                    <td className="mono">{s.apiEndpoint}</td>
                    <td onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs" onClick={() => nav(s.spaRoute)}>Mở trong React SPA</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager
            page={page}
            pageSize={pageSize}
            total={filteredScreens.length}
            onPage={setPage}
            onPageSize={ps => { setPageSize(ps); setPage(1) }}
          />
        </>
      )}

      {tab === 'reports' && (
        <>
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
                {pagedReports.map((r, idx) => (
                  <tr key={r.id} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => nav('/reports')} onDoubleClick={() => nav('/reports')}>
                    <td>{(page - 1) * pageSize + idx + 1}</td>
                    <td className="mono"><b>{r.code}</b></td>
                    <td>{r.title}</td>
                    <td><span className="pill">{r.category}</span></td>
                    <td className="mono">{`/api/v1${r.path}`}</td>
                    <td onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn xs" onClick={() => nav('/reports')}>Chạy trong React SPA</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager
            page={page}
            pageSize={pageSize}
            total={filteredReports.length}
            onPage={setPage}
            onPageSize={ps => { setPageSize(ps); setPage(1) }}
          />
        </>
      )}
    </div>
  )
}
