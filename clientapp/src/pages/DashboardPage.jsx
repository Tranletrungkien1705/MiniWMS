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

/**
 * Trang Tổng quan Điều hành Kho vận (Dashboard).
 * @returns {JSX.Element}
 */
export default function DashboardPage() {
  const nav = useNavigate()
  const [dash, setDash] = useState(null)
  const [balances, setBalances] = useState([])
  const [docs, setDocs] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [exporting, setExporting] = useState('')
  const [selectedLowStock, setSelectedLowStock] = useState(null)

  const handleExport = async (kind) => {
    setErr(''); setExporting(kind)
    try {
      if (kind === 'xlsx') {
        await downloadExportFile('/api/v1/export/inventory.xlsx', 'MiniWMS-TonKho-TongHop.xlsx')
      } else {
        await downloadExportFile('/api/v1/export/inventory.pdf', 'MiniWMS-TonKho-TongHop.pdf')
      }
    } catch (e) { setErr(e.message) }
    finally { setExporting('') }
  }

  const load = async () => {
    setLoading(true); setErr('')
    try {
      const [d, b, dc] = await Promise.all([
        api.dashboard(),
        api.balances(null),
        api.docs()
      ])
      setDash(d)
      setBalances(b.items || [])
      setDocs(dc.items || [])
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

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Trung tâm Điều hành Kho vận — SkyCIC WMS Pro</h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Điều phối Nhập – Xuất – Chuyển kho – Kiểm kê đa điểm toàn quốc với đối soát tồn kho tức thời.
            </div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" disabled={!!exporting} onClick={() => handleExport('xlsx')}>
              <Icon name="order" size={14} /> {exporting === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
            </button>
            <button type="button" className="btn ghost sm" disabled={!!exporting} onClick={() => handleExport('pdf')}>
              <Icon name="printer" size={14} /> {exporting === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
            </button>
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
          <h3 className="card-title">Chuỗi Quy trình Nghiệp vụ Kho Chuẩn</h3>
        </div>
        <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
          <button className="btn ghost sm" onClick={() => nav('/catalog/warehouses')}>1. Danh mục Kho &amp; Hàng hóa</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/inv-in')}>2. Nhập kho hàng hóa</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/stock')}>3. Tra cứu Tồn &amp; Thẻ kho</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/inv-out')}>4. Xuất kho theo SO / RO</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/move-ord')}>5. Điều chuyển liên kho</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/inv-audit')}>6. Kiểm kê định kỳ</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/reports')}>7. {REPORTS_CATALOG.length} Báo cáo Quản trị</button>
        </div>
      </div>

      <div className="card">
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
                <tr key={i} className="clickable" onClick={() => setSelectedLowStock(b)} style={{ background: '#fff5f5' }}>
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
