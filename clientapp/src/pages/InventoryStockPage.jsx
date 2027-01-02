import React, { useLayoutEffect, useMemo, useRef, useState } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { exportRowsToCsv, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { DetailDrawer, Flash, Pager, PickerField, formatFieldLabel } from '../components/UiKit'
import { WmsPending } from '../components/wmsMotion.jsx'
import { Icon } from '../components/EnterprisePrimitives'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui/index.js'
import { filterBalances, stockTotals, stockMovement, stockAvailable, stockFetch, verifyStockActor,
  useStockRead, validCardFilter } from './stockReads.mjs'
import './stock.css'

const EMPTY = Object.freeze([])
const initialCard = { ProductCodeUser:'', InvCodes:'', ApprDTimeUTCFrom:'', ApprDTimeUTCTo:'' }
const balanceColumns = ['Kho','Mã hàng','Tên hàng hóa','ĐVT','Tồn kho','Định mức min','Giá vốn','Giá trị tồn','Cảnh báo']
const cardColumns = ['Số chứng từ','Ngày duyệt','Nghiệp vụ','Kho','Nhập','Xuất','Tồn lũy kế']
const nextPageSize = [15,25,50]
const sendFileName = (res,fallback) => {
  const header = res.headers.get('content-disposition') || ''
  try {
    const utf8 = header.match(/filename\*=UTF-8''([^;]+)/i)
    const ascii = header.match(/filename="?([^";]+)"?/i)
    return utf8 ? decodeURIComponent(utf8[1]) : ascii?.[1]?.trim() || fallback
  } catch { return fallback }
}
function saveFile(blob,filename) {
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href=url; a.download=filename
  document.body.appendChild(a)
  try { a.click() } finally { a.remove(); setTimeout(()=>URL.revokeObjectURL(url),1000) }
}
function Status({part,loading,empty,retry,children}) {
  if (part.phase==='held') return <div className="stock-state" role="status">Phiên tra cứu đã thay đổi. Tải lại ứng dụng để xác minh phiên.</div>
  if (part.phase==='loading') return <div className="stock-state" aria-busy="true"><WmsPending compact label={loading}/></div>
  if (part.phase==='error') return <div className="stock-state stock-error" role="alert"><p>{part.invalid?'Kết quả không khớp phạm vi tra cứu. Không dùng dữ liệu này.':'Chưa đọc được dữ liệu. Không hiển thị kết quả cũ.'}</p><button type="button" className="btn ghost" data-suite-action="read" onClick={retry||part.retry}>Thử lại</button></div>
  if (part.phase==='idle') return <div className="stock-state" role="status">{empty}</div>
  return children
}
function Field({label,children}) { return <td role="cell" data-label={label}><span className="stock-cell-label" aria-hidden="true">{label}</span>{children}</td> }

export default function InventoryStockPage() {
  const nav=useNavigate(), location=useLocation()
  const [params,setParams]=useSearchParams()
  const q=params.get('q') || ''
  const [tab,setTab]=useState('balances')
  const [whId,setWhId]=useState('')
  const [cardFilter,setCardFilter]=useState(initialCard)
  const [applied,setApplied]=useState(null)
  const cardRevision=useRef(0)
  const [page,setPage]=useState(1), [pageSize,setPageSize]=useState(15)
  const [cardSize,setCardSize]=useState(15)
  const [detail,setDetail]=useState(null)
  const [flash,setFlash]=useState('')
  const [exportBusy,setExportBusy]=useState(false)
  const exportRequest=useRef(null), currentView=useRef(null)
  const warehousePart=useStockRead('warehouses',{},true)
  const balancePart=useStockRead('balances',{warehouseId:whId},tab==='balances')
  const cardPart=useStockRead('card',applied,tab==='card' && !!applied,applied?.revision)
  const warehouses=warehousePart.phase==='ready'?warehousePart.data:EMPTY
  const balances=balancePart.phase==='ready'?balancePart.data:EMPTY
  const filtered=useMemo(()=>filterBalances(balances,q),[balances,q])
  const totals=useMemo(()=>stockTotals(filtered),[filtered])
  const visiblePage=Math.min(page,Math.max(1,Math.ceil(filtered.length/pageSize)))
  const paged=filtered.slice((visiblePage-1)*pageSize,visiblePage*pageSize)
  const card=cardPart.phase==='ready'?cardPart.data:null
  const cardVerified=!!card?.items.length
  const ready=tab==='balances'?balancePart.phase==='ready':cardVerified
  const view=useMemo(()=>ready?{hash:window.location.hash,tab,filtered,totals,card,applied,
    page:visiblePage,pageSize}:null,[ready,location.key,tab,whId,q,filtered,totals,card,applied,visiblePage,pageSize])
  currentView.current=view
  const invalidate=()=>{ currentView.current=null; exportRequest.current?.abort(); setDetail(null); setFlash('') }
  useLayoutEffect(()=>()=>{if(currentView.current===view)currentView.current=null; exportRequest.current?.abort()},[view])
  useLayoutEffect(()=>{setPage(1);setDetail(null)},[location.search])
  const owns=token=>!!token && currentView.current===token && stockAvailable() && window.location.hash===token.hash
  const assertOwn=token=>{if(!owns(token))throw Error('Phạm vi tra cứu đã thay đổi; chưa xuất dữ liệu.')}

  function openTab(next) {
    if(next===tab)return
    invalidate()
    setApplied(null)
    setTab(next)
  }
  function editCard(name,value) {
    invalidate();setApplied(null)
    setCardFilter(prev=>({...prev,[name]:value}))
  }
  function submitCard(filter=cardFilter,pageNumber=1,size=cardSize) {
    const request={...filter,Page:pageNumber,PageSize:size,revision:++cardRevision.current}
    invalidate()
    if(!validCardFilter(request)){setApplied(null);setFlash('Chọn mã hàng chính xác và khoảng ngày hợp lệ.');return}
    setApplied(request)
  }
  function showCard(row) {
    if(!owns(view))return
    const next={...initialCard,ProductCodeUser:row.productCode}
    // Warehouse code comes from the existing warehouse catalog, never from the display name.
    const warehouse=warehouses.find(w=>w.id===row.warehouseId)
    if(!warehouse){setFlash('Chưa xác minh được mã kho. Đọc lại danh mục kho trước khi mở thẻ.');return}
    next.InvCodes=warehouse.code
    setCardFilter(next);setTab('card');submitCard(next)
  }

  const quantityNote=totals.unit?fmtNum(totals.qty)+' '+totals.unit:filtered.length?'Không cộng SL khác ĐVT':'Không có dòng tồn'
  const exportTitle=tab==='balances'?'Báo cáo Tồn kho hiện tại':'Thẻ kho – '+(cardVerified?card.items[0].productCode:cardFilter.ProductCodeUser)
  const exportSubtitle=tab==='balances'?'Số dòng: '+fmtNum(filtered.length)+' · '+quantityNote+' · Giá trị: '+fmtMoney(totals.value):
    'Trang '+card?.page+'/'+card?.pageCount+' · Tồn đầu/cuối kỳ: '+fmtNum(card?.openingBalance)+' / '+fmtNum(card?.closingBalance)
  const exportRows=tab==='balances'?filtered.map(b=>Object.fromEntries(balanceColumns.map((k,i)=>[k,
    [b.warehouse,b.productCode,b.productName,b.uom,b.qty,b.minStock,b.costPrice,b.value,b.low?'Dưới định mức':'Đạt'][i]]))):
    (card?.items||EMPTY).map(r=>{const {qtyIn,qtyOut}=stockMovement(r);return Object.fromEntries(cardColumns.map((k,i)=>[k,
      [r.docNo,fmtDateTime(r.apprDTimeUTC||r.dateDoc),r.inventoryActionDesc||r.inventoryAction,r.invCode+' – '+r.invName,qtyIn,qtyOut,r.totalQtyInv][i]]))})
  const performExport=async (token,kind)=>{
    assertOwn(token)
    if(exportRequest.current)throw Error('Đang xuất dữ liệu.')
    const controller=new AbortController(), signal=controller.signal
    exportRequest.current=controller;setExportBusy(true)
    try {
      const actor=await verifyStockActor(signal)
      assertOwn(token)
      if(signal.aborted)throw Error('Đã hủy xuất dữ liệu.')
      if(kind==='print') { window.print(); return }
      if(kind==='csv') {
        exportRowsToCsv(tab==='balances'?'ton-kho.csv':'the-kho.csv',tab==='balances'?filtered:card.items)
        return
      }
      const workbook=kind==='workbook', pdf=kind==='pdf'
      const fileName=workbook?'MiniWMS-TonKho-TongHop.xlsx':tab==='balances'?(pdf?'bao-cao-ton-kho.pdf':'ton-kho-hien-tai.xlsx'):(pdf?'the-kho.pdf':'the-kho.xlsx')
      const endpoint=workbook?'/api/v1/export/inventory.xlsx':'/api/v1/export/table.'+(pdf?'pdf':'xlsx')
      const res=await stockFetch(endpoint,signal,workbook?{}:{method:'POST',headers:{'Content-Type':'application/json'},
        body:JSON.stringify({title:exportTitle,subtitle:exportSubtitle,fileName,columns:tab==='balances'?balanceColumns:cardColumns,rows:exportRows})})
      const blob=await res.blob()
      assertOwn(token)
      if(!blob.size || blob.type!==(pdf?'application/pdf':'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'))throw Error('Tệp xuất không hợp lệ.')
      if(actor !== await verifyStockActor(signal))throw Error('Phiên tra cứu đã thay đổi.')
      assertOwn(token)
      if(signal.aborted)throw Error('Đã hủy xuất dữ liệu.')
      const name=sendFileName(res,fileName)
      if(pdf)openVinaPdfPreview(blob,exportTitle,name)
      else saveFile(blob,name)
    } finally {
      if(exportRequest.current===controller)exportRequest.current=null
      setExportBusy(false)
    }
  }
  const localExport=kind=>performExport(view,kind).catch(()=>setFlash('Chưa xuất dữ liệu; kiểm tra phạm vi và thử lại khi dữ liệu sẵn sàng.'))
  useVinaPageExport(view?{screenKey:'stock:'+tab,title:exportTitle,
    onExportExcel:()=>performExport(view,'xlsx'),onExportPdf:()=>performExport(view,'pdf')}:null)

  const activeDetail=detail?.view===view && owns(view)?detail:null
  const openDetail=row=>{if(owns(view))setDetail({view,row})}
  const held=warehousePart.phase==='held'||balancePart.phase==='held'||cardPart.phase==='held'
  return <section className="stock-workspace" aria-label="Tồn kho và thẻ kho">
    <header className="stock-head">
      <div><h1>Tồn kho &amp; Thẻ kho</h1>
        <p>Đối chiếu lượng tồn đã ghi sổ, định mức và lịch sử phát sinh của từng mã hàng.</p></div>
      <button type="button" className="btn stock-plan" data-suite-action="stock-nav" onClick={()=>nav('/replenishment')}>Hoạch định bổ sung tồn</button>
    </header>
    <div className="stock-tabs" aria-label="Chế độ tra cứu">
      <button type="button" aria-pressed={tab==='balances'} data-suite-action="stock-tab" onClick={()=>openTab('balances')}>Tồn kho hiện tại</button>
      <button type="button" aria-pressed={tab==='card'} data-suite-action="stock-tab" onClick={()=>openTab('card')}>Lịch sử thẻ kho</button>
    </div>
    <Flash msg={flash?{ok:false,text:flash}:null} onClose={()=>setFlash('')}/>
    {held?<Status part={{phase:'held'}}/>:tab==='balances'?<>
      <div className="stock-filter">
        <label>Kho <select aria-label="Lọc theo kho" value={whId} disabled={warehousePart.phase!=='ready'} onChange={e=>{invalidate();setWhId(e.target.value);setPage(1)}}>
          <option value="">Tất cả kho</option>{warehouses.map(w=><option key={w.id} value={w.id}>{w.code} – {w.name}</option>)}</select></label>
        <label>Tìm mã / tên hàng <input type="search" aria-label="Tìm mã hoặc tên hàng" value={q} placeholder="Mã SKU hoặc tên..." onChange={e=>{invalidate();const p=new URLSearchParams(params);if(e.target.value)p.set('q',e.target.value);else p.delete('q');setPage(1);setParams(p,{replace:true})}}/></label>
        <button type="button" className="btn" data-suite-action="read" onClick={()=>{invalidate();setPage(1);balancePart.retry()}}>Làm mới</button>
        {warehousePart.phase==='loading'&&<p role="status" className="stock-note">Đang đọc danh mục kho…</p>}
        {warehousePart.phase==='error'&&<div className="stock-note stock-error">Chưa đọc được danh mục kho. <button type="button" className="btn ghost" onClick={warehousePart.retry}>Thử lại danh mục</button></div>}
      </div>
      <Status part={balancePart} loading="Đang đối chiếu tồn kho…">
        <div className="stock-summary" aria-label="Tổng hợp kết quả lọc">
          <div><small>Dòng tồn</small><strong>{fmtNum(filtered.length)}</strong><span>{fmtNum(totals.low)} dòng dưới định mức</span></div>
          <div><small>Giá trị tồn theo bộ lọc</small><strong>{fmtMoney(totals.value)}</strong><span>{totals.unit?quantityNote:filtered.length?'Nhiều đơn vị tính; không cộng số lượng.':'Không có dòng phù hợp.'}</span></div>
        </div>
        {filtered.length===0?<p className="stock-state" role="status">{balances.length?'Không có dòng tồn khớp bộ lọc.':'Kho được chọn chưa có dòng tồn khác 0 đã ghi sổ.'}</p>:
          <div className="stock-ledger" role="region" aria-label="Danh sách tồn theo kho và mã hàng">
            <table role="table" aria-label="Tồn kho hiện tại"><thead><tr>{balanceColumns.slice(0,8).map(k=><th key={k}>{k}</th>)}</tr></thead>
              <tbody>{paged.map(b=><tr key={b.warehouseId+':'+b.productId} data-low={b.low?'true':'false'} onClick={()=>openDetail(b)}>
                <Field label="Kho">{b.warehouse}</Field>
                <Field label="Mã hàng"><button type="button" className="stock-row-open" onClick={e=>{e.stopPropagation();openDetail(b)}}>{b.productCode}<small>Xem chi tiết</small></button></Field>
                <Field label="Tên hàng">{b.productName}{b.low&&<span className="stock-low">Dưới định mức</span>}</Field>
                <Field label="ĐVT">{b.uom}</Field>
                <Field label="Tồn kho"><b>{fmtNum(b.qty)}</b></Field>
                <Field label="Định mức min">{fmtNum(b.minStock)}</Field>
                <Field label="Giá vốn">{fmtMoney(b.costPrice)}</Field>
                <Field label="Giá trị tồn"><b>{fmtMoney(b.value)}</b></Field>
              </tr>)}</tbody>
            </table>
          </div>}
        {filtered.length>0&&<Pager page={visiblePage} pageSize={pageSize} total={filtered.length} onPage={n=>{invalidate();setPage(n)}} onPageSize={n=>{if(nextPageSize.includes(n)){invalidate();setPageSize(n);setPage(1)}}}/>}
      </Status>
      <div className="stock-exports"><button type="button" className="btn ghost" disabled={!view||exportBusy||!filtered.length} onClick={()=>localExport('csv')}>Xuất CSV tồn kho</button>
        <button type="button" className="btn ghost" disabled={!view||exportBusy} onClick={()=>localExport('workbook')}>Workbook toàn bộ kho (.xlsx)</button>
        <small>Workbook tổng hợp toàn tổ chức, không chỉ bộ lọc hiện tại.</small></div>
    </>:<>
      <form className="stock-filter stock-card-filter" onSubmit={e=>{e.preventDefault();submitCard()}}>
        <div><PickerField label="Mã hàng chính xác" type="product" value={cardFilter.ProductCodeUser} onChange={v=>editCard('ProductCodeUser',v)}/></div>
        <div><PickerField label="Mã kho (tùy chọn)" type="mstInventory" value={cardFilter.InvCodes} onChange={v=>editCard('InvCodes',v)}/></div>
        <label>Từ ngày (UTC)<input type="date" value={cardFilter.ApprDTimeUTCFrom} onChange={e=>editCard('ApprDTimeUTCFrom',e.target.value)}/></label>
        <label>Đến ngày (UTC)<input type="date" max="9999-12-30" value={cardFilter.ApprDTimeUTCTo} onChange={e=>editCard('ApprDTimeUTCTo',e.target.value)}/></label>
        <button type="submit" className="btn" data-suite-action="read">Xem thẻ kho</button>
      </form>
      <Status part={cardPart} loading="Đang đọc lịch sử thẻ kho…" empty="Chọn mã hàng chính xác, sau đó bấm Xem thẻ kho.">
        {!cardVerified?<p className="stock-state" role="status">Không có dòng phát sinh để đối chiếu mã hàng trong phạm vi này. Không suy ra tồn bằng 0.</p>:<>
          <div className="stock-card-identity"><b>{card.items[0].productCode}</b><span>{card.items[0].mp_ProductName}</span><small>{applied.InvCodes?'Kho: '+applied.InvCodes:'Tất cả kho'} · Số liệu kỳ theo máy chủ</small></div>
          <div className="stock-summary" aria-label="Số dư theo kỳ"><div><small>Tồn đầu kỳ</small><strong>{fmtNum(card.openingBalance)}</strong></div><div><small>Tồn cuối kỳ</small><strong>{fmtNum(card.closingBalance)}</strong></div></div>
          <div className="stock-ledger" role="region" aria-label="Danh sách phát sinh thẻ kho"><table role="table"><thead><tr>{cardColumns.map(k=><th key={k}>{k}</th>)}</tr></thead><tbody>
            {card.items.map(r=>{const {qtyIn,qtyOut}=stockMovement(r);return <tr key={JSON.stringify([r.docNo,r.invCode,r.inventoryAction])} onClick={()=>openDetail(r)}>
              <Field label="Số chứng từ"><button type="button" className="stock-row-open" onClick={e=>{e.stopPropagation();openDetail(r)}}>{r.docNo}<small>Xem chi tiết</small></button></Field>
              <Field label="Ngày duyệt">{fmtDateTime(r.apprDTimeUTC||r.dateDoc)}</Field>
              <Field label="Nghiệp vụ">{r.inventoryActionDesc||r.inventoryAction}</Field>
              <Field label="Kho">{r.invCode} – {r.invName}</Field>
              <Field label="Nhập"><span className="stock-in">{qtyIn>0?'+'+fmtNum(qtyIn):'—'}</span></Field>
              <Field label="Xuất"><span className="stock-out">{qtyOut>0?'-'+fmtNum(qtyOut):'—'}</span></Field>
              <Field label="Tồn lũy kế"><b>{fmtNum(r.totalQtyInv)}</b></Field>
            </tr>})}</tbody></table></div>
          <Pager page={card.page} pageSize={card.pageSize} total={card.totalCount} onPage={n=>submitCard(cardFilter,n,cardSize)}
            onPageSize={n=>{if(nextPageSize.includes(n)){setCardSize(n);submitCard(cardFilter,1,n)}}}/>
        </>}
      </Status>
      <div className="stock-exports"><button type="button" className="btn ghost" disabled={!view||exportBusy} onClick={()=>localExport('csv')}>Xuất CSV thẻ kho</button><small>CSV, Excel và PDF chỉ gồm trang đang hiển thị.</small></div>
    </>}
    {activeDetail && <DetailDrawer title={tab==='balances'?'Chi tiết tồn kho – '+activeDetail.row.productCode:'Chi tiết phát sinh – '+activeDetail.row.docNo}
      subtitle={tab==='balances'?activeDetail.row.productName+' – '+activeDetail.row.warehouse:activeDetail.row.invCode+' – '+(activeDetail.row.inventoryActionDesc||activeDetail.row.inventoryAction)}
      badge={tab==='balances'?<span className={'badge '+(activeDetail.row.low?'danger':'success')}>{activeDetail.row.low?'Dưới định mức':'Đạt định mức'}</span>:null}
      size="narrow" onClose={()=>setDetail(null)} footer={<>
        {tab==='balances'?<><button type="button" className="btn ghost" data-suite-action="read" onClick={()=>showCard(activeDetail.row)}>Xem thẻ kho</button><button type="button" className="btn" onClick={()=>{if(owns(view))nav('/inv-in')}}>+ Lập phiếu nhập</button></>:<button type="button" className="btn ghost" disabled={exportBusy} onClick={()=>localExport('print')}><Icon name="printer" size={14}/> In</button>}
        <button type="button" className="btn gray" onClick={()=>setDetail(null)}>Đóng</button>
      </>}>
      <div className="dl">{Object.entries(activeDetail.row).filter(([,v])=>v===null||typeof v!=='object').map(([k,v])=>
        <div className="dl-item" key={k}><span className="k">{formatFieldLabel(k)}</span><span className="v">{v==null||v===''?'—':typeof v==='boolean'?(v?'Có':'Không'):String(v)}</span></div>)}</div>
    </DetailDrawer>}
  </section>
}
