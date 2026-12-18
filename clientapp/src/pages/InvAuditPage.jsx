import React, { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDateTime, fmtNum } from '../api'
import { Flash, Pager, StatusBadge } from '../components/UiKit'
import VarianceReconcileDrawer from '../components/VarianceReconcileDrawer'
import { VinaAuditDiffDrawer, useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang danh sách Phiếu Kiểm kê kho — điều hướng toàn trang sang /inv-audit/new & /inv-audit/:id.
 * @returns {JSX.Element}
 */
export default function InvAuditPage() {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ Q: '', Status: '', Page: 1, PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [reconcileAuditId, setReconcileAuditId] = useState(null)
  const [auditDiff, setAuditDiff] = useState({ open: false, title: '', subtitle: '', entries: [] })

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.audits(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const auditExportRows = rows.map(r => ({
    'Số phiếu kiểm kê': r.ifInvAudNo || '',
    'Kho kiểm kê': `${r.invCodeAudit || ''} · ${r.invNameAudit || ''}`,
    'Số dòng hàng': r.lineCount ?? 0,
    'Ghi chú': r.remark || '',
    'Ngày tạo': fmtDateTime(r.createdAt),
    'Trạng thái': r.ifInvAuditStatus || ''
  }))

  useVinaPageExport({
    title: 'Danh sách Phiếu Kiểm kê kho',
    onExportExcel: () => exportTableXlsx({
      title: 'Danh sách Phiếu Kiểm kê kho',
      subtitle: `Tổng số phiếu: ${rows.length}`,
      fileName: 'kiem-ke-kho.xlsx',
      rows: auditExportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Danh sách Phiếu Kiểm kê kho',
      subtitle: `Tổng số phiếu: ${rows.length}`,
      fileName: 'kiem-ke-kho.pdf',
      rows: auditExportRows
    })
  }, [rows])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Kiểm kê kho</h1>
            <div className="muted">Tạo phiếu kiểm kê tự nạp tồn kho · Kiểm đếm theo Lô SX (InvAuditLot) &amp; Quét Serial (InvAuditSerial) · Duyệt &amp; Điều chỉnh tồn</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => nav('/replenishment')}>Bổ sung tồn kho</button>
            <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('kiem-ke-kho.csv', rows)}>Xuất CSV</button>
            <button type="button" className="btn sm" onClick={() => nav('/inv-audit/new')}>+ Tạo Phiếu Kiểm kê</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số phiếu KK)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="KK..." />
          </div>
          <div className="f-item">
            <label>Trạng thái</label>
            <select value={filter.Status} onChange={e => setFilter({ ...filter, Status: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="0">Chờ duyệt</option>
              <option value="1">Đã duyệt</option>
              <option value="3">Hoàn tất</option>
              <option value="2">Đã hủy</option>
            </select>
          </div>
          <button type="button" className="btn sm" onClick={() => { const nf = { ...filter, Page: 1 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
        </div>

        <div className="table-wrap" data-no-row-detail="true">
          <table data-no-row-detail="true">
            <thead>
              <tr>
                <th>Số phiếu kiểm kê</th>
                <th>Kho kiểm kê</th>
                <th className="right">Số dòng hàng</th>
                <th>Ghi chú</th>
                <th>Ngày tạo</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Chưa có phiếu kiểm kê.</td></tr>}
              {!loading && rows.map(r => (
                <tr
                  key={r.id}
                  className="clickable"
                  title="Nhấp đúp để mở không gian kiểm kê toàn trang"
                  onDoubleClick={() => nav(`/inv-audit/${r.id}`)}
                >
                  <td className="mono">
                    <Link to={`/inv-audit/${r.id}`} className="doc-code-link" onClick={e => e.stopPropagation()}>
                      {r.ifInvAudNo}
                    </Link>
                  </td>
                  <td><b>{r.invCodeAudit}</b> · {r.invNameAudit}</td>
                  <td className="right tnum">{fmtNum(r.lineCount)}</td>
                  <td>{r.remark || '—'}</td>
                  <td>{fmtDateTime(r.createdAt)}</td>
                  <td><StatusBadge value={r.ifInvAuditStatus} /></td>
                  <td>
                    <div className="row">
                      <button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); setReconcileAuditId(r.id) }}>
                        Đối soát CL
                      </button>
                      <button type="button" className="btn ghost xs" onClick={e => { e.stopPropagation(); nav(`/inv-audit/${r.id}`) }}>
                        Xem chi tiết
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

      <VarianceReconcileDrawer
        open={reconcileAuditId !== null}
        mode="audit"
        auditId={reconcileAuditId}
        onClose={() => setReconcileAuditId(null)}
        onSuccess={() => load(filter)}
        onOpenAuditDiff={(auditDoc) => {
          if (!auditDoc) return
          const entries = (auditDoc.lines || []).map((l, idx) => ({
            id: l.id || idx,
            actionLabel: `Dòng kiểm kê ${l.productCode || ''}`,
            actor: auditDoc.approvedBy || auditDoc.createdBy || 'Thủ kho',
            actorRole: 'Kiểm kê kho',
            timestamp: auditDoc.approvedAt || auditDoc.createdAt,
            note: l.remark || auditDoc.remark || '',
            before: { productCode: l.productCode, qtyInit: l.qtyInit, qtyActual: l.qtyInit, diffQty: 0 },
            after: { productCode: l.productCode, qtyInit: l.qtyInit, qtyActual: l.qtyActual, diffQty: (l.qtyActual ?? 0) - (l.qtyInit ?? 0) }
          }))
          setAuditDiff({
            open: true,
            title: `Audit Diff Kiểm kê — ${auditDoc.ifInvAudNo || ''}`,
            subtitle: `${auditDoc.invCodeAudit || ''} · ${auditDoc.invNameAudit || ''}`,
            entries
          })
        }}
      />

      <VinaAuditDiffDrawer
        open={auditDiff.open}
        onClose={() => setAuditDiff(d => ({ ...d, open: false }))}
        title={auditDiff.title}
        subtitle={auditDiff.subtitle}
        entries={auditDiff.entries}
        fieldLabels={{ productCode: 'Mã hàng', qtyInit: 'Tồn sổ sách', qtyActual: 'Thực đếm', diffQty: 'Chênh lệch' }}
      />
    </div>
  )
}
