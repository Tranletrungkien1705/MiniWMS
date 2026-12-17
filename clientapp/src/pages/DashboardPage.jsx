/**
 * DashboardPage.jsx — Bảng điều hành tổng quan SkyCIC WMS Pro.
 * Hiển thị KPI điều hành, Biểu đồ cột tồn kho theo kho, Biểu đồ tròn trạng thái chứng từ,
 * Cảnh báo tồn dưới định mức và tác vụ nhanh.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, downloadExportFile, fmtMoney, fmtNum } from '../api'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { DetailDrawer, Flash, formatFieldLabel } from '../components/UiKit'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang Tổng quan Điều hành Kho vận (Dashboard).
 * @returns {JSX.Element}
 */
export default function DashboardPage() {
  const nav = useNavigate()
  const [dash, setDash] = useState(null)
  const [balances, setBalances] = useState([])
  const [docs, setDocs] = useState([])
  const [putaways, setPutaways] = useState([])
  const [waves, setWaves] = useState([])
  const [cycles, setCycles] = useState([])
  const [inDocs, setInDocs] = useState([])
  const [outDocs, setOutDocs] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [selectedLowStock, setSelectedLowStock] = useState(null)

  useVinaPageExport({
    title: 'Tổng quan Điều hành & Tồn kho Tổng hợp',
    onExportExcel: () => downloadExportFile('/api/v1/export/inventory.xlsx', 'MiniWMS-TonKho-TongHop.xlsx'),
    onExportPdf: () => downloadExportFile('/api/v1/export/inventory.pdf', 'MiniWMS-TonKho-TongHop.pdf'),
  }, [])

  const load = async () => {
    setLoading(true); setErr('')
    try {
      const [dRes, bRes, dcRes, pwRes, wvRes, cyRes, inRes, outRes] = await Promise.allSettled([
        api.dashboard(),
        api.balances(null),
        api.docs(),
        api.wmsPro.putawayTasks({}),
        api.wmsPro.pickWaves({}),
        api.wmsPro.cycleCounts({}),
        api.invInSearch({ Page: 1, PageSize: 50 }),
        api.invOutSearch({ Page: 1, PageSize: 50 }),
      ])
      if (dRes.status === 'fulfilled') setDash(dRes.value)
      if (bRes.status === 'fulfilled') setBalances(bRes.value.items || [])
      if (dcRes.status === 'fulfilled') setDocs(dcRes.value.items || [])
      if (pwRes.status === 'fulfilled') setPutaways(pwRes.value.items || [])
      if (wvRes.status === 'fulfilled') setWaves(wvRes.value.items || [])
      if (cyRes.status === 'fulfilled') setCycles(cyRes.value.items || [])
      if (inRes.status === 'fulfilled') setInDocs(inRes.value.items || [])
      if (outRes.status === 'fulfilled') setOutDocs(outRes.value.items || [])
      if (dRes.status === 'rejected') setErr(dRes.reason?.message || 'Lỗi tải dữ liệu điều hành kho')
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load() }, [])

  const lowStockRows = useMemo(
    () => balances.filter(b => b.low || (b.minStock > 0 && b.qty <= b.minStock)),
    [balances]
  )

  const whChartData = useMemo(() => {
    const map = new Map()
    for (const b of balances) {
      const key = b.warehouse || 'Kho khác'
      const shortLabel = key.replace(/^Kho\s+Phụ\s+tùng\s+/i, '').replace(/^Kho\s+/i, '')
      map.set(shortLabel, (map.get(shortLabel) || 0) + (Number(b.qty) || 0))
    }
    return Array.from(map.entries()).map(([label, value]) => ({ label, value }))
  }, [balances])

  const docSlices = useMemo(() => {
    const posted = docs.filter(d => d.status === 1 || d.skycicStatus === 'APPROVE').length
    const draft = docs.filter(d => d.status === 0 || d.skycicStatus === 'PENDING').length
    const cancelled = docs.filter(d => d.status === 2 || d.skycicStatus === 'CANCEL').length
    return [
      { label: 'Đã ghi sổ', value: posted || dash?.postedDocs || 0, color: '#047857' },
      { label: 'Chờ duyệt / Nháp', value: draft || dash?.draftDocs || 0, color: '#d97706' },
      { label: 'Đã hủy', value: cancelled, color: '#94a3b8' },
    ]
  }, [docs, dash])

  const cards = [
    { label: 'Kho hàng hoạt động', val: dash?.warehouses, icon: 'warehouse', to: '/catalog/warehouses', hint: 'Mạng lưới kho toàn quốc' },
    { label: 'Danh mục Hàng hóa / SKU', val: dash?.products, icon: 'layers', to: '/catalog/mst-products', hint: 'Phụ tùng & Vật tư chuẩn' },
    { label: 'Tổng số lượng tồn kho', val: dash?.totalOnHand, icon: 'truck', to: '/stock', hint: 'Theo dõi tồn & Thẻ kho' },
    { label: 'Tổng giá trị tồn kho', val: dash ? fmtMoney(dash.inventoryValue) : null, raw: true, icon: 'finance', to: '/stock', hint: 'Định giá vốn bình quân', delta: '+100% đồng bộ', up: true },
    { label: 'Phiếu kho đã ghi sổ', val: dash?.postedDocs, icon: 'order', to: '/inv-in', hint: `Đang chờ duyệt: ${dash?.draftDocs ?? 0}` },
    { label: 'Cảnh báo dưới định mức', val: dash?.lowStock, icon: 'shield', to: '/stock', hint: 'Mặt hàng cần bổ sung', delta: dash?.lowStock > 0 ? 'Cần nhập' : 'An toàn', up: !(dash?.lowStock > 0) },
    { label: 'Phân hệ Vận hành', val: CATALOG_REGISTRY.length + 7, icon: 'settings', to: '/catalog/mst-inventories', hint: 'Kho · Đối tác · Phân quyền' },
    { label: 'Báo cáo Quản trị', val: REPORTS_CATALOG.length, icon: 'chart', to: '/reports', hint: 'Tồn · Nhập/Xuất · Thẻ kho' },
  ]

  const workflowSteps = useMemo(() => {
    const inPending = inDocs.filter(x => x.status === 0 || x.skycicStatus === 'PENDING').length
    const pwPending = putaways.filter(p => String(p.status || '').toUpperCase() !== 'DONE' && String(p.status || '').toUpperCase() !== 'CONFIRMED').length
    const wavePending = waves.filter(w => !['SHIPPED', 'DELIVERED', 'DONE'].includes(String(w.waveStatus || w.status || '').toUpperCase())).length
    const outPending = outDocs.filter(x => x.status === 0 || x.skycicStatus === 'PENDING').length
    const cyclePending = cycles.filter(c => !['APPROVED', 'ADJUSTED', 'DONE'].includes(String(c.cycleStatus || '').toUpperCase())).length

    return [
      {
        id: 'wms-b1',
        stepNo: 1,
        phase: 'input',
        title: 'Kế hoạch PO / ASN Đầu vào',
        subtitle: 'Tiếp nhận đơn mua, lập phiếu nhập dự kiến & kiểm tra hồ sơ lô đầu vào.',
        role: 'Mua hàng',
        count: inDocs.length || Number(dash?.draftDocs ?? 0),
        countLabel: inPending > 0 ? `(${inPending} chờ)` : 'phiếu nhập',
        status: inPending > 0 ? 'warn' : 'ok',
        route: '/inv-in',
      },
      {
        id: 'wms-b2',
        stepNo: 2,
        phase: 'input',
        title: 'KCS Kiểm định & Nhập kho Bin/Lô',
        subtitle: 'Kiểm định lô nhập kho & thực thi tác vụ cất hàng vào kệ Bin (Putaway).',
        role: 'Thủ kho',
        count: putaways.length,
        countLabel: pwPending > 0 ? `(${pwPending} chờ Bin)` : 'lệnh Bin',
        status: pwPending > 0 ? 'warn' : 'ok',
        route: '/execution?tab=putaway',
        passLabel: 'Quản lý Tồn kho FEFO',
        passRoute: '/execution?tab=fefo',
        failLabel: 'Xuất trả NCC (RT-NCC)',
        failRoute: '/catalog/inv-return-sup',
      },
      {
        id: 'wms-b3',
        stepNo: 3,
        phase: 'process',
        title: 'Quản lý Tồn kho FEFO & Chuyển kho',
        subtitle: 'Theo dõi tồn theo hạn dùng FEFO, giữ chỗ SO/RO & lệnh điều chuyển liên kho.',
        role: 'Thủ kho',
        count: lowStockRows.length || balances.length,
        countLabel: lowStockRows.length > 0 ? 'cảnh báo min' : 'dòng tồn',
        status: lowStockRows.length > 0 ? 'danger' : 'ok',
        route: '/execution?tab=fefo',
      },
      {
        id: 'wms-b4',
        stepNo: 4,
        phase: 'process',
        title: 'Phân bổ & Lấy hàng Wave/Picking',
        subtitle: 'Phát hành Wave soạn hàng, phân bổ tồn khả dụng & lấy hàng theo kệ.',
        role: 'Kho vận',
        count: waves.length,
        countLabel: wavePending > 0 ? `(${wavePending} đang xử lý)` : 'wave picking',
        status: wavePending > 0 ? 'warn' : 'ok',
        route: '/execution?tab=wave',
        passLabel: 'Đóng gói & Xuất kho',
        passRoute: '/inv-out',
        failLabel: 'Điều chuyển bổ sung tồn',
        failRoute: '/move-ord',
      },
      {
        id: 'wms-b5',
        stepNo: 5,
        phase: 'approve',
        title: 'Đóng gói Carton & Xuất kho',
        subtitle: 'Đóng thùng Carton/SSCC, ký duyệt phiếu xuất kho SO/RO & bàn giao vận đơn.',
        role: 'Kho vận',
        count: outDocs.length || Number(dash?.postedDocs ?? 0),
        countLabel: outPending > 0 ? `(${outPending} chờ duyệt)` : 'phiếu xuất',
        status: outPending > 0 ? 'warn' : 'ok',
        route: '/inv-out',
        passLabel: 'Kiểm kê & Giá vốn',
        passRoute: '/inv-audit',
        failLabel: 'Khách hàng trả lại hàng',
        failRoute: '/catalog/inv-cus-return',
      },
      {
        id: 'wms-b6',
        stepNo: 6,
        phase: 'finance',
        title: 'Kiểm kê, Định giá vốn & Chứng từ',
        subtitle: 'Kiểm kê kho định kỳ, duyệt chênh lệch kiểm kê & tính giá vốn bình quân.',
        role: 'Kế toán',
        count: cycles.length,
        countLabel: cyclePending > 0 ? `(${cyclePending} chờ duyệt)` : 'phiếu kiểm kê',
        status: cyclePending > 0 ? 'warn' : 'ok',
        route: '/inv-audit',
        passLabel: '27 Báo cáo Nhập–Xuất–Tồn',
        passRoute: '/reports',
        failLabel: 'Đối soát Bảng Tồn kho',
        failRoute: '/stock',
      },
      {
        id: 'wms-b7',
        stepNo: 7,
        phase: 'done',
        title: '27 Báo cáo Nhập–Xuất–Tồn & Phân nhóm tồn kho',
        subtitle: 'Trung tâm 27 báo cáo Nhập–Xuất–Tồn, tuổi tồn theo hạn sử dụng & phân nhóm tồn kho.',
        role: 'Quản lý',
        count: REPORTS_CATALOG.length,
        countLabel: 'báo cáo BI',
        status: 'ok',
        route: '/reports',
      },
    ]
  }, [inDocs, outDocs, putaways, waves, cycles, balances, lowStockRows, dash])

  return (
    <div>
      <VinaWorkflowMap
        title="Bản đồ Luồng Kho vận — 7 Bước Chuẩn"
        subtitle="Lọc theo vai trò (Mua hàng, Thủ kho, Kho vận, Kế toán, Quản lý) hoặc bấm trực tiếp vào bất kỳ bước nào để xử lý ngay."
        steps={workflowSteps}
        activeStepId="wms-b3"
        onSelectStep={(step) => step?.route && nav(step.route)}
      />

      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Trung tâm Điều hành Kho vận</h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Điều phối Nhập – Xuất – Chuyển kho – Kiểm kê đa điểm toàn quốc với đối soát tồn kho tức thời.
            </div>
          </div>
          <div className="row">
            <button className="btn sm" onClick={() => nav('/inv-in')}>+ Tạo Phiếu Nhập kho</button>
            <button className="btn ghost sm" onClick={() => nav('/inv-out')}>+ Tạo Phiếu Xuất kho</button>
            <button className="btn ghost sm" onClick={() => nav('/move-ord')}>Điều chuyển kho</button>
            <button className="btn gray sm" onClick={load}>{loading ? 'Đang tải...' : 'Làm mới'}</button>
          </div>
        </div>
        <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />
      </div>

      <div className="kpi-grid">
        {cards.map((c, i) => (
          <div className="kpi" key={i} onClick={() => nav(c.to)}>
            <div className="kpi-top">
              <span className="kpi-label">{c.label}</span>
              <span className="kpi-icon"><Icon name={c.icon} size={16} /></span>
            </div>
            <div className="kpi-val">{dash ? (c.raw ? c.val : fmtNum(c.val)) : '…'}</div>
            <div className="kpi-sub">
              <span>{c.hint}</span>
              {c.delta && <span className={c.up ? 'delta-up' : 'delta-down'}>{c.delta}</span>}
            </div>
          </div>
        ))}
      </div>

      <div className="charts-grid">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">Phân bổ Tồn kho theo Chi nhánh Kho</h2>
              <div className="muted">Tổng số lượng hàng hóa thực tế đang lưu trữ tại từng kho</div>
            </div>
            <button className="btn ghost xs" onClick={() => nav('/stock')}>Chi tiết →</button>
          </div>
          {whChartData.length > 0 ? (
            <EnterpriseBarChart data={whChartData} valueFmt={v => `${fmtNum(v)} đv`} />
          ) : (
            <div className="muted center" style={{ padding: 36 }}>Đang tổng hợp số liệu tồn kho theo chi nhánh...</div>
          )}
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">Trạng thái Chứng từ Kho</h2>
              <div className="muted">Tỷ trọng phiếu Nhập / Xuất / Điều chuyển</div>
            </div>
            <button className="btn ghost xs" onClick={() => nav('/inv-in')}>Xem phiếu →</button>
          </div>
          <EnterpriseDonutChart slices={docSlices} centerLabel="Chứng từ" />
        </div>
      </div>

      <div className="card" style={{ marginTop: 18 }}>
        <div className="card-header">
          <div>
            <h3 className="card-title">Cảnh báo Tồn kho Dưới Định mức An toàn ({lowStockRows.length} mục)</h3>
            <div className="muted">Các mặt hàng chạm ngưỡng tối thiểu cần lập phiếu nhập bổ sung</div>
          </div>
          <div className="row">
            <button className="btn sm" onClick={() => nav('/inv-in')}>+ Lập Phiếu Nhập bổ sung</button>
            <button className="btn ghost sm" onClick={() => nav('/stock')}>Mở bảng Tồn kho →</button>
          </div>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Kho</th>
                <th>Mã hàng</th>
                <th>Tên hàng hóa</th>
                <th>ĐVT</th>
                <th className="right">Tồn hiện tại</th>
                <th className="right">Định mức min</th>
                <th className="right">Giá trị tồn</th>
              </tr>
            </thead>
            <tbody>
              {lowStockRows.length === 0 && (
                <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Tất cả mặt hàng đều đạt định mức an toàn.</td></tr>
              )}
              {lowStockRows.slice(0, 10).map((b, i) => (
                <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => setSelectedLowStock(b)} onDoubleClick={() => setSelectedLowStock(b)} style={{ background: '#fff5f5' }}>
                  <td>{b.warehouse}</td>
                  <td className="mono"><b>{b.productCode}</b></td>
                  <td>{b.productName} <span className="badge danger">Dưới định mức</span></td>
                  <td>{b.uom}</td>
                  <td className="right tnum"><b>{fmtNum(b.qty)}</b></td>
                  <td className="right tnum muted">{fmtNum(b.minStock)}</td>
                  <td className="right tnum">{fmtMoney(b.value)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {selectedLowStock && (
        <DetailDrawer
          title={`Cảnh báo Tồn kho — ${selectedLowStock.productCode}`}
          subtitle={`${selectedLowStock.productName} · ${selectedLowStock.warehouse}`}
          badge={<span className="badge danger">Dưới định mức</span>}
          size="narrow"
          onClose={() => setSelectedLowStock(null)}
          footer={
            <>
              <button type="button" className="btn ghost" onClick={() => { setSelectedLowStock(null); nav('/stock') }}>Mở Tồn kho &amp; Thẻ kho</button>
              <button type="button" className="btn" onClick={() => { setSelectedLowStock(null); nav('/inv-in') }}>+ Lập Phiếu Nhập bổ sung</button>
              <button type="button" className="btn gray" onClick={() => setSelectedLowStock(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            {Object.entries(selectedLowStock).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{formatFieldLabel(k)}</span>
                <span className="v">{typeof v === 'boolean' ? (v ? 'Có' : 'Không') : (v ?? '—')}</span>
              </div>
            ))}
          </div>
        </DetailDrawer>
      )}
    </div>
  )
}
