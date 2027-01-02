import { WmsPending } from '../components/wmsMotion.jsx'
import React, { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, downloadExportFile, exportTablePdf, exportTableXlsx, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { DetailDrawer, Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui/index.js'
import { usePutawayReads, putawayCounts, eligiblePutawayDoc, selectedPutawayDoc } from './putawayReads.mjs'
import './putaway-desk.css'

const TABS = [
  { id: 'fefo', label: '1. Phân bổ lô Hết hạn trước xuất trước & Giữ chỗ' },
  { id: 'putaway', label: '2. Cất hàng lên kệ' },
  { id: 'cycle', label: '3. Duyệt Chênh lệch Kiểm kê' },
  { id: 'wave', label: '4. Phiếu lấy hàng gộp – Đóng gói – Giao' },
  { id: 'bi', label: '5. BI Tuổi tồn & Vòng quay' },
  { id: 'bom', label: '6. Định mức lắp ráp BOM (Sản xuất)' },
]

export default function WmsExecutionPage() {
  const [searchParams] = useSearchParams()
  const qTab = searchParams.get('tab')
  const [tab, setTab] = useState(() => (['fefo', 'putaway', 'cycle', 'wave', 'bi', 'bom'].includes(qTab) ? qTab : 'fefo'))

  useEffect(() => {
    if (qTab && ['fefo', 'putaway', 'cycle', 'wave', 'bi', 'bom'].includes(qTab)) {
      setTab(qTab)
    }
  }, [qTab])
  const [warehouses, setWarehouses] = useState([])
  const [products, setProducts] = useState([])
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  // Pagination state (15 / 25 / 50)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)

  // 1. FEFO & Stock Reservation
  const [fefoForm, setFefoForm] = useState({ warehouseId: '', productId: '', qty: 5, refType: 'SO', refNo: '' })
  const [fefoPreview, setFefoPreview] = useState(null)
  const [reservations, setReservations] = useState([])

  // 2. Bin Putaway
  const putaway = usePutawayReads(tab==='putaway')
  const putawaySnapshot = putaway.snapshot
  const putawayReady = putawaySnapshot.phase==='ready' && putaway.owns(putawaySnapshot)
  const putaways = putawayReady ? putawaySnapshot.tasks : []
  const invInDocs = putawayReady ? putawaySnapshot.docs : []
  const [selectedInDocId, setSelectedInDocId] = useState('')
  const [binPrompt, setBinPrompt] = useState(null)
  const [actualBin, setActualBin] = useState('')
  const [putawayDetail, setPutawayDetail] = useState(null)
  const putawayDetailTrigger = useRef(null), putawaySelectionStarted = useRef(false)
  const activePutawayDetail = putawayReady && putaways.includes(putawayDetail) ? putawayDetail : null
  const activeBinPrompt = putawayReady && putaways.includes(binPrompt) && binPrompt?.status==='PENDING'
  const closePutawayDetail = () => {
    const control=putawayDetailTrigger.current; setPutawayDetail(null)
    requestAnimationFrame(()=>{if(control?.isConnected)control.focus({preventScroll:true})})
  }
  useLayoutEffect(()=>{
    if(tab!=='putaway'||!putawayReady){
      setBinPrompt(null);setActualBin('');setPutawayDetail(null)
      if(tab!=='putaway'||putawaySnapshot.phase==='held')setSelectedInDocId('')
      return
    }
    const first=!putawaySelectionStarted.current;putawaySelectionStarted.current=true
    setSelectedInDocId(previous=>selectedPutawayDoc(invInDocs,previous)?previous:(first?String(invInDocs.find(eligiblePutawayDoc)?.id??''):''))
    setPage(p=>Math.min(p, Math.max(1,Math.ceil(putaways.length/pageSize))))
  },[tab,putawaySnapshot.phase,putawayReady?putawaySnapshot:null,pageSize])
  useLayoutEffect(()=>{
    if(activePutawayDetail)document.querySelector('.wms-putaway-inspect .modal-head button')?.focus({preventScroll:true})
  },[activePutawayDetail])

  // 3. Cycle-Count Variance
  const [cycleCounts, setCycleCounts] = useState([])
  const [cycleModal, setCycleModal] = useState(null)
  const [countLines, setCountLines] = useState([])
  const [varianceNote, setVarianceNote] = useState('')

  // 4. Pick-Pack-Ship Wave
  const [waves, setWaves] = useState([])
  const [activeWave, setActiveWave] = useState(null)
  const [showNewWave, setShowNewWave] = useState(false)
  const [waveDraft, setWaveDraft] = useState({ warehouseId: '', carrierName: 'Viettel Post', orderNo: 'SO-2026-001', productId: '', qty: 2, remark: '' })
  const [packModal, setPackModal] = useState(null)
  const [packInput, setPackInput] = useState({ cartonNo: '', ssccCode: '' })
  const [shipModal, setShipModal] = useState(null)
  const [shipInput, setShipInput] = useState({ carrierName: 'Viettel Post', vehiclePlate: '29C-88912', trackingNo: '' })
  const [detailRow, setDetailRow] = useState(null)
  const [podModal, setPodModal] = useState(null)
  const [podSigner, setPodSigner] = useState('')

  // 5. Aging & Turnover BI
  const [biWhId, setBiWhId] = useState('')
  const [biQ, setBiQ] = useState('')
  const [biData, setBiData] = useState(null)

  // 6. Định mức BOM sản xuất & lắp ráp (PrdBoms)
  const [bomSearch, setBomSearch] = useState('')
  const [bomRows, setBomRows] = useState([])
  const [bomDraft, setBomDraft] = useState({ productCodeParent: 'COMBO-BD-40K', productCode: '', qty: 1 })

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  useEffect(() => {
    setPage(1)
  }, [tab])

  useEffect(() => {
    Promise.all([api.warehouses(), api.products({ Page: 1, PageSize: 100 })]).then(([w, p]) => {
      const wItems = w.items || []
      const pItems = p.items || []
      setWarehouses(wItems)
      setProducts(pItems)
      if (wItems.length > 0) {
        setFefoForm(prev => ({ ...prev, warehouseId: prev.warehouseId || String(wItems[0].id) }))
        setWaveDraft(prev => ({ ...prev, warehouseId: prev.warehouseId || String(wItems[0].id) }))
      }
      if (pItems.length > 0) {
        setFefoForm(prev => ({ ...prev, productId: prev.productId || String(pItems[0].id) }))
        setWaveDraft(prev => ({ ...prev, productId: prev.productId || String(pItems[0].id) }))
      }
    }).catch(() => {})
  }, [])

  const loadTabData = async (targetTab = tab) => {
    if (targetTab === 'putaway') return putaway.refresh()
    setBusy(true)
    try {
      if (targetTab === 'fefo') {
        const res = await api.wmsPro.reservations({})
        setReservations(res.items || [])
      } else if (targetTab === 'cycle') {
        const res = await api.wmsPro.cycleCounts({})
        setCycleCounts(res.items || [])
      } else if (targetTab === 'wave') {
        const res = await api.wmsPro.pickWaves({})
        const items = res.items || []
        setWaves(items)
        if (activeWave) {
          const fresh = items.find(w => w.id === activeWave.id)
          setActiveWave(fresh || null)
        }
      } else if (targetTab === 'bi') {
        const data = await api.wmsPro.biAgingTurnover({ warehouseId: biWhId || undefined, q: biQ || undefined })
        setBiData(data)
      } else if (targetTab === 'bom') {
        const res = await api.wmsPro.getBom(bomSearch)
        setBomRows(res?.items || [])
      }
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  useEffect(() => {
    loadTabData(tab)
  }, [tab])

  const runPreviewFefo = async () => {
    if (!fefoForm.warehouseId || !fefoForm.productId) return flash(false, 'Chọn Kho và Hàng hóa để mô phỏng Hết hạn trước xuất trước.')
    try {
      const r = await api.wmsPro.fefoPreview(Number(fefoForm.warehouseId), Number(fefoForm.productId), Number(fefoForm.qty) || 1)
      setFefoPreview(r)
    } catch (e) { flash(false, e.message) }
  }

  const doReserveStock = async (e) => {
    e.preventDefault()
    try {
      const res = await api.wmsPro.reserveStock({
        warehouseId: Number(fefoForm.warehouseId),
        productId: Number(fefoForm.productId),
        qty: Number(fefoForm.qty) || 1,
        refType: fefoForm.refType || 'SO',
        refNo: fefoForm.refNo || `SO-${new Date().toISOString().slice(2, 10).replace(/-/g, '')}`
      })
      flash(true, res.msg || 'Đã giữ chỗ tồn kho theo Hết hạn trước xuất trước!')
      await runPreviewFefo()
      await loadTabData('fefo')
    } catch (ex) { flash(false, ex.message) }
  }

  const doReleaseReservation = async (id) => {
    try {
      const res = await api.wmsPro.releaseReservation(id)
      flash(true, res.msg)
      await loadTabData('fefo')
    } catch (ex) { flash(false, ex.message) }
  }

  const doGeneratePutaway = async () => {
    if (!selectedInDocId) return flash(false, 'Chọn phiếu nhập kho đã duyệt để sinh tác vụ Cất hàng lên kệ.')
    try {
      const res = await api.wmsPro.generatePutawayFromDoc(Number(selectedInDocId))
      flash(true, res.msg)
      await loadTabData('putaway')
    } catch (ex) { flash(false, ex.message) }
  }

  const doConfirmPutaway = async () => {
    if (!binPrompt) return
    try {
      const res = await api.wmsPro.confirmPutaway(binPrompt.id, actualBin || binPrompt.suggestedBinCode)
      flash(true, res.msg)
      setBinPrompt(null)
      await loadTabData('putaway')
    } catch (ex) { flash(false, ex.message) }
  }

  const openCycleCountModal = (c) => {
    setCycleModal(c)
    setCountLines((c.lines || []).map(l => ({ lineId: l.id, productId: l.productId, productCode: l.productCode, productName: l.productName, qtyInit: l.qtyInit, qtyActual: l.qtyActual, remark: l.remark || '' })))
    setVarianceNote(c.varianceNote || '')
  }

  const doSubmitCycleCount = async () => {
    if (!cycleModal) return
    try {
      const res = await api.wmsPro.submitCycleCount(cycleModal.id, {
        counts: countLines.map(l => ({ lineId: l.lineId, productId: l.productId, qtyActual: Number(l.qtyActual), remark: l.remark })),
        varianceNote
      })
      flash(true, res.msg)
      setCycleModal(null)
      await loadTabData('cycle')
    } catch (ex) { flash(false, ex.message) }
  }

  const doApproveVariance = async (c) => {
    try {
      const res = await api.wmsPro.approveCycleCountVariance(c.id, c.varianceNote || 'Phê duyệt chênh lệch kiểm kê định kỳ')
      flash(true, res.msg)
      await loadTabData('cycle')
    } catch (ex) { flash(false, ex.message) }
  }

  const doAdjustCycle = async (c) => {
    try {
      const res = await api.wmsPro.adjustCycleCount(c.id)
      flash(true, res.msg)
      await loadTabData('cycle')
    } catch (ex) { flash(false, ex.message) }
  }

  const doCreateWave = async (e) => {
    e.preventDefault()
    try {
      const res = await api.wmsPro.createPickWave({
        warehouseId: Number(waveDraft.warehouseId),
        carrierName: waveDraft.carrierName,
        remark: waveDraft.remark,
        lines: [{
          orderNo: waveDraft.orderNo || 'SO-NEW',
          productId: Number(waveDraft.productId),
          qty: Number(waveDraft.qty) || 1
        }]
      })
      flash(true, res.msg)
      setShowNewWave(false)
      await loadTabData('wave')
    } catch (ex) { flash(false, ex.message) }
  }

  const waveStepIdx = (st) => {
    const order = ['DRAFT', 'RELEASED', 'PICKING', 'PACKED', 'SHIPPED', 'DELIVERED']
    const idx = order.indexOf(String(st || '').toUpperCase())
    return idx >= 0 ? idx : 0
  }

  const exportCurrentTab = async (kind) => {
    if (tab === 'putaway') {
      const fn = kind === 'xlsx' ? exportTableXlsx : exportTablePdf
      return putaway.exportOwned(putawaySnapshot, fn, {
          title: 'Danh sách Tác vụ Cất hàng lên kệ',
          fileName: `bin-putaway.${kind}`,
          rows: putaways.map(p => ({ 'Mã tác vụ': p.taskNo, 'Phiếu nhập': p.docCode, 'Kho': p.warehouseCode, 'Hàng hóa': `${p.productCode} · ${p.productName}`, 'Lô': p.productLotNo || '—', 'SL': p.qty, 'Kệ đề xuất': p.suggestedBinCode, 'Kệ thực tế': p.actualBinCode || '—', 'Trạng thái': p.status }))
        })
    }
    try {
      if (tab === 'bi') {
        const ext = kind === 'xlsx' ? 'xlsx' : 'pdf'
        const qStr = new URLSearchParams()
        if (biWhId) qStr.set('warehouseId', biWhId)
        if (biQ) qStr.set('q', biQ)
        const suf = qStr.toString() ? `?${qStr.toString()}` : ''
        await downloadExportFile(`/api/v1/export/bi-aging-turnover.${ext}${suf}`, `MiniWMS-BI-TuoiTon-VongQuay.${ext}`)
        return
      }
      const fn = kind === 'xlsx' ? exportTableXlsx : exportTablePdf
      if (tab === 'fefo') {
        await fn({
          title: 'Danh sách Giữ chỗ Tồn kho Hết hạn trước xuất trước',
          fileName: `fefo-giu-cho.${kind}`,
          rows: reservations.map(r => ({ 'Mã giữ chỗ': r.reservationNo, 'Tham chiếu': `${r.refType} · ${r.refNo}`, 'Kho': r.warehouseCode, 'Mã hàng': r.productCode, 'Tên hàng': r.productName, 'Lô hàng': r.productLotNo, 'HSD': fmtDate(r.expiredDate), 'SL giữ': r.qtyReserved, 'Trạng thái': r.status }))
        })
      } else if (tab === 'cycle') {
        await fn({
          title: 'Bảng Kiểm kê & Phê duyệt Chênh lệch Tồn kho',
          fileName: `kiem-ke-chenh-lech.${kind}`,
          rows: cycleCounts.map(c => ({ 'Số phiếu KK': c.code, 'Kho': c.warehouseCode, 'Bước Cycle': c.cycleStatus, 'Số dòng': c.lineCount, 'Chênh lệch SL': c.totalVarianceQty, 'Giá trị CL': c.totalVarianceValue, 'Người kiểm': c.countedBy || '—', 'Người duyệt CL': c.approvedVarianceBy || '—' }))
        })
      } else if (tab === 'wave') {
        await fn({
          title: 'Tổng hợp Phiếu lấy hàng gộp – Đóng gói – Giao vận',
          fileName: `pick-pack-ship-waves.${kind}`,
          rows: waves.map(w => ({ 'Số phiếu lấy hàng gộp': w.waveNo, 'Kho': w.warehouseCode, 'Trạng thái': w.status, 'Số đơn': w.totalOrders, 'Tổng SL': w.totalQty, 'Đã soạn': w.pickedQty, 'ĐVVC': w.carrierName || '—', 'Mã vận đơn': w.trackingNo || '—', 'Người xác nhận đã giao hàng': w.podSignedBy || '—' }))
        })
      }
    } catch (ex) { flash(false, ex.message) }
  }

  useVinaPageExport(tab==='putaway'&&(!putawayReady||putaway.exporting)?null:{
    title: TABS.find(t => t.id === tab)?.label || 'Điều hành Kho Chuyên sâu',
    onExportExcel: () => exportCurrentTab('xlsx'),
    onExportPdf: () => exportCurrentTab('pdf')
  }, [tab, reservations, putawaySnapshot, cycleCounts, waves, biWhId, biQ])

  const pagedSlice = (arr) => arr.slice((page - 1) * pageSize, page * pageSize)
  const biItems = biData?.items || []

  return (
    <div className={tab==='putaway'?'wms-execution-putaway':undefined}>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Điều hành Kho Chuyên sâu (Hết hạn trước xuất trước · Cất hàng lên kệ · Kiểm kê · Phiếu lấy hàng gộp · Phân tích)</h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Quản trị vòng đời hàng hóa theo Hạn dùng (Hết hạn trước xuất trước), vị trí kệ, phê duyệt chênh lệch kiểm kê 4 bước và phân tích Vòng quay / Tuổi tồn kho.
            </div>
          </div>
          <div className="row">
            <button type="button" className="btn gray sm" data-suite-action="read" disabled={tab==="putaway"&&putawaySnapshot.phase==="held"} onClick={() => loadTabData(tab)}>
              {(tab==='putaway'?putawaySnapshot.phase==='loading':busy) ? 'Đang tải...' : 'Làm mới'}
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="tabs">
          {TABS.map(t => (
            <button
              key={t.id}
              type="button"
              data-suite-action="section" className={`tab-btn ${tab === t.id ? 'active' : ''}`}
              onClick={() => { if(tab==='putaway'&&t.id!==tab)putaway.leave();setTab(t.id) }}
            >
              {t.label}
            </button>
          ))}
        </div>

        {/* 1. FEFO & STOCK RESERVATION */}
        {tab === 'fefo' && (
          <div>
            <form onSubmit={doReserveStock} className="filter-bar">
              <div className="f-item">
                <label>Kho hàng</label>
                <select value={fefoForm.warehouseId} onChange={e => setFefoForm({ ...fefoForm, warehouseId: e.target.value })}>
                  {warehouses.length === 0 && <option value="">-- Đang tải kho --</option>}
                  {warehouses.map(w => <option key={w.id} value={w.id}>{w.code} · {w.name}</option>)}
                </select>
              </div>
              <div className="f-item" style={{ minWidth: 230 }}>
                <label>Hàng hóa / SKU</label>
                <select value={fefoForm.productId} onChange={e => setFefoForm({ ...fefoForm, productId: e.target.value })}>
                  {products.length === 0 && <option value="">-- Đang tải hàng hóa --</option>}
                  {products.map(p => <option key={p.id} value={p.id}>{p.productCode || p.code} · {p.productName || p.name}</option>)}
                </select>
              </div>
              <div className="f-item" style={{ maxWidth: 110 }}>
                <label>Số lượng cần</label>
                <input type="number" min="1" step="1" value={fefoForm.qty} onChange={e => setFefoForm({ ...fefoForm, qty: e.target.value })} />
              </div>
              <div className="f-item" style={{ maxWidth: 120 }}>
                <label>Loại chứng từ</label>
                <select value={fefoForm.refType} onChange={e => setFefoForm({ ...fefoForm, refType: e.target.value })}>
                  <option value="SO">Đơn bán SO</option>
                  <option value="RO">Lệnh SC RO</option>
                  <option value="OUT">Phiếu xuất</option>
                </select>
              </div>
              <div className="f-item" style={{ maxWidth: 160 }}>
                <label>Số tham chiếu</label>
                <input placeholder="VD: SO-2026-09" value={fefoForm.refNo} onChange={e => setFefoForm({ ...fefoForm, refNo: e.target.value })} />
              </div>
              <button type="button" className="btn ghost sm" onClick={runPreviewFefo}>Mô phỏng Hết hạn trước xuất trước</button>
              <button type="submit" className="btn sm">Giữ chỗ Tồn kho</button>
            </form>

            {fefoPreview && (
              <div className="card" style={{ background: 'var(--surface-subtle)', marginBottom: 14 }}>
                <div className="section-h" style={{ marginTop: 0 }}>
                  <span>Kết quả Mô phỏng Hết hạn trước xuất trước — {fefoPreview.productCode} ({fefoPreview.productName})</span>
                  <span>
                    Yêu cầu: <b>{fmtNum(fefoPreview.requestedQty)}</b> · Phân bổ được: <b>{fmtNum(fefoPreview.allocatedTotal)}</b>
                    {fefoPreview.shortfallQty > 0 && <span className="badge danger" style={{ marginLeft: 8 }}>Thiếu {fmtNum(fefoPreview.shortfallQty)}</span>}
                  </span>
                </div>
                <div className="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>Vị trí Bin</th>
                        <th>Số Lô</th>
                        <th>Ngày SX</th>
                        <th>Hạn dùng</th>
                        <th className="right">Còn hạn (ngày)</th>
                        <th className="right">Khả dụng Lô</th>
                        <th className="right">Đề xuất lấy</th>
                        <th>Trạng thái HSD</th>
                      </tr>
                    </thead>
                    <tbody>
                      {fefoPreview.slices.length === 0 && (
                        <tr><td colSpan={8} className="center muted">Chưa có lô khả dụng tại kho này.</td></tr>
                      )}
                      {fefoPreview.slices.map(s => (
                        <tr key={s.balanceLotId}>
                          <td className="mono">{s.invCode || '—'}</td>
                          <td className="mono"><b>{s.productLotNo}</b></td>
                          <td>{fmtDate(s.productionDate)}</td>
                          <td>{fmtDate(s.expiredDate)}</td>
                          <td className="right tnum">{s.daysToExpiry ?? '—'}</td>
                          <td className="right tnum">{fmtNum(s.qtyAvailOk)}</td>
                          <td className="right tnum"><b>{fmtNum(s.allocatedQty)}</b></td>
                          <td>
                            <span className={`badge ${s.isExpired ? 'danger' : (s.daysToExpiry !== null && s.daysToExpiry <= 60 ? 'warning' : 'success')}`}>
                              {s.isExpired ? 'Hết hạn (Chặn xuất)' : (s.daysToExpiry !== null && s.daysToExpiry <= 60 ? 'Cận hạn — Ưu tiên xuất' : 'Đạt chuẩn xuất kho')}
                            </span>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            )}

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Mã giữ chỗ</th>
                    <th>Tham chiếu</th>
                    <th>Kho</th>
                    <th>Hàng hóa</th>
                    <th>Lô hàng</th>
                    <th>HSD</th>
                    <th className="right">SL giữ</th>
                    <th>Hết hiệu lực</th>
                    <th>Trạng thái</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {busy && <tr><td colSpan={10} className="wms-pending-cell"><WmsPending compact label="Đang đọc phân bổ theo hạn dùng…" /></td></tr>}
                  {!busy && pagedSlice(reservations).length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 18 }}>Chưa có phiếu giữ chỗ tồn kho nào.</td></tr>}
                  {!busy && pagedSlice(reservations).map(r => (
                    <tr key={r.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Giữ chỗ ${r.reservationNo}`, row: r })}>
                      <td className="mono"><b>{r.reservationNo}</b></td>
                      <td><span className="pill">{r.refType}</span> <span className="mono">{r.refNo}</span></td>
                      <td className="mono">{r.warehouseCode}</td>
                      <td><span className="mono">{r.productCode}</span> · {r.productName}</td>
                      <td className="mono">{r.productLotNo}</td>
                      <td>{fmtDate(r.expiredDate)}</td>
                      <td className="right tnum"><b>{fmtNum(r.qtyReserved)}</b></td>
                      <td>{fmtDateTime(r.expiresAtUtc)}</td>
                      <td><StatusBadge value={r.status} /></td>
                      <td>
                        {r.status === 'RESERVED' && (
                          <button type="button" className="btn danger xs" onClick={() => doReleaseReservation(r.id)}>Giải phóng giữ chỗ</button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={reservations.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
          </div>
        )}


        {/* 2. BIN PUTAWAY TASKS */}
        {tab === 'putaway' && (
          <section className="wms-putaway" aria-label="Điều phối cất hàng">
            {putawaySnapshot.phase !== 'ready' || !putawayReady ? (
              <div className="wms-putaway-state" role={['error','held'].includes(putawaySnapshot.phase)?'alert':'status'}>
                {putawaySnapshot.phase === 'held' ? <><strong>Phiên làm việc đã thay đổi</strong><span>Tải lại trang để xác minh phạm vi kho trước khi tiếp tục.</span></>
                  : putawaySnapshot.phase === 'error' ? <><strong>Chưa đọc được tác vụ cất hàng</strong><span>Không hiển thị số liệu cũ hoặc tác vụ chưa xác minh.</span><button type="button" className="btn ghost" onClick={putaway.refresh}>Thử lại</button></>
                    : <WmsPending compact announce={false} label="Đang đọc tác vụ và phiếu nhập đã ghi sổ…" />}
              </div>
            ) : (
              <>
                <header className="wms-putaway-summary">
                  <div><small>TÁC VỤ CẤT HÀNG</small><strong data-private>{fmtNum(putaways.length)}</strong><span>Máy chủ trả về</span></div>
                  <div className="wms-putaway-summary-pending"><small>CHỜ CẤT KỆ</small><strong data-private>{fmtNum(putawayCounts(putaways).pending)}</strong><span>Trạng thái PENDING</span></div>
                  <div className="wms-putaway-summary-done"><small>ĐÃ HOÀN TẤT</small><strong data-private>{fmtNum(putawayCounts(putaways).completed)}</strong><span>Trạng thái COMPLETED</span></div>
                </header>
                <div className="wms-putaway-receipts">
                  <label htmlFor="wms-putaway-doc"><strong>Phiếu nhập kho đã ghi sổ</strong><small>Đợt gần nhất: <span data-private>{invInDocs.length}/{putawaySnapshot.docTotal}</span> phiếu (tối đa 30). Chọn phiếu có kho đích.</small></label>
                  <select id="wms-putaway-doc" value={selectedPutawayDoc(invInDocs,selectedInDocId)?selectedInDocId:''} disabled={!invInDocs.some(eligiblePutawayDoc)} onChange={e => {if(putaway.owns(putawaySnapshot))setSelectedInDocId(e.target.value)}}>
                    <option value="">-- {invInDocs.length?'Chọn phiếu nhập':'Chưa có phiếu nhập đã ghi sổ'} --</option>
                    {invInDocs.map(d => <option data-private key={d.id} value={d.id} disabled={!eligiblePutawayDoc(d)}>{d.ifInvInNo} · {d.invCodeIn || 'Chưa có kho đích'} ({fmtNum(d.totalQty)} SP)</option>)}
                  </select>
                  <button type="button" className="btn wms-putaway-generate" disabled={!selectedPutawayDoc(invInDocs,selectedInDocId)} onClick={() => {if(putaway.owns(putawaySnapshot)&&selectedPutawayDoc(invInDocs,selectedInDocId))doGeneratePutaway()}}>+ Tạo tác vụ cất hàng</button>
                </div>
                {putaways.length === 0 ? <div className="wms-putaway-state" role="status"><strong>Chưa có tác vụ cất hàng</strong><span>Máy chủ chưa trả về tác vụ nào.</span></div> :
                  <>
                    <div className="wms-putaway-table table-wrap">
                      <table role="table" aria-label="Danh sách tác vụ cất hàng">
                        <thead><tr>
                          <th>Mã tác vụ / Phiếu nhập</th><th>Kho / Vùng</th><th>Hàng hóa / Lô &amp; serial</th><th className="right">Số lượng</th>
                          <th>Kệ đề xuất / Thực tế</th><th>Trạng thái</th><th>Thao tác</th>
                        </tr></thead>
                        <tbody>{pagedSlice(putaways).map(t => (
                          <tr key={t.id} data-no-row-detail="true" onDoubleClick={e=>{if(!e.target.closest("button")&&putaway.owns(putawaySnapshot)){putawayDetailTrigger.current=e.currentTarget.querySelector("[data-suite-action=read]");setPutawayDetail(t)}}}>
                            <td data-label="Tác vụ / Phiếu"><span className="wms-putaway-value"><b className="mono">{t.taskNo}</b><small className="mono">{t.docCode}</small></span></td>
                            <td data-label="Kho / Vùng"><span className="wms-putaway-value"><b>{t.warehouseCode || '—'}</b><small>{t.zoneType}</small></span></td>
                            <td data-label="Hàng hóa"><span className="wms-putaway-value"><b>{t.productCode || '—'}</b><span>{t.productName || '—'}</span><small>Lô: {t.productLotNo || '—'}</small><small>Serial: {t.serialNo || '—'}</small></span></td>
                            <td data-label="Số lượng" className="right tnum"><b>{fmtNum(t.qty)}</b></td>
                            <td data-label="Vị trí kệ"><span className="wms-putaway-value"><small>Đề xuất</small><b className="mono">{t.suggestedBinCode}</b><small>Thực tế</small><span className="mono">{t.actualBinCode || 'Chưa ghi nhận'}</span></span></td>
                            <td data-label="Trạng thái"><span className={`wms-putaway-status ${t.status==='PENDING'?'pending':'completed'}`}>{t.status==='PENDING'?'Chờ cất kệ':'Đã hoàn tất'}</span></td>
                            <td data-label="Thao tác"><div className="wms-putaway-actions">
                              <button type="button" className="btn ghost" data-suite-action="read" onClick={e=>{if(putaway.owns(putawaySnapshot)){putawayDetailTrigger.current=e.currentTarget;setPutawayDetail(t)}}}>Xem chi tiết</button>
                              {t.status==='PENDING' && <button type="button" className="btn success" onClick={() => {if(putaway.owns(putawaySnapshot)){setBinPrompt(t);setActualBin(t.suggestedBinCode)}}}>Xác nhận cất Bin</button>}
                            </div></td>
                          </tr>
                        ))}</tbody>
                      </table>
                    </div>
                    <Pager page={page} pageSize={pageSize} total={putaways.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
                  </>
                }
                <p className="wms-putaway-scope">Số lượng hiển thị theo từng hàng; không cộng gộp hàng khác đơn vị.</p>
              </>
            )}
          </section>
        )}

        {/* 3. CYCLE-COUNT VARIANCE APPROVAL */}
        {tab === 'cycle' && (
          <div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Số phiếu Kiểm kê</th>
                    <th>Kho kiểm</th>
                    <th>Quy trình 4 bước</th>
                    <th className="right">Số dòng</th>
                    <th className="right">CL Số lượng</th>
                    <th className="right">Giá trị Chênh lệch</th>
                    <th>Người đếm</th>
                    <th>Người duyệt CL</th>
                    <th>Thao tác phê duyệt</th>
                  </tr>
                </thead>
                <tbody>
                  {busy && <tr><td colSpan={9} className="wms-pending-cell"><WmsPending compact label="Đang tải phiếu kiểm kê…" /></td></tr>}
                  {!busy && pagedSlice(cycleCounts).length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 18 }}>Chưa có phiếu kiểm kê.</td></tr>}
                  {!busy && pagedSlice(cycleCounts).map(c => (
                    <tr key={c.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Phiếu kiểm kê ${c.code}`, row: c })}>
                      <td className="mono"><b>{c.code}</b></td>
                      <td><b>{c.warehouseCode}</b> · {c.warehouseName}</td>
                      <td><StatusBadge value={c.cycleStatus} /></td>
                      <td className="right tnum">{fmtNum(c.lineCount)}</td>
                      <td className="right tnum">
                        <b style={{ color: c.totalVarianceQty === 0 ? 'var(--text)' : c.totalVarianceQty > 0 ? 'var(--ok)' : 'var(--err)' }}>
                          {c.totalVarianceQty > 0 ? `+${fmtNum(c.totalVarianceQty)}` : fmtNum(c.totalVarianceQty)}
                        </b>
                      </td>
                      <td className="right tnum">{fmtMoney(c.totalVarianceValue)}</td>
                      <td>{c.countedBy || '—'}</td>
                      <td>{c.approvedVarianceBy || '—'}</td>
                      <td>
                        <div className="row">
                          {(c.cycleStatus === 'Draft' || c.cycleStatus === 'Counted') && (
                            <button type="button" className="btn ghost xs" onClick={() => openCycleCountModal(c)}>Nhập số đếm</button>
                          )}
                          {c.cycleStatus === 'Counted' && (
                            <button type="button" className="btn warning xs" onClick={() => doApproveVariance(c)}>Duyệt Chênh lệch</button>
                          )}
                          {c.cycleStatus === 'Approved' && (
                            <button type="button" className="btn success xs" onClick={() => doAdjustCycle(c)}>Điều chỉnh Tồn kho</button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={cycleCounts.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
          </div>
        )}

        {/* 4. PICK-PACK-SHIP WAVE */}
        {tab === 'wave' && (
          <div>
            <div className="toolbar" style={{ marginBottom: 12 }}>
              <button type="button" className="btn sm" onClick={() => setShowNewWave(true)}>+ Tạo Phiếu lấy hàng gộp mới</button>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Số phiếu lấy hàng gộp</th>
                    <th>Kho</th>
                    <th>Trạng thái</th>
                    <th className="right">Số đơn</th>
                    <th className="right">Tổng SL</th>
                    <th className="right">Đã lấy</th>
                    <th>Kiện</th>
                    <th>ĐVVC / Vận đơn</th>
                    <th>Người xác nhận đã giao hàng</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {busy && <tr><td colSpan={10} className="wms-pending-cell"><WmsPending compact label="Đang tải phiếu lấy hàng và giao…" /></td></tr>}
                  {!busy && pagedSlice(waves).length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 18 }}>Chưa có phiếu lấy hàng gộp.</td></tr>}
                  {!busy && pagedSlice(waves).map(w => (
                    <tr key={w.id} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => setActiveWave(w)} onDoubleClick={() => setActiveWave(w)}>
                      <td className="mono"><b>{w.waveNo}</b></td>
                      <td className="mono">{w.warehouseCode}</td>
                      <td><StatusBadge value={w.status} /></td>
                      <td className="right tnum">{w.totalOrders}</td>
                      <td className="right tnum">{fmtNum(w.totalQty)}</td>
                      <td className="right tnum"><b>{fmtNum(w.pickedQty)}</b></td>
                      <td className="center tnum">{w.packedCartons || 0}</td>
                      <td>{w.carrierName || '—'} {w.trackingNo ? <div className="mono muted" style={{ fontSize: 11 }}>{w.trackingNo}</div> : null}</td>
                      <td>{w.podSignedBy || '—'}</td>
                      <td onClick={e => e.stopPropagation()}>
                        <button type="button" className="btn ghost xs" onClick={() => setActiveWave(w)}>Xử lý phiếu</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={waves.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
          </div>
        )}

        {/* 5. INVENTORY AGING & TURNOVER BI */}
        {tab === 'bi' && (
          <div>
            <div className="filter-bar">
              <div className="f-item" style={{ maxWidth: 250 }}>
                <label>Lọc theo Kho</label>
                <select value={biWhId} onChange={e => setBiWhId(e.target.value)}>
                  <option value="">-- Tất cả kho --</option>
                  {warehouses.map(w => <option key={w.id} value={w.id}>{w.code} · {w.name}</option>)}
                </select>
              </div>
              <div className="f-item">
                <label>Tìm Mã / Tên SKU</label>
                <input placeholder="VD: PT-LOC-DAU..." value={biQ} onChange={e => setBiQ(e.target.value)} />
              </div>
              <button type="button" className="btn sm" onClick={() => { setPage(1); loadTabData('bi') }}>Phân tích BI</button>
            </div>

            {biData && (
              <div className="kpi-grid" style={{ marginBottom: 14 }}>
                <div className="kpi"><span className="kpi-label">Tổng Giá trị Tồn</span><div className="kpi-val">{fmtMoney(biData.totalStockValue)}</div><div className="kpi-sub">{biData.totalSkus} SKU đang tồn</div></div>
                <div className="kpi"><span className="kpi-label">Giá vốn Xuất 90 ngày</span><div className="kpi-val">{fmtMoney(biData.totalCogs90d)}</div><div className="kpi-sub">Nhu cầu tiêu thụ</div></div>
                <div className="kpi"><span className="kpi-label">Vòng quay / Năm (Turnover)</span><div className="kpi-val">{Number(biData.avgTurnover || 0).toFixed(2)}x</div><div className="kpi-sub">DIO: {Number(biData.avgDioDays || 0).toFixed(1)} ngày</div></div>
                <div className="kpi"><span className="kpi-label">Cảnh báo Cận hạn &amp; Tồn chậm</span><div className="kpi-val">{biData.expiringSoonCount} / {biData.deadStockCount}</div><div className="kpi-sub">HSD &le;60N / Dead Stock</div></div>
              </div>
            )}

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Kho</th>
                    <th>Mã hàng</th>
                    <th>Tên hàng hóa</th>
                    <th>ABC</th>
                    <th className="right">SL Tồn</th>
                    <th className="right">Giá trị tồn</th>
                    <th className="right">Tuổi tồn</th>
                    <th>Nhóm tuổi</th>
                    <th>Cảnh báo HSD</th>
                    <th className="right">Xuất 90N</th>
                    <th className="right">Vòng quay/Năm</th>
                    <th className="right">DIO (Ngày)</th>
                  </tr>
                </thead>
                <tbody>
                  {busy && <tr><td colSpan={12} className="wms-pending-cell"><WmsPending compact label="Đang tổng hợp tồn kho…" /></td></tr>}
                  {!busy && pagedSlice(biItems).length === 0 && <tr><td colSpan={12} className="center muted" style={{ padding: 18 }}>Chưa có dữ liệu tồn kho.</td></tr>}
                  {!busy && pagedSlice(biItems).map((r, i) => (
                    <tr key={`${r.warehouseId}_${r.productId}_${i}`} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Tồn kho ${r.productCode}`, row: r })}>
                      <td className="mono">{r.warehouse}</td>
                      <td className="mono"><b>{r.productCode}</b></td>
                      <td>{r.productName}</td>
                      <td className="center"><span className={`badge ${r.abcClass === 'A' ? 'primary' : r.abcClass === 'B' ? 'info' : 'secondary'}`}>{r.abcClass}</span></td>
                      <td className="right tnum">{fmtNum(r.onHandQty)}</td>
                      <td className="right tnum"><b>{fmtMoney(r.stockValue)}</b></td>
                      <td className="right tnum">{r.stockAgeDays}d</td>
                      <td><span className="pill">{r.agingBucket}</span></td>
                      <td>
                        <span className={`badge ${r.expiryBucket === 'Đã hết hạn' || r.expiryBucket === '<=30 ngày' ? 'danger' : r.expiryBucket === '31-60 ngày' ? 'warning' : 'secondary'}`}>
                          {r.expiryBucket}{r.daysToExpiry != null ? ` (${r.daysToExpiry}d)` : ''}
                        </span>
                      </td>
                      <td className="right tnum">{fmtNum(r.outboundQty90d)}</td>
                      <td className="right tnum"><b>{Number(r.annualTurnover || 0).toFixed(2)}x</b></td>
                      <td className="right tnum">{Number(r.dioDays || 0).toFixed(1)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={biItems.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
          </div>
        )}

        {/* 6. ĐỊNH MỨC LẮP RÁP BOM (SẢN XUẤT / ĐÓNG BỘ) */}
        {tab === 'bom' && (
          <div>
            <div className="filter-bar">
              <div className="f-item" style={{ minWidth: 240 }}>
                <label>Tìm theo mã thành phẩm cha / vật tư</label>
                <input value={bomSearch} onChange={e => setBomSearch(e.target.value)} placeholder="VD: COMBO-BD-40K hoặc mã LK..." />
              </div>
              <button type="button" className="btn sm" onClick={() => loadTabData('bom')}>Tra cứu Định mức</button>
              <form
                onSubmit={async (e) => {
                  e.preventDefault()
                  if (!bomDraft.productCodeParent.trim() || !bomDraft.productCode.trim()) return flash(false, 'Nhập đủ mã thành phẩm cha & mã vật tư cấu thành.')
                  try {
                    const existing = bomRows.filter(x => x.productCodeParent === bomDraft.productCodeParent.trim())
                      .map(x => ({ productCode: x.productCode, qty: Number(x.qty) || 1 }))
                    const items = [...existing.filter(x => x.productCode !== bomDraft.productCode.trim()), { productCode: bomDraft.productCode.trim(), qty: Number(bomDraft.qty) || 1 }]
                    await api.wmsPro.saveBom({ productCodeParent: bomDraft.productCodeParent.trim(), items })
                    flash(true, `Đã lưu cấu trúc BOM cho ${bomDraft.productCodeParent.trim()}!`)
                    setBomDraft(prev => ({ ...prev, productCode: '', qty: 1 }))
                    await loadTabData('bom')
                  } catch (err) { flash(false, err.message) }
                }}
                style={{ display: 'flex', gap: 8, alignItems: 'flex-end', flexWrap: 'wrap', marginLeft: 'auto' }}
              >
                <div className="f-item" style={{ maxWidth: 160 }}>
                  <label>Thành phẩm cha</label>
                  <input value={bomDraft.productCodeParent} onChange={e => setBomDraft({ ...bomDraft, productCodeParent: e.target.value })} />
                </div>
                <div className="f-item" style={{ maxWidth: 170 }}>
                  <label>Vật tư / Linh kiện</label>
                  <select value={bomDraft.productCode} onChange={e => setBomDraft({ ...bomDraft, productCode: e.target.value })}>
                    <option value="">-- Chọn SKU --</option>
                    {products.map(p => <option key={p.id} value={p.code}>{p.code} · {p.name}</option>)}
                  </select>
                </div>
                <div className="f-item" style={{ maxWidth: 90 }}>
                  <label>Định mức</label>
                  <input type="number" min="0.01" step="0.01" value={bomDraft.qty} onChange={e => setBomDraft({ ...bomDraft, qty: e.target.value })} />
                </div>
                <button type="submit" className="btn sm">+ Thêm dòng BOM</button>
              </form>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Thành phẩm / Bộ lắp ráp</th>
                    <th>Mã linh kiện</th>
                    <th>Tên vật tư cấu thành</th>
                    <th>ĐVT</th>
                    <th className="right">Định mức SL</th>
                    <th className="right">Giá vốn định mức</th>
                    <th className="right">Giá bán quy đổi</th>
                    <th>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {busy && <tr><td colSpan={8} className="wms-pending-cell"><WmsPending compact label="Đang đọc định mức lắp ráp…" /></td></tr>}
                  {!busy && pagedSlice(bomRows).length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 18 }}>Chưa có dữ liệu định mức BOM phù hợp.</td></tr>}
                  {!busy && pagedSlice(bomRows).map((r, idx) => (
                    <tr key={`${r.productCodeParent}_${r.productCode}_${idx}`}>
                      <td className="mono"><b>{r.productCodeParent}</b></td>
                      <td className="mono">{r.productCodeUser || r.productCode}</td>
                      <td>{r.productName}</td>
                      <td>{r.unitCode || 'cái'}</td>
                      <td className="right tnum"><b>{fmtNum(r.qty)}</b></td>
                      <td className="right tnum">{fmtMoney(r.upBuyAmount)}</td>
                      <td className="right tnum">{fmtMoney(r.upSellAmount)}</td>
                      <td><StatusBadge value={r.flagActive ? 'Active' : 'Inactive'} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={bomRows.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
          </div>
        )}
      </div>

      {/* Modal xác nhận Bin Putaway */}

      {activePutawayDetail && (
        <Modal title="Chi tiết tác vụ cất hàng" size="wms-putaway-inspect" onClose={closePutawayDetail} footer={<button type="button" className="btn gray" onClick={closePutawayDetail}>Đóng</button>}>
          <dl className="wms-putaway-detail-grid">
            {[
              ['Mã tác vụ',activePutawayDetail.taskNo],['Phiếu nhập',activePutawayDetail.docCode],
              ['Kho',activePutawayDetail.warehouseCode],['Tên kho',activePutawayDetail.warehouseName],
              ['Hàng hóa',activePutawayDetail.productCode],['Tên hàng',activePutawayDetail.productName],
              ['Số lượng',fmtNum(activePutawayDetail.qty)],['Vùng',activePutawayDetail.zoneType],
              ['Lô',activePutawayDetail.productLotNo],['Serial',activePutawayDetail.serialNo],
              ['Kệ đề xuất',activePutawayDetail.suggestedBinCode],['Kệ thực tế',activePutawayDetail.actualBinCode],
              ['Trạng thái',activePutawayDetail.status==='PENDING'?'Chờ cất kệ':'Đã hoàn tất'],
              ['Phân công',activePutawayDetail.assignedTo],['Tạo lúc',fmtDateTime(activePutawayDetail.createdAt)],
              ['Hoàn tất lúc',activePutawayDetail.completedAt?fmtDateTime(activePutawayDetail.completedAt):null],
              ['Người hoàn tất',activePutawayDetail.completedBy],['Ghi chú',activePutawayDetail.remark]
            ].map(([label,value])=><div key={label}><dt>{label}</dt><dd data-private>{value==null||value===''?'—':value}</dd></div>)}
          </dl>
        </Modal>
      )}

      {activeBinPrompt && (
        <Modal
          title={`Xác nhận Cất hàng lên kệ —${binPrompt.taskNo}`}
          size="wms-putaway-confirm"
          onClose={() => setBinPrompt(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setBinPrompt(null)}>Hủy</button>
              <button type="button" className="btn success" onClick={()=>{if(putaway.owns(putawaySnapshot)&&activeBinPrompt)doConfirmPutaway()}}>Xác nhận Cất hàng lên kệ</button>
            </>
          }
        >
          <p className="muted">Sản phẩm: <b>{binPrompt.productCode} · {binPrompt.productName}</b> (SL: {fmtNum(binPrompt.qty)})</p>
          <label>Mã vị trí kệ thực tế</label>
          <input value={actualBin} onChange={e => setActualBin(e.target.value)} autoFocus />
        </Modal>
      )}

      {/* Modal nhập số đếm Kiểm kê */}
      {cycleModal && (
        <Modal
          title={`Nhập số liệu Kiểm đếm thực tế — ${cycleModal.code}`}
          size="wide"
          onClose={() => setCycleModal(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setCycleModal(null)}>Đóng</button>
              <button type="button" className="btn" onClick={doSubmitCycleCount}>Lưu kết quả đếm (Counted)</button>
            </>
          }
        >
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead>
                <tr>
                  <th>Mã SP</th>
                  <th>Tên hàng</th>
                  <th className="right">Tồn sổ sách</th>
                  <th className="right">SL Thực đếm</th>
                  <th>Ghi chú</th>
                </tr>
              </thead>
              <tbody>
                {countLines.map((l, idx) => (
                  <tr key={l.lineId || idx}>
                    <td className="mono">{l.productCode}</td>
                    <td>{l.productName}</td>
                    <td className="right tnum">{fmtNum(l.qtyInit)}</td>
                    <td style={{ width: 120 }}>
                      <input type="number" min="0" value={l.qtyActual} onChange={e => setCountLines(prev => prev.map((x, i) => i === idx ? { ...x, qtyActual: e.target.value } : x))} />
                    </td>
                    <td>
                      <input value={l.remark} onChange={e => setCountLines(prev => prev.map((x, i) => i === idx ? { ...x, remark: e.target.value } : x))} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <label>Giải trình chênh lệch (Variance Note)</label>
          <input value={varianceNote} onChange={e => setVarianceNote(e.target.value)} placeholder="Lý do thừa / thiếu hàng khi kiểm đếm..." />
        </Modal>
      )}

      {/* Drawer xử lý Wave Pick-Pack-Ship */}
      {activeWave && (
        <DetailDrawer
          title={`Điều hành Phiếu lấy hàng gộp ${activeWave.waveNo}`}
          subtitle={`Kho ${activeWave.warehouseCode} · ĐVVC: ${activeWave.carrierName || 'Chưa chỉ định'}`}
          badge={<StatusBadge value={activeWave.status} />}
          onClose={() => setActiveWave(null)}
          footer={
            <>
              {activeWave.status === 'DRAFT' && (
                <button type="button" className="btn sm" onClick={async () => {
                  try { const r = await api.wmsPro.releasePickWave(activeWave.id); flash(true, r.msg); await loadTabData('wave') }
                  catch (e) { flash(false, e.message) }
                }}>1. Phát hành phiếu lấy hàng gộp</button>
              )}
              {(activeWave.status === 'RELEASED' || activeWave.status === 'PICKING') && (
                <button type="button" className="btn sm" onClick={() => { setPackModal(activeWave); setPackInput({ cartonNo: `CTN-${activeWave.waveNo}-01`, ssccCode: '' }) }}>
                  3. Đóng gói (Pack SSCC)
                </button>
              )}
              {activeWave.status === 'PACKED' && (
                <button type="button" className="btn warning sm" onClick={() => { setShipModal(activeWave); setShipInput({ carrierName: activeWave.carrierName || 'Viettel Post', vehiclePlate: '29C-88912', trackingNo: '' }) }}>
                  4. Giao ĐVVC (Ship)
                </button>
              )}
              {activeWave.status === 'SHIPPED' && (
                <button type="button" className="btn success sm" onClick={() => { setPodModal(activeWave); setPodSigner('Đại lý nhận hàng') }}>
                  5. Xác nhận đã giao hàng
                </button>
              )}
              <button type="button" className="btn gray" onClick={() => setActiveWave(null)}>Đóng</button>
            </>
          }
        >
          <WorkflowStepper steps={['Tạo phiếu', 'Phát hành', 'Đang soạn', 'Đã đóng gói', 'Đang giao', 'Đã giao hàng']} currentIdx={waveStepIdx(activeWave.status)} />
          <div className="section-h">Danh sách tuyến lấy hàng theo Hết hạn trước xuất trước ({(activeWave.tasks || []).length} dòng)</div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Đơn hàng</th>
                  <th>Hàng hóa</th>
                  <th>Bin</th>
                  <th>Lô hàng</th>
                  <th className="right">Yêu cầu</th>
                  <th className="right">Đã lấy</th>
                  <th>Thùng / SSCC</th>
                  <th>Trạng thái</th>
                  <th>Xác nhận lấy</th>
                </tr>
              </thead>
              <tbody>
                {(activeWave.tasks || []).map(t => (
                  <tr key={t.id}>
                    <td className="mono">{t.orderNo}</td>
                    <td><span className="mono">{t.productCode}</span> · {t.productName}</td>
                    <td className="mono">{t.binCode}</td>
                    <td className="mono">{t.productLotNo}</td>
                    <td className="right tnum">{fmtNum(t.qtyRequested)}</td>
                    <td className="right tnum"><b>{fmtNum(t.qtyPicked)}</b></td>
                    <td className="mono">{t.cartonNo || '—'}</td>
                    <td><StatusBadge value={t.status} /></td>
                    <td>
                      {t.status === 'PENDING' && activeWave.status !== 'DRAFT' && (
                        <button type="button" className="btn xs" onClick={async () => {
                          try { const r = await api.wmsPro.pickWaveTask(activeWave.id, t.id, t.qtyRequested); flash(true, r.msg); await loadTabData('wave') }
                          catch (e) { flash(false, e.message) }
                        }}>Lấy đủ {fmtNum(t.qtyRequested)}</button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </DetailDrawer>
      )}

      {/* Modal tạo Pick Wave */}
      {showNewWave && (
        <Modal
          title="Tạo Phiếu lấy hàng gộp mới"
          onClose={() => setShowNewWave(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setShowNewWave(false)}>Hủy</button>
              <button type="submit" form="new-wave-form" className="btn">Tạo phiếu</button>
            </>
          }
        >
          <form id="new-wave-form" onSubmit={doCreateWave} className="form-grid">
            <div>
              <label>Kho xuất hàng</label>
              <select value={waveDraft.warehouseId} onChange={e => setWaveDraft({ ...waveDraft, warehouseId: e.target.value })}>
                {warehouses.length === 0 && <option value="">-- Đang tải kho --</option>}
                {warehouses.map(w => <option key={w.id} value={w.id}>{w.code} · {w.name}</option>)}
              </select>
            </div>
            <div>
              <label>Số đơn SO / RO</label>
              <input value={waveDraft.orderNo} onChange={e => setWaveDraft({ ...waveDraft, orderNo: e.target.value })} required />
            </div>
            <div>
              <label>Hàng hóa</label>
              <select value={waveDraft.productId} onChange={e => setWaveDraft({ ...waveDraft, productId: e.target.value })}>
                {products.length === 0 && <option value="">-- Đang tải hàng hóa --</option>}
                {products.map(p => <option key={p.id} value={p.id}>{p.productCode || p.code} · {p.productName || p.name}</option>)}
              </select>
            </div>
            <div>
              <label>Số lượng yêu cầu</label>
              <input type="number" min="1" value={waveDraft.qty} onChange={e => setWaveDraft({ ...waveDraft, qty: e.target.value })} required />
            </div>
            <div>
              <label>Đơn vị vận chuyển</label>
              <input value={waveDraft.carrierName} onChange={e => setWaveDraft({ ...waveDraft, carrierName: e.target.value })} />
            </div>
            <div>
              <label>Ghi chú</label>
              <input value={waveDraft.remark} onChange={e => setWaveDraft({ ...waveDraft, remark: e.target.value })} />
            </div>
          </form>
        </Modal>
      )}

      {/* Modal đóng gói SSCC */}
      {packModal && (
        <Modal title={`Đóng gói Phiếu lấy hàng gộp ${packModal.waveNo}`} onClose={() => setPackModal(null)} footer={<>
          <button type="button" className="btn gray" onClick={() => setPackModal(null)}>Hủy</button>
          <button type="button" className="btn" onClick={async () => {
            try { const r = await api.wmsPro.packPickWave(packModal.id, packInput); flash(true, r.msg); setPackModal(null); await loadTabData('wave') }
            catch (e) { flash(false, e.message) }
          }}>Xác nhận Đóng gói</button>
        </>}>
          <div className="form-grid">
            <div><label>Số thùng Carton</label><input value={packInput.cartonNo} onChange={e => setPackInput({ ...packInput, cartonNo: e.target.value })} /></div>
            <div><label>Mã vạch SSCC-18 (tự sinh nếu trống)</label><input value={packInput.ssccCode} onChange={e => setPackInput({ ...packInput, ssccCode: e.target.value })} /></div>
          </div>
        </Modal>
      )}

      {/* Modal bàn giao ĐVVC */}
      {shipModal && (
        <Modal title={`Bàn giao vận chuyển Phiếu lấy hàng gộp ${shipModal.waveNo}`} onClose={() => setShipModal(null)} footer={<>
          <button type="button" className="btn gray" onClick={() => setShipModal(null)}>Hủy</button>
          <button type="button" className="btn warning" onClick={async () => {
            try { const r = await api.wmsPro.shipPickWave(shipModal.id, shipInput); flash(true, r.msg); setShipModal(null); await loadTabData('wave') }
            catch (e) { flash(false, e.message) }
          }}>Xác nhận Giao vận &amp; Trừ tồn lô</button>
        </>}>
          <div className="form-grid">
            <div><label>Đơn vị vận chuyển</label><input value={shipInput.carrierName} onChange={e => setShipInput({ ...shipInput, carrierName: e.target.value })} /></div>
            <div><label>Biển số xe</label><input value={shipInput.vehiclePlate} onChange={e => setShipInput({ ...shipInput, vehiclePlate: e.target.value })} /></div>
            <div><label>Mã vận đơn Tracking</label><input value={shipInput.trackingNo} onChange={e => setShipInput({ ...shipInput, trackingNo: e.target.value })} placeholder="Tự sinh nếu để trống" /></div>
          </div>
        </Modal>
      )}

      {detailRow && (
        <Modal title={detailRow.title} onClose={() => setDetailRow(null)} footer={<button type="button" className="btn gray" onClick={() => setDetailRow(null)}>Đóng</button>}>
          <div className="dl">
            {Object.entries(detailRow.row).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div className="dl-item" key={k}><span className="k">{k}</span><span className="v">{v === null || v === '' ? '—' : String(v)}</span></div>
            ))}
          </div>
        </Modal>
      )}

      {/* Modal POD */}
      {podModal && (
        <Modal title={`Xác nhận đã giao hàng — ${podModal.waveNo}`} onClose={() => setPodModal(null)} footer={<>
          <button type="button" className="btn gray" onClick={() => setPodModal(null)}>Hủy</button>
          <button type="button" className="btn success" onClick={async () => {
            try { const r = await api.wmsPro.deliverPickWave(podModal.id, podSigner); flash(true, r.msg); setPodModal(null); await loadTabData('wave') }
            catch (e) { flash(false, e.message) }
          }}>Hoàn tất Giao nhận</button>
        </>}>
          <label>Người ký xác nhận đã giao hàng tại điểm giao</label>
          <input value={podSigner} onChange={e => setPodSigner(e.target.value)} autoFocus />
        </Modal>
      )}
    </div>
  )
}
