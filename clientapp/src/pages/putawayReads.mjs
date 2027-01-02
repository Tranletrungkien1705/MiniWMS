import { useLayoutEffect, useRef, useState } from 'react'
import { actorKey } from '../components/invInAllocation.js'

export const PUTAWAY_TASKS = '/api/v1/wms-pro/putaway-tasks'
export const PUTAWAY_DOCS = '/api/v1/inv-in/search?Page=1&PageSize=30&Status=Posted'
const id = v => Number.isInteger(v) && v > 0 && v <= 2147483647
const text = v => typeof v === 'string' && v.trim() !== ''
const optional = v => v == null || typeof v === 'string'
const number = v => typeof v === 'number' && Number.isFinite(v)
const unique = rows => new Set(rows.map(r => r.id)).size === rows.length
export function acceptedPutaway(tasks, docs) {
  const rows = tasks?.items, incoming = docs?.items
  if (!Array.isArray(rows) || !rows.every(r => id(r?.id) && text(r.taskNo) && id(r.stockDocId) && text(r.docCode) &&
    id(r.warehouseId) && typeof r.warehouseCode === 'string' && typeof r.warehouseName === 'string' &&
    id(r.productId) && typeof r.productCode === 'string' && typeof r.productName === 'string' &&
    optional(r.productLotNo) && optional(r.serialNo) && number(r.qty) && text(r.zoneType) &&
    text(r.suggestedBinCode) && optional(r.actualBinCode) && ['PENDING','COMPLETED'].includes(r.status) &&
    text(r.createdAt) && optional(r.completedAt) && optional(r.assignedTo) && optional(r.completedBy) && optional(r.remark)) || !unique(rows)) return null
  if (!Array.isArray(incoming) || !Number.isSafeInteger(docs.totalCount) || docs.totalCount < 0 ||
    docs.page !== 1 || docs.pageSize !== 30 || docs.pageCount !== Math.max(1,Math.ceil(docs.totalCount/30)) ||
    incoming.length !== Math.min(30,docs.totalCount) || !incoming.every(d => id(d?.id) && text(d.ifInvInNo) &&
    d.ifInvInStatus === 'APPROVE' && (d.toWarehouseId == null || id(d.toWarehouseId)) && optional(d.invCodeIn) && number(d.totalQty)) ||
    !unique(incoming)) return null
  // Keep just the native document selection fields, never customer or invoice details.
  return { tasks:rows, docs:incoming.map(({id,ifInvInNo,toWarehouseId,invCodeIn,totalQty}) => ({id,ifInvInNo,toWarehouseId,invCodeIn,totalQty})), docTotal:docs.totalCount }
}
export const eligiblePutawayDoc = d => id(d?.toWarehouseId) && text(d.invCodeIn)
export const selectedPutawayDoc = (docs,value) => docs.find(d => eligiblePutawayDoc(d) && String(d.id) === value) || null
export const putawayCounts = rows => ({ pending:rows.filter(r=>r.status==='PENDING').length, completed:rows.filter(r=>r.status==='COMPLETED').length })
export const ownsPutawayRoute = hash => /^#\/execution\/?(?:\?|$)/.test(hash)

let documentActor = null, started = false, held = false
const listeners = new Set()
function hold() { if (started) { held=true; listeners.forEach(fn=>fn()) } }
if (typeof window !== 'undefined') {
  window.addEventListener('vina:auth-changed',hold)
  window.addEventListener('pagehide',hold)
  window.addEventListener('pageshow',e=>{if(e.persisted)hold()})
}
const available = () => !held && ownsPutawayRoute(window.location.hash)
const stale = () => Error('Phạm vi cất hàng đã thay đổi; chưa xuất dữ liệu.')
async function read(url,signal) {
  const r=await fetch(url,{credentials:'same-origin',method:'GET',signal,cache:'no-store',redirect:'error',_vcRefreshRetried:true})
  if (!signal.aborted && (r.status===401 || r.status===403)) hold()
  if (!r.ok) throw Error('Không đọc được dữ liệu cất hàng.')
  return r.json()
}
async function verifyActor(signal) {
  if (!available() || signal.aborted) throw stale()
  const data=await read('/api/whoami',signal)
  if (!available() || signal.aborted) throw stale()
  let actor
  try { actor=actorKey(data) } catch { hold();throw stale() }
  if(documentActor!==null && documentActor!==actor) {hold();throw stale()}
  documentActor=actor
  return actor
}
export function usePutawayReads(active) {
  const [state,setState]=useState({phase:'loading'})
  const [exporting,setExporting]=useState(false)
  const current=useRef(null), request=useRef(null), exportingRequest=useRef(null), live=useRef(false), routeHash=useRef(null)
  const cancel=()=>{ current.current=null;request.current?.abort();request.current=null;exportingRequest.current?.abort();exportingRequest.current=null }
  const routeCurrent=()=>available() && routeHash.current===window.location.hash
  const owns=snapshot=>live.current && routeCurrent() && snapshot?.phase==='ready' && current.current===snapshot
  useLayoutEffect(()=>{
    live.current=active
    const invalidate=()=>{cancel();setState({phase:'held'});setExporting(false)}
    const routeChange=()=>{if(!routeCurrent()){cancel();setState({phase:'error'});setExporting(false)}}
    if(active) { started=true;routeHash.current=window.location.hash;listeners.add(invalidate);window.addEventListener('hashchange',routeChange);if(held)invalidate();else setState({phase:'loading'}) }
    else {cancel();setState({phase:'loading'});setExporting(false)}
    return ()=>{live.current=false;listeners.delete(invalidate);window.removeEventListener('hashchange',routeChange);cancel()}
  },[active])
  const refresh=async()=>{
    if(!live.current || !available())return
    cancel();routeHash.current=window.location.hash;setExporting(false);const controller=new AbortController(),signal=controller.signal
    request.current=controller;setState({phase:'loading'})
    const fresh=()=>live.current && routeCurrent() && !signal.aborted && request.current===controller
    try {
      const actor=await verifyActor(signal)
      if(!fresh())return
      const [tasks,docs]=await Promise.all([read(PUTAWAY_TASKS,signal),read(PUTAWAY_DOCS,signal)])
      if(!fresh())return
      const data=acceptedPutaway(tasks,docs)
      if(actor!==await verifyActor(signal)||!fresh())return
      const next=data?{phase:'ready',...data}:{phase:'error'}
      current.current=next;setState(next)
    }catch {if(fresh()){current.current=null;setState({phase:'error'});controller.abort()}}
  }
  const exportOwned=async(snapshot,fn,payload)=>{
    if(!owns(snapshot)||exportingRequest.current)throw stale()
    const controller=new AbortController(),signal=controller.signal
    exportingRequest.current=controller;setExporting(true)
    const assertCurrent=()=>{if(!owns(snapshot)||signal.aborted||exportingRequest.current!==controller)throw stale()}
    try{
      const actor=await verifyActor(signal);assertCurrent()
      await fn(payload,{fetchOptions:{signal,cache:'no-store',redirect:'error',_vcRefreshRetried:true},
        beforeDownload:async()=>{assertCurrent();if(actor!==await verifyActor(signal))throw stale();assertCurrent()},
        assertCurrent})
    }catch{throw stale()}
    finally{if(exportingRequest.current===controller){exportingRequest.current=null;setExporting(false)}}
  }
  const leave=()=>{live.current=false;cancel();setExporting(false);setState({phase:'loading'})}
  return {snapshot:active?(held?{phase:'held'}:state):{phase:'loading'},refresh,owns,exportOwned,exporting,leave}
}
