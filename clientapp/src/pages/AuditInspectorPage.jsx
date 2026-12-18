/**
 * AuditInspectorPage.jsx — Trình thanh tra Nhật ký Kiểm toán & Chênh lệch cấp trường (erp-audit-trail-field-diff).
 * Route: /audit-trail
 * Components: FieldDiffTable, BeforeAfterDiff, AuditDiffViewer, DryRunRestorePreviewModal
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  AlertTriangle,
  CheckCircle2,
  Eye,
  FileDiff,
  GitBranch,
  History,
  RefreshCw,
  RotateCcw,
  Search,
  ShieldCheck
} from 'lucide-react'
import {
  api,
  exportTablePdf,
  exportTableXlsx,
  fmtDateTime,
  fmtNum
} from '../api'
import { Flash, Modal } from '../components/UiKit'
import {
  VinaEmptyState,
  VinaKpiStrip,
  VinaSkeletonTable,
  useVinaPageExport
} from '../vinacore-ui/index.js'

const CHANGE_BADGE = {
  MODIFIED: { label: 'Đã sửa', cls: 'badge warning', bg: '#fffbeb', color: '#b45309' },
  ADDED: { label: 'Thêm mới', cls: 'badge success', bg: '#ecfdf5', color: '#047857' },
  REMOVED: { label: 'Đã xóa', cls: 'badge danger', bg: '#fef2f2', color: '#b91c1c' },
  UNCHANGED: { label: 'Giữ nguyên', cls: 'badge secondary', bg: '#f8fafc', color: '#64748b' }
}

const ACTION_BADGE = {
  CREATE: 'badge info',
  UPDATE: 'badge warning',
  APPROVE: 'badge success',
  POST: 'badge success',
  QUARANTINE: 'badge danger',
  ADJUST: 'badge warning',
  CANCEL: 'badge secondary'
}

function formatScalar(val) {
  if (val === null || val === undefined || val === '') return '—'
  if (typeof val === 'boolean') return val ? 'Có (true)' : 'Không (false)'
  if (typeof val === 'number') return val.toLocaleString('vi-VN')
  if (typeof val === 'string') return val
  try {
    return JSON.stringify(val)
  } catch {
    return String(val)
  }
}

export function FieldDiffTable({ fieldChanges = [], changedOnly = true }) {
  const rows = useMemo(
    () => (changedOnly ? fieldChanges.filter((f) => f.changeType !== 'UNCHANGED') : fieldChanges),
    [fieldChanges, changedOnly]
  )

  if (!rows.length) {
    return (
      <div className="muted" style={{ padding: 16, textAlign: 'center', background: '#f8fafc', borderRadius: 10, border: '1px solid #e2e8f0' }}>
        Không có trường dữ liệu nào thay đổi trong bản ghi này.
      </div>
    )
  }

  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Trường dữ liệu</th>
            <th>Trạng thái</th>
            <th>Giá trị trước (OldValue)</th>
            <th>Giá trị sau (NewValue)</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((c) => {
            const meta = CHANGE_BADGE[c.changeType] || CHANGE_BADGE.UNCHANGED
            const changed = c.changeType !== 'UNCHANGED'
            return (
              <tr key={c.field} style={changed ? { background: '#fcfdfd' } : undefined}>
                <td>
                  <div style={{ fontWeight: 700, color: '#0f172a' }}>{c.label || c.field}</div>
                  <div className="mono muted" style={{ fontSize: 11 }}>{c.field}</div>
                </td>
                <td>
                  <span className={meta.cls}>{meta.label}</span>
                </td>
                <td
                  style={{
                    background: changed && c.changeType !== 'ADDED' ? '#fef2f2' : undefined,
                    color: changed && c.changeType !== 'ADDED' ? '#991b1b' : '#475569',
                    textDecoration: c.changeType === 'MODIFIED' || c.changeType === 'REMOVED' ? 'line-through' : 'none',
                    fontFamily: 'JetBrains Mono, ui-monospace, monospace',
                    fontSize: 12
                  }}
                >
                  {formatScalar(c.oldValue)}
                </td>
                <td
                  style={{
                    background: changed && c.changeType !== 'REMOVED' ? '#ecfdf5' : undefined,
                    color: changed && c.changeType !== 'REMOVED' ? '#065f46' : '#475569',
                    fontWeight: changed ? 700 : 400,
                    fontFamily: 'JetBrains Mono, ui-monospace, monospace',
                    fontSize: 12
                  }}
                >
                  {formatScalar(c.newValue)}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}

export function BeforeAfterDiff({ before = {}, after = {} }) {
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: 12 }}>
      <div style={{ border: '1px solid #fecaca', background: '#fef2f2', borderRadius: 10, padding: 12, minWidth: 0 }}>
        <div style={{ fontSize: 12, fontWeight: 800, color: '#991b1b', marginBottom: 8 }}>
          Trước thay đổi (BeforeJson)
        </div>
        <pre
          className="mono"
          style={{
            margin: 0,
            fontSize: 11.5,
            lineHeight: 1.5,
            color: '#7f1d1d',
            overflowX: 'auto',
            whiteSpace: 'pre-wrap',
            wordBreak: 'break-word'
          }}
        >
          {JSON.stringify(before || {}, null, 2)}
        </pre>
      </div>
      <div style={{ border: '1px solid #a7f3d0', background: '#ecfdf5', borderRadius: 10, padding: 12, minWidth: 0 }}>
        <div style={{ fontSize: 12, fontWeight: 800, color: '#065f46', marginBottom: 8 }}>
          Sau thay đổi (AfterJson)
        </div>
        <pre
          className="mono"
          style={{
            margin: 0,
            fontSize: 11.5,
            lineHeight: 1.5,
            color: '#064e3b',
            overflowX: 'auto',
            whiteSpace: 'pre-wrap',
            wordBreak: 'break-word'
          }}
        >
          {JSON.stringify(after || {}, null, 2)}
        </pre>
      </div>
    </div>
  )
}

export function AuditDiffViewer({ entry, loading, restoreBusy, onOpenRestorePreview }) {
  const [changedOnly, setChangedOnly] = useState(true)
  const [viewMode, setViewMode] = useState('table') // 'table' | 'json'

  if (loading) {
    return (
      <div className="card" style={{ marginBottom: 0 }}>
        <VinaSkeletonTable rows={5} cols={4} />
      </div>
    )
  }

  if (!entry) {
    return (
      <div className="card" style={{ marginBottom: 0 }}>
        <VinaEmptyState
          title="Chọn một bản ghi nhật ký"
          description="Bấm vào một dòng nhật ký bên danh sách để kiểm tra chênh lệch từng trường (Field-level Diff) và xem trước khôi phục."
        />
      </div>
    )
  }

  const changes = entry.fieldChanges || []
  const changedCount = changes.filter((c) => c.changeType !== 'UNCHANGED').length

  return (
    <div className="card" style={{ marginBottom: 0, display: 'flex', flexDirection: 'column', gap: 14 }}>
      <div className="card-header" style={{ marginBottom: 0 }}>
        <div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <span className="mono" style={{ fontSize: 14, fontWeight: 800, color: '#0f172a' }}>{entry.entryCode}</span>
            <span className={ACTION_BADGE[entry.action] || 'badge secondary'}>{entry.action}</span>
            <span className="badge secondary">{entry.entityType}</span>
            <span className="mono badge info">{entry.entityCode}</span>
          </div>
          <div className="muted" style={{ marginTop: 4 }}>
            Người thao tác: <b>{entry.actor}</b> ({entry.actorRole}) · Thời điểm: <b>{fmtDateTime(entry.createdAtUtc)}</b>
          </div>
          {entry.reason && (
            <div style={{ marginTop: 6, fontSize: 12.5, color: '#334155', background: '#f8fafc', padding: '7px 10px', borderRadius: 8, border: '1px solid #e2e8f0' }}>
              <b>Diễn giải:</b> {entry.reason}
            </div>
          )}
        </div>
        <button
          type="button"
          className="btn ghost sm"
          disabled={restoreBusy}
          onClick={() => onOpenRestorePreview(entry.id)}
        >
          <RotateCcw size={14} /> {restoreBusy ? 'Đang mô phỏng...' : 'Xem trước Khôi phục (Dry-Run)'}
        </button>
      </div>

      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 10 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 12, flexWrap: 'wrap' }}>
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer', fontSize: 12.5 }}>
            <input type="checkbox" checked={changedOnly} onChange={(e) => setChangedOnly(e.target.checked)} />
            <span>Chỉ hiện trường thay đổi ({changedCount}/{changes.length})</span>
          </label>
        </div>
        <div className="tabs" style={{ marginBottom: 0 }}>
          <button
            type="button"
            className={`tab-btn ${viewMode === 'table' ? 'active' : ''}`}
            onClick={() => setViewMode('table')}
          >
            <FileDiff size={14} style={{ verticalAlign: 'text-bottom', marginRight: 4 }} />
            Bảng Diff cấp trường
          </button>
          <button
            type="button"
            className={`tab-btn ${viewMode === 'json' ? 'active' : ''}`}
            onClick={() => setViewMode('json')}
          >
            <Eye size={14} style={{ verticalAlign: 'text-bottom', marginRight: 4 }} />
            Before / After JSON
          </button>
        </div>
      </div>

      {viewMode === 'table' ? (
        <FieldDiffTable fieldChanges={changes} changedOnly={changedOnly} />
      ) : (
        <BeforeAfterDiff before={entry.before} after={entry.after} />
      )}
    </div>
  )
}

export default function AuditInspectorPage() {
  const [loading, setLoading] = useState(true)
  const [detailLoading, setDetailLoading] = useState(false)
  const [restoreBusy, setRestoreBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [entityType, setEntityType] = useState('ALL')
  const [actionFilter, setActionFilter] = useState('ALL')
  const [actorFilter, setActorFilter] = useState('')
  const [searchQ, setSearchQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)

  const [listData, setListData] = useState({ items: [], total: 0, summary: { totalEntries: 0, totalChangedFields: 0, distinctEntityTypes: [], distinctActions: [] } })
  const [selectedId, setSelectedId] = useState(null)
  const [selectedDetail, setSelectedDetail] = useState(null)
  const [restorePreview, setRestorePreview] = useState(null)

  const flash = useCallback((ok, text) => {
    setMsg({ ok, text })
    if (ok) {
      window.setTimeout(() => setMsg((cur) => (cur?.text === text ? null : cur)), 5500)
    }
  }, [])

  const loadList = useCallback(async (targetPage = page) => {
    setLoading(true)
    try {
      const res = await api.auditTrail.list({
        entityType: entityType !== 'ALL' ? entityType : '',
        action: actionFilter !== 'ALL' ? actionFilter : '',
        actor: actorFilter,
        q: searchQ,
        page: targetPage,
        pageSize
      })
      const items = res?.items || []
      setListData(res || { items: [], total: 0, summary: {} })
      setSelectedId((cur) => {
        if (cur && items.some((x) => x.id === cur)) return cur
        return items[0]?.id || null
      })
    } catch (e) {
      flash(false, e?.message || 'Không tải được nhật ký kiểm toán.')
    } finally {
      setLoading(false)
    }
  }, [entityType, actionFilter, actorFilter, searchQ, page, pageSize, flash])

  useEffect(() => {
    loadList(page)
  }, [page, pageSize, entityType, actionFilter, loadList])

  useEffect(() => {
    if (!selectedId) {
      setSelectedDetail(null)
      return
    }
    let alive = true
    setDetailLoading(true)
    api.auditTrail.diff(selectedId)
      .then((res) => {
        if (alive) setSelectedDetail(res)
      })
      .catch((e) => {
        if (alive) flash(false, e?.message || 'Không tải được chi tiết diff.')
      })
      .finally(() => {
        if (alive) setDetailLoading(false)
      })
    return () => { alive = false }
  }, [selectedId, flash])

  const handleOpenRestorePreview = async (entryId) => {
    setRestoreBusy(true)
    try {
      const res = await api.auditTrail.restorePreview(entryId)
      setRestorePreview(res)
    } catch (e) {
      flash(false, e?.message || 'Không tạo được bản xem trước khôi phục.')
    } finally {
      setRestoreBusy(false)
    }
  }

  const totalPages = Math.max(1, Math.ceil((listData?.total || 0) / pageSize))

  const exportRows = useMemo(
    () =>
      (listData?.items || []).map((r) => ({
        MaAudit: r.entryCode,
        DoiTuong: r.entityType,
        MaChungTu: r.entityCode,
        HanhDong: r.action,
        NguoiThaoTac: r.actor,
        VaiTro: r.actorRole,
        SoTruongDoi: r.changedFieldsCount,
        DienGiai: r.reason || '',
        ThoiDiem: fmtDateTime(r.createdAtUtc)
      })),
    [listData]
  )

  useVinaPageExport({
    title: 'Thanh tra Nhật ký Kiểm toán & Field Diff',
    onExportExcel: async () => {
      await exportTableXlsx({
        title: 'Nhật ký Kiểm toán cấp trường (Audit Trail)',
        subtitle: `Tổng số: ${listData?.total || 0} bản ghi`,
        fileName: 'NhatKyKiemToan_AuditTrail.xlsx',
        rows: exportRows
      })
    },
    onExportPdf: async () => {
      await exportTablePdf({
        title: 'Báo cáo Nhật ký Kiểm toán Hệ thống WMS',
        subtitle: `Trang ${page}/${totalPages} · Tổng ${listData?.total || 0} bản ghi`,
        fileName: 'NhatKyKiemToan_AuditTrail.pdf',
        rows: exportRows
      })
    }
  })

  const kpis = [
    {
      label: 'Tổng bản ghi Audit',
      value: fmtNum(listData?.summary?.totalEntries ?? listData?.total ?? 0),
      sub: 'Lưu vết bất biến Before/After',
      tone: 'brand'
    },
    {
      label: 'Tổng trường biến động',
      value: fmtNum(listData?.summary?.totalChangedFields ?? 0),
      sub: 'Cấp trường (Field-Level Diff)',
      tone: 'ok'
    },
    {
      label: 'Phân loại đối tượng',
      value: fmtNum((listData?.summary?.distinctEntityTypes || []).length),
      sub: (listData?.summary?.distinctEntityTypes || []).join(', ') || 'StockDoc, InvBalanceLot...',
      tone: 'info'
    },
    {
      label: 'Trang hiện tại',
      value: `${page} / ${totalPages}`,
      sub: `Hiển thị ${(listData?.items || []).length} / ${listData?.total || 0} dòng`,
      tone: 'neutral'
    }
  ]

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
      {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}

      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header">
          <div>
            <h2 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <History size={19} color="#00703c" />
              <span>Thanh tra Nhật ký Kiểm toán &amp; Field-Level Diff</span>
            </h2>
            <div className="muted">
              Đối chiếu giá trị Trước / Sau từng trường dữ liệu trên chứng từ kho, tồn kho lô, ma trận duyệt và xem trước khôi phục (Dry-Run).
            </div>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            <Link to="/genealogy" className="btn ghost sm">
              <GitBranch size={14} /> Phả hệ Lô hàng
            </Link>
            <button type="button" className="btn ghost sm" onClick={() => loadList(page)} disabled={loading}>
              <RefreshCw size={14} /> Làm mới
            </button>
          </div>
        </div>

        <form
          onSubmit={(e) => {
            e.preventDefault()
            setPage(1)
            loadList(1)
          }}
          className="filter-bar"
          style={{ marginBottom: 0 }}
        >
          <div className="f-item" style={{ flex: 2, minWidth: 190 }}>
            <label>Từ khóa (Mã phiếu, Lô, Diễn giải, Trường)</label>
            <input
              type="text"
              value={searchQ}
              onChange={(e) => setSearchQ(e.target.value)}
              placeholder="Tìm PN260801-001, LOT-2607-A1..."
              style={{ fontSize: 16 }}
            />
          </div>
          <div className="f-item">
            <label>Loại đối tượng</label>
            <select
              value={entityType}
              onChange={(e) => {
                setEntityType(e.target.value)
                setPage(1)
              }}
              style={{ fontSize: 16 }}
            >
              <option value="ALL">Tất cả đối tượng</option>
              <option value="StockDoc">StockDoc (Phiếu kho)</option>
              <option value="InvBalanceLot">InvBalanceLot (Tồn kho Lô)</option>
              <option value="RecallCampaign">RecallCampaign (Thu hồi)</option>
              <option value="ApprovalInstance">ApprovalInstance (Phê duyệt)</option>
              <option value="WmsPutawayTask">WmsPutawayTask (Cất kệ)</option>
              <option value="Product">Product (Hàng hóa)</option>
            </select>
          </div>
          <div className="f-item">
            <label>Hành động</label>
            <select
              value={actionFilter}
              onChange={(e) => {
                setActionFilter(e.target.value)
                setPage(1)
              }}
              style={{ fontSize: 16 }}
            >
              <option value="ALL">Tất cả hành động</option>
              <option value="CREATE">CREATE</option>
              <option value="UPDATE">UPDATE</option>
              <option value="POST">POST</option>
              <option value="APPROVE">APPROVE</option>
              <option value="QUARANTINE">QUARANTINE</option>
              <option value="ADJUST">ADJUST</option>
            </select>
          </div>
          <div className="f-item">
            <label>Người thao tác</label>
            <input
              type="text"
              value={actorFilter}
              onChange={(e) => setActorFilter(e.target.value)}
              placeholder="Email / tài khoản..."
              style={{ fontSize: 16 }}
            />
          </div>
          <button type="submit" className="btn" disabled={loading}>
            <Search size={15} /> Lọc Audit
          </button>
        </form>
      </div>

      <VinaKpiStrip items={kpis} />

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(330px, 1fr))', gap: 16, alignItems: 'start' }}>
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title">Danh sách Biến động ({listData?.total || 0})</h3>
              <div className="muted">Trang {page} / {totalPages} · Tổng {listData?.total || 0} bản ghi</div>
            </div>
            <select
              value={pageSize}
              onChange={(e) => {
                setPageSize(Number(e.target.value))
                setPage(1)
              }}
              style={{ width: 'auto', fontSize: 13 }}
              aria-label="Số dòng mỗi trang"
            >
              <option value={15}>15 dòng/trang</option>
              <option value={25}>25 dòng/trang</option>
              <option value={50}>50 dòng/trang</option>
            </select>
          </div>

          {loading ? (
            <VinaSkeletonTable rows={6} cols={4} />
          ) : (listData?.items || []).length === 0 ? (
            <VinaEmptyState title="Không có bản ghi phù hợp" description="Thử xóa bộ lọc để xem toàn bộ lịch sử kiểm toán." />
          ) : (
            <>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Mã Audit / Đối tượng</th>
                      <th>Hành động</th>
                      <th>Người thao tác</th>
                      <th style={{ textAlign: 'right' }}>Trường đổi</th>
                    </tr>
                  </thead>
                  <tbody>
                    {listData.items.map((r) => {
                      const active = r.id === selectedId
                      return (
                        <tr
                          key={r.id}
                          onClick={() => setSelectedId(r.id)}
                          style={{
                            cursor: 'pointer',
                            background: active ? '#ecfdf5' : undefined
                          }}
                        >
                          <td>
                            <div className="mono" style={{ fontWeight: 700, color: '#0f172a' }}>{r.entryCode}</div>
                            <div style={{ fontSize: 11.5, color: '#475569' }}>
                              <span className="badge secondary">{r.entityType}</span> <b className="mono">{r.entityCode}</b>
                            </div>
                          </td>
                          <td>
                            <span className={ACTION_BADGE[r.action] || 'badge secondary'}>{r.action}</span>
                          </td>
                          <td>
                            <div style={{ fontWeight: 600 }}>{r.actor}</div>
                            <div className="muted" style={{ fontSize: 11 }}>{fmtDateTime(r.createdAtUtc)}</div>
                          </td>
                          <td style={{ textAlign: 'right' }} className="tnum">
                            <span className="badge info">{r.changedFieldsCount}</span>
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>

              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: 12, flexWrap: 'wrap', gap: 8 }}>
                <span className="muted">Trang {page} / {totalPages} · Tổng {listData?.total || 0} bản ghi</span>
                <div style={{ display: 'flex', gap: 6 }}>
                  <button type="button" className="btn ghost xs" disabled={page <= 1} onClick={() => setPage((p) => Math.max(1, p - 1))}>
                    Trước
                  </button>
                  <button type="button" className="btn ghost xs" disabled={page >= totalPages} onClick={() => setPage((p) => Math.min(totalPages, p + 1))}>
                    Sau
                  </button>
                </div>
              </div>
            </>
          )}
        </div>

        <AuditDiffViewer
          entry={selectedDetail}
          loading={detailLoading}
          restoreBusy={restoreBusy}
          onOpenRestorePreview={handleOpenRestorePreview}
        />
      </div>

      {restorePreview && (
        <Modal
          title={`Xem trước Khôi phục (Dry-Run) · ${restorePreview.entryCode}`}
          onClose={() => setRestorePreview(null)}
          footer={
            <button type="button" className="btn gray sm" onClick={() => setRestorePreview(null)}>
              Đóng xem trước
            </button>
          }
        >
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div style={{ background: '#f0f9ff', border: '1px solid #bae6fd', borderRadius: 10, padding: '10px 12px', fontSize: 12.5, color: '#0369a1', display: 'flex', gap: 8, alignItems: 'flex-start' }}>
              <ShieldCheck size={16} style={{ flexShrink: 0, marginTop: 2 }} />
              <div>
                <strong>Chế độ Dry-Run an toàn (Không ghi đè DB):</strong> Đối chiếu trạng thái sống hiện tại của{' '}
                <span className="mono">{restorePreview.entityType} / {restorePreview.entityCode}</span> với ảnh chụp trước thay đổi.
              </div>
            </div>

            {(restorePreview.warnings || []).length > 0 && (
              <div style={{ background: '#fffbeb', border: '1px solid #fde68a', borderRadius: 10, padding: '10px 12px', fontSize: 12.5, color: '#92400e' }}>
                <div style={{ fontWeight: 700, display: 'flex', alignItems: 'center', gap: 6, marginBottom: 4 }}>
                  <AlertTriangle size={14} /> Lưu ý kiểm soát nghiệp vụ
                </div>
                <ul style={{ margin: 0, paddingLeft: 18 }}>
                  {restorePreview.warnings.map((w, idx) => <li key={idx}>{w}</li>)}
                </ul>
              </div>
            )}

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Trường</th>
                    <th>Giá trị hiện hành (Live)</th>
                    <th>Khôi phục về (Before)</th>
                    <th>Tác động</th>
                  </tr>
                </thead>
                <tbody>
                  {(restorePreview.restoreChanges || []).map((rc) => (
                    <tr key={rc.field}>
                      <td>
                        <div style={{ fontWeight: 700 }}>{rc.label}</div>
                        <div className="mono muted" style={{ fontSize: 11 }}>{rc.field}</div>
                      </td>
                      <td className="mono" style={{ fontSize: 12 }}>{formatScalar(rc.currentValue)}</td>
                      <td className="mono" style={{ fontSize: 12, fontWeight: rc.willChange ? 700 : 400, color: rc.willChange ? '#00703c' : undefined }}>
                        {formatScalar(rc.restoreToValue)}
                      </td>
                      <td>
                        {rc.willChange ? (
                          <span className="badge warning">Sẽ hoàn tác</span>
                        ) : (
                          <span className="badge secondary">Không đổi</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </Modal>
      )}
    </div>
  )
}
