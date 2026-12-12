import React, { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtMoney, fmtNum } from '../api'
import { Flash, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang danh sách Lệnh Điều chuyển kho — điều hướng toàn trang sang /inv-move/new & /inv-move/:id.
 * @returns {JSX.Element}
 */
export default function InvMoveOrdPage() {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ Q: '', Status: '', Page: 1, PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.moveOrds(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const moveExportRows = rows.map(r => ({
    'Số lệnh chuyển': r.ifMoNo || '',
    'Loại': r.moveOrdType || '',
    'Từ kho': `${r.fromWarehouseCode || ''} · ${r.fromWarehouseName || ''}`,
    'Đến kho': `${r.toWarehouseCode || ''} · ${r.toWarehouseName || ''}`,
    'Tổng SL': r.totalQty ?? 0,
    'Giá trị': r.totalValMove ?? 0,
    'Trạng thái': r.status || ''
  }))

  useVinaPageExport({
    title: 'Danh sách Lệnh Điều chuyển kho',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh sách Lệnh Điều chuyển kho',
      subtitle: `Tổng số lệnh: ${rows.length}`,
      fileName: 'dieu-chuyen-kho.xlsx',
      rows: moveExportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Danh sách Lệnh Điều chuyển kho',
      subtitle: `Tổng số lệnh: ${rows.length}`,
      fileName: 'dieu-chuyen-kho.pdf',
      rows: moveExportRows
    })
  }, [rows])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Lệnh Điều chuyển kho</h1>
            <div className="muted">Chuyển kho đa dòng · Phân bổ Lô SX (InvMoveOrdLot) &amp; Serial (InvMoveOrdSerial) · Duyệt đồng bộ tồn kho</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('chuyen-kho.csv', rows)}>Xuất CSV</button>
            <button type="button" className="btn sm" onClick={() => nav('/inv-move/new')}>+ Tạo Lệnh Chuyển kho</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số lệnh chuyển)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="MO..." />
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
                <th>Số lệnh chuyển</th>
                <th>Loại</th>
                <th>Từ kho</th>
                <th>Đến kho</th>
                <th className="right">Tổng SL</th>
                <th className="right">Giá trị</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có lệnh điều chuyển.</td></tr>}
              {!loading && rows.map(r => (
                <tr
                  key={r.id}
                  className="clickable"
                  title="Nhấp đúp để mở không gian lệnh điều chuyển toàn trang"
                  onDoubleClick={() => nav(`/inv-move/${r.id}`)}
                >
                  <td className="mono">
                    <Link to={`/inv-move/${r.id}`} className="doc-code-link" onClick={e => e.stopPropagation()}>
                      {r.ifMoNo}
                    </Link>
                  </td>
                  <td><span className="pill">{r.moveOrdType}</span></td>
                  <td><b>{r.fromWarehouseCode}</b> · {r.fromWarehouseName}</td>
                  <td><b>{r.toWarehouseCode}</b> · {r.toWarehouseName}</td>
                  <td className="right tnum"><b>{fmtNum(r.totalQty)}</b></td>
                  <td className="right tnum">{fmtMoney(r.totalValMove)}</td>
                  <td><StatusBadge value={r.status} /></td>
                  <td>
                    <button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); nav(`/inv-move/${r.id}`) }}>
                      Xem chi tiết
                    </button>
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
