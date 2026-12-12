import React, { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fetchExportBlob, fmtMoney, fmtNum } from '../api'
import { Flash, Pager, StatusBadge } from '../components/UiKit'
import { SkeletonRows } from '../components/EnterprisePrimitives'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang danh sách Phiếu Xuất kho — điều hướng toàn trang sang /inv-out/new & /inv-out/:id.
 * @returns {JSX.Element}
 */
export default function InvOutPage() {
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
      const r = await api.invOutSearch(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { api.warehouses().then(r => setWarehouses(r.items)) }, [])
  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const invOutExportRows = rows.map(r => ({
    'Số phiếu xuất': r.ifInvOutNo || '',
    'Loại xuất': r.invOutType || '',
    'Kho xuất': `${r.invCodeOut || ''} · ${r.invNameOut || ''}`,
    'Khách hàng': `${r.customerCode || ''} ${r.customerName ? `· ${r.customerName}` : ''}`.trim(),
    'Tham chiếu SO/RO': r.refNo || '',
    'Tổng SL': r.totalQty ?? 0,
    'Tổng tiền sau VAT': r.totalValOutAfterVat ?? 0,
    'Trạng thái': r.ifInvOutStatus || ''
  }))

  useVinaPageExport({
    title: 'Danh sách Phiếu Xuất kho',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh sách Phiếu Xuất kho',
      subtitle: `Tổng số phiếu: ${rows.length}`,
      fileName: 'phieu-xuat-kho.xlsx',
      rows: invOutExportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Danh sách Phiếu Xuất kho',
      subtitle: `Tổng số phiếu: ${rows.length}`,
      fileName: 'phieu-xuat-kho.pdf',
      rows: invOutExportRows
    })
  }, [rows])

  const openSlipPdf = async (r) => {
    try {
      const { blob, fileName } = await fetchExportBlob(`/api/v1/export/invout/${r.id}/slip.pdf`)
      openVinaPdfPreview(blob, `Phiếu Xuất kho — ${r.ifInvOutNo || r.id}`, fileName || `PhieuXuatKho-${r.ifInvOutNo || r.id}.pdf`)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Phiếu Xuất kho</h1>
            <div className="muted">Xuất kho đa dòng · Lấy vật tư từ Đơn hàng bán (SO), Lệnh sửa chữa (RO), Phân bổ Lô FEFO &amp; Tem QR xác thực</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('phieu-xuat-kho.csv', rows)}>Xuất CSV</button>
            <button type="button" className="btn sm" onClick={() => nav('/inv-out/new')}>+ Tạo Phiếu Xuất kho</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số phiếu / KH)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="PX..." />
          </div>
          <div className="f-item">
            <label>Kho xuất</label>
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
                <th>Số phiếu xuất</th>
                <th>Loại xuất</th>
                <th>Kho xuất</th>
                <th>Khách hàng</th>
                <th>Tham chiếu SO/RO</th>
                <th className="right">Tổng SL</th>
                <th className="right">Tổng tiền (sau VAT)</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={9} rows={5} />}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có phiếu xuất kho.</td></tr>}
              {!loading && rows.map(r => (
                <tr
                  key={r.id}
                  className="clickable"
                  title="Nhấp đúp để mở không gian chứng từ toàn trang"
                  onDoubleClick={() => nav(`/inv-out/${r.id}`)}
                >
                  <td className="mono">
                    <Link to={`/inv-out/${r.id}`} className="doc-code-link" onClick={e => e.stopPropagation()}>
                      {r.ifInvOutNo}
                    </Link>
                  </td>
                  <td><span className="pill">{r.invOutType || '—'}</span></td>
                  <td><b>{r.invCodeOut}</b> · {r.invNameOut}</td>
                  <td><b>{r.customerCode}</b> {r.customerName ? `· ${r.customerName}` : ''}</td>
                  <td className="mono">{r.refNo || '—'}</td>
                  <td className="right tnum"><b>{fmtNum(r.totalQty)}</b></td>
                  <td className="right tnum"><b>{fmtMoney(r.totalValOutAfterVat)}</b></td>
                  <td><StatusBadge value={r.ifInvOutStatus} /></td>
                  <td>
                    <div className="row">
                      <button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); nav(`/inv-out/${r.id}`) }}>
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
