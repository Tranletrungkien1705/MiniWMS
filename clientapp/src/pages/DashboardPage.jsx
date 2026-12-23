/**
 * DashboardPage.jsx: toàn cảnh kho. Mỗi kệ trong cảnh là một kho, số pallet theo tồn thật, biển treo ghi số tồn và số mã sắp hết.
 */
import React, { useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, downloadExportFile, fmtMoney, fmtNum, todayIso } from '../api'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'
import { VinaScene } from '../scene/VinaScene.jsx'
import { Part, useSources } from './useSources.jsx'
import '@fontsource-variable/saira/wght.css'
import './dashboard.css'

const SOURCES = {
  dash: () => api.dashboard(),
  balances: () => api.balances(null),
  docs: () => api.docs(),
  reservations: () => api.wmsPro.reservations({ status: 'RESERVED' }),
  putaways: () => api.wmsPro.putawayTasks({}),
  waves: () => api.wmsPro.pickWaves({}),
  cycles: () => api.wmsPro.cycleCounts({})
}
const DOC_PATH = { 0: '/inv-in', 1: '/inv-out', 2: '/inv-move' }
const upper = (v) => String(v || '').toUpperCase()

export default function DashboardPage() {
  const nav = useNavigate()
  const { data, part } = useSources(SOURCES)
  useVinaPageExport({
    title: 'Tồn kho tổng hợp',
    onExportExcel: () => downloadExportFile('/api/v1/export/inventory.xlsx', 'MiniWMS-TonKho-TongHop.xlsx'),
    onExportPdf: () => downloadExportFile('/api/v1/export/inventory.pdf', 'MiniWMS-TonKho-TongHop.pdf')
  }, [])

  const balances = data.balances?.items || []
  const docs = data.docs?.items || []
  const held = (data.reservations?.items || []).reduce((s, r) => s + Number(r.qtyReserved || 0), 0)
  const total = balances.reduce((s, b) => s + b.qty, 0)

  const racks = useMemo(() => {
    const m = new Map()
    balances.forEach(b => { const r = m.get(b.warehouseId) || { id: b.warehouseId, full: b.warehouse, name: b.warehouse.replace(/^Kho\s+(Phụ tùng\s+)?/i, ''), qty: 0, low: 0 }; r.qty += b.qty; if (b.low) r.low += 1; m.set(b.warehouseId, r) })
    return [...m.values()].sort((a, b) => b.qty - a.qty)
  }, [data.balances]) // eslint-disable-line react-hooks/exhaustive-deps
  const low = useMemo(() => balances.filter(b => b.low).sort((a, b) => a.qty / a.minStock - b.qty / b.minStock), [data.balances]) // eslint-disable-line react-hooks/exhaustive-deps

  const flow = useMemo(() => { // 14 ngày gần nhất có phiếu đã ghi sổ
    const m = new Map()
    docs.filter(d => d.status === 1 && d.type !== 2).forEach(d => { const k = String(d.date).slice(0, 10); const x = m.get(k) || { day: k, in: 0, out: 0 }; x[d.type === 0 ? 'in' : 'out'] += d.totalQty; m.set(k, x) })
    return [...m.values()].sort((a, b) => a.day.localeCompare(b.day)).slice(-14)
  }, [data.docs]) // eslint-disable-line react-hooks/exhaustive-deps
  const peak = Math.max(1, ...flow.flatMap(f => [f.in, f.out]))

  const drafts = docs.filter(d => d.status === 0)
  const putPending = (data.putaways?.items || []).filter(p => !['DONE', 'CONFIRMED'].includes(upper(p.status))).length
  const wavePending = (data.waves?.items || []).filter(w => !['SHIPPED', 'DELIVERED', 'DONE'].includes(upper(w.waveStatus || w.status))).length
  const cyclePending = (data.cycles?.items || []).filter(c => !['APPROVED', 'ADJUSTED', 'DONE'].includes(upper(c.cycleStatus))).length
  const todos = [
    { n: drafts.length, label: 'phiếu chờ duyệt', to: drafts[0] ? DOC_PATH[drafts[0].type] || '/inv-in' : '/inv-in' },
    { n: low.length, label: 'mã dưới định mức', to: '/stock' },
    { n: putPending, label: 'pallet chờ cất lên kệ', to: '/execution?tab=putaway' },
    { n: wavePending, label: 'đợt soạn hàng dở', to: '/execution?tab=wave' },
    { n: cyclePending, label: 'phiếu kiểm kê chưa chốt', to: '/execution?tab=cycle' }
  ].filter(t => t.n > 0)

  const n = (key, v) => (data[key] ? v : '…')
  const inDraft = drafts.filter(d => d.type === 0).length
  const outDraft = drafts.filter(d => d.type === 1).length
  const steps = [
    { id: 'b1', stepNo: 1, phase: 'input', title: 'Lập phiếu nhập', subtitle: 'Từ đơn mua hoặc điều chỉnh', role: 'Mua hàng', count: n('docs', docs.filter(d => d.type === 0).length), pendingCount: inDraft || undefined, countLabel: 'phiếu', status: inDraft ? 'warn' : 'ok', route: '/inv-in' },
    { id: 'b2', stepNo: 2, phase: 'input', title: 'Kiểm và cất lên kệ', subtitle: 'Theo ô kệ và số lô', role: 'Thủ kho', count: n('putaways', data.putaways?.items.length), pendingCount: putPending || undefined, countLabel: 'lệnh cất', status: putPending ? 'warn' : 'ok', route: '/execution?tab=putaway', failLabel: 'Trả nhà cung cấp', failRoute: '/catalog/inv-return-sup' },
    { id: 'b3', stepNo: 3, phase: 'process', title: 'Giữ hàng theo hạn dùng', subtitle: 'Lô hết hạn trước xuất trước', role: 'Thủ kho', count: n('balances', low.length || balances.length), countLabel: low.length ? 'mã sắp hết' : 'dòng tồn', status: low.length ? 'danger' : 'ok', route: '/execution?tab=fefo' },
    { id: 'b4', stepNo: 4, phase: 'process', title: 'Soạn hàng theo đợt', subtitle: 'Gom nhiều đơn một lượt đi', role: 'Kho vận', count: n('waves', data.waves?.items.length), pendingCount: wavePending || undefined, countLabel: 'đợt', status: wavePending ? 'warn' : 'ok', route: '/execution?tab=wave' },
    { id: 'b5', stepNo: 5, phase: 'approve', title: 'Đóng thùng và xuất', subtitle: 'Duyệt phiếu, giao vận đơn', role: 'Kho vận', count: n('docs', docs.filter(d => d.type === 1).length), pendingCount: outDraft || undefined, countLabel: 'phiếu', status: outDraft ? 'warn' : 'ok', route: '/inv-out', failLabel: 'Khách trả lại', failRoute: '/catalog/inv-cus-return' },
    { id: 'b6', stepNo: 6, phase: 'finance', title: 'Kiểm kê, chốt giá vốn', subtitle: 'Duyệt chênh lệch', role: 'Kế toán', count: n('cycles', data.cycles?.items.length), pendingCount: cyclePending || undefined, countLabel: 'phiếu', status: cyclePending ? 'warn' : 'ok', route: '/inv-audit' },
    { id: 'b7', stepNo: 7, phase: 'done', title: 'Báo cáo nhập xuất tồn', subtitle: 'Thẻ kho, tuổi tồn', role: 'Quản lý', count: n('dash', data.dash?.postedDocs), countLabel: 'phiếu đã ghi sổ', status: 'ok', route: '/reports' }
  ]

  return (
    <div className="wh" data-dash="toan-canh">
      <header className="wh-head">
        <div className="wh-hero">
          <Part of={part('balances')} height={150}>
            <h1>Tồn khả dụng</h1>
            <p className="wh-num">{fmtNum(Math.max(0, total - held))}</p>
            <p>{racks.length} kho, {new Set(balances.filter(b => b.qty > 0).map(b => b.productId)).size} mã còn hàng{held > 0 ? `, ${fmtNum(held)} đang giữ cho đơn` : ''}. {data.dash && <>Giá trị {fmtMoney(data.dash.inventoryValue)}.</>}</p>
          </Part>
        </div>
        <nav className="wh-todo" aria-label="Việc cần làm">
          <Part of={part('docs')} height={96}>
            {todos.length === 0 ? <p>Không còn việc chờ.</p> : todos.map(t => <button type="button" key={t.label} onClick={() => nav(t.to)}><b>{fmtNum(t.n)}</b><span>{t.label}</span></button>)}
          </Part>
        </nav>
      </header>

      <section className="wh-view">
        <VinaScene className="wh-scene" load={() => import('../scene/warehouse.js')} data={data.balances && racks} label="Tồn theo kho"
          items={racks.slice(0, 6).map(r => ({ label: r.full, note: `${fmtNum(r.qty)} tồn${r.low ? `, ${r.low} mã sắp hết` : ''}` }))} onPick={() => nav('/stock')} />
      </section>

      <div className="wh-acts">
        <button type="button" onClick={() => nav('/inv-in/new')}>Lập phiếu nhập</button>
        <button type="button" onClick={() => nav('/inv-out/new')}>Lập phiếu xuất</button>
        <button type="button" onClick={() => nav('/inv-move/new')}>Chuyển kho</button>
      </div>

      <section className="wh-flow">
        <h2>Hàng vào và ra</h2>
        <Part of={part('docs')} height={230}>
          {flow.length === 0 ? <p>Chưa có phiếu nào ghi sổ.</p> : (
            <>
              <ol style={{ gridTemplateColumns: `repeat(${flow.length}, minmax(0, 1fr))` }}>{flow.map(f => (
                <li key={f.day} className={f.day === todayIso() ? 'now' : ''} title={`${f.day.split('-').reverse().join('/')}: nhập ${fmtNum(f.in)}, xuất ${fmtNum(f.out)}`}>
                  <span className="up"><b>{f.in > 0 && fmtNum(f.in)}</b><i style={{ height: (f.in / peak) * 130 }} /></span>
                  <time dateTime={f.day}>{f.day.slice(8, 10)}/{f.day.slice(5, 7)}</time>
                  <span className="down"><i style={{ height: (f.out / peak) * 130 }} /><b>{f.out > 0 && fmtNum(f.out)}</b></span>
                </li>
              ))}</ol>
              <p className="wh-legend"><i className="in" />Nhập <i className="out" />Xuất, theo {flow.length} ngày có phiếu gần nhất</p>
            </>
          )}
        </Part>
      </section>

      <div className="wh-two">
        <section>
          <header><h2>Sắp hết hàng</h2><button type="button" onClick={() => nav('/replenishment')}>Kế hoạch bổ sung</button></header>
          <Part of={part('balances')} height={300}>
            {low.length === 0 ? <p>Mọi mã đều trên định mức.</p> : (
              <table><tbody>{low.slice(0, 7).map(b => (
                <tr key={`${b.warehouseId}-${b.productId}`} onClick={() => nav(`/stock?q=${encodeURIComponent(b.productCode)}`)}>
                  <td><strong>{b.productName}</strong><small>{b.productCode}, {b.warehouse}</small></td>
                  <td className="gauge"><i style={{ '--w': `${Math.min(100, (b.qty / b.minStock) * 100)}%` }} /></td>
                  <td className="num"><b>{fmtNum(b.qty)}</b><small>cần {fmtNum(b.minStock)} {b.uom}</small></td>
                </tr>
              ))}</tbody></table>
            )}
          </Part>
        </section>
        <section>
          <header><h2>Phiếu kho mới</h2><button type="button" onClick={() => nav('/inv-in')}>Tất cả phiếu</button></header>
          <Part of={part('docs')} height={300}>
            {docs.length === 0 ? <p>Chưa có phiếu nào.</p> : (
              <table><tbody>{[...docs].sort((a, b) => String(b.createdAt).localeCompare(String(a.createdAt))).slice(0, 7).map(d => (
                <tr key={d.id} onClick={() => nav(`${DOC_PATH[d.type] || '/inv-in'}/${d.id}`)}>
                  <td><strong>{d.typeText} {d.code}</strong><small>{d.partnerName || d.toWarehouse || d.fromWarehouse}</small></td>
                  <td><span className={`badge ${d.statusCss}`}>{d.statusText.replace(/\s*\(.*\)/, '')}</span></td>
                  <td className="num"><b>{fmtNum(d.totalQty)}</b><small>{new Date(d.date).toLocaleDateString('vi-VN')}</small></td>
                </tr>
              ))}</tbody></table>
            )}
          </Part>
        </section>
      </div>

      <VinaWorkflowMap title="Đường đi của hàng trong kho" subtitle="" steps={steps} activeStepId={low.length ? 'b3' : 'b5'} onSelectStep={(s) => s?.route && nav(s.route)} />
    </div>
  )
}
