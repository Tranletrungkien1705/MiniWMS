// Import-only allocation rules. The server still owns inventory, status and permissions.
const fail = (text) => { throw new Error(text) }
const positiveId = (n) => Number.isSafeInteger(n) && n > 0
const text = (v) => typeof v === 'string' && v.trim().length > 0
const optional = (v) => v == null || v === '' ? null : v
const sortById = (a, b) => a.id - b.id

export function lotCents(value) {
  const m = String(value ?? '').trim().match(/^(\d+)(?:[.,](\d{1,2}))?$/)
  if (!m) return null
  const cents = Number(m[1]) * 100 + Number((m[2] || '').padEnd(2, '0'))
  return Number.isSafeInteger(cents) && cents > 0 && cents <= 214748364700 ? cents : null
}
export function formatCents(cents) {
  if (cents == null) return '—'
  const n = Math.abs(cents)
  return (cents < 0 ? '−' : '') + String(Math.floor(n / 100)) + (n % 100 ? ',' + String(n % 100).padStart(2, '0') : '')
}
function dateValue(value) {
  if (value == null || value === '') return null
  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}(?:T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})?)?$/.test(value)) fail('Ngày không hợp lệ.')
  const day = value.slice(0, 10)
  const dt = new Date(day + 'T00:00:00Z')
  if (!Number.isFinite(dt.getTime()) || dt.toISOString().slice(0, 10) !== day) fail('Ngày không hợp lệ.')
  return value.length === 10 ? value + 'T00:00:00' : value.replace(/\.0+(?=Z|[+-]\d{2}:\d{2}$|$)/, '')
}

export function actorKey(who) {
  if (who?.app !== 'miniwms' || !text(who.sub) || (who.tenant != null && typeof who.tenant !== 'string') || !Array.isArray(who.roles) || who.roles.some(r => !text(r)) || who.roles.length === 0) fail('Không xác minh được phiên MiniWMS.')
  // Keep exact tenant identity; null is distinct from any named tenant.
  return JSON.stringify([who.sub, who.tenant ?? null, [...who.roles].sort()])
}

export function inspectDocument(doc, id) {
  if (!positiveId(id) || doc?.id !== id || !text(doc.ifInvInNo) ||
      !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(doc.orgId || '') ||
      !positiveId(doc.warehouseId) || !text(doc.invCodeIn) ||
      !['PENDING', 'APPROVE', 'CANCEL'].includes(doc.ifInvInStatus) ||
      !Object.prototype.hasOwnProperty.call(doc, 'updatedAt') || (doc.updatedAt != null && typeof doc.updatedAt !== 'string') ||
      !Array.isArray(doc.lines)) fail('Không xác minh được đúng phiếu nhập, kho hoặc trạng thái.')
  const groups = new Map(), seen = new Set()
  const lines = doc.lines.map(l => {
    if (!positiveId(l?.id) || seen.has(l.id) || !positiveId(l.productId) || !Number.isInteger(l.qty) || l.qty <= 0 || !text(l.productCode)) fail('Dòng hàng trên máy chủ không hợp lệ.')
    seen.add(l.id)
    const g = groups.get(l.productId) || { id: l.productId, code: l.productCode, name: l.productName || l.productCode, qty: 0, lot: false, serial: false }
    if (g.code !== l.productCode) fail('Mã hàng không nhất quán.')
    g.qty += l.qty
    if (!Number.isSafeInteger(g.qty) || g.qty > 2147483647) fail('Số lượng hàng vượt giới hạn.')
    g.lot ||= l.flagLot === true
    g.serial ||= l.flagSerial === true
    groups.set(l.productId, g)
    return { id: l.id, productId: l.productId, productCode: l.productCode, qty: l.qty, flagLot: l.flagLot, flagSerial: l.flagSerial,
      location: optional(l.invCodeInActual), lotNo: optional(l.lotNo), serialNo: optional(l.serialNo), revision: optional(l.logLuAt), codeGuid: optional(l.codeGuid) }
  }).sort(sortById)
  const org = doc.orgId.toLowerCase()
  const revision = JSON.stringify({ id, org, code: doc.ifInvInNo, warehouseId: doc.warehouseId, warehouseCode: doc.invCodeIn, status: doc.ifInvInStatus,
    createdAt: doc.createdAt, updatedAt: doc.updatedAt, flagQr:doc.flagQr, logLuAt:optional(doc.logLuAt), codeGuid: optional(doc.codeGuid), lines })
  return { doc, id, org, code: doc.ifInvInNo, warehouseId: doc.warehouseId, warehouseCode: doc.invCodeIn, status: doc.ifInvInStatus, groups: [...groups.values()], lineStates: lines, lineTargets: JSON.stringify(lines.map(l => [l.id,l.productId,l.productCode,l.qty,l.location,l.codeGuid])), revision }
}

export function normalizedRow(kind, row) {
  const location = typeof row?.invCodeInActual === 'string' ? row.invCodeInActual.trim() : ''
  if (!location) fail('Vui lòng nhập vị trí kho.')
  if (kind === 'serials') {
    const code = typeof row.serialNo === 'string' ? row.serialNo.trim() : ''
    if (!code) fail('Vui lòng quét hoặc nhập Serial.')
    return { serialNo: code, invCodeInActual: location }
  }
  if (kind !== 'lots') fail('Loại phân bổ không hợp lệ.')
  const code = typeof row.productLotNo === 'string' ? row.productLotNo.trim() : ''
  const cents = lotCents(row.qty)
  if (!code || cents == null) fail('Nhập số lô và số lượng dương, tối đa hai chữ số thập phân.')
  return { productLotNo: code, invCodeInActual: location, qty: cents / 100, productionDate: dateValue(row.productionDate), expiredDate: dateValue(row.expiredDate), remark: typeof row.remark === 'string' ? row.remark.trim() || null : null }
}
// Ordinal-style case-insensitive local duplicate guard; server remains authoritative.
export const rowKey = (kind, row) => kind === 'serials' ? row.serialNo.toUpperCase() : JSON.stringify([row.productLotNo.toUpperCase(), row.invCodeInActual.toUpperCase()])
const canonicalRows = (kind, rows) => rows.map(r => normalizedRow(kind, r)).sort((a, b) => (rowKey(kind, a) < rowKey(kind, b) ? -1 : rowKey(kind, a) > rowKey(kind, b) ? 1 : 0))
export function totalCents(kind, rows) {
  if (kind === 'serials') return rows.length * 100
  return rows.reduce((sum, r) => {
    const c = lotCents(r.qty)
    if (c == null || !Number.isSafeInteger(sum + c)) fail('Số lượng lô không hợp lệ.')
    return sum + c
  }, 0)
}

export function validateDraft(kind, rows, qty, requireFull = true) {
  if (!Array.isArray(rows) || !positiveId(qty)) fail('Chưa xác minh số lượng trên phiếu.')
  const clean = rows.map(r => normalizedRow(kind, r))
  const keys = new Set()
  for (const row of clean) {
    const key = rowKey(kind, row)
    if (keys.has(key)) fail(kind === 'serials' ? 'Serial đã có trong bản nháp.' : 'Lô đã có tại vị trí này.')
    keys.add(key)
  }
  const count = totalCents(kind, clean)
  if (count > qty * 100) fail('Vượt số lượng trên phiếu.')
  if (requireFull && (!clean.length || count !== qty * 100)) fail('Phải phân bổ đủ số lượng ghi trên phiếu trước khi lưu.')
  return clean
}

export function inspectChildren(kind, raw, document) {
  if (raw?.docId !== document.id || raw.ifInvInNo !== document.code || raw.status !== document.status || !Array.isArray(raw.items)) fail('Danh sách phân bổ không khớp phiếu nhập.')
  const seenIds = new Set(), keys = new Set(), ids = new Set(document.groups.map(g => g.id))
  const rows = raw.items.map(item => {
    if (!positiveId(item?.id) || seenIds.has(item.id) || item.docId !== document.id || !ids.has(item.productId) || !text(item.status) || (document.status === 'PENDING' && item.status !== 'PENDING')) fail('Dòng phân bổ trên máy chủ không hợp lệ.')
    seenIds.add(item.id)
    const row = normalizedRow(kind, item)
    const key = JSON.stringify([item.productId, rowKey(kind, row)])
    if (keys.has(key)) fail('Máy chủ có dòng phân bổ trùng; cần kiểm tra lại.')
    keys.add(key)
    return { ...row, id: item.id, docId: item.docId, productId: item.productId, status: item.status, logLuAt: optional(item.logLuAt), logLuBy: optional(item.logLuBy), valDateExpired: kind === 'lots' ? optional(item.valDateExpired) : null }
  }).sort(sortById)
  return { rows, rawItems: raw.items, revision: JSON.stringify(rows) }
}

export function sameSnapshot(a, b) {
  return Boolean(a && b && a.actor === b.actor && a.document.revision === b.document.revision && a.children.revision === b.children.revision && a.otherChildren?.revision === b.otherChildren?.revision && a.qr?.revision === b.qr?.revision)
}
export function productRows(snapshot, productId) { return snapshot.children.rows.filter(r => r.productId === productId) }
export function sameRows(kind, a, b) {
  return JSON.stringify(canonicalRows(kind, a)) === JSON.stringify(canonicalRows(kind, b))
}
export function diffRows(kind, oldRows, newRows) {
  const a = new Map(canonicalRows(kind, oldRows).map(r => [rowKey(kind, r), r]))
  const b = new Map(canonicalRows(kind, newRows).map(r => [rowKey(kind, r), r]))
  const removed = [], added = [], changed = []
  for (const [key, old] of a) {
    if (!b.has(key)) removed.push(old)
    else if (JSON.stringify(old) !== JSON.stringify(b.get(key))) changed.push({ old, next: b.get(key) })
  }
  for (const [key, next] of b) if (!a.has(key)) added.push(next)
  return { removed, added, changed }
}

export function verifyMutationShape(kind, result, docId, productId, expected) {
  if (result?.ok !== true || result.count !== expected.length || !Array.isArray(result.items) || result.items.length !== expected.length ||
      result.items.some(r => !positiveId(r?.id) || r.docId !== docId || r.productId !== productId || r.status !== 'PENDING') ||
      new Set(result.items.map(r => r.id)).size !== result.items.length || !sameRows(kind, result.items, expected)) fail('Phản hồi lưu không khớp bản đã xác nhận.')
}

const volatilePending = new Map()
const markerKey = (id) => 'miniwms.inv-in-allocation.pending.v1:' + id
export function readPending(id, storage) {
  try {
    const useBrowser = storage == null || storage === globalThis.sessionStorage
    storage ||= globalThis.sessionStorage
    const raw = storage.getItem(markerKey(id))
    if (raw == null) return useBrowser && volatilePending.has(id) ? { unavailable:true } : null
    let m
    try { m = JSON.parse(raw) } catch { return { corrupt: true } }
    return m?.docId === id && positiveId(m.productId) && ['lots', 'serials'].includes(m.kind) && text(m.attempt) && /^[a-f0-9]{64}$/.test(m.scope || '') ? m : { corrupt: true }
  } catch { return { unavailable: true } }
}
export function putPending(marker, storage) {
  storage ||= globalThis.sessionStorage
  if (readPending(marker.docId, storage) !== null) fail('Có yêu cầu chưa được đối chiếu hoặc không mở được bộ nhớ phiên.')
  storage.setItem(markerKey(marker.docId), JSON.stringify(marker))
  const readBack = readPending(marker.docId, storage)
  if (!readBack || readBack.attempt !== marker.attempt || readBack.scope !== marker.scope) fail('Không lưu được dấu đối chiếu; chưa gửi yêu cầu.')
  if (storage === globalThis.sessionStorage) volatilePending.set(marker.docId, marker)
}
export function clearPending(marker, storage) {
  storage ||= globalThis.sessionStorage
  const current = readPending(marker.docId, storage)
  if (!current || current.attempt !== marker.attempt || current.scope !== marker.scope || current.productId !== marker.productId || current.kind !== marker.kind) fail('Dấu đối chiếu đã thay đổi.')
  storage.removeItem(markerKey(marker.docId))
  if (storage === globalThis.sessionStorage) volatilePending.delete(marker.docId)
  if (readPending(marker.docId, storage) !== null) fail('Chưa gỡ được dấu đối chiếu.')
}
export async function scopeHash(actor, document) {
  if (!globalThis.crypto?.subtle) fail('Không xác minh được phạm vi phiên an toàn.')
  const bytes = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(JSON.stringify([actor, document.org, document.id, document.code])))
  return [...new Uint8Array(bytes)].map(n => n.toString(16).padStart(2, '0')).join('')
}


export async function fetchAllocationSnapshot(request, id, kind) {
  if (!['lots', 'serials'].includes(kind)) fail('Loại phân bổ không hợp lệ.')
  const options = { cache: 'no-store', redirect: 'error', _vcRefreshRetried: true }
  const actor = actorKey(await request('/api/whoami', options))
  const first = inspectDocument(await request('/inv-in/' + id, options), id)
  const otherKind = kind === 'lots' ? 'serials' : 'lots'
  const [raw,otherRaw,qrRaw] = await Promise.all([kind,otherKind,'qr'].map(k=>request('/inv-in/' + id + '/' + k, options)))
  const children = inspectChildren(kind, raw, first)
  const otherChildren = inspectChildren(otherKind, otherRaw, first)
  if (qrRaw?.docId !== id || qrRaw.ifInvInNo !== first.code || qrRaw.status !== first.status || !Array.isArray(qrRaw.items) || qrRaw.items.some(q=>!positiveId(q?.id)||q.docId!==id||!positiveId(q.productId)||!text(q.qrCode)) || new Set(qrRaw.items.map(q=>q.id)).size!==qrRaw.items.length) fail('Danh sách QR không khớp phiếu nhập.')
  const qr = { rawItems:qrRaw.items, revision:JSON.stringify([...qrRaw.items].sort(sortById)) }
  const document = inspectDocument(await request('/inv-in/' + id, options), id)
  if (first.revision !== document.revision || actor !== actorKey(await request('/api/whoami', options))) fail('Phiếu hoặc phiên vừa thay đổi; hãy đọc lại.')
  return { actor, document, children, otherChildren, qr }
}

export function verifyPersisted(kind, before, after, productId, expected, reply) {
  const a = before.document, b = after.document
  if (before.otherChildren?.revision !== after.otherChildren?.revision || before.qr?.revision !== after.qr?.revision) fail('Phân bổ khác hoặc danh sách QR đã thay đổi khi lưu.')
  if (before.actor !== after.actor || a.id !== b.id || a.org !== b.org || a.code !== b.code || a.warehouseId !== b.warehouseId || a.warehouseCode !== b.warehouseCode ||
      b.status !== 'PENDING' || a.lineTargets !== b.lineTargets || JSON.stringify(a.groups.map(g => [g.id,g.code,g.qty]).sort()) !== JSON.stringify(b.groups.map(g => [g.id,g.code,g.qty]).sort())) fail('Phiếu hoặc phiên đã thay đổi sau khi gửi.')
  const flag = kind === 'serials' ? 'flagSerial' : 'flagLot'
  const summaryField = kind === 'serials' ? 'serialNo' : 'lotNo'
  const summary = expected.map(r => r[summaryField === 'serialNo' ? 'serialNo' : 'productLotNo']).join(',')
  for (let i=0; i<a.lineStates.length; i++) {
    const old = a.lineStates[i], now = b.lineStates[i]
    if (old.productId !== productId) { if (JSON.stringify(old) !== JSON.stringify(now)) fail('Dòng hàng khác đã thay đổi khi lưu.') }
    else {
      const { revision: oldRevision, ...oldFields } = old
      const { revision: nowRevision, ...newFields } = now
      if (JSON.stringify({...oldFields, [flag]:true, [summaryField]:summary}) !== JSON.stringify(newFields)) fail('Chưa xác minh được cờ và tổng hợp lô/Serial trên dòng hàng.')
    }
  }
  const oldOther = before.children.rows.filter(r => r.productId !== productId)
  const newOther = after.children.rows.filter(r => r.productId !== productId)
  const actual = productRows(after, productId)
  if (JSON.stringify(oldOther) !== JSON.stringify(newOther) || !sameRows(kind, actual, expected) ||
      JSON.stringify(actual.map(r => r.id).sort()) !== JSON.stringify(reply.items.map(r => r.id).sort())) fail('Chưa đối chiếu được chính xác dữ liệu sau khi lưu.')
  return true
}


// The mounted app uses HashRouter. Read the actual hash immediately, not the document path or a stale React render.
export function importHashOwnsRoute(routeKey, hash) {
  if (typeof routeKey !== 'string' || !routeKey.startsWith('inv-in:')) return true
  if (typeof hash !== 'string' || !hash.startsWith('#/')) return false
  const path = hash.slice(1).split(/[?#]/, 1)[0]
  return path === '/inv-in/' + routeKey.slice('inv-in:'.length)
}
