import React, { useCallback, useEffect, useMemo, useState } from 'react'
import {
  AlertTriangle,
  Boxes,
  CheckCircle2,
  ClipboardCheck,
  Clock,
  Eye,
  EyeOff,
  History,
  RefreshCw,
  ShieldCheck,
  X,
} from 'lucide-react'
import { apiFetch, qs } from '../api'
import VarianceReconcileDrawer from '../components/VarianceReconcileDrawer'
import {
  VinaAuditDiffDrawer,
  VinaEmptyState,
  VinaFloatingBulkBar,
  VinaKpiStrip,
  VinaListToolbar,
  VinaSavedViewsBar,
  VinaSkeletonTable,
} from '../vinacore-ui/index.js'

const AUDIT_FIELD_LABELS = {
  binCode: 'Vị trí Bin/Rack',
  sku: 'Mã SKU',
  bookQty: 'Tồn sổ sách',
  blindCountedQty: 'SL kiểm kê mù',
  varianceQty: 'Chênh lệch SL',
  varianceValue: 'Giá trị chênh lệch (VNĐ)',
  status: 'Trạng thái',
  countedBy: 'Thủ kho kiểm đếm',
  approvedBy: 'Người phê duyệt',
}

const DEFAULT_VIEWS = [
  { id: 'fefo_urgent', name: 'Cảnh báo HSD < 30 ngày', filters: { expiringOnly: true, abcClass: 'ALL', statusFilter: 'ALL' } },
  { id: 'abc_a', name: 'Hàng nhóm A (Quay vòng nhanh)', filters: { expiringOnly: false, abcClass: 'A', statusFilter: 'ALL' } },
  { id: 'pending_blind', name: 'Chờ kiểm kê mù', filters: { expiringOnly: false, abcClass: 'ALL', statusFilter: 'PENDING_COUNT' } },
  { id: 'need_approve', name: 'Có chênh lệch chờ duyệt', filters: { expiringOnly: false, abcClass: 'ALL', statusFilter: 'COUNTED_VARIANCE' } },
]

function fmtNum(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN')
}

function fmtMoney(n) {
  const v = Number(n) || 0
  return `${v.toLocaleString('vi-VN')} đ`
}

function fmtDateTime(s) {
  if (!s) return '—'
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? String(s) : d.toLocaleString('vi-VN')
}

function statusMeta(status) {
  switch (status) {
    case 'PENDING_COUNT':
      return { label: 'Chờ kiểm kê mù', bg: '#eff6ff', fg: '#1d4ed8', bd: '#bfdbfe' }
    case 'COUNTED_VARIANCE':
      return { label: 'Lệch · Chờ duyệt', bg: '#fef2f2', fg: '#b91c1c', bd: '#fecaca' }
    case 'COUNTED_MATCH':
      return { label: 'Khớp 100%', bg: '#f0fdf4', fg: '#15803d', bd: '#bbf7d0' }
    case 'APPROVED':
      return { label: 'Đã chốt sổ', bg: '#f1f5f9', fg: '#334155', bd: '#cbd5e1' }
    default:
      return { label: status || '—', bg: '#f8fafc', fg: '#475569', bd: '#e2e8f0' }
  }
}

export default function CycleCountFefoPage() {
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [flash, setFlash] = useState(null)

  // Blind mode masks bookQty for uncounted bins so counters cannot copy system stock
  const [blindMode, setBlindMode] = useState(true)

  // Filters
  const [searchQ, setSearchQ] = useState('')
  const [abcClass, setAbcClass] = useState('ALL')
  const [statusFilter, setStatusFilter] = useState('ALL')
  const [expiringOnly, setExpiringOnly] = useState(false)

  // Data
  const [bins, setBins] = useState([])
  const [audits, setAudits] = useState([])
  const [summary, setSummary] = useState({
    totalBins: 0,
    expiringUnder30Count: 0,
    pendingCount: 0,
    varianceCount: 0,
    approvedCount: 0,
    netVarianceValue: 0,
    absVarianceValue: 0,
    classACount: 0,
    classBCount: 0,
    classCCount: 0,
  })

  // Bulk selection
  const [selectedIds, setSelectedIds] = useState([])

  // Blind Count Modal
  const [countTarget, setCountTarget] = useState(null)
  const [countDraft, setCountDraft] = useState({ countedQty: '', counterName: 'thukho.ca1', note: '' })

  // Audit Diff Drawer
  const [auditDrawer, setAuditDrawer] = useState({
    open: false,
    title: 'Nhật ký Kiểm kê mù & Phê duyệt Chênh lệch',
    subtitle: '',
    entries: [],
  })
  const [reconcileDrawer, setReconcileDrawer] = useState({ open: false, focusBin: null })

  const notify = (ok, text) => {
    setFlash({ ok, text })
    window.setTimeout(() => {
      setFlash((cur) => (cur?.text === text ? null : cur))
    }, 6000)
  }

  const loadBins = useCallback(async () => {
    setLoading(true)
    try {
      const data = await apiFetch(
        `/cycle-count-fefo/bins${qs({
          q: searchQ,
          abcClass: abcClass !== 'ALL' ? abcClass : '',
          status: statusFilter !== 'ALL' ? statusFilter : '',
          expiringOnly: expiringOnly ? 'true' : '',
        })}`
      )
      setBins(data?.items || [])
      setAudits(data?.audits || [])
      if (data?.summary) setSummary(data.summary)
    } catch (e) {
      notify(false, e?.message || 'Không tải được danh sách vị trí FEFO & kiểm kê ABC.')
    } finally {
      setLoading(false)
    }
  }, [searchQ, abcClass, statusFilter, expiringOnly])

  useEffect(() => {
    loadBins()
  }, [loadBins])

  const openAuditDrawer = (title, subtitle, list) => {
    const entries = (list && list.length > 0 ? list : audits).map((a) => ({
      id: a.id,
      actionLabel: `${a.auditCode} · ${a.actionType === 'APPROVE_ADJUSTMENT' ? 'Phê duyệt điều chỉnh' : 'Kiểm kê mù'} (${a.binCode})`,
      actor: a.actor,
      actorRole: a.actionType === 'APPROVE_ADJUSTMENT' ? 'Quản đốc Kho' : 'Thủ kho',
      timestamp: a.createdAtUtc,
      note: a.note,
      before: a.before,
      after: a.after,
    }))
    setAuditDrawer({ open: true, title, subtitle, entries })
  }

  const openBlindCountModal = (bin) => {
    setCountTarget(bin)
    setCountDraft({
      countedQty: bin.blindCountedQty !== null && bin.blindCountedQty !== undefined ? String(bin.blindCountedQty) : '',
      counterName: bin.lastCountedBy || 'thukho.ca1',
      note: '',
    })
  }

  const handleSubmitBlindCount = async (e) => {
    e.preventDefault()
    if (!countTarget) return
    const qty = Number(countDraft.countedQty)
    if (!Number.isFinite(qty) || qty < 0) {
      notify(false, 'Vui lòng nhập số lượng thực đếm hợp lệ (>= 0).')
      return
    }
    setBusy(true)
    try {
      const res = await apiFetch(`/cycle-count-fefo/bins/${encodeURIComponent(countTarget.id)}/submit-blind-count`, {
        method: 'POST',
        body: {
          countedQty: Math.round(qty),
          counterName: countDraft.counterName.trim(),
          note: countDraft.note.trim(),
        },
      })
      const b = res.bin
      setCountTarget(null)
      notify(
        true,
        `Đã ghi nhận kiểm kê mù ${b.binCode}: thực đếm ${fmtNum(b.blindCountedQty)} (chênh lệch ${b.varianceQty > 0 ? '+' : ''}${fmtNum(b.varianceQty)}, giá trị ${fmtMoney(b.varianceValue)}).`
      )
      await loadBins()
      if (res?.audit) {
        openAuditDrawer(`Audit Diff Kiểm kê mù · ${b.binCode}`, `${b.sku} · ${b.productName}`, [res.audit])
      }
    } catch (err) {
      notify(false, err?.message || 'Ghi nhận kiểm kê mù thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleBatchApprove = async (idsToApprove = selectedIds) => {
    const validIds = idsToApprove.filter((id) => {
      const row = bins.find((b) => b.id === id)
      return row && row.status !== 'APPROVED'
    })
    if (validIds.length === 0) {
      notify(false, 'Vui lòng chọn các vị trí Bin/Rack có kết quả kiểm kê chưa chốt sổ.')
      return
    }
    setBusy(true)
    try {
      const res = await apiFetch('/cycle-count-fefo/bins/batch-approve', {
        method: 'POST',
        body: {
          ids: validIds,
          note: `Phê duyệt hàng loạt ${validIds.length} vị trí kiểm kê ABC & FEFO`,
        },
      })
      setSelectedIds([])
      notify(true, `Đã phê duyệt & chốt sổ điều chỉnh tồn kho cho ${res.approvedCount} vị trí Bin/Rack.`)
      await loadBins()
      if (res?.audits?.length) {
        openAuditDrawer('Nhật ký Phê duyệt Chênh lệch Hàng loạt', `${res.approvedCount} vị trí vừa chốt sổ`, res.audits)
      }
    } catch (err) {
      notify(false, err?.message || 'Phê duyệt hàng loạt thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const kpiItems = useMemo(
    () => [
      {
        key: 'expiring',
        label: 'Lô FEFO sắp hết hạn (< 30 ngày)',
        value: fmtNum(summary.expiringUnder30Count),
        delta: 'Ưu tiên xuất trước',
        deltaType: summary.expiringUnder30Count > 0 ? 'down' : 'up',
        tone: summary.expiringUnder30Count > 0 ? 'danger' : 'success',
        icon: <Clock size={16} />,
        onClick: () => setExpiringOnly((v) => !v),
      },
      {
        key: 'pending',
        label: 'Bin chờ kiểm kê mù ABC',
        value: fmtNum(summary.pendingCount),
        subtext: `A: ${summary.classACount} · B: ${summary.classBCount} · C: ${summary.classCCount}`,
        tone: 'brand',
        icon: <Boxes size={16} />,
        onClick: () => {
          setExpiringOnly(false)
          setStatusFilter('PENDING_COUNT')
        },
      },
      {
        key: 'variance',
        label: 'Vị trí lệch chờ phê duyệt',
        value: fmtNum(summary.varianceCount),
        delta: fmtMoney(summary.netVarianceValue),
        deltaType: summary.netVarianceValue < 0 ? 'down' : 'up',
        tone: summary.varianceCount > 0 ? 'warning' : 'success',
        icon: <AlertTriangle size={16} />,
        onClick: () => {
          setExpiringOnly(false)
          setStatusFilter('COUNTED_VARIANCE')
        },
      },
      {
        key: 'approved',
        label: 'Đã chốt sổ kỳ kiểm kê',
        value: `${summary.approvedCount} / ${summary.totalBins}`,
        delta: 'Audit Diff đầy đủ',
        deltaType: 'up',
        tone: 'success',
        icon: <ShieldCheck size={16} />,
        onClick: () => {
          setExpiringOnly(false)
          setStatusFilter('APPROVED')
        },
      },
    ],
    [summary]
  )

  const currentFilters = useMemo(
    () => ({ q: searchQ, abcClass, statusFilter, expiringOnly }),
    [searchQ, abcClass, statusFilter, expiringOnly]
  )

  const applySavedView = (filters) => {
    if (!filters || Object.keys(filters).length === 0) {
      setSearchQ('')
      setAbcClass('ALL')
      setStatusFilter('ALL')
      setExpiringOnly(false)
      return
    }
    if (filters.q !== undefined) setSearchQ(filters.q)
    if (filters.abcClass !== undefined) setAbcClass(filters.abcClass)
    if (filters.statusFilter !== undefined) setStatusFilter(filters.statusFilter)
    if (filters.expiringOnly !== undefined) setExpiringOnly(Boolean(filters.expiringOnly))
  }

  const toggleSelect = (id) => {
    setSelectedIds((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]))
  }

  const approvableBins = useMemo(() => bins.filter((b) => b.status !== 'APPROVED'), [bins])

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14, paddingBottom: 68 }}>
      {/* Header Banner */}
      <div
        className="card"
        style={{
          marginBottom: 0,
          display: 'flex',
          flexWrap: 'wrap',
          justifyContent: 'space-between',
          alignItems: 'center',
          gap: 12,
        }}
      >
        <div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <span
              style={{
                fontSize: 12,
                fontWeight: 700,
                padding: '3px 10px',
                borderRadius: 999,
                background: '#ecfdf5',
                color: '#047857',
                border: '1px solid #a7f3d0',
              }}
            >
              ABC Blind Cycle Count · FEFO
            </span>
            <h2 style={{ margin: 0, fontSize: 18, fontWeight: 700, color: '#0f172a' }}>
              Kiểm kê mù ABC &amp; Xuất kho FEFO theo Hạn dùng
            </h2>
          </div>
          <p className="muted" style={{ margin: '4px 0 0', fontSize: 13 }}>
            Danh sách Bin/Rack tự động sắp xếp theo thứ tự FEFO (Hết hạn trước xuất trước), hỗ trợ ẩn tồn sổ sách khi kiểm kê mù và duyệt chênh lệch hàng loạt có Audit Diff.
          </p>
        </div>

        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
          <button
            type="button"
            className={`btn sm ${blindMode ? '' : 'ghost'}`}
            style={blindMode ? { background: '#0f172a', color: '#fff', borderColor: '#0f172a' } : undefined}
            onClick={() => setBlindMode((v) => !v)}
            title="Bật chế độ kiểm kê mù để ẩn cột Tồn sổ sách với các Bin chưa đếm"
          >
            {blindMode ? <EyeOff size={15} /> : <Eye size={15} />}
            {blindMode ? 'Đang ẩn tồn sổ sách (Mù)' : 'Hiện đầy đủ tồn sổ sách'}
          </button>
          <button
            type="button"
            className="btn ghost sm"
            onClick={() => setReconcileDrawer({ open: true, focusBin: null })}
          >
            <AlertTriangle size={15} /> Đối soát Chênh lệch ({summary.varianceCount})
          </button>
          <button
            type="button"
            className="btn ghost sm"
            onClick={() => openAuditDrawer('Nhật ký Kiểm kê mù & Phê duyệt FEFO', `${audits.length} giao dịch gần nhất`, audits)}
          >
            <History size={15} /> Audit Diff ({audits.length})
          </button>
        </div>
      </div>

      {flash && (
        <div className={`flash ${flash.ok ? 'ok' : 'err'}`} role="status" style={{ marginBottom: 0 }}>
          <span>{flash.text}</span>
          <button type="button" className="btn xs gray" onClick={() => setFlash(null)} aria-label="Đóng thông báo">
            <X size={13} />
          </button>
        </div>
      )}

      {/* KPI Strip */}
      <VinaKpiStrip items={kpiItems} loading={loading && bins.length === 0} />

      {/* Saved Views Bar */}
      <VinaSavedViewsBar
        appCode="miniwms"
        screenKey="cycle_count_fefo"
        currentFilters={currentFilters}
        defaultViews={DEFAULT_VIEWS}
        onApplyView={applySavedView}
        onResetFilters={() => applySavedView({})}
        apiBaseUrl="/api/v1/saved-views"
      />

      {/* Toolbar */}
      <VinaListToolbar
        searchValue={searchQ}
        onSearchChange={setSearchQ}
        searchPlaceholder="Tìm vị trí Bin (Khu A-01-01), SKU, tên vật tư, số lô..."
        filters={[
          { key: 'ALL', label: 'Tất cả ABC', active: abcClass === 'ALL', onClick: () => setAbcClass('ALL') },
          { key: 'A', label: 'Nhóm A', count: summary.classACount, active: abcClass === 'A', onClick: () => setAbcClass('A') },
          { key: 'B', label: 'Nhóm B', count: summary.classBCount, active: abcClass === 'B', onClick: () => setAbcClass('B') },
          { key: 'C', label: 'Nhóm C', count: summary.classCCount, active: abcClass === 'C', onClick: () => setAbcClass('C') },
          { key: 'EXP30', label: 'HSD < 30 ngày', count: summary.expiringUnder30Count, active: expiringOnly, onClick: () => setExpiringOnly((v) => !v) },
        ]}
        extra={
          <div style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
            <select
              aria-label="Lọc trạng thái kiểm kê"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              style={{ fontSize: 13.5, padding: '6px 10px', borderRadius: 8, border: '1px solid #cbd5e1', background: '#fff' }}
            >
              <option value="ALL">Mọi trạng thái</option>
              <option value="PENDING_COUNT">Chờ kiểm kê mù</option>
              <option value="COUNTED_VARIANCE">Có chênh lệch chờ duyệt</option>
              <option value="COUNTED_MATCH">Khớp 100%</option>
              <option value="APPROVED">Đã chốt sổ</option>
            </select>
            <button type="button" className="btn ghost sm" onClick={loadBins} disabled={loading} title="Tải lại">
              <RefreshCw size={14} />
            </button>
          </div>
        }
      />

      {/* FEFO Bin Picking & Blind Cycle Count Table */}
      <div className="card" style={{ marginBottom: 0 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10, flexWrap: 'wrap', gap: 8 }}>
          <strong style={{ fontSize: 15, color: '#0f172a' }}>
            Hàng đợi Vị trí Bin/Rack theo FEFO ({bins.length} vị trí — sắp xếp Hạn dùng tăng dần)
          </strong>
          <span className="muted" style={{ fontSize: 12.5 }}>
            Tích chọn các vị trí đã kiểm kê để dùng thanh nổi Phê duyệt điều chỉnh hàng loạt.
          </span>
        </div>

        {loading ? (
          <VinaSkeletonTable rows={8} columns={9} />
        ) : bins.length === 0 ? (
          <VinaEmptyState
            title="Không có vị trí Bin/Rack khớp bộ lọc"
            description="Thử đặt lại bộ lọc ABC hoặc tắt chế độ chỉ hiện hàng sắp hết hạn."
            action={{ label: 'Đặt lại bộ lọc', onClick: () => applySavedView({}) }}
          />
        ) : (
          <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
            <table className="tbl" style={{ width: '100%', minWidth: 1020 }}>
              <thead>
                <tr>
                  <th style={{ width: 38 }}>
                    <input
                      type="checkbox"
                      aria-label="Chọn tất cả Bin có thể phê duyệt"
                      checked={approvableBins.length > 0 && selectedIds.length === approvableBins.length}
                      onChange={(e) => setSelectedIds(e.target.checked ? approvableBins.map((b) => b.id) : [])}
                    />
                  </th>
                  <th>FEFO</th>
                  <th>Vị trí Bin &amp; Kho</th>
                  <th>ABC</th>
                  <th>Hàng hóa &amp; Lô</th>
                  <th>Hạn dùng (FEFO)</th>
                  <th>Tồn sổ sách</th>
                  <th>Thực đếm mù</th>
                  <th>Chênh lệch</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {bins.map((b) => {
                  const st = statusMeta(b.status)
                  const isApproved = b.status === 'APPROVED'
                  const isChecked = selectedIds.includes(b.id)
                  const hideBook = blindMode && b.status === 'PENDING_COUNT'
                  const expTone =
                    b.daysToExpiry <= 15
                      ? { bg: '#fef2f2', fg: '#b91c1c', bd: '#fecaca', txt: `Khẩn · còn ${b.daysToExpiry} ngày` }
                      : b.daysToExpiry <= 30
                        ? { bg: '#fffbeb', fg: '#b45309', bd: '#fde68a', txt: `Cảnh báo · còn ${b.daysToExpiry} ngày` }
                        : { bg: '#f0fdf4', fg: '#15803d', bd: '#bbf7d0', txt: `Còn ${b.daysToExpiry} ngày` }
                  const abcTone =
                    b.abcClass === 'A'
                      ? { bg: '#fef2f2', fg: '#b91c1c' }
                      : b.abcClass === 'B'
                        ? { bg: '#eff6ff', fg: '#1d4ed8' }
                        : { bg: '#f1f5f9', fg: '#475569' }

                  return (
                    <tr key={b.id} style={b.isExpiringSoon ? { background: '#fffbeb44' } : undefined}>
                      <td>
                        <input
                          type="checkbox"
                          disabled={isApproved}
                          checked={isChecked}
                          onChange={() => toggleSelect(b.id)}
                          aria-label={`Chọn vị trí ${b.binCode}`}
                        />
                      </td>
                      <td className="mono tabular-nums" style={{ fontWeight: 700, color: '#047857' }}>
                        #{b.fefoRank}
                      </td>
                      <td>
                        <div className="mono" style={{ fontWeight: 700, color: '#0f172a' }}>{b.binCode}</div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{b.warehouseName}</div>
                      </td>
                      <td>
                        <span
                          style={{
                            display: 'inline-block',
                            fontWeight: 700,
                            fontSize: 12,
                            padding: '2px 8px',
                            borderRadius: 6,
                            background: abcTone.bg,
                            color: abcTone.fg,
                          }}
                        >
                          {b.abcClass}
                        </span>
                      </td>
                      <td>
                        <div style={{ fontWeight: 600, color: '#0f172a' }}>{b.productName}</div>
                        <div className="mono muted" style={{ fontSize: 11.5 }}>
                          {b.sku} · Lô {b.lotNo}
                        </div>
                      </td>
                      <td style={{ whiteSpace: 'nowrap' }}>
                        <div className="mono" style={{ fontSize: 12.5, fontWeight: 600 }}>{b.expiryDate}</div>
                        <span
                          className="tabular-nums"
                          style={{
                            display: 'inline-block',
                            marginTop: 2,
                            fontSize: 11,
                            fontWeight: 700,
                            padding: '1px 7px',
                            borderRadius: 999,
                            background: expTone.bg,
                            color: expTone.fg,
                            border: `1px solid ${expTone.bd}`,
                          }}
                        >
                          {expTone.txt}
                        </span>
                      </td>
                      <td className="tabular-nums" style={{ fontWeight: 600 }}>
                        {hideBook ? (
                          <span className="muted" title="Ẩn trong chế độ Kiểm kê mù">•••• (Ẩn)</span>
                        ) : (
                          fmtNum(b.bookQty)
                        )}
                      </td>
                      <td className="tabular-nums" style={{ fontWeight: 700 }}>
                        {b.blindCountedQty !== null && b.blindCountedQty !== undefined ? fmtNum(b.blindCountedQty) : '—'}
                      </td>
                      <td className="tabular-nums" style={{ whiteSpace: 'nowrap' }}>
                        {b.blindCountedQty === null || b.blindCountedQty === undefined ? (
                          <span className="muted">—</span>
                        ) : (
                          <div>
                            <strong style={{ color: b.varianceQty === 0 ? '#15803d' : b.varianceQty < 0 ? '#b91c1c' : '#b45309' }}>
                              {b.varianceQty > 0 ? `+${fmtNum(b.varianceQty)}` : fmtNum(b.varianceQty)}
                            </strong>
                            <div className="muted" style={{ fontSize: 11 }}>{fmtMoney(b.varianceValue)}</div>
                          </div>
                        )}
                      </td>
                      <td>
                        <span
                          style={{
                            display: 'inline-block',
                            fontSize: 11.5,
                            fontWeight: 700,
                            padding: '2px 8px',
                            borderRadius: 999,
                            background: st.bg,
                            color: st.fg,
                            border: `1px solid ${st.bd}`,
                            whiteSpace: 'nowrap',
                          }}
                        >
                          {st.label}
                        </span>
                      </td>
                      <td style={{ whiteSpace: 'nowrap' }}>
                        <div style={{ display: 'flex', gap: 6 }}>
                          {!isApproved && (
                            <button
                              type="button"
                              className="btn xs"
                              style={{ background: '#00703c', color: '#fff', borderColor: '#00703c' }}
                              disabled={busy}
                              onClick={() => openBlindCountModal(b)}
                            >
                              <ClipboardCheck size={13} /> Kiểm kê mù
                            </button>
                          )}
                          {(b.status === 'COUNTED_VARIANCE' || b.status === 'COUNTED_MATCH') && (
                            <>
                              <button
                                type="button"
                                className="btn ghost xs"
                                disabled={busy}
                                onClick={() => setReconcileDrawer({ open: true, focusBin: b })}
                              >
                                Đối soát
                              </button>
                              <button
                                type="button"
                                className="btn ghost xs"
                                disabled={busy}
                                onClick={() => handleBatchApprove([b.id])}
                              >
                                <CheckCircle2 size={13} /> Duyệt
                              </button>
                            </>
                          )}
                          <button
                            type="button"
                            className="btn ghost xs"
                            onClick={() => {
                              const binAudits = audits.filter((a) => a.binId === b.id || a.binCode === b.binCode)
                              openAuditDrawer(`Audit Diff · ${b.binCode}`, `${b.sku} · ${b.productName}`, binAudits)
                            }}
                            title="Xem lịch sử Audit Diff"
                          >
                            <History size={13} />
                          </button>
                        </div>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Floating Bulk Action Bar */}
      <VinaFloatingBulkBar
        selectedCount={selectedIds.length}
        totalCount={approvableBins.length}
        unitLabel="vị trí Bin/Rack"
        onClearSelection={() => setSelectedIds([])}
        onSelectAll={() => setSelectedIds(approvableBins.map((b) => b.id))}
        actions={[
          {
            key: 'approve',
            label: 'Phê duyệt điều chỉnh hàng loạt',
            variant: 'primary',
            loading: busy,
            onClick: () => handleBatchApprove(selectedIds),
          },
        ]}
      />

      {/* Modal: Submit Blind Count */}
      {countTarget && (
        <div className="vc-modal-backdrop" role="dialog" aria-modal="true" aria-label="Ghi nhận Kiểm kê mù" onClick={() => setCountTarget(null)}>
          <div className="vc-modal" style={{ maxWidth: 500, width: 'calc(100vw - 24px)' }} onClick={(e) => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
              <div>
                <h3 style={{ margin: 0, fontSize: 16 }}>Kiểm kê mù · {countTarget.binCode}</h3>
                <div className="muted" style={{ fontSize: 12.5 }}>
                  {countTarget.sku} — {countTarget.productName} (Lô {countTarget.lotNo})
                </div>
              </div>
              <button type="button" className="btn xs ghost" onClick={() => setCountTarget(null)}>Đóng</button>
            </div>

            <div
              style={{
                background: '#f8fafc',
                border: '1px solid #e2e8f0',
                borderRadius: 8,
                padding: 10,
                fontSize: 12.5,
                marginBottom: 12,
              }}
            >
              Chế độ <strong>Kiểm kê mù (Blind Count)</strong> đang bảo vệ tính trung thực số liệu: tồn sổ sách chỉ được đối chiếu sau khi bạn xác nhận số đếm thực tế tại kệ.
            </div>

            <form onSubmit={handleSubmitBlindCount} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 13 }}>
                Số lượng thực đếm tại Bin {countTarget.binCode} *
                <input
                  type="number"
                  min={0}
                  required
                  autoFocus
                  value={countDraft.countedQty}
                  onChange={(e) => setCountDraft((d) => ({ ...d, countedQty: e.target.value }))}
                  placeholder="Nhập số lượng đếm thực tế..."
                  style={{ fontSize: 16, padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1' }}
                />
              </label>
              <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 13 }}>
                Nhân viên kiểm đếm
                <input
                  type="text"
                  value={countDraft.counterName}
                  onChange={(e) => setCountDraft((d) => ({ ...d, counterName: e.target.value }))}
                  style={{ fontSize: 16, padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1' }}
                />
              </label>
              <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 13 }}>
                Ghi chú kiểm kê
                <input
                  type="text"
                  value={countDraft.note}
                  onChange={(e) => setCountDraft((d) => ({ ...d, note: e.target.value }))}
                  placeholder="VD: Kiểm đếm thực tế kệ tầng 2, còn nguyên seal thùng..."
                  style={{ fontSize: 16, padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1' }}
                />
              </label>

              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 6 }}>
                <button type="button" className="btn ghost sm" onClick={() => setCountTarget(null)}>Hủy</button>
                <button type="submit" className="btn sm" style={{ background: '#00703c', color: '#fff', borderColor: '#00703c' }} disabled={busy}>
                  <ClipboardCheck size={14} /> {busy ? 'Đang đối soát...' : 'Ghi nhận & Đối soát chênh lệch'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Audit Diff Drawer */}
      <VinaAuditDiffDrawer
        open={auditDrawer.open}
        onClose={() => setAuditDrawer((d) => ({ ...d, open: false }))}
        title={auditDrawer.title}
        subtitle={auditDrawer.subtitle}
        entries={auditDrawer.entries}
        fieldLabels={AUDIT_FIELD_LABELS}
      />

      <VarianceReconcileDrawer
        open={reconcileDrawer.open}
        mode="fefo"
        fefoBins={bins}
        focusBin={reconcileDrawer.focusBin}
        onClose={() => setReconcileDrawer({ open: false, focusBin: null })}
        onSuccess={async (res) => {
          setReconcileDrawer({ open: false, focusBin: null })
          await loadBins()
          if (res?.audits?.length) {
            openAuditDrawer('Nhật ký Đối soát & Chốt sổ FEFO', `${res.approvedCount} vị trí vừa chốt sổ`, res.audits)
          }
        }}
        onOpenAuditDiff={() => {
          const target = reconcileDrawer.focusBin
          const list = target ? audits.filter((a) => a.binId === target.id || a.binCode === target.binCode) : audits
          openAuditDrawer(
            target ? `Audit Diff · ${target.binCode}` : 'Nhật ký Kiểm kê mù & Phê duyệt FEFO',
            target ? `${target.sku} · ${target.productName}` : `${audits.length} giao dịch gần nhất`,
            list
          )
        }}
      />
    </div>
  )
}
