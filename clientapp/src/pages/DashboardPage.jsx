import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, fmtMoney, fmtNum } from '../api'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { Flash } from '../components/UiKit'

export default function DashboardPage() {
  const nav = useNavigate()
  const [dash, setDash] = useState(null)
  const [balances, setBalances] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')

  const load = async () => {
    setLoading(true); setErr('')
    try {
      const [d, b] = await Promise.all([
        api.dashboard(),
        api.balances(null)
      ])
      setDash(d)
      setBalances(b.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load() }, [])

  const lowStockRows = balances.filter(b => b.low || (b.minStock > 0 && b.qty <= b.minStock))

  const cards = [
    { label: 'Kho hàng hoạt động', val: dash?.warehouses, to: '/catalog/warehouses', hint: 'Warehouses · Mst_Inventory' },
    { label: 'Mặt hàng / Phụ tùng', val: dash?.products, to: '/catalog/mst-products', hint: 'Mst_Product · Đồng bộ PIM' },
    { label: 'Tổng số lượng tồn kho', val: dash?.totalOnHand, to: '/stock', hint: 'Xem chi tiết tồn & thẻ kho' },
    { label: 'Tổng giá trị tồn kho', val: dash ? fmtMoney(dash.inventoryValue) : null, raw: true, to: '/stock', hint: 'Tính theo giá vốn bình quân', color: 'var(--success)' },
    { label: 'Phiếu kho đã ghi sổ', val: dash?.postedDocs, to: '/inv-in', hint: `Nháp đang chờ: ${dash?.draftDocs ?? 0}` },
    { label: 'Cảnh báo dưới định mức', val: dash?.lowStock, to: '/stock', hint: 'Cần nhập bổ sung kho', color: dash?.lowStock > 0 ? 'var(--danger)' : 'var(--success)' },
    { label: 'Phân hệ Danh mục & Cài đặt', val: CATALOG_REGISTRY.length + 5, to: '/catalog/mst-inventories', hint: 'Kho · SP · Đối tác · Phân quyền' },
    { label: 'Báo cáo Quản trị (Rpt*)', val: REPORTS_CATALOG.length, to: '/reports', hint: 'Tồn · Nhập/Xuất · Thẻ kho · CSV' },
  ]

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Tổng quan Hệ thống Quản lý Kho — MiniWMS (React SPA)</h2>
            <div className="muted" style={{ marginTop: 4 }}>
              Điều hành Nhập – Xuất – Chuyển kho – Kiểm kê đa dòng với Popup chọn mã trực tiếp &amp; đối soát tồn kho tức thời.
            </div>
          </div>
          <div className="row">
            <button className="btn sm" onClick={() => nav('/inv-in')}>+ Tạo Phiếu Nhập kho</button>
            <button className="btn ghost sm" onClick={() => nav('/inv-out')}>+ Tạo Phiếu Xuất kho</button>
            <button className="btn ghost sm" onClick={() => nav('/move-ord')}>Chuyển kho</button>
            <button className="btn gray sm" onClick={load}>{loading ? 'Đang tải...' : 'Làm mới'}</button>
          </div>
        </div>
        <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />
      </div>

      <div className="kpi-grid">
        {cards.map((c, i) => (
          <div className="kpi" key={i} onClick={() => nav(c.to)}>
            <div className="l">{c.label}</div>
            <div className="v" style={c.color ? { color: c.color } : undefined}>
              {dash ? (c.raw ? c.val : fmtNum(c.val)) : '…'}
            </div>
            <div className="s">{c.hint} →</div>
          </div>
        ))}
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Quy trình Kho Đầu–Cuối (End-to-End WMS Flow)</h3>
        </div>
        <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
          <button className="btn ghost sm" onClick={() => nav('/catalog/warehouses')}>1. Kho &amp; Hàng hóa (Mst_Product)</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/inv-in')}>2. Nhập kho (InvF_InventoryIn)</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/stock')}>3. Tồn kho &amp; Thẻ kho</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/inv-out')}>4. Xuất kho (InvF_InventoryOut)</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/move-ord')}>5. Chuyển kho (InvF_MoveOrd)</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/inv-audit')}>6. Kiểm kê (InvF_InvAudit)</button>
          <span className="muted">→</span>
          <button className="btn ghost sm" onClick={() => nav('/reports')}>7. 25 Báo cáo Quản trị (Rpt*)</button>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Cảnh báo Tồn kho thấp hơn định mức ({lowStockRows.length} mặt hàng)</h3>
          <button className="btn ghost sm" onClick={() => nav('/stock')}>Mở bảng Tồn kho →</button>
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
                <tr key={i} style={{ background: '#fff5f5' }}>
                  <td>{b.warehouse}</td>
                  <td className="mono"><b>{b.productCode}</b></td>
                  <td>{b.productName} <span className="badge danger">Dưới định mức</span></td>
                  <td>{b.uom}</td>
                  <td className="right"><b>{fmtNum(b.qty)}</b></td>
                  <td className="right muted">{fmtNum(b.minStock)}</td>
                  <td className="right">{fmtMoney(b.value)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
