import { WmsPending } from '../components/wmsMotion.jsx'
import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, downloadExportFile, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { DetailDrawer, Flash, Pager, PickerField, formatFieldLabel } from '../components/UiKit'
import { Icon } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function InventoryStockPage() {
  const nav = useNavigate()
  const [tab, setTab] = useState('balances')
  const [warehouses, setWarehouses] = useState([])
  const [whId, setWhId] = useState('')
  const [q, setQ] = useState('')
  const [balances, setBalances] = useState([])
  const [cardFilter, setCardFilter] = useState({ ProductCodeUser: 'PT-LOC-DAU', InvCodes: '', ApprDTimeUTCFrom: '', ApprDTimeUTCTo: '' })
  const [cardRes, setCardRes] = useState(null)
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')
  const [selectedBalance, setSelectedBalance] = useState(null)
  const [selectedCardRow, setSelectedCardRow] = useState(null)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)

  useEffect(() => { api.warehouses().then(r => setWarehouses(r.items)) }, [])

  const loadBalances = async (w = whId) => {
    setLoading(true); setErr('')
    try {
      const r = await api.balances(w || null)
      setBalances(r.items)
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  const loadCard = async () => {
    setLoading(true); setErr('')
    try {
      const r = await api.report('/reports/warehouse-card', cardFilter)
      setCardRes(r)
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { loadBalances(whId) }, [whId])
  useEffect(() => { if (tab === 'card') loadCard() }, [tab])

  const filteredBalances = balances.filter(b => {
    if (!q.trim()) return true
    const kw = q.trim().toLowerCase()
    return (b.productCode || '').toLowerCase().includes(kw) ||
      (b.productName || '').toLowerCase().includes(kw) ||
      (b.warehouse || '').toLowerCase().includes(kw)
  })
  const totalValue = filteredBalances.reduce((s, r) => s + (r.value || 0), 0)
  const totalQty = filteredBalances.reduce((s, r) => s + (r.qty || 0), 0)
  const pagedBalances = filteredBalances.slice((page - 1) * pageSize, page * pageSize)

  const runExport = async (fn) => {
    setErr('')
    try { await fn() } catch (e) { setErr(e.message) }
  }

  const balanceExportRows = filteredBalances.map(b => ({
    'Kho': b.warehouse,
    'Mã hàng': b.productCode,
    'Tên hàng hóa': b.productName,
    'ĐVT': b.uom,
    'Tồn kho': b.qty,
    'Định mức min': b.minStock || 0,
    'Giá vốn': b.costPrice,
    'Giá trị tồn': b.value,
    'Cảnh báo': b.low ? 'Dưới định mức' : 'Đạt'
  }))

  const cardExportRows = (cardRes?.items || []).map(r => {
    const qtyIn = Number(r.iN_TotalQty ?? r.in_TotalQty ?? r.qtyIn ?? 0) + Number(r.cusreturN_TotalQty ?? 0) + Number(r.auditiN_TotalQty ?? 0)
    const qtyOut = Number(r.ouT_TotalQty ?? r.out_TotalQty ?? r.qtyOut ?? 0) + Number(r.returnsuP_TotalQty ?? 0) + Number(r.auditouT_TotalQty ?? 0)
    return {
      'Số chứng từ': r.docNo || '',
      'Ngày duyệt': fmtDateTime(r.apprDTimeUTC || r.dateDoc),
      'Nghiệp vụ': r.inventoryActionDesc || r.inventoryAction || '',
      'Kho': `${r.invCode || ''} · ${r.invName || ''}`,
      'Nhập': qtyIn,
      'Xuất': qtyOut,
      'Tồn lũy kế': r.totalQtyInv ?? r.qtyTrans ?? 0
    }
  })

  useVinaPageExport(
    tab === 'balances'
      ? {
          title: 'Báo cáo Tồn kho hiện tại',
          onExportExcel: () => exportTableXlsx({
            title: 'Báo cáo Tồn kho hiện tại',
            subtitle: `Tổng SL: ${fmtNum(totalQty)} · Tổng giá trị: ${fmtMoney(totalValue)}`,
            fileName: 'ton-kho-hien-tai.xlsx',
            rows: balanceExportRows
          }),
          onExportPdf: () => exportTablePdf({
            title: 'Báo cáo Tồn kho hiện tại',
            subtitle: `Tổng SL: ${fmtNum(totalQty)} · Tổng giá trị: ${fmtMoney(totalValue)}`,
            fileName: 'bao-cao-ton-kho.pdf',
            rows: balanceExportRows
          })
        }
      : {
          title: `Thẻ kho — ${cardFilter.ProductCodeUser || 'Tất cả'}`,
          onExportExcel: () => exportTableXlsx({
            title: `Thẻ kho — ${cardFilter.ProductCodeUser || 'Tất cả'}`,
            subtitle: `Tồn đầu kỳ: ${fmtNum(cardRes?.openingBalance)} · Tồn cuối kỳ: ${fmtNum(cardRes?.closingBalance)}`,
            fileName: 'the-kho.xlsx',
            rows: cardExportRows
          }),
          onExportPdf: () => exportTablePdf({
            title: `Thẻ kho — ${cardFilter.ProductCodeUser || 'Tất cả'}`,
            subtitle: `Tồn đầu kỳ: ${fmtNum(cardRes?.openingBalance)} · Tồn cuối kỳ: ${fmtNum(cardRes?.closingBalance)}`,
            fileName: 'the-kho.pdf',
            rows: cardExportRows
          })
        },
    [tab, filteredBalances, cardRes, cardFilter.ProductCodeUser, totalQty, totalValue]
  )

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Tồn kho &amp; Lịch sử Thẻ kho</h1>
          <div className="muted">Tra cứu tồn kho theo kho/mặt hàng, cảnh báo dưới định mức và lịch sử biến động Thẻ kho</div>
        </div>
        <div className="row">
          <button type="button" className="btn sm" onClick={() => nav('/replenishment')}>
            Hoạch định Bổ sung tồn
          </button>
          {tab === 'balances' && (
            <>
              <button className="btn ghost sm" onClick={() => exportRowsToCsv('ton-kho.csv', filteredBalances)}>Xuất CSV Tồn kho</button>
              <button className="btn ghost sm" onClick={() => runExport(() => downloadExportFile('/api/v1/export/inventory.xlsx', 'MiniWMS-TonKho-TongHop.xlsx'))}>
                Workbook Tổng hợp (.xlsx)
              </button>
            </>
          )}
          {tab === 'card' && cardRes?.items && (
            <button className="btn ghost sm" onClick={() => exportRowsToCsv('the-kho.csv', cardRes.items)}>Xuất CSV Thẻ kho</button>
          )}
        </div>
      </div>

      <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

      <div className="tabs">
        <button className={`tab-btn ${tab === 'balances' ? 'active' : ''}`} onClick={() => setTab('balances')}>
          Tồn kho hiện tại ({filteredBalances.length})
        </button>
        <button className={`tab-btn ${tab === 'card' ? 'active' : ''}`} onClick={() => setTab('card')}>
          Lịch sử Thẻ kho (Warehouse Card)
        </button>
      </div>

      {tab === 'balances' && (
        <>
          <div className="filter-bar">
            <div className="f-item">
              <label>Lọc theo Kho</label>
              <select value={whId} onChange={e => setWhId(e.target.value)}>
                <option value="">— Tất cả kho —</option>
                {warehouses.map(w => <option key={w.id} value={w.id}>{w.code} · {w.name}</option>)}
              </select>
            </div>
            <div className="f-item" style={{ minWidth: 220 }}>
              <label>Tìm mã / tên hàng</label>
              <input value={q} onChange={e => setQ(e.target.value)} placeholder="Mã SKU hoặc tên..." />
            </div>
            <button className="btn sm" data-suite-action="read" onClick={() => loadBalances(whId)}>Làm mới</button>
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Kho</th>
                  <th>Mã hàng</th>
                  <th>Tên hàng hóa</th>
                  <th>ĐVT</th>
                  <th className="right">Tồn kho</th>
                  <th className="right">Định mức min</th>
                  <th className="right">Giá vốn</th>
                  <th className="right">Giá trị tồn</th>
                </tr>
              </thead>
              <tbody>
                {loading && <tr><td colSpan={8} className="wms-pending-cell"><WmsPending compact label="Đang tải tồn kho theo kho…" /></td></tr>}
                {!loading && filteredBalances.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Không có dữ liệu tồn kho.</td></tr>}
                {!loading && pagedBalances.map((b, i) => (
                  <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => setSelectedBalance(b)} onDoubleClick={() => setSelectedBalance(b)} style={b.low ? { background: '#fff5f5' } : undefined}>
                    <td>{b.warehouse}</td>
                    <td className="mono"><b>{b.productCode}</b></td>
                    <td>
                      {b.productName}
                      {b.low && <span className="badge danger" style={{ marginLeft: 6 }}>Dưới định mức</span>}
                    </td>
                    <td>{b.uom}</td>
                    <td className="right"><b>{fmtNum(b.qty)}</b></td>
                    <td className="right muted">{b.minStock || '—'}</td>
                    <td className="right">{fmtMoney(b.costPrice)}</td>
                    <td className="right"><b>{fmtMoney(b.value)}</b></td>
                  </tr>
                ))}
              </tbody>
              {filteredBalances.length > 0 && (
                <tfoot>
                  <tr>
                    <td colSpan={4} className="right" style={{ fontWeight: 700 }}>TỔNG CỘNG</td>
                    <td className="right" style={{ fontWeight: 700 }}>{fmtNum(totalQty)}</td>
                    <td></td>
                    <td></td>
                    <td className="right" style={{ fontWeight: 700, color: 'var(--primary)' }}>{fmtMoney(totalValue)}</td>
                  </tr>
                </tfoot>
              )}
            </table>
          </div>
          <Pager page={page} pageSize={pageSize} total={filteredBalances.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
        </>
      )}

      {tab === 'card' && (
        <>
          <div className="filter-bar">
            <div className="f-item" style={{ minWidth: 210 }}>
              <PickerField
                label="Mã hàng (Popup)"
                type="product"
                value={cardFilter.ProductCodeUser}
                onChange={v => setCardFilter(p => ({ ...p, ProductCodeUser: v }))}
              />
            </div>
            <div className="f-item" style={{ minWidth: 190 }}>
              <PickerField
                label="Mã kho (tùy chọn)"
                type="mstInventory"
                value={cardFilter.InvCodes}
                onChange={v => setCardFilter(p => ({ ...p, InvCodes: v }))}
              />
            </div>
            <div className="f-item">
              <label>Từ ngày</label>
              <input type="date" value={cardFilter.ApprDTimeUTCFrom} onChange={e => setCardFilter(p => ({ ...p, ApprDTimeUTCFrom: e.target.value }))} />
            </div>
            <div className="f-item">
              <label>Đến ngày</label>
              <input type="date" value={cardFilter.ApprDTimeUTCTo} onChange={e => setCardFilter(p => ({ ...p, ApprDTimeUTCTo: e.target.value }))} />
            </div>
            <button className="btn sm" data-suite-action="read" onClick={loadCard}>Xem Thẻ kho</button>
          </div>

          {cardRes && (
            <div className="row" style={{ marginBottom: 10 }}>
              <span className="pill">Tồn đầu kỳ: <b>{fmtNum(cardRes.openingBalance)}</b></span>
              <span className="pill">Tồn cuối kỳ: <b>{fmtNum(cardRes.closingBalance)}</b></span>
            </div>
          )}

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Số chứng từ</th>
                  <th>Ngày duyệt</th>
                  <th>Nghiệp vụ</th>
                  <th>Kho</th>
                  <th className="right">Nhập</th>
                  <th className="right">Xuất</th>
                  <th className="right">Tồn lũy kế</th>
                </tr>
              </thead>
              <tbody>
                {loading && <tr><td colSpan={7} className="wms-pending-cell"><WmsPending compact label="Đang đọc thẻ kho…" /></td></tr>}
                {!loading && (!cardRes?.items || cardRes.items.length === 0) && (
                  <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Không có phát sinh thẻ kho cho mã hàng này.</td></tr>
                )}
                {!loading && (cardRes?.items || []).map((r, i) => {
                  const qtyIn = Number(r.iN_TotalQty ?? r.in_TotalQty ?? r.qtyIn ?? 0) + Number(r.cusreturN_TotalQty ?? 0) + Number(r.auditiN_TotalQty ?? 0)
                  const qtyOut = Number(r.ouT_TotalQty ?? r.out_TotalQty ?? r.qtyOut ?? 0) + Number(r.returnsuP_TotalQty ?? 0) + Number(r.auditouT_TotalQty ?? 0)
                  const bal = r.totalQtyInv ?? r.qtyTrans ?? 0
                  return (
                    <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => setSelectedCardRow(r)} onDoubleClick={() => setSelectedCardRow(r)}>
                      <td className="mono"><b>{r.docNo}</b></td>
                      <td>{fmtDateTime(r.apprDTimeUTC || r.dateDoc)}</td>
                      <td><span className="pill">{r.inventoryActionDesc || r.inventoryAction}</span></td>
                      <td>{r.invCode} · {r.invName}</td>
                      <td className="right" style={{ color: 'var(--success)' }}>{qtyIn > 0 ? `+${fmtNum(qtyIn)}` : '—'}</td>
                      <td className="right" style={{ color: 'var(--danger)' }}>{qtyOut > 0 ? `-${fmtNum(qtyOut)}` : '—'}</td>
                      <td className="right"><b>{fmtNum(bal)}</b></td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
          <Pager page={page} pageSize={pageSize} total={filteredBalances.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
        </>
      )}

      {selectedBalance && (
        <DetailDrawer
          title={`Chi tiết Tồn kho — ${selectedBalance.productCode}`}
          subtitle={`${selectedBalance.productName} · ${selectedBalance.warehouse}`}
          badge={selectedBalance.low ? <span className="badge danger">Dưới định mức</span> : <span className="badge success">Đạt định mức</span>}
          size="narrow"
          onClose={() => setSelectedBalance(null)}
          footer={
            <>
              <button type="button" className="btn ghost" onClick={() => {
                setCardFilter(p => ({ ...p, ProductCodeUser: selectedBalance.productCode }))
                setSelectedBalance(null)
                setTab('card')
              }}>Xem Thẻ kho</button>
              <button type="button" className="btn" onClick={() => nav('/inv-in')}>+ Lập Phiếu Nhập</button>
              <button type="button" className="btn gray" onClick={() => setSelectedBalance(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            {Object.entries(selectedBalance).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{formatFieldLabel(k)}</span>
                <span className="v">{typeof v === 'boolean' ? (v ? 'Có' : 'Không') : (v ?? '—')}</span>
              </div>
            ))}
          </div>
        </DetailDrawer>
      )}

      {selectedCardRow && (
        <DetailDrawer
          title={`Chi tiết Phát sinh Thẻ kho — ${selectedCardRow.docNo || ''}`}
          subtitle={`${selectedCardRow.invCode || ''} · ${selectedCardRow.inventoryActionDesc || selectedCardRow.inventoryAction || ''}`}
          size="narrow"
          onClose={() => setSelectedCardRow(null)}
          footer={
            <>
              <button type="button" className="btn ghost" onClick={() => window.print()}>
                <Icon name="printer" size={14} /> In
              </button>
              <button type="button" className="btn gray" onClick={() => setSelectedCardRow(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            {Object.entries(selectedCardRow).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{formatFieldLabel(k)}</span>
                <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
              </div>
            ))}
          </div>
        </DetailDrawer>
      )}
    </div>
  )
}
