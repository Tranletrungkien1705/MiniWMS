import React, { useEffect, useMemo, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDate, fmtDateTime, fmtMoney, fmtNum, todayIso } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import {
  DetailDrawer,
  Flash,
  Modal,
  Pager,
  PickerField,
  PopupPickerModal,
  StatusBadge,
  formatFieldLabel,
  getPropCI
} from '../components/UiKit'
import { Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import { useVinaPageExport, VinaImageUploader } from '../vinacore-ui/index.js'

const MEDIA_URL_SPLIT_RE = /(?:\r?\n|;\s*(?=https?:|data:|\/)|(?<!base64),\s*(?=https?:|data:|\/))/i

function splitMediaList(raw) {
  const s = String(raw || '').trim()
  if (!s) return []
  if (s.startsWith('[')) {
    try {
      const arr = JSON.parse(s)
      if (Array.isArray(arr)) return arr.map(x => String(x || '').trim()).filter(Boolean)
    } catch { /* fallback */ }
  }
  return s.split(MEDIA_URL_SPLIT_RE).map(x => x.trim()).filter(Boolean)
}

function appendMediaUrl(existing, nextUrl) {
  const list = splitMediaList(existing)
  const clean = String(nextUrl || '').trim()
  if (clean && !list.includes(clean)) list.push(clean)
  return list.join('\n')
}

function escapeXml(text) {
  return String(text || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&apos;')
}

function buildProductSvgDataUrl(name = 'Vật tư', code = '') {
  const raw = (code || name || 'WMS').trim()
  const label = escapeXml(raw.length > 14 ? raw.slice(0, 13) + '…' : raw)
  const svg = `<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 120 84'><rect width='120' height='84' rx='8' fill='#eff6ff'/><rect x='22' y='16' width='76' height='44' rx='6' fill='#ffffff' stroke='#2563eb' stroke-width='2'/><path d='M22 30 L98 30 M46 16 L46 60' stroke='#93c5fd' stroke-width='1.5'/><circle cx='72' cy='44' r='9' fill='#dbeafe' stroke='#2563eb' stroke-width='1.5'/><text x='60' y='75' font-size='10' font-weight='700' text-anchor='middle' fill='#1e3a8a' font-family='sans-serif'>${label}</text></svg>`
  return `data:image/svg+xml;utf8,${encodeURIComponent(svg)}`
}

function isVideoUrl(url = '') {
  const low = String(url).toLowerCase()
  return /\.(mp4|webm|ogg|mov)(\?|$)/i.test(low) || low.startsWith('data:video/')
}

function isPdfUrl(url = '') {
  const low = String(url).toLowerCase()
  return /\.pdf(\?|$)/i.test(low) || low.startsWith('data:application/pdf')
}

function isImageUrl(url = '') {
  const low = String(url).toLowerCase()
  if (isVideoUrl(low) || isPdfUrl(low)) return false
  return /\.(png|jpe?g|webp|gif|svg)(\?|$)/i.test(low) || low.startsWith('data:image/') || low.includes('/api/v1/media/')
}

function ProductThumbnail({ src, name, code, width = 44, height = 34 }) {
  const fallback = buildProductSvgDataUrl(name, code)
  const first = splitMediaList(src)[0] || fallback
  return (
    <img
      src={first}
      alt={name || code || 'Sản phẩm'}
      width={width}
      height={height}
      onError={(e) => {
        const img = e.currentTarget
        if (img.dataset.fallbackApplied === '1') return
        img.dataset.fallbackApplied = '1'
        img.src = fallback
      }}
      style={{ width, height, objectFit: 'cover', borderRadius: 6, border: '1px solid #cbd5e1', background: '#f8fafc', display: 'block' }}
    />
  )
}

async function uploadWmsMediaFile(file, kind, ownerId = '') {
  const toDataUrl = () => new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(String(reader.result || ''))
    reader.onerror = () => reject(new Error('Không đọc được tệp.'))
    reader.readAsDataURL(file)
  })
  if (kind === 'image') {
    const dataUrl = await toDataUrl()
    try {
      const res = await fetch('/api/v1/media/upload', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ ownerType: 'wms_item', ownerId, fileName: file.name, dataUrl })
      })
      if (res.ok) {
        const j = await res.json()
        if (j?.url) return j.url
      }
    } catch { /* fallback */ }
  }
  // Kho tệp lỗi thì báo cho người dùng; không nhét base64 vào bản ghi rồi giả vờ đã tải lên.
  const fd = new FormData()
  fd.append('file', file)
  fd.append('title', ownerId ? `${ownerId} - ${file.name}` : file.name)
  const res = await fetch('/api/v1/vina-media/upload', { method: 'POST', credentials: 'same-origin', body: fd })
  const j = await res.json().catch(() => ({}))
  if (!res.ok || !j?.url) throw new Error(j?.error || `Không tải được tệp ${file.name} lên kho ảnh (lỗi ${res.status}).`)
  return j.url
}

function detectPickerType(fieldName = '') {
  const n = fieldName.toLowerCase()
  if (n === 'warehouseid' || n === 'fromwarehouseid' || n === 'towarehouseid') return 'warehouse'
  if (n === 'invcode' || n === 'invcodeparent' || n === 'invcodes') return 'mstInventory'
  if (n === 'invintype') return 'invInType'
  if (n === 'invouttype') return 'invOutType'
  if (n === 'invtype') return 'invType'
  if (n === 'invleveltype') return 'invLevelType'
  if (n === 'unitcode') return 'unit'
  if (n === 'brandcode') return 'brand'
  if (n === 'productgrpcode') return 'productGroup'
  if (n === 'customergrpcode') return 'customerGroup'
  if (n === 'customersourcecode') return 'customerSource'
  if (n === 'provincecode') return 'province'
  if (n === 'districtcode') return 'district'
  if (n === 'customercode') return 'customer'
  if (n === 'productcode') return 'product'
  if (n === 'usercode') return 'sysUser'
  if (n === 'groupcode') return 'sysGroup'
  if (n === 'objectcode') return 'sysObject'
  if (n === 'areacodeparent' || n === 'areacode') return 'area'
  return null
}

function getDocStatus(row, mod) {
  if (!row) return ''
  if (mod?.statusKey) {
    const v = getPropCI(row, mod.statusKey)
    if (v !== undefined && v !== null && v !== '') return String(v).toUpperCase()
  }
  for (const k of ['status', 'ifReturnSupStatus', 'ifInvCusReturnStatus', 'ifInvInStatus', 'ifInvOutStatus', 'ifInvAuditStatus']) {
    const v = getPropCI(row, k)
    if (v !== undefined && v !== null && v !== '') return String(v).toUpperCase()
  }
  return ''
}

function isEditableDoc(row, mod) {
  if (!mod?.canEdit) return false
  const st = getDocStatus(row, mod)
  if (!st) return true
  return st === 'PENDING' || st === 'DRAFT'
}

function actionLabel(act) {
  if (act === 'approve') return 'Duyệt & Ghi sổ'
  if (act === 'cancel') return 'Hủy phiếu'
  return act
}

function formatScalarValue(key, val) {
  if (val === null || val === undefined || val === '') return '—'
  if (typeof val === 'boolean') return val ? 'Có' : 'Không'
  const low = key.toLowerCase()
  if (low.includes('status') || low === 'flagactive') return <StatusBadge value={val} />
  if (typeof val !== 'number' && (low.includes('date') || low.endsWith('at') || low.endsWith('utc'))) return fmtDateTime(val)
  if (typeof val === 'number') {
    if (low.includes('val') || low.startsWith('up') || low.includes('price') || low.includes('amt')) {
      return fmtMoney(val)
    }
    return fmtNum(val)
  }
  return String(val)
}

export default function GenericModulePage() {
  const { moduleId } = useParams()
  const mod = useMemo(() => CATALOG_REGISTRY.find(x => x.id === moduleId) || CATALOG_REGISTRY[0], [moduleId])

  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [filters, setFilters] = useState({})
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [editModal, setEditModal] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [detailData, setDetailData] = useState(null)
  const [detailLoading, setDetailLoading] = useState(false)
  const [detailBusy, setDetailBusy] = useState(false)
  const [showCostCalc, setShowCostCalc] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  useEffect(() => {
    setPage(1); setFilters({}); setMsg(null); setEditModal(null); setDetailRow(null); setDetailData(null); setShowCostCalc(false)
  }, [mod?.id])

  const load = async (p = page, f = filters, ps = pageSize) => {
    if (!mod) return
    setLoading(true)
    try {
      const r = await api.list(mod.listPath || mod.path, { ...f, Page: p, PageSize: ps })
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message); setRows([]); setTotal(0) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(page, filters, pageSize) }, [mod?.id, page, pageSize])

  if (!mod) return <div className="card">Không tìm thấy phân hệ.</div>

  const cols = useMemo(() => {
    if (rows.length > 0) {
      return Object.keys(rows[0]).filter(k => {
        const v = rows[0][k]
        if (v !== null && typeof v === 'object') return false
        return !['orgId', 'logLuAt', 'logLuBy', 'codeGuid', 'networkId', 'imageUrl', 'productImagePathList', 'productFilePathList'].includes(k)
      }).slice(0, 8)
    }
    return mod.fields.map(f => f.name).filter(n => !['imageUrl', 'productImagePathList', 'productFilePathList'].includes(n)).slice(0, 8)
  }, [rows, mod])
  const hasImageCol = mod.fields.some(f => f.type === 'image' || f.type === 'media-images') || mod.id === 'mst-products'

  const getRowKey = (row) => {
    if (!row) return ''
    const val = getPropCI(row, mod.keyParam)
    if (val !== undefined && val !== null && val !== '') return String(val)
    const firstKey = Object.keys(row).find(k => k.toLowerCase().endsWith('code') || k.toLowerCase() === 'id')
    return firstKey ? String(row[firstKey]) : ''
  }

  const openDetailDrawer = async (row) => {
    setDetailRow(row)
    setDetailData(row)
    const k = getRowKey(row)
    if (!k) return
    if (mod.hasLines || mod.keyParam === 'id') {
      setDetailLoading(true)
      try {
        const full = await api.get(mod.path, k)
        if (full && typeof full === 'object') {
          setDetailData(full.data || full)
        }
      } catch (err) {
        // Giữ nguyên dữ liệu hàng hiện tại nếu phân hệ chỉ có endpoint danh sách
        console.warn('[GenericModulePage] Detail fetch fallback:', err?.message || err)
      } finally {
        setDetailLoading(false)
      }
    }
  }

  const doDelete = async (row) => {
    const k = getRowKey(row)
    if (!k) return flash(false, 'Không xác định được khóa bản ghi để xóa.')
    if (!window.confirm(`Xóa bản ghi ${k}? Không thể khôi phục.`)) return
    setDetailBusy(true)
    try {
      await api.remove(mod.deletePath || mod.path, k)
      flash(true, `Đã xóa bản ghi ${k} thành công.`)
      setDetailRow(null); setDetailData(null)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
    finally { setDetailBusy(false) }
  }

  const doAction = async (row, act) => {
    const k = getRowKey(row)
    setDetailBusy(true)
    try {
      const res = await api.action(mod.path, k, act, {})
      flash(true, res?.msg || `Đã ${actionLabel(act).toLowerCase()} cho bản ghi ${k}!`)
      await load(page, filters)
      if (detailRow && getRowKey(detailRow) === k) {
        await openDetailDrawer(row)
      }
    } catch (e) { flash(false, e.message) }
    finally { setDetailBusy(false) }
  }

  const openEditForRow = async (row) => {
    let targetRow = row
    const k = getRowKey(row)
    if (mod.hasLines && k && !Array.isArray(row?.lines)) {
      try {
        const full = await api.get(mod.path, k)
        if (full && typeof full === 'object') targetRow = full.data || full
      } catch { /* fallback to row */ }
    }
    setDetailRow(null)
    setEditModal({ mode: 'edit', row: targetRow, key: k })
  }

  const activeDetail = detailData || detailRow
  const activeDetailStatus = getDocStatus(activeDetail, mod)
  const activeDetailLines = Array.isArray(activeDetail?.lines) ? activeDetail.lines : []
  const activeDetailSerials = Array.isArray(activeDetail?.serials) ? activeDetail.serials : []
  const detailFields = activeDetail
    ? Object.entries(activeDetail).filter(([k, v]) =>
        (v === null || typeof v !== 'object') &&
        !['orgId', 'codeGuid', 'networkId'].includes(k)
      )
    : []

  const genericExportCols = cols.map(c => formatFieldLabel(c))
  const genericExportRows = rows.map(row => {
    const obj = {}
    cols.forEach((c, idx) => { obj[genericExportCols[idx]] = row[c] })
    return obj
  })

  useVinaPageExport({
    title: mod.title,
    onExportExcel: () => exportTableXlsx({
      title: mod.title,
      subtitle: mod.subtitle || mod.group || '',
      fileName: `${mod.id}.xlsx`,
      columns: genericExportCols,
      rows: genericExportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: mod.title,
      subtitle: mod.subtitle || mod.group || '',
      fileName: `${mod.id}.pdf`,
      columns: genericExportCols,
      rows: genericExportRows
    })
  }, [mod.id, mod.title, cols, rows])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">{mod.title}</h1>
          <div className="muted">{mod.subtitle || mod.group}</div>
        </div>
        <div className="row">
          {rows.length > 0 && (
            <>
              <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv(`${mod.id}.csv`, rows, cols)}>Xuất CSV</button>
              <button type="button" className="btn ghost sm" onClick={() => window.print()}>
                <Icon name="printer" size={14} /> In bảng
              </button>
            </>
          )}
          {mod.id === 'mst-products' && (
            <button type="button" className="btn gray sm" onClick={async () => {
              try { const r = await api.importPim(); flash(true, r.msg || 'Đã đồng bộ danh mục sản phẩm!'); load(page, filters) }
              catch (e) { flash(false, e.message) }
            }}>Đồng bộ danh mục</button>
          )}
          {mod.id === 'invoice-temp-groups' && (
            <button type="button" className="btn gray sm" onClick={async () => {
              try {
                const r = await api.syncInvoiceTempGroups()
                flash(true, `Đã đồng bộ ${r.syncedGroups} nhóm mẫu hóa đơn (${r.totalLinkedDocs} chứng từ kho)!`)
                load(page, filters)
              } catch (e) { flash(false, e.message) }
            }}>Đồng bộ Xuất kho (Sync Inventory)</button>
          )}
          {mod.canCalcCost && (
            <button type="button" className="btn ghost sm" onClick={() => setShowCostCalc(true)}>
              Tính giá vốn bình quân
            </button>
          )}
          {mod.canCreate && (
            <button type="button" className="btn sm" onClick={() => {
              const init = {}
              mod.fields.forEach(f => {
                if (f.type === 'date' && f.defaultVal === undefined) init[f.name] = todayIso()
                else init[f.name] = f.defaultVal !== undefined ? f.defaultVal : ''
              })
              setEditModal({ mode: 'create', row: init })
            }}>+ Thêm mới</button>
          )}
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      {mod.filters.length > 0 && (
        <div className="filter-bar">
          {mod.filters.map(fl => {
            const ptype = detectPickerType(fl.name)
            if (ptype) {
              return (
                <div className="f-item" key={fl.name} style={{ minWidth: 190 }}>
                  <PickerField label={fl.label} type={ptype} value={filters[fl.name] || ''}
                    onChange={v => setFilters(prev => ({ ...prev, [fl.name]: v }))} />
                </div>
              )
            }
            return (
              <div className="f-item" key={fl.name}>
                <label>{fl.label}</label>
                <input
                  type={fl.type === 'date' ? 'date' : fl.type === 'number' ? 'number' : 'text'}
                  value={filters[fl.name] || ''}
                  onChange={e => setFilters(prev => ({ ...prev, [fl.name]: e.target.value }))}
                  onKeyDown={e => e.key === 'Enter' && (setPage(1), load(1, filters))}
                />
              </div>
            )
          })}
          <button type="button" className="btn sm" onClick={() => { setPage(1); load(1, filters) }}>Tìm kiếm</button>
          <button type="button" className="btn gray sm" onClick={() => { setFilters({}); setPage(1); load(1, {}) }}>Làm mới</button>
        </div>
      )}

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              {hasImageCol && <th>Ảnh</th>}
              {cols.map(c => <th key={c}>{formatFieldLabel(c)}</th>)}
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={cols.length + 1 + (hasImageCol ? 1 : 0)} rows={5} />}
            {!loading && rows.length === 0 && <tr><td colSpan={cols.length + 1 + (hasImageCol ? 1 : 0)} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu.</td></tr>}
            {!loading && rows.map((row, idx) => {
              const st = getDocStatus(row, mod)
              const rowCanAction = !st || st === 'PENDING' || st === 'DRAFT'
              return (
                <tr
                  key={getRowKey(row) + '_' + idx}
                  className="clickable"
                  title="Nhấp đúp để xem chi tiết"
                  tabIndex={0}
                  onDoubleClick={() => openDetailDrawer(row)}
                  onClick={() => openDetailDrawer(row)}
                  onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); openDetailDrawer(row) } }}
                >
                  {hasImageCol && (
                    <td>
                      <ProductThumbnail
                        src={row.imageUrl || row.productImagePathList}
                        name={row.productName || row.productCode}
                        code={row.productCode}
                      />
                    </td>
                  )}
                  {cols.map(c => {
                    const val = row[c]
                    if (c.toLowerCase().includes('status') || c.toLowerCase() === 'flagactive') {
                      return <td key={c}><StatusBadge value={val} /></td>
                    }
                    if (typeof val === 'boolean') {
                      return <td key={c}><span className={`badge ${val ? 'success' : 'secondary'}`}>{val ? 'Có' : 'Không'}</span></td>
                    }
                    return <td key={c} className={c.toLowerCase().endsWith('code') || c.toLowerCase().endsWith('no') ? 'mono' : ''}>{formatScalarValue(c, val)}</td>
                  })}
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row">
                      <button type="button" className="btn ghost xs" onClick={() => openDetailDrawer(row)}>Chi tiết</button>
                      {isEditableDoc(row, mod) && (
                        <button type="button" className="btn ghost xs" onClick={() => openEditForRow(row)}>Sửa</button>
                      )}
                      {rowCanAction && mod.actions.map(act => (
                        <button key={act} type="button" className={`btn ${act === 'cancel' ? 'danger' : 'success'} xs`} onClick={() => doAction(row, act)}>
                          {act === 'approve' ? 'Duyệt' : act === 'cancel' ? 'Hủy' : act}
                        </button>
                      ))}
                      {mod.canDelete && rowCanAction && (
                        <button type="button" className="btn danger xs" onClick={() => doDelete(row)}>Xóa</button>
                      )}
                    </div>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
      <Pager
        page={page}
        pageSize={pageSize}
        total={total}
        onPage={setPage}
        onPageSize={ps => { setPageSize(ps); setPage(1) }}
      />

      {detailRow && (
        <DetailDrawer
          title={`Chi tiết — ${mod.title}`}
          subtitle={`Mã bản ghi: ${getRowKey(activeDetail) || '—'}`}
          badge={activeDetailStatus ? <StatusBadge value={activeDetailStatus} /> : null}
          onClose={() => { setDetailRow(null); setDetailData(null) }}
          footer={
            <>
              <button type="button" className="btn ghost" onClick={() => window.print()}>
                <Icon name="printer" size={14} /> In phiếu
              </button>
              {isEditableDoc(activeDetail, mod) && (
                <button type="button" className="btn ghost" onClick={() => openEditForRow(activeDetail)}>
                  Sửa
                </button>
              )}
              {(!activeDetailStatus || activeDetailStatus === 'PENDING' || activeDetailStatus === 'DRAFT') && mod.actions.map(act => (
                <button
                  key={act}
                  type="button"
                  disabled={detailBusy}
                  className={`btn ${act === 'cancel' ? 'danger' : 'success'}`}
                  onClick={() => doAction(activeDetail, act)}
                >
                  {actionLabel(act)}
                </button>
              ))}
              {mod.canDelete && (!activeDetailStatus || activeDetailStatus === 'PENDING' || activeDetailStatus === 'DRAFT') && (
                <button type="button" disabled={detailBusy} className="btn danger" onClick={() => doDelete(activeDetail)}>
                  Xóa
                </button>
              )}
              <button type="button" className="btn gray" onClick={() => { setDetailRow(null); setDetailData(null) }}>Đóng</button>
            </>
          }
        >
          {activeDetailStatus && (
            <WorkflowStepper
              steps={['Nháp', 'Chờ duyệt', 'Đã ghi sổ']}
              currentIdx={activeDetailStatus === 'APPROVE' || activeDetailStatus === 'POSTED' || activeDetailStatus === 'FINISH' ? 3 : activeDetailStatus === 'CANCEL' ? 0 : 1}
            />
          )}
          {detailLoading && <p className="muted">Đang tải chi tiết đầy đủ...</p>}
          {(hasImageCol || activeDetail?.imageUrl || activeDetail?.productImagePathList || activeDetail?.productFilePathList) && (() => {
            const rawMedia = [
              ...splitMediaList(activeDetail?.imageUrl),
              ...splitMediaList(activeDetail?.productImagePathList),
              ...splitMediaList(activeDetail?.productFilePathList),
            ]
            const imgs = rawMedia.filter(u => isImageUrl(u) || (!isVideoUrl(u) && !isPdfUrl(u)))
            const vids = rawMedia.filter(isVideoUrl)
            const pdfs = rawMedia.filter(isPdfUrl)
            const fallback = buildProductSvgDataUrl(activeDetail?.productName, activeDetail?.productCode)
            return (
              <div style={{ marginBottom: 14, padding: 12, border: '1px solid #e2e8f0', borderRadius: 8, background: '#f8fafc' }}>
                <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 8 }}>Hình ảnh, Video &amp; Tài liệu Đính kèm</div>
                <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginBottom: vids.length || pdfs.length ? 10 : 0 }}>
                  {(imgs.length > 0 ? imgs : [fallback]).map((src, i) => (
                    <a key={`${i}-${src.slice(0, 20)}`} href={src} target="_blank" rel="noreferrer">
                      <img
                        src={src}
                        alt={activeDetail?.productName || `Ảnh ${i + 1}`}
                        onError={(e) => {
                          const img = e.currentTarget
                          if (img.dataset.fallbackApplied === '1') return
                          img.dataset.fallbackApplied = '1'
                          img.src = fallback
                        }}
                        style={{ width: 92, height: 68, objectFit: 'cover', borderRadius: 6, border: '1px solid #cbd5e1', background: '#fff', display: 'block' }}
                      />
                    </a>
                  ))}
                </div>
                {vids.length > 0 && (
                  <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginBottom: pdfs.length ? 10 : 0 }}>
                    {vids.map((v, i) => (
                      <video key={`${i}-${v.slice(0, 20)}`} controls preload="metadata" src={v} style={{ width: 220, maxHeight: 130, borderRadius: 6, background: '#0f172a' }} />
                    ))}
                  </div>
                )}
                {pdfs.length > 0 && (
                  <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                    {pdfs.map((p, i) => (
                      <a key={`${i}-${p.slice(0, 20)}`} href={p} target="_blank" rel="noreferrer" className="btn ghost xs" style={{ textDecoration: 'none' }}>
                        Xem tài liệu PDF #{i + 1}
                      </a>
                    ))}
                  </div>
                )}
              </div>
            )
          })()}
          <div className="dl">
            {detailFields.map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{formatFieldLabel(k)}</span>
                <span className="v">{formatScalarValue(k, v)}</span>
              </div>
            ))}
          </div>

          {activeDetailLines.length > 0 && (
            <>
              <div className="section-h">Chi tiết dòng hàng ({activeDetailLines.length} dòng)</div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      {Object.keys(activeDetailLines[0]).filter(k => activeDetailLines[0][k] === null || typeof activeDetailLines[0][k] !== 'object').slice(0, 8).map(lk => (
                        <th key={lk}>{formatFieldLabel(lk)}</th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {activeDetailLines.map((line, i) => (
                      <tr key={line.id || i}>
                        {Object.keys(activeDetailLines[0]).filter(k => activeDetailLines[0][k] === null || typeof activeDetailLines[0][k] !== 'object').slice(0, 8).map(lk => (
                          <td key={lk}>{formatScalarValue(lk, line[lk])}</td>
                        ))}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}

          {activeDetailSerials.length > 0 && (
            <>
              <div className="section-h">Danh sách Serial ({activeDetailSerials.length})</div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Mã SP</th>
                      <th>Số Serial</th>
                      <th>Trạng thái</th>
                    </tr>
                  </thead>
                  <tbody>
                    {activeDetailSerials.map((s, i) => (
                      <tr key={s.id || i}>
                        <td className="mono">{s.partCode || s.productCode || '—'}</td>
                        <td className="mono"><b>{s.serialNo}</b></td>
                        <td><StatusBadge value={s.status} /></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </DetailDrawer>
      )}

      {editModal && mod.hasLines && (
        <TransactionalDocModal
          mod={mod}
          mode={editModal.mode}
          initialRow={editModal.row}
          editKey={editModal.key}
          onClose={() => setEditModal(null)}
          onSaved={(text) => { setEditModal(null); flash(true, text); load(page, filters) }}
        />
      )}

      {editModal && !mod.hasLines && (
        <GenericEditModal
          mod={mod}
          mode={editModal.mode}
          initialRow={editModal.row}
          editKey={editModal.key}
          onClose={() => setEditModal(null)}
          onSaved={(text) => { setEditModal(null); flash(true, text); load(page, filters) }}
        />
      )}

      {showCostCalc && (
        <CostPriceCalcModal
          onClose={() => setShowCostCalc(false)}
          onSaved={(text) => { setShowCostCalc(false); flash(true, text); load(page, filters) }}
        />
      )}
    </div>
  )
}

function TransactionalDocModal({ mod, mode, initialRow, editKey, onClose, onSaved }) {
  const [form, setForm] = useState(() => {
    const obj = {}
    mod.fields.forEach(f => {
      const existing = getPropCI(initialRow, f.name)
      obj[f.name] = existing !== undefined && existing !== null
        ? String(existing)
        : (f.defaultVal !== undefined ? String(f.defaultVal) : '')
    })
    return obj
  })

  const mapInitialLines = () => {
    const rawLines = Array.isArray(initialRow?.lines) ? initialRow.lines : []
    if (rawLines.length > 0) {
      return rawLines.map(l => ({
        productId: l.productId || '',
        productCode: l.productCode || l.partCode || '',
        productName: l.productName || l.partName || '',
        unitCode: l.unitCode || 'cái',
        qty: l.qty || 1,
        unitPrice: l.upReturnSup ?? l.upCusReturn ?? l.upOut ?? 0,
        vat: l.vat ?? l.vatRate ?? 10,
        lotNo: l.lotNo || '',
        remark: l.remark || ''
      }))
    }
    return [{ productId: '', productCode: '', productName: '', unitCode: 'cái', qty: 1, unitPrice: 0, vat: 10, lotNo: '', remark: '' }]
  }

  const [lines, setLines] = useState(mapInitialLines)
  const [rowPickerIdx, setRowPickerIdx] = useState(null)
  const [roots, setRoots] = useState([])
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    if (mode === 'create' && (mod.lineType === 'returnSup' || mod.lineType === 'cusReturn' || mod.lineType === 'inFg' || mod.lineType === 'outFg')) {
      if (!form.warehouseId) {
        api.warehouses().then(r => {
          if (r.items.length > 0) {
            const w = r.items[0]
            setForm(prev => prev.warehouseId ? prev : ({ ...prev, warehouseId: String(w.id), invCode: prev.invCode || w.code }))
          }
        })
      }
    }
    if (mod.lineType === 'exportCross') {
      api.exportCrossRoots().then(r => setRoots(r.items || [])).catch(() => {})
    }
  }, [mod.lineType])

  const setLine = (idx, patch) => setLines(prev => prev.map((l, i) => i === idx ? { ...l, ...patch } : l))

  const pickProductIntoRow = (idx, p) => {
    setLine(idx, {
      productId: p.id,
      productCode: p.productCode || p.code || '',
      productName: p.productName || p.name || '',
      unitCode: p.unitCode || p.uom || 'cái',
      unitPrice: Number(mod.lineType === 'returnSup' ? (p.upBuy ?? 0) : (p.upSell ?? p.upBuy ?? 0)),
      vat: Number(p.vatRate ?? 10)
    })
  }

  const applyRootExportDoc = (rootCode) => {
    const root = roots.find(r => r.ifInvOutNo === rootCode)
    setForm(prev => ({
      ...prev,
      ifInvOutNoRoot: rootCode,
      customerCode: prev.customerCode || root?.customerCode || '',
      customerName: prev.customerName || root?.customerName || '',
    }))
    if (root?.lines?.length) {
      setLines(root.lines.map(l => ({
        productId: l.productId,
        productCode: l.productCode || '',
        productName: l.productName || '',
        unitCode: l.unitCode || 'cái',
        qty: l.qty || 1,
        unitPrice: l.upOut ?? 0,
        vat: l.vatRate ?? 10,
        lotNo: l.lotNo || '',
        remark: l.remark || ''
      })))
    }
  }

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    const validLines = lines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
    if (validLines.length === 0) return setErr('Vui lòng chọn ít nhất 1 dòng hàng hóa có số lượng > 0.')

    setSaving(true)
    try {
      const payload = {}
      mod.fields.forEach(f => {
        const raw = form[f.name]
        if (f.type === 'number') {
          if (raw !== '' && raw !== undefined) payload[f.name] = Number(raw)
        } else if (raw !== '' || f.required) {
          payload[f.name] = raw ?? ''
        }
      })

      if (mod.lineType === 'returnSup') {
        payload.lines = validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upReturnSup: Number(l.unitPrice) || 0,
          unitCode: l.unitCode || 'cái',
          lotNo: l.lotNo || undefined,
          remark: l.remark || undefined
        }))
      } else if (mod.lineType === 'cusReturn') {
        payload.lines = validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upCusReturn: Number(l.unitPrice) || 0,
          vat: Number(l.vat) || 0,
          unitCode: l.unitCode || 'cái',
          lotNo: l.lotNo || undefined,
          remark: l.remark || undefined
        }))
      } else if (mod.lineType === 'inFg') {
        payload.lines = validLines.map(l => ({
          productId: Number(l.productId),
          partCode: l.productCode,
          partName: l.productName,
          qty: Number(l.qty)
        }))
      } else if (mod.lineType === 'outFg') {
        payload.lines = validLines.map(l => ({
          productId: Number(l.productId),
          partCode: l.productCode,
          partName: l.productName,
          qty: Number(l.qty),
          remark: l.remark || undefined
        }))
      } else if (mod.lineType === 'exportCross') {
        payload.lines = validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upOut: Number(l.unitPrice) || 0,
          vatRate: l.vat === '' || l.vat == null ? 10 : Number(l.vat),
          unitCode: l.unitCode || 'cái',
          remark: l.remark || undefined
        }))
      }

      if (mode === 'create') {
        const cp = mod.createPath || mod.path
        await api.create(cp, cp.endsWith('/add-multi') ? [payload] : payload)
        onSaved(`Đã tạo mới ${mod.title} thành công!`)
      } else {
        if ((mod.updatePath || '').endsWith('/upd-multi')) await api.costPriceUpdMulti([{ ...payload, id: Number(editKey) || editKey }])
        else await api.update(mod.updatePath || mod.path, editKey, payload)
        onSaved(`Đã cập nhật ${mod.title} (${editKey}) thành công!`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${mode === 'create' ? 'Tạo mới' : 'Cập nhật'} — ${mod.title}`}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="trans-doc-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu chứng từ'}
          </button>
        </>
      }
    >
      <form id="trans-doc-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

        <div className="form-grid">
          {mod.fields.map(f => {
            if (mod.lineType === 'exportCross' && f.name === 'ifInvOutNoRoot') {
              return (
                <div key={f.name}>
                  <label>{f.label} <span style={{ color: 'var(--danger)' }}>*</span></label>
                  <select
                    value={form.ifInvOutNoRoot || ''}
                    required
                    disabled={mode === 'edit'}
                    onChange={e => applyRootExportDoc(e.target.value)}
                  >
                    <option value="">-- Chọn phiếu xuất đã duyệt --</option>
                    {roots.map(r => (
                      <option key={r.id} value={r.ifInvOutNo}>
                        {r.ifInvOutNo} · {r.customerCode} ({fmtNum(r.totalQty)} SP)
                      </option>
                    ))}
                    {form.ifInvOutNoRoot && !roots.some(r => r.ifInvOutNo === form.ifInvOutNoRoot) && (
                      <option value={form.ifInvOutNoRoot}>{form.ifInvOutNoRoot}</option>
                    )}
                  </select>
                </div>
              )
            }
            const ptype = detectPickerType(f.name)
            if (ptype) {
              return (
                <PickerField
                  key={f.name}
                  label={f.label}
                  type={ptype}
                  required={f.required}
                  value={form[f.name]}
                  onChange={v => setForm(prev => ({ ...prev, [f.name]: v }))}
                  onPickRow={row => {
                    if (ptype === 'customer') {
                      setForm(prev => ({
                        ...prev,
                        customerCode: row.customerCode,
                        customerName: row.customerName || row.customerCode
                      }))
                    } else if (ptype === 'warehouse') {
                      setForm(prev => ({
                        ...prev,
                        warehouseId: String(row.id),
                        invCode: prev.invCode !== undefined ? row.code : prev.invCode
                      }))
                    }
                  }}
                />
              )
            }
            return (
              <div key={f.name}>
                <label>{f.label}{f.required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>
                <input
                  type={f.type === 'date' ? 'date' : f.type === 'number' ? 'number' : 'text'}
                  step={f.type === 'number' ? 'any' : undefined}
                  required={f.required}
                  value={form[f.name] ?? ''}
                  onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
                />
              </div>
            )
          })}
        </div>

        <div className="section-h">
          <span>Chi tiết Hàng hóa ({lines.length} dòng)</span>
          <button
            type="button"
            className="btn sm"
            onClick={() => setLines([...lines, { productId: '', productCode: '', productName: '', unitCode: 'cái', qty: 1, unitPrice: 0, vat: 10, lotNo: '', remark: '' }])}
          >
            + Thêm dòng
          </button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th style={{ width: 32 }}>#</th>
                <th style={{ minWidth: 230 }}>Hàng hóa *</th>
                <th style={{ width: 70 }}>ĐVT</th>
                <th style={{ width: 90 }}>Số lượng *</th>
                {mod.lineType !== 'inFg' && mod.lineType !== 'outFg' && <th style={{ width: 120 }}>Đơn giá</th>}
                <th style={{ width: 140 }}>Ghi chú dòng</th>
                <th style={{ width: 42 }}></th>
              </tr>
            </thead>
            <tbody>
              {lines.map((l, idx) => (
                <tr key={idx}>
                  <td className="center">{idx + 1}</td>
                  <td>
                    <div className="picker-box">
                      <input
                        readOnly
                        value={l.productCode ? `${l.productCode} — ${l.productName}` : ''}
                        placeholder="Chọn hàng hóa..."
                      />
                      <button type="button" className="btn ghost xs" onClick={() => setRowPickerIdx(idx)}>Chọn</button>
                    </div>
                  </td>
                  <td><input value={l.unitCode} onChange={e => setLine(idx, { unitCode: e.target.value })} /></td>
                  <td><input type="number" min="1" value={l.qty} onChange={e => setLine(idx, { qty: e.target.value })} /></td>
                  {mod.lineType !== 'inFg' && mod.lineType !== 'outFg' && (
                    <td><input type="number" min="0" value={l.unitPrice} onChange={e => setLine(idx, { unitPrice: e.target.value })} /></td>
                  )}
                  <td><input value={l.remark} onChange={e => setLine(idx, { remark: e.target.value })} placeholder="Ghi chú..." /></td>
                  <td className="center">
                    {lines.length > 1 && (
                      <button type="button" className="btn danger xs" onClick={() => setLines(lines.filter((_, i) => i !== idx))}>×</button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </form>

      {rowPickerIdx !== null && (
        <PopupPickerModal
          type="product"
          onClose={() => setRowPickerIdx(null)}
          onSelect={(p) => pickProductIntoRow(rowPickerIdx, p)}
        />
      )}
    </Modal>
  )
}

function CostPriceCalcModal({ onClose, onSaved }) {
  const firstDay = `${todayIso().slice(0, 8)}01`
  const [filter, setFilter] = useState({
    EffectDTimeFrom: firstDay,
    EffectDTimeTo: todayIso(),
    WarehouseId: '',
    ProductCode: ''
  })
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(false)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const runCalc = async () => {
    setLoading(true); setErr('')
    try {
      const res = await api.costPriceCalc(filter)
      setRows(res.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { runCalc() }, [])

  const saveCalc = async () => {
    if (rows.length === 0) return setErr('Không có dòng giá vốn nào để lưu.')
    setSaving(true); setErr('')
    try {
      await api.costPriceCalcSave({
        effectDTimeUtc: filter.EffectDTimeTo || todayIso(),
        items: rows.map(r => ({
          warehouseId: r.warehouseId,
          invCode: r.invCode,
          productId: r.productId,
          upInv: r.upInv,
          remark: `Tính giá vốn bình quân kỳ ${filter.EffectDTimeFrom} - ${filter.EffectDTimeTo}`
        }))
      })
      onSaved(`Đã lưu bảng tính giá vốn bình quân (${rows.length} mặt hàng) thành công!`)
    } catch (e) { setErr(e.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tính giá vốn bình quân gia quyền theo kỳ"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>Số mặt hàng đã tính: <b>{rows.length}</b></span>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" className="btn" disabled={saving || rows.length === 0} onClick={saveCalc}>
            {saving ? 'Đang lưu...' : 'Lưu bảng giá vốn kỳ'}
          </button>
        </>
      }
    >
      <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />
      <div className="filter-bar">
        <div className="f-item">
          <label>Từ ngày</label>
          <input type="date" value={filter.EffectDTimeFrom} onChange={e => setFilter({ ...filter, EffectDTimeFrom: e.target.value })} />
        </div>
        <div className="f-item">
          <label>Đến ngày</label>
          <input type="date" value={filter.EffectDTimeTo} onChange={e => setFilter({ ...filter, EffectDTimeTo: e.target.value })} />
        </div>
        <div className="f-item">
          <PickerField label="Kho (tùy chọn)" type="warehouse" value={filter.WarehouseId}
            onChange={v => setFilter({ ...filter, WarehouseId: v })} />
        </div>
        <div className="f-item">
          <PickerField label="Mã hàng (tùy chọn)" type="product" value={filter.ProductCode}
            onChange={v => setFilter({ ...filter, ProductCode: v })} />
        </div>
        <button type="button" className="btn sm" disabled={loading} onClick={runCalc}>
          {loading ? 'Đang tính...' : 'Chạy tính giá vốn'}
        </button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Kho</th>
              <th>Mã hàng</th>
              <th>Tên hàng hóa</th>
              <th className="right">SL Đầu kỳ</th>
              <th className="right">Đơn giá ĐK</th>
              <th className="right">SL Nhập kỳ</th>
              <th className="right">Giá trị nhập</th>
              <th className="right">Giá vốn BQ mới</th>
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={8} rows={4} />}
            {!loading && rows.length === 0 && (
              <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Không có phát sinh tồn/nhập trong kỳ đã chọn.</td></tr>
            )}
            {!loading && rows.map((r, i) => (
              <tr key={i}>
                <td><b>{r.invCode}</b> · {r.warehouseName}</td>
                <td className="mono"><b>{r.productCode}</b></td>
                <td>{r.productName}</td>
                <td className="right tnum">{fmtNum(r.totalQtyDK)}</td>
                <td className="right tnum">{fmtMoney(r.upInvDK)}</td>
                <td className="right tnum">{fmtNum(r.totalQtyTK)}</td>
                <td className="right tnum">{fmtMoney(r.totalValTK)}</td>
                <td className="right tnum"><b style={{ color: 'var(--brand)' }}>{fmtMoney(r.upInv)}</b></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

function GenericEditModal({ mod, mode, initialRow, editKey, onClose, onSaved }) {
  const [form, setForm] = useState(() => {
    const obj = {}
    mod.fields.forEach(f => {
      const existing = getPropCI(initialRow, f.name)
      if (f.type === 'checkbox') {
        obj[f.name] = existing !== undefined && existing !== null ? Boolean(existing) : Boolean(f.defaultVal)
      } else if (f.type === 'date' && existing) {
        obj[f.name] = String(existing).slice(0, 10)
      } else {
        obj[f.name] = existing !== undefined && existing !== null ? String(existing) : (f.defaultVal !== undefined ? String(f.defaultVal) : '')
      }
    })
    return obj
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const payload = {}
      mod.fields.forEach(f => {
        const raw = form[f.name]
        if (f.type === 'number') {
          if (raw !== '' && raw !== undefined) payload[f.name] = Number(raw)
        } else if (f.type === 'checkbox') {
          payload[f.name] = Boolean(raw)
        } else {
          if (raw !== '' || f.required) payload[f.name] = raw ?? ''
        }
      })

      if (mod.id === 'cost-price-hist') {
        if (mode === 'create') {
          await api.costPriceAddMulti([payload])
          onSaved(`Đã thêm mới ${mod.title} thành công!`)
        } else {
          await api.costPriceUpdMulti([{ id: Number(editKey), upInv: Number(payload.upInv) || 0, remark: payload.remark }])
          onSaved(`Đã cập nhật ${mod.title} (${editKey}) thành công!`)
        }
        return
      }

      if (mode === 'create') {
        const cp = mod.createPath || mod.path
        await api.create(cp, cp.endsWith('/add-multi') ? [payload] : payload)
        onSaved(`Đã thêm mới ${mod.title} thành công!`)
      } else {
        if ((mod.updatePath || '').endsWith('/upd-multi')) await api.costPriceUpdMulti([{ ...payload, id: Number(editKey) || editKey }])
        else await api.update(mod.updatePath || mod.path, editKey, payload)
        onSaved(`Đã cập nhật ${mod.title} (${editKey}) thành công!`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${mode === 'create' ? 'Thêm mới' : 'Cập nhật'} — ${mod.title}`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="gen-edit-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu dữ liệu'}
          </button>
        </>
      }
    >
      <form id="gen-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          {mod.fields.map(f => {
            const ptype = detectPickerType(f.name)
            const isKeyEdit = mode === 'edit' && f.name.toLowerCase() === mod.keyParam.toLowerCase()
            if (f.type === 'image') {
              const fallback = buildProductSvgDataUrl(form.productName || mod.title, form.productCode || editKey)
              return (
                <div key={f.name} style={{ gridColumn: '1 / -1', display: 'flex', flexDirection: 'column', gap: 8 }}>
                  <VinaImageUploader
                    label={f.label}
                    value={form[f.name]}
                    uploadEndpoint="/api/v1/media/upload"
                    ownerType="wms_item"
                    ownerId={editKey || ''}
                    onChange={url => setForm(prev => ({ ...prev, [f.name]: url }))}
                  />
                  <div>
                    <label style={{ fontSize: 12 }}>Hoặc nhập URL ảnh trực tiếp</label>
                    <div className="row" style={{ gap: 8, alignItems: 'center' }}>
                      <img
                        src={splitMediaList(form[f.name])[0] || fallback}
                        alt={f.label}
                        onError={(e) => {
                          const img = e.currentTarget
                          if (img.dataset.fallbackApplied === '1') return
                          img.dataset.fallbackApplied = '1'
                          img.src = fallback
                        }}
                        style={{ width: 44, height: 34, objectFit: 'cover', borderRadius: 6, border: '1px solid #cbd5e1', background: '#fff' }}
                      />
                      <input
                        style={{ flex: 1 }}
                        value={form[f.name] ?? ''}
                        placeholder="https://... hoặc /api/v1/media/..."
                        onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
                      />
                    </div>
                  </div>
                </div>
              )
            }
            if (f.type === 'media-images' || f.type === 'media-files') {
              const entries = splitMediaList(form[f.name])
              const imgs = entries.filter(u => isImageUrl(u) || (f.type === 'media-images' && !isVideoUrl(u) && !isPdfUrl(u)))
              const vids = entries.filter(isVideoUrl)
              const pdfs = entries.filter(isPdfUrl)
              const fallback = buildProductSvgDataUrl(form.productName || mod.title, form.productCode || editKey)
              return (
                <div key={f.name} style={{ gridColumn: '1 / -1', padding: 10, border: '1px solid #e2e8f0', borderRadius: 8, background: '#f8fafc' }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap', marginBottom: 6 }}>
                    <label style={{ margin: 0, fontWeight: 700 }}>{f.label}</label>
                    <div className="row" style={{ gap: 6 }}>
                      <label className="btn ghost xs" style={{ cursor: 'pointer', margin: 0 }}>
                        + Tải Ảnh
                        <input
                          type="file"
                          accept="image/png,image/jpeg,image/webp,image/svg+xml"
                          style={{ display: 'none' }}
                          onChange={async (e) => {
                            const file = e.target.files?.[0]
                            e.target.value = ''
                            if (!file) return
                            try {
                              const url = await uploadWmsMediaFile(file, 'image', form.productCode || editKey)
                              setForm(prev => ({ ...prev, [f.name]: appendMediaUrl(prev[f.name], url) }))
                            } catch (ex) { setErr(ex.message) }
                          }}
                        />
                      </label>
                      <label className="btn ghost xs" style={{ cursor: 'pointer', margin: 0 }}>
                        + Tải Video
                        <input
                          type="file"
                          accept="video/mp4,video/webm,video/*"
                          style={{ display: 'none' }}
                          onChange={async (e) => {
                            const file = e.target.files?.[0]
                            e.target.value = ''
                            if (!file) return
                            try {
                              const url = await uploadWmsMediaFile(file, 'video', form.productCode || editKey)
                              setForm(prev => ({ ...prev, [f.name]: appendMediaUrl(prev[f.name], url) }))
                            } catch (ex) { setErr(ex.message) }
                          }}
                        />
                      </label>
                      <label className="btn ghost xs" style={{ cursor: 'pointer', margin: 0 }}>
                        + Tải PDF
                        <input
                          type="file"
                          accept="application/pdf,.pdf"
                          style={{ display: 'none' }}
                          onChange={async (e) => {
                            const file = e.target.files?.[0]
                            e.target.value = ''
                            if (!file) return
                            try {
                              const url = await uploadWmsMediaFile(file, 'pdf', form.productCode || editKey)
                              setForm(prev => ({ ...prev, [f.name]: appendMediaUrl(prev[f.name], url) }))
                            } catch (ex) { setErr(ex.message) }
                          }}
                        />
                      </label>
                    </div>
                  </div>
                  <textarea
                    rows={2}
                    style={{ width: '100%', fontSize: 12.5 }}
                    value={form[f.name] ?? ''}
                    placeholder="Nhập URL ảnh / video (.mp4, .webm) / PDF (mỗi dòng 1 link hoặc ngăn cách bởi dấu ;)"
                    onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
                  />
                  {imgs.length > 0 && (
                    <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginTop: 6 }}>
                      {imgs.map((src, i) => (
                        <img
                          key={`${i}-${src.slice(0, 20)}`}
                          src={src}
                          alt={`Media ${i + 1}`}
                          onError={(e) => {
                            const img = e.currentTarget
                            if (img.dataset.fallbackApplied === '1') return
                            img.dataset.fallbackApplied = '1'
                            img.src = fallback
                          }}
                          style={{ width: 64, height: 48, objectFit: 'cover', borderRadius: 6, border: '1px solid #cbd5e1', background: '#fff' }}
                        />
                      ))}
                    </div>
                  )}
                  {vids.length > 0 && (
                    <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginTop: 6 }}>
                      {vids.map((v, i) => (
                        <video key={`${i}-${v.slice(0, 20)}`} controls preload="metadata" src={v} style={{ width: 190, maxHeight: 110, borderRadius: 6, background: '#0f172a' }} />
                      ))}
                    </div>
                  )}
                  {pdfs.length > 0 && (
                    <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginTop: 6 }}>
                      {pdfs.map((p, i) => (
                        <a key={`${i}-${p.slice(0, 20)}`} href={p} target="_blank" rel="noreferrer" className="btn ghost xs" style={{ textDecoration: 'none' }}>
                          Xem PDF #{i + 1}
                        </a>
                      ))}
                    </div>
                  )}
                </div>
              )
            }
            if (f.type === 'checkbox') {
              return (
                <div key={f.name} style={{ display: 'flex', alignItems: 'center', gap: 8, paddingTop: 18 }}>
                  <input
                    id={`chk_${f.name}`}
                    type="checkbox"
                    style={{ width: 'auto' }}
                    checked={Boolean(form[f.name])}
                    onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.checked }))}
                  />
                  <label htmlFor={`chk_${f.name}`} style={{ margin: 0 }}>{f.label}</label>
                </div>
              )
            }
            if (ptype && !isKeyEdit && !(mode === 'create' && f.name.toLowerCase() === mod.keyParam.toLowerCase())) {
              return (
                <PickerField
                  key={f.name}
                  label={f.label}
                  type={ptype}
                  required={f.required}
                  value={form[f.name]}
                  onChange={v => setForm(prev => ({ ...prev, [f.name]: v }))}
                  onPickRow={row => {
                    if (mod.id === 'cost-price-hist' && ptype === 'product') {
                      setForm(prev => ({ ...prev, productId: String(row.id), productCode: row.productCode || '' }))
                    }
                  }}
                />
              )
            }
            return (
              <div key={f.name}>
                <label>{f.label}{f.required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>
                <input
                  type={f.type === 'date' ? 'date' : f.type === 'number' ? 'number' : 'text'}
                  step={f.type === 'number' ? 'any' : undefined}
                  required={f.required}
                  readOnly={isKeyEdit}
                  value={form[f.name] ?? ''}
                  onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
                />
              </div>
            )
          })}
        </div>
      </form>
    </Modal>
  )
}
