import React, { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'
import { Barcode, Boxes, Check, Layers, Pencil, RefreshCw, ScanLine, Trash2, AlertTriangle } from 'lucide-react'
import { apiFetch } from '../api'
import {
  actorKey, clearPending, diffRows, fetchAllocationSnapshot, formatCents, productRows, putPending, readPending,
  sameRows, sameSnapshot, scopeHash, totalCents, validateDraft, verifyMutationShape, verifyPersisted
} from './invInAllocation.js'
import './inv-in-allocation.css'

const unit = (kind, cents) => kind === 'serials' ? String(cents / 100) : formatCents(cents)
const rowLabel = (kind, row) => kind === 'serials' ? row.serialNo : row.productLotNo
const initialEntry = (location = '') => ({ code: '', location, qty: '1', productionDate: '', expiredDate: '', remark: '' })
const rowDetails = (kind, row) => kind === 'serials'
  ? row.serialNo + ' · ' + row.invCodeInActual
  : [row.productLotNo, row.invCodeInActual, 'SL ' + formatCents(totalCents(kind, [row])), row.productionDate && 'NSX ' + row.productionDate.slice(0, 10),
      row.expiredDate && 'HSD ' + row.expiredDate.slice(0, 10), row.remark].filter(Boolean).join(' · ')

export default function InvInAllocationWorkspace({ docId, kind, routeKey, isCurrent, onPhase, onVerified, readOnly, renderSerialCode, onKindRequest }) {
  const serial = kind === 'serials'
  const title = serial ? 'Serial' : 'Lô sản xuất'
  const [snapshot, setSnapshot] = useState(null)
  const [selectedId, setSelectedId] = useState(null)
  const [draft, setDraft] = useState(null)
  const draftRef = useRef(null)
  const [entry, setEntry] = useState(initialEntry)
  const [notice, setNotice] = useState({ tone: 'muted', text: 'Đang đọc đúng phiếu và phân bổ từ máy chủ…' })
  const [loading, setLoading] = useState(true)
  const [marker, setMarker] = useState(() => readPending(docId))
  const [confirm, setConfirm] = useState(null)
  const [sending, setSending] = useState(false)
  const [reconcile, setReconcile] = useState(null)
  const [ack, setAck] = useState(false)
  const active = useRef(false), io = useRef(false), scanInput = useRef(null), dialog = useRef(null), cancelButton = useRef(null)
  const confirmRef = useRef(null)
  const readOnlyRef = useRef(readOnly)
  readOnlyRef.current = readOnly
  const current = useCallback(() => active.current && isCurrent(routeKey), [isCurrent, routeKey])
  const phase = useCallback((next) => { if (current()) onPhase(routeKey, next) }, [current, onPhase, routeKey])
  const updateDraft = (rows) => { draftRef.current = rows; setDraft(rows) }
  const report = (tone, text) => { if (current()) setNotice({ tone, text }) }

  const refresh = useCallback(async (forReconcile = false) => {
    if (!current() || io.current || draftRef.current !== null) return
    io.current = true; setLoading(true); setReconcile(null); setAck(false)
    const pending = readPending(docId)
    setMarker(pending)
    phase(pending ? 'uncertain' : 'idle')
    try {
      const next = await fetchAllocationSnapshot(apiFetch, docId, kind)
      if (!current()) return
      setSnapshot(next)
      if (!readOnlyRef.current) onVerified(routeKey, kind, next)
      setSelectedId(old => next.document.groups.some(g => g.id === (pending?.productId || old)) ? (pending?.productId || old) : next.document.groups[0]?.id ?? null)
      setEntry(initialEntry(next.document.warehouseCode))
      if (forReconcile && pending?.attempt && pending.kind === kind && await scopeHash(next.actor, next.document) === pending.scope && current()) {
        setReconcile({ snapshot: next, marker: pending })
        report('warn', 'Đã đọc dữ liệu hiện tại. Kiểm tra hàng đã lưu và xác minh yêu cầu trước không còn đang xử lý; không tự gửi lại.')
      } else if (pending?.attempt) {
        report('warn', pending.kind !== kind ? 'Có yêu cầu ở phân bổ khác cần đối chiếu.' : 'Có lần lưu chưa rõ kết quả. Hãy đọc lại để đối chiếu đúng phiên.')
      } else if (pending?.corrupt || pending?.unavailable) {
        report('warn', 'Không xác minh được dấu đối chiếu trong phiên. Không thể ghi phân bổ; cần kiểm tra bộ nhớ phiên.')
      } else {
        report('muted', next.document.groups.length ? 'Chọn hàng hóa để xem phân bổ đã lưu.' : 'Phiếu chưa có hàng hóa đã lưu.')
      }
    } catch (e) {
      if (current()) { setSnapshot(null); report('error', e.message || 'Không đọc được phiếu; không thể ghi.') }
    } finally {
      io.current = false
      if (current()) setLoading(false)
    }
  }, [current, docId, kind, phase, onVerified, routeKey])

  useLayoutEffect(() => {
    active.current = true
    refresh()
    return () => { active.current = false; onPhase(routeKey, readPending(docId) ? 'uncertain' : 'idle') }
  }, [docId, refresh, routeKey, onPhase])
  useEffect(() => {
    if (draft === null && !marker?.attempt) return
    const warn = e => { e.preventDefault(); e.returnValue = '' }
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [draft, marker])
  useLayoutEffect(() => {
    if (confirm && dialog.current && !dialog.current.open) {
      dialog.current.showModal()
      cancelButton.current?.focus()
    }
  }, [confirm])

  const group = snapshot?.document.groups.find(g => g.id === selectedId)
  const saved = group && snapshot ? productRows(snapshot, group.id) : []
  const localRows = draft ?? saved
  const expected = group ? group.qty * 100 : 0
  const savedCount = totalCents(kind, saved)
  const count = totalCents(kind, localRows)
  const remaining = expected - count
  const changed = draft !== null && !sameRows(kind, saved, draft)
  const mayEdit = Boolean(group && snapshot?.document.status === 'PENDING' && !readOnly && !marker && !loading && !sending)
  const mayStage = mayEdit && draft !== null && !confirm
  const complete = mayStage && changed && count === expected && draft.length > 0
  const choose = id => {
    if (draftRef.current !== null || io.current || marker?.attempt || marker?.corrupt) return
    setSelectedId(id); setEntry(initialEntry(snapshot.document.warehouseCode))
    report('muted', 'Đang xem phân bổ đã lưu; chưa có yêu cầu ghi.')
  }
  const startDraft = () => {
    if (!mayEdit || io.current || !current() || draftRef.current !== null || readPending(docId) !== null) return
    updateDraft(saved.map(r => ({ ...r })))
    setEntry(initialEntry(snapshot.document.warehouseCode))
    phase('draft')
    report('muted', 'Đang lập bản nháp cục bộ. Chưa ghi dữ liệu.')
    requestAnimationFrame(() => scanInput.current?.focus({preventScroll:true}))
  }
  const discard = () => {
    if (io.current || confirmRef.current || draftRef.current === null) return
    updateDraft(null); setEntry(initialEntry(snapshot?.document.warehouseCode))
    phase('idle'); report('muted', 'Đã bỏ bản nháp cục bộ; dữ liệu máy chủ không thay đổi.')
  }
  const addRow = e => {
    e.preventDefault()
    if (!mayStage || io.current || !current() || draftRef.current === null) return
    try {
      const row = serial ? { serialNo: entry.code, invCodeInActual: entry.location } :
        { productLotNo: entry.code, invCodeInActual: entry.location, qty: entry.qty, productionDate: entry.productionDate, expiredDate: entry.expiredDate, remark: entry.remark }
      const next = validateDraft(kind, [...draftRef.current, row], group.qty, false)
      updateDraft(next)
      setEntry(p => ({ ...p, code: '', qty: '1', productionDate: '', expiredDate: '', remark: '' }))
      report('ok', 'Đã thêm vào bản nháp cục bộ. Chưa lưu máy chủ.')
      scanInput.current?.focus({preventScroll:true})
    } catch (e) { report('error', e.message); scanInput.current?.focus({preventScroll:true}); scanInput.current?.select() }
  }
  const removeRow = index => {
    if (!mayStage || io.current || draftRef.current === null) return
    updateDraft(draftRef.current.filter((_, i) => i !== index))
    report('muted', 'Chỉ bỏ dòng trong bản nháp; chưa xóa phân bổ máy chủ.')
    scanInput.current?.focus({preventScroll:true})
  }
  const openConfirm = () => {
    if (!complete || io.current || confirmRef.current || !current()) return
    try {
      const rows = validateDraft(kind, draftRef.current, group.qty)
      const c = { baseline: snapshot, product: group, rows, diff: diffRows(kind, saved, rows) }
      confirmRef.current = c; setConfirm(c)
    } catch (e) { report('error', e.message) }
  }
  const closeConfirm = (force = false) => {
    if (io.current && !force) return
    confirmRef.current = null
    if (dialog.current?.open) dialog.current.close()
    setConfirm(null)
  }
  const send = async () => {
    const c = confirmRef.current
    if (!c || io.current || readOnlyRef.current || !current()) return
    io.current = true; setSending(true); phase('saving')
    let attempted = false, durable = null
    try {
      if (readPending(docId) !== null) throw new Error('Có yêu cầu chưa đối chiếu; không gửi lại.')
      const before = await fetchAllocationSnapshot(apiFetch, docId, kind)
      if (!current() || readOnlyRef.current || !sameSnapshot(c.baseline, before) || before.document.status !== 'PENDING') throw new Error('Phiếu, phiên hoặc phân bổ đã thay đổi. Chưa gửi; hãy bỏ bản nháp và đọc lại.')
      const rows = validateDraft(kind, c.rows, c.product.qty)
      const scope = await scopeHash(before.actor, before.document)
      if (!current() || readOnlyRef.current) throw new Error('Trang hoặc phiên đã thay đổi. Chưa gửi.')
      // Recheck exact actor and roles immediately after the async digest; no replay.
      const latestActor = actorKey(await apiFetch('/api/whoami', { cache: 'no-store', redirect: 'error', _vcRefreshRetried: true }))
      if (!current() || readOnlyRef.current || before.actor !== latestActor) throw new Error('Phiếu hoặc phiên vừa thay đổi. Chưa gửi.')
      durable = { docId, kind, productId: c.product.id, scope, attempt: crypto.randomUUID() }
      putPending(durable)
      setMarker(durable)
      if (!current() || readOnlyRef.current) {
        clearPending(durable); durable = null
        throw new Error('Trang đã thay đổi. Chưa gửi.')
      }
      attempted = true
      const reply = await apiFetch('/inv-in/' + docId + '/' + kind, {
        method: 'POST', cache: 'no-store', redirect: 'error', _vcRefreshRetried: true, body: { productId: c.product.id, [kind]: rows }
      })
      if (!current()) return
      verifyMutationShape(kind, reply, docId, c.product.id, rows)
      const after = await fetchAllocationSnapshot(apiFetch, docId, kind)
      if (!current()) return
      verifyPersisted(kind, before, after, c.product.id, rows, reply)
      clearPending(durable)
      setMarker(null); setSnapshot(after); updateDraft(null); phase('idle')
      setEntry(initialEntry(after.document.warehouseCode))
      onVerified(routeKey, kind, after)
      report('ok', 'Đã lưu và đọc lại đúng phân bổ máy chủ. Phiếu vẫn chưa ghi sổ kho.')
    } catch (e) {
      if (!current()) return
      const pending = readPending(docId)
      setMarker(pending)
      if (attempted || pending) {
        phase('uncertain'); updateDraft(null); setSnapshot(null); setReconcile(null); setAck(false)
        report('warn', attempted ? 'Chưa xác định kết quả lưu. Không gửi lại; hãy đọc lại và đối chiếu yêu cầu trước.' : 'Dấu đối chiếu chưa rõ; không gửi yêu cầu mới.')
      } else {
        phase('draft'); report('error', e.message || 'Chưa gửi yêu cầu lưu.')
      }
    } finally {
      io.current = false
      if (current()) { setSending(false); closeConfirm(true) }
    }
  }
  const finishReconcile = async () => {
    if (!ack || !reconcile || io.current || !current() || readOnlyRef.current) return
    io.current = true; setLoading(true)
    try {
      const next = await fetchAllocationSnapshot(apiFetch, docId, kind)
      if (!current() || !sameSnapshot(reconcile.snapshot, next) || await scopeHash(next.actor, next.document) !== reconcile.marker.scope || !current()) throw new Error('Dữ liệu hoặc phiên vừa thay đổi; đối chiếu lại.')
      const latestActor = actorKey(await apiFetch('/api/whoami', { cache: 'no-store', redirect: 'error', _vcRefreshRetried: true }))
      if (!current() || latestActor !== next.actor || readOnlyRef.current) throw new Error('Phiên vừa thay đổi; đối chiếu lại.')
      clearPending(reconcile.marker)
      setMarker(null); setSnapshot(next); setReconcile(null); setAck(false); phase('idle')
      onVerified(routeKey, kind, next)
      report('muted', 'Đã kết thúc đối chiếu thủ công. Không có yêu cầu ghi mới nào được gửi.')
    } catch (e) { setReconcile(null); setAck(false); report('warn', e.message || 'Chưa kết thúc đối chiếu.') }
    finally { io.current = false; if (current()) setLoading(false) }
  }

  return (
    <section className="inalloc" aria-label={'Không gian phân bổ ' + title} data-no-row-detail="true">
      <header className="inalloc-top">
        <div className="inalloc-brand"><span className="inalloc-icon">{serial ? <Barcode size={22}/> : <Layers size={22}/>}</span><div><span className="inalloc-kicker">PHIẾU NHẬP KHO · PHÂN BỔ</span><h2>{title}</h2></div></div>
        <div className="inalloc-ident">{snapshot ? <><b>{snapshot.document.code}</b><span>{snapshot.document.warehouseCode} · {snapshot.document.status === 'PENDING' ? 'Chưa ghi sổ' : snapshot.document.status === 'APPROVE' ? 'Đã ghi sổ' : 'Đã hủy'}</span></> : <span>Chưa xác minh phiếu</span>}</div>
        <button type="button" className="inalloc-button" disabled={loading || sending || draft !== null} onClick={() => refresh(Boolean(marker))}><RefreshCw size={16}/> {marker ? 'Đọc lại để đối chiếu' : 'Đọc lại'}</button>
      </header>
      <div className={'inalloc-notice ' + notice.tone} role="status" aria-live="polite">{notice.tone === 'warn' || notice.tone === 'error' ? <AlertTriangle size={16}/> : notice.tone === 'ok' ? <Check size={16}/> : <Boxes size={16}/>}<span>{notice.text}</span></div>
      {marker?.attempt && marker.kind !== kind && <div className="inalloc-uncertain"><button type="button" className="inalloc-button" disabled={sending || loading} onClick={() => onKindRequest(marker.kind)}>Mở phân bổ cần đối chiếu</button></div>}
      {reconcile && <div className="inalloc-uncertain"><p>Đối chiếu với danh sách đã lưu bên dưới. Nếu chưa biết yêu cầu cũ còn đang xử lý hay không, không mở khóa.</p><label><input type="checkbox" checked={ack} onChange={e => setAck(e.target.checked)}/> Tôi đã kiểm tra dữ liệu hiện tại và xác minh yêu cầu cũ không còn đang xử lý.</label><button type="button" className="inalloc-button" disabled={!ack || loading || readOnly} onClick={finishReconcile}>Kết thúc đối chiếu (không ghi)</button></div>}
      {loading && !snapshot ? <div className="inalloc-empty" aria-busy="true">Đang đọc dữ liệu kho…</div> : !snapshot ? <div className="inalloc-empty">Chưa có dữ liệu xác minh. Không thể nhập hoặc lưu.</div> :
        <div className="inalloc-grid">
          <nav className="inalloc-products" aria-label="Hàng hóa trong phiếu">
            <p className="inalloc-subhead"><Boxes size={16}/> Hàng hóa <span>{snapshot.document.groups.length}</span></p>
            {snapshot.document.groups.map(g => {
              const value = totalCents(kind, productRows(snapshot, g.id))
              return <button type="button" key={g.id} className={'inalloc-product' + (g.id === selectedId ? ' selected' : '')} aria-pressed={g.id === selectedId}
                disabled={draft !== null || loading || sending || Boolean(marker?.attempt || marker?.corrupt)} onClick={() => choose(g.id)}><span className="inalloc-product-icon">{serial ? <Barcode size={17}/> : <Layers size={17}/>}</span><span className="inalloc-product-label"><b>{g.code}</b><span>{g.name}</span></span><span className={'inalloc-product-count' + (value === g.qty * 100 ? ' done' : '')}>{unit(kind, value)}/{g.qty}</span></button>
            })}
          </nav>
          <div className="inalloc-detail">
            {!group ? <div className="inalloc-empty">Lưu dòng hàng trong Thông tin trước khi phân bổ.</div> : <>
              <div className="inalloc-detail-title"><div><span className="inalloc-kicker">HÀNG ĐANG CHỌN</span><h3>{group.code} · {group.name}</h3></div>{draft === null ? <button type="button" className="inalloc-button primary" disabled={!mayEdit} onClick={startDraft}><Pencil size={16}/>{saved.length ? 'Sửa phân bổ' : 'Lập bản nháp'}</button> : <button type="button" className="inalloc-button" disabled={sending} onClick={discard}>Bỏ bản nháp</button>}</div>
              <div className="inalloc-stats"><div><span>SL trên phiếu</span><strong>{group.qty}</strong></div><div><span>Đã lưu</span><strong>{unit(kind, savedCount)}</strong></div><div><span>{remaining < 0 ? 'Vượt số lượng' : draft === null ? 'Còn thiếu đã lưu' : 'Còn thiếu bản nháp'}</span><strong>{unit(kind, Math.abs(remaining))}</strong></div><div className="inalloc-progress-wrap"><span>{draft === null ? 'Phân bổ đã đọc' : 'Bản nháp · chưa ghi'} <b>{unit(kind, count)}/{group.qty}</b></span><div className="inalloc-progress"><i style={{ width: Math.min(100, Math.max(0, count / expected * 100)) + '%' }}/></div></div></div>
              {draft !== null && <form className="inalloc-entry" onSubmit={addRow}>
                <label className="inalloc-code-input"><span>{serial ? 'Quét / nhập Serial' : 'Số lô'}</span><input ref={scanInput} value={entry.code} disabled={!mayStage} onChange={e => setEntry(p => ({ ...p, code: e.target.value }))} autoComplete="off" placeholder={serial ? 'Quét rồi Enter' : 'Nhập hoặc quét số lô'}/></label>
                <label><span>Vị trí kho</span><input value={entry.location} disabled={!mayStage} onChange={e => setEntry(p => ({ ...p, location: e.target.value }))}/></label>
                {!serial && <><label className="inalloc-qty"><span>Số lượng lô</span><input inputMode="decimal" value={entry.qty} disabled={!mayStage} onChange={e => setEntry(p => ({ ...p, qty: e.target.value }))}/></label><label><span>Ngày sản xuất</span><input type="date" value={entry.productionDate} disabled={!mayStage} onChange={e => setEntry(p => ({ ...p, productionDate: e.target.value }))}/></label><label><span>Hạn sử dụng</span><input type="date" value={entry.expiredDate} disabled={!mayStage} onChange={e => setEntry(p => ({ ...p, expiredDate: e.target.value }))}/></label><label><span>Ghi chú</span><input value={entry.remark} disabled={!mayStage} onChange={e => setEntry(p => ({ ...p, remark: e.target.value }))}/></label></>}
                <button type="submit" className="inalloc-button" disabled={!mayStage}><ScanLine size={17}/> Thêm vào bản nháp</button>
              </form>}
              <div className="inalloc-rows">
                <div className="inalloc-rows-title"><b>{draft === null ? 'Phân bổ đã lưu' : 'Danh sách bản nháp'}</b><span>{localRows.length} dòng · {draft === null ? 'Chỉ đọc' : 'Chưa gửi'}</span></div>
                {!localRows.length && <div className="inalloc-empty">Chưa có dòng {title.toLowerCase()}.</div>}
                {localRows.map((r, i) => <div className="inalloc-row" key={r.id || rowLabel(kind, r) + '-' + r.invCodeInActual + '-' + i}><span className="inalloc-row-icon">{serial ? <Barcode size={19}/> : <Layers size={19}/>}</span><div><b>{rowLabel(kind, r)}</b><span>{r.invCodeInActual}{!serial && ' · SL ' + formatCents(totalCents(kind, [r]))}</span>{!serial && <small>{[r.productionDate && 'NSX ' + r.productionDate.slice(0,10), r.expiredDate && 'HSD ' + r.expiredDate.slice(0,10), r.remark].filter(Boolean).join(' · ')}</small>}</div>{draft === null && serial && renderSerialCode && <div className="inalloc-codes">{renderSerialCode(r, snapshot.document.code)}</div>}{draft !== null && <button type="button" className="inalloc-button icon" aria-label={'Bỏ khỏi bản nháp ' + rowLabel(kind, r)} disabled={!mayStage} onClick={() => removeRow(i)}><Trash2 size={16}/></button>}</div>)}
              </div>
              <footer className="inalloc-foot"><span>{draft === null ? 'Lưu phân bổ không ghi sổ kho.' : 'Chỉ lưu một đợt đủ số lượng cho hàng đang chọn.'}</span>{draft !== null && <button type="button" className="inalloc-button primary" disabled={!complete} onClick={openConfirm}><Check size={17}/> Xem lại &amp; xác nhận</button>}</footer>
            </>}
          </div>
        </div>}
      {confirm && <dialog className="inalloc-confirm" ref={dialog} aria-labelledby="inalloc-confirm-title" onCancel={e => { e.preventDefault(); closeConfirm() }}>
        <h2 id="inalloc-confirm-title">Xác nhận lưu toàn bộ {title.toLowerCase()}</h2>
        <p>{confirm.baseline.document.code} · Kho {confirm.baseline.document.warehouseCode} · {confirm.product.code} · SL {confirm.product.qty}</p>
        <p>Thay toàn bộ phân bổ {title.toLowerCase()} của hàng này. Không duyệt phiếu hoặc ghi sổ.</p>
        <div className="inalloc-review"><div><b>Đã lưu: {unit(kind, totalCents(kind, productRows(confirm.baseline, confirm.product.id)))}</b>{productRows(confirm.baseline, confirm.product.id).map(r => <p key={r.id}>{rowDetails(kind, r)}</p>)}</div><div><b>Sẽ lưu: {unit(kind, totalCents(kind, confirm.rows))}</b>{confirm.rows.map((r,i) => <p key={i}>{rowDetails(kind, r)}</p>)}</div></div>
        <p>Thêm {confirm.diff.added.length} · Bỏ {confirm.diff.removed.length} · Đổi {confirm.diff.changed.length}</p>
        {sending && <p role="status">Đang kiểm tra phiên, phiếu và dữ liệu đã lưu trước/sau khi gửi…</p>}
        <footer><button ref={cancelButton} type="button" className="inalloc-button" disabled={sending} onClick={() => closeConfirm()}>Quay lại</button><button type="button" className="inalloc-button primary" disabled={sending} onClick={send}>Xác nhận lưu một lần</button></footer>
      </dialog>}
    </section>
  )
}

