import React, { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fetchExportBlob, fmtMoney, fmtNum } from '../api'
import { Flash, Pager, StatusBadge } from '../components/UiKit'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang danh sách Phiếu Nhập kho — điều hướng toàn trang sang /inv-in/new & /inv-in/:id.
 * @returns {JSX.Element}
 */
export default function InvInPage() {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ Q: '', Status: '', WarehouseId: '', Page: 1, PageSize: 15 })
  const [warehouses, setWarehouses] = useState([])
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.invInSearch(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { api.warehouses().then(r => setWarehouses(r.items)) }, [])
  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const invInExportRows = rows.map(r => ({
    'Số phiếu nhập': r.ifInvInNo || '',
    'Loại nhập': r.invInType || '',
    'Kho nhập': `${r.invCodeIn || ''} · ${r.invNameIn || ''}`,
    'Nhà cung cấp': `${r.customerCode || ''} ${r.customerName ? `· ${r.customerName}` : ''}`.trim(),
    'Số HĐ': r.invoiceNo || '',
    'Tổng SL': r.totalQty ?? 0,
    'Tổng tiền sau VAT': r.totalValInAfterDesc ?? 0,
    'Trạng thái': r.ifInvInStatus || ''
  }))

  useVinaPageExport({
    title: 'Danh sách Phiếu Nhập kho',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh sách Phiếu Nhập kho',
      subtitle: `Tổng số phiếu: ${rows.length}`,
      fileName: 'phieu-nhap-kho.xlsx',
      rows: invInExportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Danh sách Phiếu Nhập kho',
      subtitle: `Tổng số phiếu: ${rows.length}`,
      fileName: 'phieu-nhap-kho.pdf',
      rows: invInExportRows
    })
  }, [rows])

  const openSlipPdf = async (r) => {
    try {
      const { blob, fileName } = await fetchExportBlob(`/api/v1/export/invin/${r.id}/slip.pdf`)
      openVinaPdfPreview(blob, `Phiếu Nhập kho — ${r.ifInvInNo || r.id}`, fileName || `PhieuNhapKho-${r.ifInvInNo || r.id}.pdf`)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Phiếu Nhập kho</h1>
            <div className="muted">Lập phiếu nhập đa dòng · Quản lý Lô SX (NSX/HSD), Serial / QR &amp; Duyệt ghi sổ tăng tồn kho tức thời</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('phieu-nhap-kho.csv', rows)}>Xuất CSV</button>
            <button type="button" className="btn sm" onClick={() => nav('/inv-in/new')}>+ Tạo Phiếu Nhập kho</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số phiếu / NCC)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="PN..." />
          </div>
          <div className="f-item">
            <label>Kho nhập</label>
            <select value={filter.WarehouseId} onChange={e => setFilter({ ...filter, WarehouseId: e.target.value })}>
              <option value="">Tất cả kho</option>
              {warehouses.map(w => <option key={w.id} value={w.id}>{w.code} · {w.name}</option>)}
            </select>
          </div>
          <div className="f-item">
            <label>Trạng thái</label>
            <select value={filter.Status} onChange={e => setFilter({ ...filter, Status: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="0">Chờ duyệt</option>
              <option value="1">Đã duyệt</option>
              <option value="2">Đã hủy</option>
            </select>
          </div>
          <button type="button" className="btn sm" onClick={() => { const nf = { ...filter, Page: 1 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
        </div>

        <div className="table-wrap" data-no-row-detail="true">
          <table data-no-row-detail="true">
            <thead>
              <tr>
                <th>Số phiếu nhập</th>
                <th>Loại nhập</th>
                <th>Kho nhập</th>
                <th>Nhà cung cấp</th>
                <th>Số HĐ</th>
                <th className="right">Tổng SL</th>
                <th className="right">Tổng tiền (sau VAT)</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có phiếu nhập kho.</td></tr>}
              {!loading && rows.map(r => (
                <tr
                  key={r.id}
                  className="clickable"
                  title="Nhấp đúp để mở không gian chứng từ toàn trang"
                  onDoubleClick={() => nav(`/inv-in/${r.id}`)}
                >
                  <td className="mono">
                    <Link to={`/inv-in/${r.id}`} className="doc-code-link" onClick={e => e.stopPropagation()}>
                      {r.ifInvInNo}
                    </Link>
                  </td>
                  <td><span className="pill">{r.invInType || '—'}</span></td>
                  <td><b>{r.invCodeIn}</b> · {r.invNameIn}</td>
                  <td><b>{r.customerCode}</b> {r.customerName ? `· ${r.customerName}` : ''}</td>
                  <td className="mono">{r.invoiceNo || '—'}</td>
                  <td className="right tnum"><b>{fmtNum(r.totalQty)}</b></td>
                  <td className="right tnum"><b>{fmtMoney(r.totalValInAfterDesc)}</b></td>
                  <td><StatusBadge value={r.ifInvInStatus} /></td>
                  <td>
                    <div className="row">
                      <button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); nav(`/inv-in/${r.id}`) }}>
                        Xem chi tiết
                      </button>
                      <button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); openSlipPdf(r) }}>
                        In Phiếu A4
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager
          page={filter.Page}
          pageSize={filter.PageSize}
          total={total}
          onPage={p => setFilter({ ...filter, Page: p })}
          onPageSize={ps => setFilter({ ...filter, PageSize: ps, Page: 1 })}
        />
      </div>
    </div>
  )
}
