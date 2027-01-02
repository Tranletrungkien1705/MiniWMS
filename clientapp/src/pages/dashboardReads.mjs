import { useCallback, useEffect, useRef, useState } from 'react'
import { apiFetch } from '../api'

// These are the existing dashboard's seven native READ endpoints. No export or write path.
export const DASHBOARD_READS = Object.freeze({
  dash: '/dashboard',
  balances: '/balances',
  docs: '/docs',
  reservations: '/wms-pro/reservations?status=RESERVED',
  putaways: '/wms-pro/putaway-tasks',
  waves: '/wms-pro/pick-waves',
  cycles: '/wms-pro/cycle-counts'
})
const record = v => v !== null && typeof v === 'object' && !Array.isArray(v)
const text = v => typeof v === 'string' && v.trim().length > 0
const optionalText = v => v == null || typeof v === 'string'
const integer = Number.isSafeInteger
const count = v => integer(v) && v >= 0
const id = v => integer(v) && v > 0
const num = v => typeof v === 'number' && Number.isFinite(v)
const date = v => text(v) && /^\d{4}-\d{2}-\d{2}T/.test(v) && Number.isFinite(Date.parse(v))
const unique = (items, key) => new Set(items.map(key)).size === items.length
const isBalance = b => record(b) && id(b.warehouseId) && text(b.warehouse) && id(b.productId) &&
  text(b.productCode) && text(b.productName) && text(b.uom) && integer(b.qty) && count(b.minStock) &&
  num(b.costPrice) && num(b.value) && typeof b.low === 'boolean' && b.low === (b.minStock > 0 && b.qty <= b.minStock)
const isDoc = d => record(d) && id(d.id) && text(d.code) && [0,1,2].includes(d.type) &&
  [0,1,2].includes(d.status) && text(d.typeText) && text(d.statusText) && text(d.statusCss) &&
  date(d.date) && date(d.createdAt) && integer(d.totalQty) && optionalText(d.partnerName) &&
  optionalText(d.fromWarehouse) && optionalText(d.toWarehouse)
const isReservation = r => record(r) && id(r.id) && id(r.warehouseId) && id(r.productId) &&
  num(r.qtyReserved) && r.qtyReserved >= 0 && r.status === 'RESERVED'
const putawayStates = ['PENDING','COMPLETED']
const waveStates = ['DRAFT','RELEASED','PICKING','PACKED','SHIPPED','DELIVERED']
const cycleStates = ['Draft','Counted','Approved','Adjusted']
const cycleFormStates = ['PENDING','APPROVE','CANCEL','FINISH']
const isTask = (r,states) => record(r) && id(r.id) && states.includes(r.status)
const isCycle = r => record(r) && id(r.id) && cycleStates.includes(r.cycleStatus) && cycleFormStates.includes(r.status) &&
  (r.cycleStatus !== 'Adjusted' || ['CANCEL','FINISH'].includes(r.status))

/** Accept only the native envelope for each endpoint; successful empty and unknown are different. */
export function acceptedDashboardRead(key, raw) {
  if (key === 'dash') {
    if (!record(raw) || !['warehouses','products','postedDocs','draftDocs','lowStock'].every(k => count(raw[k])) ||
        !integer(raw.totalOnHand) || !num(raw.inventoryValue)) return null
    return raw
  }
  if (key === 'balances' || key === 'docs') {
    if (!Array.isArray(raw) || !raw.every(key === 'balances' ? isBalance : isDoc) ||
        !unique(raw,key === 'balances' ? b => b.warehouseId + ':' + b.productId : d => d.id)) return null
    return raw
  }
  const validate = key === 'reservations' ? isReservation : key === 'putaways' ? r => isTask(r,putawayStates) : key === 'waves' ? r => isTask(r,waveStates) : key === 'cycles' ? isCycle : null
  if (!validate || !record(raw) || Object.keys(raw).length !== 1 || !Array.isArray(raw.items) ||
      !raw.items.every(validate) || !unique(raw.items, r => r.id)) return null
  return raw.items
}

export function commonBalanceUnit(rows) {
  if (!Array.isArray(rows) || rows.length === 0 || rows.some(b => !text(b.uom))) return null
  const units = new Set(rows.map(b => b.uom))
  return units.size === 1 ? rows[0].uom : null
}

// Count native states only: completed putaways, shipped waves, cancelled or finished
// forms cannot be presented as actionable pending work. Invalid/unknown state data
// is rejected as a whole by acceptedDashboardRead, so it cannot create an all-clear.
export function dashboardPendingCount(key, rows) {
  if (key === 'putaways') return rows.filter(r => r.status === 'PENDING').length
  if (key === 'waves') return rows.filter(r => ['DRAFT','RELEASED','PICKING','PACKED'].includes(r.status)).length
  if (key === 'cycles') return rows.filter(r => ['PENDING','APPROVE'].includes(r.status) && ['Draft','Counted','Approved'].includes(r.cycleStatus)).length
  return 0
}

// App.jsx statically imports DashboardPage (including this module). A known auth
// change or pagehide is document-wide, even while the route is absent. Only a new
// document can begin a fresh set of dashboard reads through native session checks.
let documentHeld = false
const listeners = new Set()
const heldParts = () => Object.fromEntries(Object.keys(DASHBOARD_READS).map(k=>[k,{phase:'held'}]))
const holdDocument = () => {
  documentHeld = true
  listeners.forEach(hold => hold())
}
if (typeof window !== 'undefined') {
  window.addEventListener('vina:auth-changed',holdDocument)
  window.addEventListener('pagehide',holdDocument)
}

// Each mount owns its active request map, but never resets the document latch.
export function useDashboardReads() {
  const [parts, setParts] = useState(() => documentHeld ? heldParts() : {})
  const alive = useRef(false)
  const active = useRef(new Map())
  const read = useCallback(key => {
    if (!alive.current || documentHeld || !Object.hasOwn(DASHBOARD_READS,key)) return
    active.current.get(key)?.abort()
    const controller = new AbortController()
    active.current.set(key,controller)
    setParts(p => ({...p,[key]:{phase:'loading'}}))
    const current = () => alive.current && !documentHeld && active.current.get(key) === controller && !controller.signal.aborted
    apiFetch(DASHBOARD_READS[key], {method:'GET', cache:'no-store', redirect:'error', _vcRefreshRetried:true, signal:controller.signal})
      .then(raw => {
        if (!current()) return
        const data = acceptedDashboardRead(key,raw)
        setParts(p => ({...p,[key]:data === null ? {phase:'error',invalid:true} : {phase:'ready',data}}))
      })
      .catch(() => { if (current()) setParts(p => ({...p,[key]:{phase:'error'}})) })
  }, [])
  useEffect(() => {
    alive.current = true
    const hold = () => {
      active.current.forEach(c => c.abort())
      active.current.clear()
      setParts(heldParts())
    }
    listeners.add(hold)
    if (documentHeld) hold()
    else Object.keys(DASHBOARD_READS).forEach(read)
    return () => {
      alive.current = false
      listeners.delete(hold)
      active.current.forEach(c => c.abort())
      active.current.clear()
    }
  }, [read])
  const visible = documentHeld ? heldParts() : parts
  const part = key => ({...(visible[key] || {phase:'loading'}), retry:() => read(key)})
  return {parts:visible,part}
}
