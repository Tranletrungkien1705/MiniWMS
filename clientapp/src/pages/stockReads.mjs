import { useLayoutEffect, useRef, useState } from 'react'
import { actorKey } from '../components/invInAllocation.js'

const object = v => v !== null && typeof v === 'object' && !Array.isArray(v)
const text = v => typeof v === 'string' && v.trim() !== ''
const id = v => Number.isSafeInteger(v) && v > 0
const count = v => Number.isSafeInteger(v) && v >= 0
const num = v => typeof v === 'number' && Number.isFinite(v)
const distinct = (rows,key) => new Set(rows.map(key)).size === rows.length
const norm = v => String(v ?? '').trim().toUpperCase()
const unfilteredWarehouse = v => v === '' || v === null || v === undefined
const validWarehouseId = v => (typeof v === 'number' || (typeof v === 'string' && /^[1-9]\d*$/.test(v))) && id(Number(v))
const path = '/api/v1'

export function stockPath(kind, filter = {}) {
  if (kind === 'warehouses') return path + '/warehouses'
  if (kind === 'balances') {
    const v = filter.warehouseId
    if (unfilteredWarehouse(v)) return path + '/balances'
    if (!validWarehouseId(v)) return null
    return path + '/balances?warehouseId=' + Number(v)
  }
  if (kind !== 'card' || !validCardFilter(filter)) return null
  const params = new URLSearchParams()
  for (const k of ['ProductCodeUser','InvCodes','ApprDTimeUTCFrom','ApprDTimeUTCTo','Page','PageSize']) {
    const v = String(filter[k] ?? '').trim()
    if (v) params.set(k,v)
  }
  return path + '/reports/warehouse-card?' + params
}
function validDay(v) {
  if (v === '') return true
  return /^\d{4}-\d{2}-\d{2}$/.test(v) && Number.isFinite(Date.parse(v)) &&
    new Date(v+'T00:00:00Z').toISOString().slice(0,10) === v && v < '9999-12-31'
}
export function validCardFilter(f) {
  return text(f?.ProductCodeUser) && typeof f.InvCodes === 'string' &&
    (!f.InvCodes.trim() || f.InvCodes.split(',').some(v=>v.trim())) &&
    validDay(f.ApprDTimeUTCFrom) && validDay(f.ApprDTimeUTCTo) &&
    (!f.ApprDTimeUTCFrom || !f.ApprDTimeUTCTo || f.ApprDTimeUTCFrom <= f.ApprDTimeUTCTo) &&
    id(f.Page) && [15,25,50].includes(f.PageSize)
}
export function acceptedStockRead(kind, raw, filter = {}) {
  if (kind === 'warehouses') {
    return Array.isArray(raw) && raw.every(w=>object(w) && id(w.id) && text(w.code) && text(w.name)) &&
      distinct(raw,w=>w.id) ? raw : null
  }
  if (kind === 'balances') {
    if (!unfilteredWarehouse(filter.warehouseId) && !validWarehouseId(filter.warehouseId)) return null
    return Array.isArray(raw) && raw.every(b=>object(b) && id(b.warehouseId) && id(b.productId) &&
      text(b.warehouse) && text(b.productCode) && text(b.productName) && text(b.uom) &&
      Number.isSafeInteger(b.qty) && count(b.minStock) && num(b.costPrice) && num(b.value) &&
      typeof b.low === 'boolean' && b.low === (b.minStock > 0 && b.qty <= b.minStock) &&
      (unfilteredWarehouse(filter.warehouseId) || b.warehouseId === Number(filter.warehouseId))) &&
      distinct(raw,b=>b.warehouseId+':'+b.productId) ? raw : null
  }
  if (kind !== 'card' || !validCardFilter(filter) || !object(raw) || !Array.isArray(raw.items) ||
      !count(raw.totalCount) || raw.page !== filter.Page || raw.pageSize !== filter.PageSize ||
      raw.pageCount !== Math.max(1,Math.ceil(raw.totalCount/raw.pageSize)) || raw.page > raw.pageCount ||
      raw.items.length !== Math.min(raw.pageSize,Math.max(0,raw.totalCount-(raw.page-1)*raw.pageSize)) ||
      !num(raw.openingBalance) || !num(raw.closingBalance)) return null
  const code = norm(filter.ProductCodeUser)
  const wh = filter.InvCodes.split(',').map(norm).filter(Boolean)
  const actions = ['IN','OUT','MOVE_IN','MOVE_OUT','CUSRETURN','AUDITIN','RETURNSUP','AUDITOUT']
  if (!raw.items.every(r=>object(r) && text(r.docNo) && text(r.invCode) && text(r.invName) &&
      text(r.productCode) && typeof r.mp_ProductCodeUser === 'string' && text(r.mp_ProductName) && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(r.orgID || '') &&
      (norm(r.productCode) === code || (text(r.mp_ProductCodeUser) && norm(r.mp_ProductCodeUser) === code)) &&
      (!wh.length || wh.includes(norm(r.invCode))) && actions.includes(r.inventoryAction) &&
      num(r.qtyTrans) && num(r.totalQtyInv) &&
      (/^(IN|MOVE_IN|CUSRETURN|AUDITIN)$/.test(r.inventoryAction) ? r.qtyTrans >= 0 : r.qtyTrans <= 0) &&
      /^\d{4}-\d{2}-\d{2}$/.test(r.dateDoc) &&
      (!filter.ApprDTimeUTCFrom || r.dateDoc >= filter.ApprDTimeUTCFrom) &&
      (!filter.ApprDTimeUTCTo || r.dateDoc <= filter.ApprDTimeUTCTo))) return null
  if (new Set(raw.items.map(r=>norm(r.productCode))).size > 1 || new Set(raw.items.map(r=>r.orgID.toLowerCase())).size > 1 ||
      !distinct(raw.items,r=>JSON.stringify([r.docNo,r.invCode,r.inventoryAction]))) return null
  // With no native row, this response cannot distinguish a missing code from an empty valid card.
  return raw
}
export const filterBalances = (rows,q) => rows.filter(r=>[r.productCode,r.productName,r.warehouse]
  .some(v=>String(v).toLowerCase().includes(String(q).trim().toLowerCase())))
export function stockTotals(rows) {
  const units = [...new Set(rows.map(r=>r.uom))]
  return { unit:units.length===1?units[0]:null, qty:units.length===1?rows.reduce((sum,r)=>sum+r.qty,0):null,
    value:rows.reduce((sum,r)=>sum+r.value,0), low:rows.filter(r=>r.low).length }
}
export const stockMovement = row => ({ qtyIn:Math.max(0,row.qtyTrans), qtyOut:Math.max(0,-row.qtyTrans) })
export const ownsStockRoute = hash => /^#\/stock\/?(?:\?|$)/.test(hash)

let held = false, documentActor = null
const listeners = new Set()
function hold() {
  held = true
  listeners.forEach(fn=>fn())
}
if (typeof window !== 'undefined') {
  window.addEventListener('vina:auth-changed',hold)
  window.addEventListener('pagehide',hold)
}
const isCurrentRoute = () => ownsStockRoute(window.location.hash)
export const stockAvailable = () => !held && isCurrentRoute()

// Existing same-origin routes only. No automatic refresh/replay after a failed session.
export async function stockFetch(url,signal,init = {}) {
  const response = await fetch(url,{ credentials:'same-origin', method:'GET', cache:'no-store',
    redirect:'error', _vcRefreshRetried:true, signal, ...init })
  if (!signal?.aborted && (response.status === 401 || response.status === 403)) hold()
  if (!response.ok) throw Error('Không đọc được dữ liệu (HTTP '+response.status+').')
  return response
}
export async function verifyStockActor(signal) {
  if (!stockAvailable() || signal?.aborted) throw Error('Phiên tra cứu đã thay đổi.')
  const who = await (await stockFetch('/api/whoami',signal)).json()
  if (signal?.aborted || !stockAvailable()) throw Error('Phiên tra cứu đã thay đổi.')
  let key
  try { key = actorKey(who) } catch { hold(); throw Error('Không xác minh được phiên MiniWMS.') }
  if (documentActor !== null && documentActor !== key) { hold(); throw Error('Phiên tra cứu đã thay đổi.') }
  documentActor = key
  return key
}
export function useStockRead(kind, filter, active, revision = 0) {
  const endpoint = active ? stockPath(kind,filter) : null
  const key = endpoint ? endpoint + '|' + revision : ''
  const [state,setState] = useState({key:'',phase:'idle'})
  const [attempt,setAttempt] = useState(0)
  const request = useRef(null)
  useLayoutEffect(()=>{
    const onHold = ()=>{request.current?.abort(); setState({key,phase:'held'})}
    listeners.add(onHold)
    if (held) onHold()
    else if (endpoint) {
      const controller = new AbortController()
      request.current = controller
      const signal = controller.signal
      const current = ()=>request.current===controller && !signal.aborted && stockAvailable()
      setState({key,attempt,phase:'loading'})
      ;(async()=>{
        const actor = await verifyStockActor(signal)
        if (!current()) return
        const response = await stockFetch(endpoint,signal)
        const data = acceptedStockRead(kind,await response.json(),filter)
        if (!current()) return
        if (actor !== await verifyStockActor(signal) || !current()) return
        setState({key,attempt,phase:data===null?'error':'ready',data:data??undefined,invalid:data===null})
      })().catch(()=>{if(current())setState({key,attempt,phase:'error'})})
    }
    return ()=>{ listeners.delete(onHold); request.current?.abort(); request.current=null }
  },[key,attempt])
  const retry = ()=>{request.current?.abort(); setAttempt(a=>a+1)}
  if (held) return {phase:'held',retry}
  if (!endpoint) return {phase:'idle',retry}
  return {...(state.key===key && state.attempt===attempt ? state : {phase:'loading'}),retry}
}
