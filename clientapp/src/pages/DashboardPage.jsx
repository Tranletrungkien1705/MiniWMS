/** Toàn cảnh vận hành kho. Existing read sources and navigation only. */
import React, { useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import { downloadExportFile, fmtMoney, fmtNum, todayIso } from '../api'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'
import { VinaScene } from '../scene/VinaScene.jsx'
import { WmsPending } from '../components/wmsMotion.jsx'
import { useSuiteMotionPolicy } from '../components/suiteMotion.jsx'
import { commonBalanceUnit, dashboardPendingCount, useDashboardReads } from './dashboardReads.mjs'
import '@fontsource-variable/saira/wght.css'
import './dashboard.css'

const DOC_PATH = { 0: '/inv-in', 1: '/inv-out', 2: '/inv-move' }
const EMPTY = Object.freeze([])
const labels = {dash:'tổng quan kho',balances:'tồn theo kho',docs:'phiếu kho',reservations:'giữ chỗ',putaways:'lệnh cất',waves:'đợt soạn',cycles:'kiểm kê'}

function ReadPart({part,source,children}) {
  if (part.phase === 'held') return <p className="wh-empty" role="status">Phiên đã thay đổi. Xác minh lại phiên trước khi xem dữ liệu.</p>
  if (part.phase === 'error') return <div className="wh-error" role="alert">Chưa đọc được {labels[source]}.{part.invalid && ' Phản hồi không đúng dạng dữ liệu.'}<button type="button" onClick={part.retry} data-suite-action="dashboard-retry">Đọc lại {labels[source]}</button></div>
  if (part.phase !== 'ready') return <div className="wh-wait"><WmsPending compact label={'Đang đọc '+labels[source]+'…'} /></div>
  return children
}
function RackMark() {
  return <span className="wh-rack-mark" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round"><path d="M3 21V3h18v18M3 9h18M3 15h18M9 3v18m6-18v18M5 21h14"/></svg></span>
}

export default function DashboardPage() {
  const nav = useNavigate()
  const {parts,part} = useDashboardReads()
  const motion = useSuiteMotionPolicy()
  useVinaPageExport({
    title: 'Tồn kho tổng hợp',
    onExportExcel: () => downloadExportFile('/api/v1/export/inventory.xlsx', 'MiniWMS-TonKho-TongHop.xlsx'),
    onExportPdf: () => downloadExportFile('/api/v1/export/inventory.pdf', 'MiniWMS-TonKho-TongHop.pdf')
  }, [])

  const dash = parts.dash?.data
  const balances = parts.balances?.data || EMPTY, docs = parts.docs?.data || EMPTY
  const reservations = parts.reservations?.data || EMPTY
  const unit = commonBalanceUnit(balances)
  const racks = useMemo(() => {
    const m = new Map()
    balances.forEach(b => {
      const r = m.get(b.warehouseId) || {id:b.warehouseId,full:b.warehouse,name:b.warehouse.replace(/^Kho\s+(Phụ tùng\s+)?/i,''),qty:0,rows:0,low:0}
      if (unit) r.qty += b.qty
      r.rows += 1
      if (b.low) r.low += 1
      m.set(b.warehouseId,r)
    })
    return [...m.values()].sort((a,b)=>unit ? b.qty-a.qty : a.full.localeCompare(b.full,'vi'))
  }, [balances,unit])
  const low = useMemo(()=>balances.filter(b=>b.low).sort((a,b)=>a.qty/a.minStock-b.qty/b.minStock),[balances])
  const flow = useMemo(()=>{
    const m = new Map()
    docs.filter(d=>d.status===1&&d.type!==2).forEach(d=>{
      const k=String(d.date).slice(0,10),x=m.get(k)||{day:k,in:0,out:0}
      x[d.type===0?'in':'out']+=d.totalQty;m.set(k,x)
    })
    return [...m.values()].sort((a,b)=>a.day.localeCompare(b.day)).slice(-14)
  },[docs])
  const peak = Math.max(1,...flow.flatMap(f=>[f.in,f.out]))
  const drafts = docs.filter(d=>d.status===0)
  const putPending = dashboardPendingCount('putaways',parts.putaways?.data || EMPTY)
  const wavePending = dashboardPendingCount('waves',parts.waves?.data || EMPTY)
  const cyclePending = dashboardPendingCount('cycles',parts.cycles?.data || EMPTY)
  const todos = [
    {source:'docs',n:drafts.length,label:'phiếu chờ duyệt',to:drafts[0]?DOC_PATH[drafts[0].type]||'/inv-in':'/inv-in'},
    {source:'balances',n:low.length,label:'dòng dưới định mức',to:'/stock'},
    {source:'reservations',n:reservations.length,label:'dòng giữ chỗ RESERVED'},
    {source:'putaways',n:putPending,label:'lệnh chờ cất lên kệ',to:'/execution?tab=putaway'},
    {source:'waves',n:wavePending,label:'đợt chưa xuất',to:'/execution?tab=wave'},
    {source:'cycles',n:cyclePending,label:'phiếu kiểm kê chưa chốt',to:'/execution?tab=cycle'}
  ]
  const complete = part('dash').phase==='ready' && todos.every(t=>part(t.source).phase==='ready')
  const held = Object.values(parts).some(x=>x.phase==='held')
  const n = (key,value)=>part(key).phase==='ready'?value:undefined
  const sourceNote = (key,description)=>part(key).phase==='ready'?description:'Chưa có dữ liệu xác minh · '+description
  const inDraft = drafts.filter(d=>d.type===0).length,outDraft=drafts.filter(d=>d.type===1).length
  const steps = [
    {id:'b1',stepNo:1,phase:'input',title:'Lập phiếu nhập',subtitle:sourceNote('docs','Từ đơn mua hoặc điều chỉnh'),role:'Mua hàng',count:n('docs',docs.filter(d=>d.type===0).length),pendingCount:n('docs',inDraft||undefined),countLabel:'phiếu',status:part('docs').phase==='ready'?(inDraft?'warn':'ok'):undefined,route:'/inv-in'},
    {id:'b2',stepNo:2,phase:'input',title:'Kiểm và cất lên kệ',subtitle:sourceNote('putaways','Theo ô kệ và số lô'),role:'Thủ kho',count:n('putaways',parts.putaways?.data?.length),pendingCount:n('putaways',putPending||undefined),countLabel:'lệnh cất',status:part('putaways').phase==='ready'?(putPending?'warn':'ok'):undefined,route:'/execution?tab=putaway',failLabel:'Trả nhà cung cấp',failRoute:'/catalog/inv-return-sup'},
    {id:'b3',stepNo:3,phase:'process',title:'Giữ hàng theo hạn dùng',subtitle:sourceNote('balances','Lô hết hạn trước xuất trước'),role:'Thủ kho',count:n('balances',low.length||balances.length),countLabel:low.length?'dòng dưới định mức':'dòng tồn',status:part('balances').phase==='ready'?(low.length?'danger':'ok'):undefined,route:'/execution?tab=fefo'},
    {id:'b4',stepNo:4,phase:'process',title:'Soạn hàng theo đợt',subtitle:sourceNote('waves','Gom nhiều đơn một lượt đi'),role:'Kho vận',count:n('waves',parts.waves?.data?.length),pendingCount:n('waves',wavePending||undefined),countLabel:'đợt',status:part('waves').phase==='ready'?(wavePending?'warn':'ok'):undefined,route:'/execution?tab=wave'},
    {id:'b5',stepNo:5,phase:'approve',title:'Đóng thùng và xuất',subtitle:sourceNote('docs','Duyệt phiếu, giao vận đơn'),role:'Kho vận',count:n('docs',docs.filter(d=>d.type===1).length),pendingCount:n('docs',outDraft||undefined),countLabel:'phiếu',status:part('docs').phase==='ready'?(outDraft?'warn':'ok'):undefined,route:'/inv-out',failLabel:'Khách trả lại',failRoute:'/catalog/inv-cus-return'},
    {id:'b6',stepNo:6,phase:'finance',title:'Kiểm kê, chốt giá vốn',subtitle:sourceNote('cycles','Duyệt chênh lệch'),role:'Kế toán',count:n('cycles',parts.cycles?.data?.length),pendingCount:n('cycles',cyclePending||undefined),countLabel:'phiếu',status:part('cycles').phase==='ready'?(cyclePending?'warn':'ok'):undefined,route:'/inv-audit'},
    {id:'b7',stepNo:7,phase:'done',title:'Báo cáo nhập xuất tồn',subtitle:sourceNote('dash','Thẻ kho, tuổi tồn'),role:'Quản lý',count:n('dash',dash?.postedDocs),countLabel:'phiếu đã ghi sổ',status:part('dash').phase==='ready'?'ok':undefined,route:'/reports'}
  ]

  return <div className="wh" data-dash="toan-canh">
    <header className="wh-head">
      <section className="wh-hero" aria-label="Tổng quan kho">
        <span className="wh-eyebrow">MINIWMS · VẬN HÀNH KHO</span>
        <h1>Toàn cảnh kho</h1>
        <ReadPart part={part('dash')} source="dash">
          <p className="wh-metric-caption">Giá trị tồn theo sổ kho</p>
          <p className="wh-num">{dash && fmtMoney(dash.inventoryValue)}</p>
          <div className="wh-kpis">
            <span><strong>{dash?.warehouses}</strong>Kho</span><span><strong>{dash?.products}</strong>Mã hàng</span><span><strong>{dash?.postedDocs}</strong>Phiếu đã ghi sổ</span><span><strong>{dash?.draftDocs}</strong>Phiếu nháp</span>
          </div>
        </ReadPart>
        <p className="wh-hero-note">Tồn khả dụng cần xem theo từng mã và kho. Không cộng số lượng khác đơn vị tính thành một tổng tồn khả dụng.</p>
      </section>
      <section className="wh-todo" aria-label="Việc cần làm">
        <header><div><span className="wh-eyebrow">HÀNG ĐỢI VẬN HÀNH</span><h2>Việc cần làm</h2></div></header>
        <div className="wh-todo-grid">{todos.map(t=>{
          const state=part(t.source)
          if(state.phase==='ready'&&t.n>0&&t.to) return <button key={t.source} className="wh-task ready-action" type="button" data-source={t.source} data-phase="ready" data-suite-action="dashboard-task" onClick={()=>nav(t.to)}><b>{fmtNum(t.n)}</b><span>{t.label}</span></button>
          return <div key={t.source} className="wh-task" data-source={t.source} data-phase={state.phase}>
            <b>{state.phase==='ready'?fmtNum(t.n):'—'}</b><span>{t.label}</span>
            {state.phase==='loading'&&<small>Đang đọc</small>}
            {state.phase==='held'&&<small>Phiên đã đổi</small>}
            {state.phase==='error'&&<button type="button" className="wh-retry" data-suite-action="dashboard-retry" onClick={state.retry}>Đọc lại</button>}
          </div>
        })}</div>
        <p className="wh-status-line" role="status">{held?'Phiên đã đổi. Chưa xác minh dữ liệu.':!complete?'Chưa đọc đủ các nguồn. Không kết luận hết việc chờ.':todos.every(t=>t.n===0)?'Không còn việc chờ trong các nguồn đã đọc.':'Có việc cần xử lý trong các nguồn đã đọc.'}</p>
      </section>
    </header>

    <nav className="wh-acts" aria-label="Chứng từ kho">
      <button type="button" data-suite-action="dashboard-nav" onClick={()=>nav('/inv-in/new')}>Lập phiếu nhập</button>
      <button type="button" data-suite-action="dashboard-nav" onClick={()=>nav('/inv-out/new')}>Lập phiếu xuất</button>
      <button type="button" data-suite-action="dashboard-nav" onClick={()=>nav('/inv-move/new')}>Chuyển kho</button>
    </nav>

    <section className="wh-view" aria-label="Tồn theo kho">
      <header className="wh-section-head"><div><h2>Tồn theo kho</h2><p>Danh sách từ các dòng tồn đã đọc; số dòng không phải số kho vật lý hay pallet.</p></div></header>
      <ReadPart part={part('balances')} source="balances">
        {racks.length===0?<p className="wh-empty">Chưa có dòng tồn kho.</p>:<>
          <ul className="wh-racks">{racks.map(r=><li key={r.id}><button type="button" data-suite-action="dashboard-rack" aria-label={'Xem tồn kho '+r.full} onClick={()=>nav('/stock')}><RackMark/><span><strong>{r.full}</strong><small>{fmtNum(r.rows)} dòng tồn · {fmtNum(r.low)} dòng dưới định mức</small>{unit&&<small>{fmtNum(r.qty)} {unit} · tổng dòng cùng đơn vị</small>}</span></button></li>)}</ul>
          {!unit&&<p className="wh-status-line">Các dòng có nhiều đơn vị tính; không vẽ tổng số lượng theo kho.</p>}
          {unit&&racks.length>0&&(motion&2)?<div className="wh-scene-shell">
            <p className="wh-status-line">Mô hình minh họa tương đối tối đa 6 kho, cùng đơn vị {unit}; không phải số pallet hay vị trí thật.</p>
            <VinaScene className="wh-scene" load={()=>import('../scene/warehouse.js')} data={racks} label="Minh họa tồn theo kho"
              items={racks.slice(0,6).map(r=>({label:r.full,note:fmtNum(r.qty)+' '+unit+(r.low?', '+r.low+' dòng dưới định mức':'')}))} onPick={()=>nav('/stock')}/>
          </div>:null}
        </>}
      </ReadPart>
    </section>

    <section className="wh-flow" aria-label="Hàng vào và ra">
      <header className="wh-section-head"><div><h2>Hàng vào và ra</h2><p>Tổng số lượng trên các dòng phiếu đã ghi sổ, không quy đổi đơn vị tính; không phải tồn khả dụng.</p></div></header>
      <ReadPart part={part('docs')} source="docs">
        {flow.length===0?<p className="wh-empty">Chưa có phiếu nào ghi sổ.</p>:<>
          <div className="wh-flow-scroll" role="region" tabIndex={0} aria-label="Biểu đồ phiếu kho, cuộn ngang để xem toàn bộ ngày">
            <ol style={{gridTemplateColumns:'repeat('+flow.length+', minmax(64px,1fr))'}}>{flow.map(f=><li key={f.day} className={f.day===todayIso()?'now':''} aria-label={f.day+': nhập '+fmtNum(f.in)+', xuất '+fmtNum(f.out)} title={f.day.split('-').reverse().join('/')+': nhập '+fmtNum(f.in)+', xuất '+fmtNum(f.out)}>
              <span className="up"><b>{f.in>0&&fmtNum(f.in)}</b><i style={{height:Math.max(0,f.in/peak)*130}}/></span>
              <time dateTime={f.day}>{f.day.slice(8,10)}/{f.day.slice(5,7)}</time>
              <span className="down"><i style={{height:Math.max(0,f.out/peak)*130}}/><b>{f.out>0&&fmtNum(f.out)}</b></span>
            </li>)}</ol>
          </div><p className="wh-legend"><i/>Nhập <i className="out"/>Xuất · {flow.length} ngày có phiếu gần nhất</p>
        </>}
      </ReadPart>
    </section>

    <div className="wh-two">
      <section aria-label="Dưới định mức">
        <header className="wh-section-head"><h2>Dưới định mức</h2><button type="button" data-suite-action="dashboard-nav" onClick={()=>nav('/replenishment')}>Kế hoạch bổ sung</button></header>
        <ReadPart part={part('balances')} source="balances">
          {low.length===0?<p className="wh-empty">{balances.length?'Không có dòng dưới định mức trong dữ liệu đã đọc.':'Chưa có dòng tồn để kiểm tra định mức.'}</p>:<div className="wh-table-scroll"><table><tbody>{low.slice(0,7).map(b=><tr key={b.warehouseId+'-'+b.productId} onClick={()=>nav('/stock?q='+encodeURIComponent(b.productCode))}>
            <td><button className="wh-row-action" data-suite-action="dashboard-stock" type="button" onClick={e=>{e.stopPropagation();nav('/stock?q='+encodeURIComponent(b.productCode))}}>{b.productName}<small>{b.productCode} · {b.warehouse}</small></button></td>
            <td className="gauge"><i aria-hidden="true" style={{'--w':Math.max(0,Math.min(100,b.qty/b.minStock*100))+'%'}}/></td>
            <td className="num"><b>{fmtNum(b.qty)}</b><small>cần {fmtNum(b.minStock)} {b.uom}</small></td>
          </tr>)}</tbody></table></div>}
        </ReadPart>
      </section>
      <section aria-label="Phiếu kho mới">
        <header className="wh-section-head"><h2>Phiếu kho mới</h2><button type="button" data-suite-action="dashboard-nav" onClick={()=>nav('/inv-in')}>Tất cả phiếu</button></header>
        <ReadPart part={part('docs')} source="docs">
          {docs.length===0?<p className="wh-empty">Chưa có phiếu nào.</p>:<div className="wh-table-scroll"><table><tbody>{[...docs].sort((a,b)=>String(b.createdAt).localeCompare(String(a.createdAt))).slice(0,7).map(d=><tr key={d.id} onClick={()=>nav((DOC_PATH[d.type]||'/inv-in')+'/'+d.id)}>
            <td><button className="wh-row-action" data-suite-action="dashboard-doc" type="button" onClick={e=>{e.stopPropagation();nav((DOC_PATH[d.type]||'/inv-in')+'/'+d.id)}}>{d.typeText} {d.code}<small>{d.partnerName||d.toWarehouse||d.fromWarehouse}</small></button></td>
            <td><span className={'badge '+d.statusCss}>{d.statusText.replace(/\s*\(.*\)/,'')}</span></td>
            <td className="num"><b>{fmtNum(d.totalQty)}</b><small>Tổng SL dòng phiếu · {new Date(d.date).toLocaleDateString('vi-VN')}</small></td>
          </tr>)}</tbody></table></div>}
        </ReadPart>
      </section>
    </div>
    <div className="wh-workflow"><VinaWorkflowMap title="Đường đi của hàng trong kho" subtitle="Sơ đồ nghiệp vụ; số liệu chỉ hiện từ nguồn đã đọc, không xác nhận hoàn thành bước." steps={steps} activeStepId={low.length?'b3':'b1'} onSelectStep={s=>s?.route&&nav(s.route)}/></div>
  </div>
}
