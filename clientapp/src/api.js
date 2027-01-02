const BASE = '/api/v1'

export function qs(params = {}) {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && String(v).trim() !== '') {
      sp.set(k, String(v).trim())
    }
  }
  const s = sp.toString()
  return s ? `?${s}` : ''
}

export async function apiFetch(path, opts = {}) {
  const url = path.startsWith('/api/') ? path : BASE + path
  const res = await fetch(url, {
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json', ...(opts.headers || {}) },
    ...opts,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  })
  const text = await res.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  if (!res.ok) {
    const code = data?.errCode || data?.errorCode ? `[${data.errCode || data.errorCode}] ` : ''
    const msg = data?.error || data?.msg || data?.title || (typeof data === 'string' && data) || `Lỗi HTTP ${res.status}`
    throw new Error(code + msg)
  }
  return data
}

export function extractList(data) {
  if (!data) return { items: [], total: 0, page: 1, pageSize: 20 }
  if (Array.isArray(data)) return { items: data, total: data.length, page: 1, pageSize: data.length || 20 }
  const items = data.items || data.Items || data.data || data.Data || data.rows || data.Rows || data.results || []
  const total = data.totalCount ?? data.TotalCount ?? data.total ?? data.Total ?? data.count ?? items.length
  const page = data.page ?? data.Page ?? 1
  const pageSize = data.pageSize ?? data.PageSize ?? 20
  return { items: Array.isArray(items) ? items : [], total, page, pageSize, raw: data }
}

export function exportRowsToCsv(filename, rows, columns = null) {
  if (!rows || rows.length === 0) return
  const cols = columns || Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
  const esc = (v) => {
    const s = v === null || v === undefined ? '' : String(v)
    return `"${s.replace(/"/g, '""')}"`
  }
  const lines = [cols.map(esc).join(','), ...rows.map(r => cols.map(c => esc(r[c])).join(','))]
  const blob = new Blob(['\uFEFF' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8;' })
  const a = document.createElement('a')
  a.href = URL.createObjectURL(blob)
  a.download = filename
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  URL.revokeObjectURL(a.href)
}

function triggerBlobDownload(blob, filename, title = '') {
  const url = URL.createObjectURL(blob)
  const isPdf = /\.pdf(\?|$)/i.test(filename || '') || blob.type === 'application/pdf'
  if (isPdf && typeof window !== 'undefined' && typeof window.__VINACORE_OPEN_PDF_PREVIEW__ === 'function') {
    window.__VINACORE_OPEN_PDF_PREVIEW__({ url, title: title || filename, fileName: filename, revokeOnClose: true })
    return
  }
  const a = document.createElement('a')
  a.href = url
  a.download = filename
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

function parseDownloadFilename(res, fallback) {
  const disp = res.headers.get('content-disposition') || ''
  const utf8Match = disp.match(/filename\*=UTF-8''([^;]+)/i)
  if (utf8Match?.[1]) return decodeURIComponent(utf8Match[1].replace(/["']/g, ''))
  const asciiMatch = disp.match(/filename="?([^";]+)"?/i)
  if (asciiMatch?.[1]) return asciiMatch[1].trim()
  return fallback
}

function normalizeExportPayload({ title, subtitle, fileName, columns, rows }) {
  const list = Array.isArray(rows) ? rows : []
  const cols = (Array.isArray(columns) && columns.length > 0)
    ? columns
    : (list.length > 0 ? Object.keys(list[0]).filter(k => list[0][k] === null || typeof list[0][k] !== 'object') : ['Dữ liệu'])
  const cleanRows = list.map(r => {
    const obj = {}
    cols.forEach(c => {
      const v = r?.[c]
      obj[c] = (v !== null && typeof v === 'object') ? JSON.stringify(v) : (v ?? '')
    })
    return obj
  })
  return { title, subtitle, fileName, columns: cols, rows: cleanRows }
}

export async function downloadExportFile(path, fallbackFilename = 'export.bin', title = '') {
  const url = path.startsWith('/api/') ? path : BASE + path
  const res = await fetch(url, { method: 'GET', credentials: 'same-origin' })
  if (!res.ok) {
    const text = await res.text().catch(() => '')
    let msg = text
    try { const j = JSON.parse(text); msg = j?.error || j?.msg || msg } catch { /* ignore */ }
    throw new Error(msg || `Lỗi tải tệp HTTP ${res.status}`)
  }
  const blob = await res.blob()
  triggerBlobDownload(blob, parseDownloadFilename(res, fallbackFilename), title || fallbackFilename)
}

export async function fetchExportBlob(path, options = {}) {
  const url = path.startsWith('/api/') ? path : BASE + path
  const res = await fetch(url, { method: 'GET', credentials: 'same-origin', ...options })
  if (!res.ok) {
    const text = await res.text().catch(() => '')
    let msg = text
    try { const j = JSON.parse(text); msg = j?.error || j?.msg || msg } catch { /* ignore */ }
    throw new Error(msg || `Lỗi tải PDF HTTP ${res.status}`)
  }
  return {
    blob: await res.blob(),
    fileName: parseDownloadFilename(res, 'chung-tu-kho.pdf')
  }
}

export async function postTablePdfBlob({ title = 'Chứng từ kho', subtitle = '', fileName = 'chung-tu-kho.pdf', columns = null, rows = [] }) {
  const res = await fetch('/api/v1/export/table.pdf', {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(normalizeExportPayload({ title, subtitle, fileName, columns, rows }))
  })
  if (!res.ok) {
    const text = await res.text().catch(() => '')
    let msg = text
    try { const j = JSON.parse(text); msg = j?.error || j?.msg || msg } catch { /* ignore */ }
    throw new Error(msg || `Lỗi tạo PDF HTTP ${res.status}`)
  }
  return {
    blob: await res.blob(),
    fileName: parseDownloadFilename(res, fileName)
  }
}

async function postExportFile(endpoint, payload, fallbackFilename, { fetchOptions, beforeDownload, assertCurrent } = {}) {
  if (assertCurrent) assertCurrent()
  const res = await fetch(endpoint, {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(normalizeExportPayload(payload)),
    ...(fetchOptions || {})
  })
  if (assertCurrent) assertCurrent()
  if (!res.ok) {
    if (assertCurrent) throw Error('Máy chủ chưa trả tệp xuất dữ liệu.')
    const text = await res.text().catch(() => '')
    let msg = text
    try { const j = JSON.parse(text); msg = j?.error || j?.msg || msg } catch { /* ignore */ }
    throw new Error(msg || `Lỗi xuất tệp HTTP ${res.status}`)
  }
  const blob = await res.blob()
  if (beforeDownload) await beforeDownload()
  if (assertCurrent) assertCurrent()
  triggerBlobDownload(blob, parseDownloadFilename(res, fallbackFilename), payload?.title || '')
}

export function exportTableXlsx({ title = 'Dữ liệu', subtitle = '', fileName = 'xuat-du-lieu.xlsx', columns = null, rows = [] }, options) {
  return postExportFile('/api/v1/export/table.xlsx', { title, subtitle, fileName, columns, rows }, fileName, options)
}

export function exportTablePdf({ title = 'Báo cáo dữ liệu', subtitle = '', fileName = 'bao-cao.pdf', columns = null, rows = [] }, options) {
  return postExportFile('/api/v1/export/table.pdf', { title, subtitle, fileName, columns, rows }, fileName, options)
}

export function fmtMoney(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN') + ' đ'
}

export function fmtNum(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN')
}

export function fmtDate(s) {
  if (!s) return '—'
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? String(s) : d.toLocaleDateString('vi-VN')
}

export function fmtDateTime(s) {
  if (!s) return '—'
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? String(s) : d.toLocaleString('vi-VN')
}

export function todayIso() {
  // Ngày theo giờ máy người dùng: toISOString lùi một ngày trước 7 giờ sáng ở Việt Nam.
  return new Date().toLocaleDateString('sv-SE')
}

// Lookups used by Popup Pickers across all WMS workflows
export const lookups = {
  warehouses: (q = '') => apiFetch('/warehouses').then(list => {
    const arr = Array.isArray(list) ? list : extractList(list).items
    const kw = q.trim().toLowerCase()
    const filtered = kw ? arr.filter(w =>
      (w.code || '').toLowerCase().includes(kw) ||
      (w.name || '').toLowerCase().includes(kw) ||
      (w.keeper || '').toLowerCase().includes(kw)
    ) : arr
    return { items: filtered, total: filtered.length }
  }),
  mstInventories: (q = '') => apiFetch('/mst-inventories' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  products: (q = '') => apiFetch('/products/search' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  outProducts: (q = '', warehouseId = null) => apiFetch('/inv-out/products' + qs({ Q: q, WarehouseId: warehouseId, Page: 1, PageSize: 100 })).then(extractList),
  customers: (q = '') => apiFetch('/customers' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  invInTypes: (q = '') => apiFetch('/inv-in-types' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  invOutTypes: (q = '') => apiFetch('/inv-out-types' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  invTypes: (q = '') => apiFetch('/inv-types' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  invLevelTypes: (q = '') => apiFetch('/inv-level-types' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  units: (q = '') => apiFetch('/mst-units' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  brands: (q = '') => apiFetch('/mst-brands' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  productGroups: (q = '') => apiFetch('/mst-product-groups' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  customerGroups: (q = '') => apiFetch('/mst-customer-groups' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  customerSources: (q = '') => apiFetch('/mst-customer-sources' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
  provinces: (q = '') => apiFetch('/master/provinces' + qs({ q, pageSize: 100 })).then(extractList),
  districts: (q = '') => apiFetch('/master/districts' + qs({ q, pageSize: 100 })).then(extractList),
  areas: (q = '') => apiFetch('/master/areas' + qs({ q, pageSize: 100 })).then(extractList),
  govIdTypes: (q = '') => apiFetch('/master/gov-id-types' + qs({ q, pageSize: 100 })).then(extractList),
  sysObjects: (q = '') => apiFetch('/master/sys-access/objects').then(r => {
    const ext = extractList(r)
    const kw = q.trim().toLowerCase()
    const items = kw ? ext.items.filter(o => (o.objectCode || '').toLowerCase().includes(kw) || (o.objectName || '').toLowerCase().includes(kw)) : ext.items
    return { items, total: items.length }
  }),
  sysUsers: (q = '') => apiFetch('/master/sys-users' + qs({ q, pageSize: 100 })).then(extractList),
  sysGroups: (q = '') => apiFetch('/sys-groups' + qs({ Q: q, Page: 1, PageSize: 100 })).then(extractList),
}

export const api = {
  // Auth
  login: (b) => apiFetch('/account/login', { method: 'POST', body: b }),
  resetPassword: (b) => apiFetch('/account/reset', { method: 'POST', body: b }),

  // Dashboard & Stock
  /** Lấy số liệu KPI tổng quan WMS. */
  dashboard: () => apiFetch('/dashboard'),
  /** Lấy danh sách tồn kho hiện hành theo kho. */
  balances: (warehouseId) => apiFetch('/balances' + qs({ warehouseId })).then(extractList),
  /** Lấy danh sách chứng từ kho (nhập/xuất/chuyển) cho thống kê biểu đồ. */
  docs: (f) => apiFetch('/docs' + qs(f)).then(extractList),
  wgInvBalance: (f) => apiFetch('/dashboard-rpt/inventory-balance' + qs(f)).then(extractList),
  wgSummaryInPivot: (f) => apiFetch('/dashboard-rpt/summary-in-pivot' + qs(f)).then(extractList),
  wgSummaryOutPivot: (f) => apiFetch('/dashboard-rpt/summary-out-pivot' + qs(f)).then(extractList),

  // Warehouses (for StockDocs) & Products & Customers
  warehouses: () => apiFetch('/warehouses').then(extractList),
  createWarehouse: (b) => apiFetch('/warehouses', { method: 'POST', body: b }),
  products: (f) => apiFetch('/products/search' + qs(f)).then(extractList),
  productGet: (id) => apiFetch(`/products/${id}`),
  productSave: (b) => apiFetch('/products/save', { method: 'POST', body: b }),
  productUpdate: (id, b) => apiFetch(`/products/${id}`, { method: 'PUT', body: b }),
  productDelete: (id) => apiFetch(`/products/${id}`, { method: 'DELETE' }),
  importPim: () => apiFetch('/products/import-pim', { method: 'POST' }),

  // 1. Phiếu nhập kho
  invInSearch: (f) => apiFetch('/inv-in/search' + qs(f)).then(extractList),
  invInList: (f) => apiFetch('/inv-in' + qs(f)).then(extractList),
  invInGet: (id) => apiFetch(`/inv-in/${id}`),
  invInCreate: (b) => apiFetch('/inv-in', { method: 'POST', body: b }),
  invInUpdate: (id, b) => apiFetch(`/inv-in/${id}`, { method: 'PUT', body: b }),
  invInUpdateInvoice: (id, b) => apiFetch(`/inv-in/${id}/invoice`, { method: 'PUT', body: b }),
  invInApprove: (id) => apiFetch(`/inv-in/${id}/approve`, { method: 'POST' }),
  invInCancel: (id) => apiFetch(`/inv-in/${id}/cancel`, { method: 'POST' }),
  invInDelete: (id) => apiFetch(`/inv-in/${id}`, { method: 'DELETE' }),
  invInLots: (id) => apiFetch(`/inv-in/${id}/lots`).then(extractList),
  invInLotsSave: (id, b) => apiFetch(`/inv-in/${id}/lots`, { method: 'POST', body: b }),
  invInLotDelete: (id, lotId) => apiFetch(`/inv-in/${id}/lots/${lotId}`, { method: 'DELETE' }),
  invInSerials: (id) => apiFetch(`/inv-in/${id}/serials`).then(extractList),
  invInSerialsSave: (id, b) => apiFetch(`/inv-in/${id}/serials`, { method: 'POST', body: b }),
  invInSerialDelete: (id, serialId) => apiFetch(`/inv-in/${id}/serials/${serialId}`, { method: 'DELETE' }),
  invInQrList: (id) => apiFetch(`/inv-in/${id}/qr`).then(extractList),
  invInQrAdd: (id, b) => apiFetch(`/inv-in/${id}/qr`, { method: 'POST', body: b }),
  invInQrDelete: (id, qrId) => apiFetch(`/inv-in/${id}/qr/${qrId}`, { method: 'DELETE' }),

  // 2. Phiếu xuất kho
  invOutSearch: (f) => apiFetch('/inv-out/search' + qs(f)).then(extractList),
  invOutList: (f) => apiFetch('/inv-out' + qs(f)).then(extractList),
  invOutGet: (id) => apiFetch(`/inv-out/${id}`),
  invOutCreate: (b) => apiFetch('/inv-out', { method: 'POST', body: b }),
  invOutUpdate: (id, b) => apiFetch(`/inv-out/${id}`, { method: 'PUT', body: b }),
  invOutApprove: (id) => apiFetch(`/inv-out/${id}/approve`, { method: 'POST' }),
  invOutCancel: (id) => apiFetch(`/inv-out/${id}/cancel`, { method: 'POST' }),
  invOutDelete: (id) => apiFetch(`/inv-out/${id}`, { method: 'DELETE' }),
  invOutTonKho: (id, productId) => apiFetch(`/inv-out/${id}/ton-kho` + qs({ productId })),
  invOutTonKhoAlloc: (id, b) => apiFetch(`/inv-out/${id}/ton-kho`, { method: 'POST', body: b }),
  invOutQrList: (ifInvOutNo) => apiFetch('/w7/inv-out/qr' + qs({ ifInvOutNo })).then(extractList),
  invOutQrAdd: (b) => apiFetch('/w7/inv-out/qr', { method: 'POST', body: b }),
  invOutQrDelete: (qrId) => apiFetch(`/w7/inv-out/qr/${qrId}`, { method: 'DELETE' }),
  invOutProducts: (f) => apiFetch('/inv-out/products' + qs(f)).then(extractList),
  /** Tra cứu Đơn hàng bán cho Modal xuất kho. */
  invOutOrdersSo: (f) => apiFetch('/inv-out/orders-so' + qs(f)).then(extractList),
  /** Lấy dòng vật tư thuộc Đơn hàng bán SO. */
  invOutOrderSoLines: (orderNo, warehouseId) => apiFetch(`/inv-out/orders-so/${encodeURIComponent(orderNo)}/lines` + qs({ warehouseId })).then(extractList),
  /** Tra cứu Lệnh sửa chữa cho Modal xuất kho. */
  invOutSerRo: (f) => apiFetch('/inv-out/ser-ro' + qs(f)).then(extractList),
  /** Lấy dòng vật tư thuộc Lệnh sửa chữa RO. */
  invOutSerRoLines: (roNo, warehouseId) => apiFetch(`/inv-out/ser-ro/${encodeURIComponent(roNo)}/lines` + qs({ warehouseId })).then(extractList),
  /** Lấy hàng hóa theo số đơn hàng/RO. */
  invOutProductsByOrder: (orderNo, warehouseId) => apiFetch('/inv-out/products-by-order' + qs({ orderNo, warehouseId })).then(extractList),

  // Thư viện Tệp & Chứng từ Kho
  /** Tìm kiếm tệp trong Thư viện Tài liệu kho. */
  mediaList: (f) => apiFetch('/media' + qs(f)).then(extractList),
  /** Lấy danh sách thư mục và số lượng tệp. */
  mediaFolders: () => apiFetch('/media/folders').then(extractList),
  /** Đăng ký tệp mới qua JSON metadata. */
  mediaCreate: (b) => apiFetch('/media', { method: 'POST', body: b }),
  /** Tải tệp vật lý lên server bằng FormData. */
  mediaUpload: async (formData) => {
    const res = await fetch('/api/v1/media/upload', { method: 'POST', credentials: 'same-origin', body: formData })
    const data = await res.json().catch(() => null)
    if (!res.ok) throw new Error(data?.error || `Lỗi tải tệp HTTP ${res.status}`)
    return data
  },
  /** Xóa tệp khỏi Thư viện Tài liệu. */
  mediaDelete: (id) => apiFetch(`/media/${id}`, { method: 'DELETE' }),

  // 3. Lệnh điều chuyển kho
  moveOrds: (f) => apiFetch('/inv-move-ord' + qs(f)).then(extractList),
  moveOrdGet: (id) => apiFetch(`/inv-move-ord/${id}`),
  moveOrdCreate: (b) => apiFetch('/inv-move-ord', { method: 'POST', body: b }),
  moveOrdUpdate: (id, b) => apiFetch(`/inv-move-ord/${id}`, { method: 'PUT', body: b }),
  moveOrdApprove: (id) => apiFetch(`/inv-move-ord/${id}/approve`, { method: 'POST' }),
  moveOrdCancel: (id) => apiFetch(`/inv-move-ord/${id}/cancel`, { method: 'POST' }),
  moveOrdDelete: (id) => apiFetch(`/inv-move-ord/${id}`, { method: 'DELETE' }),
  moveOrdLots: (id) => apiFetch(`/inv-move-ord/${id}/lots`),
  moveOrdLotsSave: (id, b) => apiFetch(`/inv-move-ord/${id}/lots`, { method: 'POST', body: b }),
  moveOrdLotDelete: (id, lotId) => apiFetch(`/inv-move-ord/${id}/lots/${lotId}`, { method: 'DELETE' }),

  // 4. Kiểm kê kho
  audits: (f) => apiFetch('/inv-audit/search' + qs(f)).then(extractList),
  auditGet: (id) => apiFetch(`/inv-audit/${id}`),
  auditCreate: (b) => apiFetch('/inv-audit', { method: 'POST', body: b }),
  auditAction: (id, b) => apiFetch(`/inv-audit/${id}/action`, { method: 'POST', body: b }),
  auditAddLine: (id, b) => apiFetch(`/inv-audit/${id}/lines`, { method: 'POST', body: b }),
  auditApprove: (id) => apiFetch(`/inv-audit/${id}/approve`, { method: 'POST' }),
  auditFinish: (id) => apiFetch(`/inv-audit/${id}/finish`, { method: 'POST' }),
  auditCancel: (id) => apiFetch(`/inv-audit/${id}/cancel`, { method: 'POST' }),
  auditLots: (id) => apiFetch(`/inv-audit/${id}/lots`).then(extractList),
  auditLotsSave: (id, b) => apiFetch(`/inv-audit/${id}/lots`, { method: 'POST', body: b }),
  auditLotUpdate: (id, lotId, b) => apiFetch(`/inv-audit/${id}/lots/${lotId}`, { method: 'PUT', body: b }),
  auditLotDelete: (id, lotId) => apiFetch(`/inv-audit/${id}/lots/${lotId}`, { method: 'DELETE' }),
  auditSerials: (id) => apiFetch(`/inv-audit/${id}/serials`).then(extractList),
  auditSerialScan: (id, b) => apiFetch(`/inv-audit/${id}/serials/scan`, { method: 'POST', body: b }),
  auditSerialsSave: (id, b) => apiFetch(`/inv-audit/${id}/serials`, { method: 'POST', body: b }),
  auditSerialDelete: (id, serialId) => apiFetch(`/inv-audit/${id}/serials/${serialId}`, { method: 'DELETE' }),
  balanceSerials: (f) => apiFetch('/reports/balance-serial' + qs(f)).then(extractList),

  // 5. Xuất chéo & Tính giá vốn bình quân
  exportCrossRoots: () => apiFetch('/inv-out/export-cross/roots').then(extractList),
  exportCrossSaveAndAppr: (b) => apiFetch('/inv-out/export-cross/save-and-appr', { method: 'POST', body: b }),
  costPriceCalc: (f) => apiFetch('/cost-price-hist/calc' + qs(f)).then(extractList),
  costPriceCalcSave: (b) => apiFetch('/cost-price-hist/calc/save', { method: 'POST', body: b }),
  costPriceAddMulti: (items) => apiFetch('/cost-price-hist/add-multi', { method: 'POST', body: items }),
  costPriceUpdMulti: (items) => apiFetch('/cost-price-hist/upd-multi', { method: 'PUT', body: items }),

  // Enterprise Execution: FEFO Allocation, Putaway, Cycle-Count Variance, Pick-Pack-Ship Wave, Aging & Turnover BI
  wmsPro: {
    fefoPreview: (warehouseId, productId, qty = 1) => apiFetch('/wms-pro/fefo-preview' + qs({ warehouseId, productId, qty })),
    reservations: (f) => apiFetch('/wms-pro/reservations' + qs(f)).then(extractList),
    reserveStock: (b) => apiFetch('/wms-pro/reservations', { method: 'POST', body: b }),
    releaseReservation: (id) => apiFetch(`/wms-pro/reservations/${id}/release`, { method: 'POST' }),
    putawayTasks: (f) => apiFetch('/wms-pro/putaway-tasks' + qs(f)).then(extractList),
    generatePutawayFromDoc: (docId) => apiFetch(`/wms-pro/putaway-tasks/from-doc/${docId}`, { method: 'POST' }),
    confirmPutaway: (id, actualBinCode) => apiFetch(`/wms-pro/putaway-tasks/${id}/confirm`, { method: 'POST', body: { actualBinCode } }),
    cycleCounts: (f) => apiFetch('/wms-pro/cycle-counts' + qs(f)).then(extractList),
    submitCycleCount: (id, b) => apiFetch(`/wms-pro/cycle-counts/${id}/submit-count`, { method: 'POST', body: b }),
    approveCycleCountVariance: (id, varianceNote) => apiFetch(`/wms-pro/cycle-counts/${id}/approve-variance`, { method: 'POST', body: { varianceNote } }),
    adjustCycleCount: (id) => apiFetch(`/wms-pro/cycle-counts/${id}/adjust`, { method: 'POST' }),
    pickWaves: (f) => apiFetch('/wms-pro/pick-waves' + qs(f)).then(extractList),
    createPickWave: (b) => apiFetch('/wms-pro/pick-waves', { method: 'POST', body: b }),
    releasePickWave: (id) => apiFetch(`/wms-pro/pick-waves/${id}/release`, { method: 'POST' }),
    pickWaveTask: (waveId, taskId, qtyPicked) => apiFetch(`/wms-pro/pick-waves/${waveId}/tasks/${taskId}/pick`, { method: 'POST', body: { qtyPicked } }),
    packPickWave: (waveId, b) => apiFetch(`/wms-pro/pick-waves/${waveId}/pack`, { method: 'POST', body: b }),
    shipPickWave: (waveId, b) => apiFetch(`/wms-pro/pick-waves/${waveId}/ship`, { method: 'POST', body: b }),
    deliverPickWave: (waveId, podSignedBy) => apiFetch(`/wms-pro/pick-waves/${waveId}/deliver`, { method: 'POST', body: { podSignedBy } }),
    biAgingTurnover: (f) => apiFetch('/wms-pro/bi/aging-turnover' + qs(f)),
    getBom: (prdid = '') => apiFetch('/w5/products/bom' + qs(prdid ? { prdid } : {})),
    saveBom: (b) => apiFetch('/w5/products/bom', { method: 'POST', body: b }),
  },

  // InvF_TempPrint & Closing Server APIs
  tempPrint: {
    types: () => apiFetch('/inv-temp-print/types'),
    list: (f) => apiFetch('/inv-temp-print' + qs(f)).then(extractList),
    get: (id) => apiFetch(`/inv-temp-print/${id}`),
    create: (b) => apiFetch('/inv-temp-print', { method: 'POST', body: b }),
    update: (id, b) => apiFetch(`/inv-temp-print/${id}`, { method: 'PUT', body: b }),
    remove: (id) => apiFetch(`/inv-temp-print/${id}`, { method: 'DELETE' }),
    preview: (id, b) => apiFetch(`/inv-temp-print/${id}/preview`, { method: 'POST', body: b || {} }),
    downloadPdf: (id, docId) => downloadExportFile(`/api/v1/inv-temp-print/${id}/pdf${qs({ docId })}`, `MiniWMS-MauIn-${id}.pdf`),
    // Structured Print Template Designer API (/api/v1/temp-print)
    listConfigs: (f) => apiFetch('/temp-print' + qs(f)),
    getConfig: (id) => apiFetch(`/temp-print/${id}`),
    createConfig: (b) => apiFetch('/temp-print', { method: 'POST', body: b }),
    updateConfig: (id, b) => apiFetch(`/temp-print/${id}`, { method: 'PUT', body: b }),
    removeConfig: (id) => apiFetch(`/temp-print/${id}`, { method: 'DELETE' }),
    previewPdfUrl: (id, docId) => `/api/v1/temp-print/${id}/preview-pdf${qs({ docId })}`,
    openPreviewPdf: async (id, title = 'Xem trước Mẫu in PDF', fileName = '', docId = null) => {
      const url = `/api/v1/temp-print/${id}/preview-pdf${qs({ docId })}`
      const res = await fetch(url, { method: 'GET', credentials: 'same-origin' })
      if (!res.ok) {
        const text = await res.text().catch(() => '')
        let msg = text
        try { const j = JSON.parse(text); msg = j?.error || j?.msg || msg } catch { /* ignore */ }
        throw new Error(msg || `Lỗi xem trước PDF HTTP ${res.status}`)
      }
      const blob = await res.blob()
      const blobUrl = URL.createObjectURL(blob)
      const safeFile = fileName || parseDownloadFilename(res, `MiniWMS-TempPrint-${id}.pdf`)
      if (typeof window !== 'undefined' && typeof window.__VINACORE_OPEN_PDF_PREVIEW__ === 'function') {
        window.__VINACORE_OPEN_PDF_PREVIEW__({
          url: blobUrl,
          title: title || safeFile,
          fileName: safeFile,
          revokeOnClose: true
        })
        return
      }
      const a = document.createElement('a')
      a.href = blobUrl
      a.download = safeFile
      document.body.appendChild(a)
      a.click()
      document.body.removeChild(a)
      setTimeout(() => URL.revokeObjectURL(blobUrl), 1000)
    },
    downloadPreviewPdfDirect: async (id, fileName = '', docId = null) => {
      const url = `/api/v1/temp-print/${id}/preview-pdf${qs({ docId })}`
      const res = await fetch(url, { method: 'GET', credentials: 'same-origin' })
      if (!res.ok) {
        const text = await res.text().catch(() => '')
        let msg = text
        try { const j = JSON.parse(text); msg = j?.error || j?.msg || msg } catch { /* ignore */ }
        throw new Error(msg || `Lỗi tải PDF HTTP ${res.status}`)
      }
      const blob = await res.blob()
      const blobUrl = URL.createObjectURL(blob)
      const safeFile = fileName || parseDownloadFilename(res, `MiniWMS-TempPrint-${id}.pdf`)
      const a = document.createElement('a')
      a.href = blobUrl
      a.download = safeFile
      document.body.appendChild(a)
      a.click()
      document.body.removeChild(a)
      setTimeout(() => URL.revokeObjectURL(blobUrl), 1000)
    }
  },
  masterServer: {
    health: () => apiFetch('/master-server/health'),
    nextSeq: (seqType, prefix) => apiFetch('/master-server/seq/next', { method: 'POST', body: { seqType, prefix } }),
    networks: (q) => apiFetch('/master-server/networks' + qs({ q })),
    nnt: (mst) => apiFetch(`/master-server/nnt/${encodeURIComponent(mst)}`),
  },
  reportServer: {
    invAudit: (f) => apiFetch('/report-server/inv-audit' + qs(f)),
    invOut: (f) => apiFetch('/report-server/inv-out' + qs(f)),
    invoices: (f) => apiFetch('/report-server/invoices' + qs(f)),
    nnt: (q) => apiFetch('/report-server/nnt' + qs({ q })),
    downloadPdf: async (reportType, warehouseId) => {
      const res = await fetch('/api/v1/report-server/render-pdf', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ reportType, warehouseId: warehouseId || null })
      })
      if (!res.ok) throw new Error(`Lỗi tải PDF ReportServer HTTP ${res.status}`)
      const blob = await res.blob()
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `MiniWMS-ReportServer-${reportType}.pdf`
      document.body.appendChild(a)
      a.click()
      document.body.removeChild(a)
      setTimeout(() => URL.revokeObjectURL(url), 1000)
    }
  },
  syncInvoiceTempGroups: () => apiFetch('/invoice-temp-groups/sync-inventory', { method: 'POST' }),

  // Multi-Step Approval Matrix & Unified Inbox
  approvalMatrix: {
    rules: (docType) => apiFetch('/approval-matrix/rules' + qs({ docType })).then(extractList),
    createRule: (b) => apiFetch('/approval-matrix/rules', { method: 'POST', body: b }),
    updateRule: (id, b) => apiFetch(`/approval-matrix/rules/${id}`, { method: 'PUT', body: b }),
    deleteRule: (id) => apiFetch(`/approval-matrix/rules/${id}`, { method: 'DELETE' }),
    matchRule: (docType, amount) => apiFetch('/approvals/match-rule' + qs({ docType, amount })),
    byDoc: (docType, docId, docCode) => apiFetch('/approvals/by-doc' + qs({ docType, docId, docCode })),
    inbox: (f) => apiFetch('/approvals/inbox' + qs(f)),
    getInstance: (id) => apiFetch(`/approvals/${id}`),
    submit: (b) => apiFetch('/approvals/submit', { method: 'POST', body: b }),
    decide: (id, b) => apiFetch(`/approvals/${id}/decide`, { method: 'POST', body: b }),
    escalateOverdue: () => apiFetch('/approvals/escalate-overdue', { method: 'POST' }),
  },

  // Replenishment Planner
  replenishment: {
    plan: (f) => apiFetch('/replenishment/plan' + qs(f)),
    createReceiptDraft: (b) => apiFetch('/replenishment/create-receipt-draft', { method: 'POST', body: b }),
  },

  // Lot Genealogy & Mock Recall
  genealogy: {
    catalog: () => apiFetch('/trace/genealogy'),
    trace: (lotOrSerial, params = {}) =>
      apiFetch(`/trace/genealogy/${encodeURIComponent(lotOrSerial)}` + qs(params)),
    campaigns: () => apiFetch('/recalls').then(extractList),
    simulate: (b) => apiFetch('/recalls/simulate', { method: 'POST', body: b }),
    quarantine: (id, b) => apiFetch(`/recalls/${id}/quarantine`, { method: 'POST', body: b || {} }),
  },

  // Enterprise Audit Trail & Field-Level Diff
  auditTrail: {
    list: (f = {}) => apiFetch('/audit-trail' + qs(f)),
    diff: (entryId) => apiFetch(`/audit-trail/${entryId}/diff`),
    restorePreview: (entryId) => apiFetch(`/audit-trail/${entryId}/restore-preview`, { method: 'POST' }),
  },

  // Generic & Reports
  list: (path, f) => apiFetch(path + qs(f)).then(extractList),
  get: (path, key) => apiFetch(`${path}/${encodeURIComponent(key)}`),
  create: (path, b) => apiFetch(path, { method: 'POST', body: b }),
  update: (path, key, b) => apiFetch(`${path}/${encodeURIComponent(key)}`, { method: 'PUT', body: b }),
  remove: (path, key) => apiFetch(`${path}/${encodeURIComponent(key)}`, { method: 'DELETE' }),
  action: (path, key, act, b) => apiFetch(`${path}/${encodeURIComponent(key)}/${act}`, { method: 'POST', body: b }),
  report: (path, f) => apiFetch(path + qs(f)),
}
