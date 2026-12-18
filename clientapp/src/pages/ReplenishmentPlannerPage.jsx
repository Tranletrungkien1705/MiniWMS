import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  AlertTriangle,
  Boxes,
  CheckCircle2,
  PackagePlus,
  RefreshCw,
  ShieldCheck,
  TrendingUp
} from 'lucide-react'
import {
  api,
  exportTablePdf,
  exportTableXlsx,
  fmtMoney,
  fmtNum
} from '../api'
import { Flash } from '../components/UiKit'
import {
  VinaEmptyState,
  VinaFloatingBulkBar,
  VinaKpiStrip,
  VinaListToolbar,
  VinaSkeletonTable,
  useVinaPageExport
} from '../vinacore-ui/index.js'

function priorityMeta(p) {
  switch (String(p || '').toUpperCase()) {
    case 'CRITICAL': return { label: 'Khẩn cấp (Hết/Nguy cấp)', css: 'danger' }
    case 'HIGH': return { label: 'Dưới định mức Min', css: 'warning' }
    case 'MEDIUM': return { label: 'Cần bù về mức Tối ưu', css: 'info' }
    default: return { label: 'Đạt định mức', css: 'success' }
  }
}

export default function ReplenishmentPlannerPage() {
  const nav = useNavigate()
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [warehouses, setWarehouses] = useState([])
  const [warehouseId, setWarehouseId] = useState('')
  const [priority, setPriority] = useState('ALL')
  const [searchQ, setSearchQ] = useState('')
  const [items, setItems] = useState([])
  const [summary, setSummary] = useState({
    totalRows: 0,
    criticalCount: 0,
    belowMinCount: 0,
    needReplenishCount: 0,
    totalSuggestedQty: 0,
    totalEstimatedBudget: 0
  })

  const [qtyEdits, setQtyEdits] = useState({})
  const [selectedKeys, setSelectedKeys] = useState([])
  const [autoSubmitApproval, setAutoSubmitApproval] = useState(true)
  const [createdDoc, setCreatedDoc] = useState(null)

  const flash = useCallback((ok, text) => {
    setMsg({ ok, text })
    if (ok) window.setTimeout(() => setMsg((cur) => (cur?.text === text ? null : cur)), 6000)
  }, [])

  useEffect(() => {
    api.warehouses().then((r) => {
      const list = r.items || []
      setWarehouses(list)
    }).catch(() => {})
  }, [])

  const loadPlan = useCallback(async () => {
    setLoading(true)
    try {
      const res = await api.replenishment.plan({
        warehouseId: warehouseId || undefined,
        priority: priority !== 'ALL' ? priority : undefined,
        q: searchQ
      })
      const rows = res?.items || []
      setItems(rows)
      if (res?.summary) setSummary(res.summary)
      const map = {}
      rows.forEach((r) => {
        const k = `${r.warehouseId}_${r.productId}`
        map[k] = r.suggestedOrderQty
      })
      setQtyEdits(map)
      setSelectedKeys([])
    } catch (e) {
      flash(false, e?.message || 'Không tải được kế hoạch bổ sung tồn kho.')
    } finally {
      setLoading(false)
    }
  }, [warehouseId, priority, searchQ, flash])

  useEffect(() => {
    loadPlan()
  }, [loadPlan])

  const rowKey = (r) => `${r.warehouseId}_${r.productId}`

  const selectedSummary = useMemo(() => {
    const picked = items.filter((r) => selectedKeys.includes(rowKey(r)))
    let totalQty = 0
    let totalVal = 0
    for (const r of picked) {
      const q = Math.max(0, Number(qtyEdits[rowKey(r)] ?? r.suggestedOrderQty) || 0)
      totalQty += q
      totalVal += q * Number(r.costPrice || 0)
    }
    return { count: picked.length, totalQty, totalVal, picked }
  }, [items, selectedKeys, qtyEdits])

  const handleCreateReceiptDraft = async () => {
    const picked = selectedSummary.picked.filter((r) => (Number(qtyEdits[rowKey(r)] ?? r.suggestedOrderQty) || 0) > 0)
    if (picked.length === 0) {
      flash(false, 'Vui lòng tick chọn ít nhất 1 SKU có số lượng đề xuất > 0.')
      return
    }
    const targetWhId = Number(picked[0].warehouseId)
    const sameWhItems = picked.filter((r) => Number(r.warehouseId) === targetWhId)
    if (sameWhItems.length < picked.length) {
      flash(false, 'Vui lòng lọc hoặc chọn các mặt hàng trong cùng 1 kho để gom thành 1 Phiếu nhập kho.')
      return
    }

    setBusy(true)
    setCreatedDoc(null)
    try {
      const res = await api.replenishment.createReceiptDraft({
        warehouseId: targetWhId,
        note: `Phiếu nhập bổ sung định mức (${sameWhItems.length} SKU)`,
        submitForApproval: autoSubmitApproval,
        items: sameWhItems.map((r) => ({
          productId: r.productId,
          qty: Math.round(Number(qtyEdits[rowKey(r)] ?? r.suggestedOrderQty) || 1)
        }))
      })
      setCreatedDoc({ id: res.docId, code: res.docCode, approval: res.approval })
      flash(true, res?.msg || `Đã tạo phiếu nhập bổ sung ${res?.docCode}.`)
      await loadPlan()
    } catch (e) {
      flash(false, e?.message || 'Tạo phiếu nhập bổ sung thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const exportRows = useMemo(() => items.map((r) => ({
    'Kho': `${r.warehouseCode} · ${r.warehouseName}`,
    'Mã SKU': r.productCode,
    'Tên hàng hóa': r.productName,
    'Tồn thực tế': r.onHandQty,
    'Giữ chỗ': r.reservedQty,
    'Đang về (Nháp)': r.pendingInboundQty,
    'Khả dụng ròng': r.netAvailableQty,
    'Định mức Min': r.minStock,
    'Tối ưu': r.optimalStock,
    'SL đề xuất nhập': qtyEdits[rowKey(r)] ?? r.suggestedOrderQty,
    'Dự toán (VNĐ)': (Number(qtyEdits[rowKey(r)] ?? r.suggestedOrderQty) || 0) * Number(r.costPrice || 0),
    'Ưu tiên': priorityMeta(r.priority).label
  })), [items, qtyEdits])

  useVinaPageExport({
    title: 'Hoạch định Bổ sung Tồn kho (Replenishment)',
    onExportExcel: () => exportTableXlsx({
      title: 'Hoạch định Bổ sung Tồn kho (Replenishment)',
      subtitle: `Tổng số SKU cần theo dõi: ${items.length}`,
      fileName: 'hoach-dinh-bo-sung-ton-kho.xlsx',
      rows: exportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Hoạch định Bổ sung Tồn kho (Replenishment)',
      subtitle: `Tổng số SKU cần theo dõi: ${items.length}`,
      fileName: 'hoach-dinh-bo-sung-ton-kho.pdf',
      rows: exportRows
    })
  }, [exportRows, items.length])

  const kpiItems = useMemo(() => [
    {
      key: 'critical',
      label: 'Cảnh báo Khẩn cấp',
      value: fmtNum(summary.criticalCount),
      delta: 'Hết / < 50% Min',
      deltaType: summary.criticalCount > 0 ? 'down' : 'up',
      tone: summary.criticalCount > 0 ? 'danger' : 'success',
      icon: <AlertTriangle size={16} />,
      active: priority === 'CRITICAL',
      onClick: () => setPriority((p) => (p === 'CRITICAL' ? 'ALL' : 'CRITICAL'))
    },
    {
      key: 'below_min',
      label: 'SKU Dưới định mức Min',
      value: fmtNum(summary.belowMinCount),
      subtext: 'Cần lên đơn nhập bù',
      tone: summary.belowMinCount > 0 ? 'warning' : 'success',
      icon: <Boxes size={16} />,
      active: priority === 'BELOW_MIN',
      onClick: () => setPriority((p) => (p === 'BELOW_MIN' ? 'ALL' : 'BELOW_MIN'))
    },
    {
      key: 'qty',
      label: 'Tổng SL Đề xuất nhập',
      value: fmtNum(summary.totalSuggestedQty),
      subtext: `${summary.needReplenishCount} SKU cần bổ sung`,
      tone: 'brand',
      icon: <TrendingUp size={16} />,
      active: priority === 'ALL',
      onClick: () => setPriority('ALL')
    },
    {
      key: 'budget',
      label: 'Dự toán Ngân sách nhập',
      value: fmtMoney(summary.totalEstimatedBudget),
      subtext: 'Theo giá vốn bình quân',
      tone: 'info',
      icon: <ShieldCheck size={16} />
    }
  ], [summary, priority])

  const selectableItems = useMemo(() => items.filter((r) => (Number(qtyEdits[rowKey(r)] ?? r.suggestedOrderQty) || 0) > 0), [items, qtyEdits])

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14, paddingBottom: 68 }}>
      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header" style={{ marginBottom: 0, paddingBottom: 0, borderBottom: 'none' }}>
          <div>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
              <span className="badge primary">
                <PackagePlus size={13} /> Replenishment Planner
              </span>
              <h1 className="card-title">Hoạch định Bổ sung Tồn kho &amp; Tạo Phiếu Nhập tự động</h1>
            </div>
            <div className="muted" style={{ marginTop: 4 }}>
              Tự động đối chiếu Tồn thực tế, Giữ chỗ FEFO, Hàng đang về (Nháp) so với định mức Min / Tối ưu / Max để đề xuất SL nhập và trình duyệt Ma trận khi vượt 50M VNĐ.
            </div>
          </div>

          <div className="row">
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
              <input
                type="checkbox"
                checked={autoSubmitApproval}
                onChange={(e) => setAutoSubmitApproval(e.target.checked)}
              />
              <span>Tự trình duyệt Ma trận</span>
            </label>
            <button
              type="button"
              className="btn sm"
              disabled={busy || selectedSummary.count === 0}
              onClick={handleCreateReceiptDraft}
            >
              <PackagePlus size={14} /> Tạo Phiếu Nhập ({selectedSummary.count})
            </button>
          </div>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      {createdDoc && (
        <div className="flash ok" style={{ marginBottom: 0 }}>
          <span>
            <CheckCircle2 size={15} style={{ verticalAlign: -2, marginRight: 6 }} />
            Đã sinh Phiếu nhập bổ sung <b>{createdDoc.code}</b>
            {createdDoc.approval ? ` · Đã trình duyệt Ma trận #${createdDoc.approval.id} (${createdDoc.approval.currentStepRole})` : ''}.
          </span>
          <div className="row">
            <button type="button" className="btn xs" onClick={() => nav(`/inv-in/${createdDoc.id}`)}>
              Mở phiếu {createdDoc.code} →
            </button>
            {createdDoc.approval && (
              <button type="button" className="btn ghost xs" onClick={() => nav('/approval-matrix')}>
                Xem Hộp thư Duyệt
              </button>
            )}
          </div>
        </div>
      )}

      <VinaKpiStrip items={kpiItems} loading={loading && items.length === 0} />

      <div className="card" style={{ marginBottom: 0 }}>
        <VinaListToolbar
          searchValue={searchQ}
          onSearchChange={setSearchQ}
          searchPlaceholder="Tìm mã SKU, tên vật tư, nhóm hàng, kho..."
          filters={[
            { key: 'ALL', label: 'Tất cả cần bổ sung', active: priority === 'ALL', onClick: () => setPriority('ALL') },
            { key: 'CRITICAL', label: 'Khẩn cấp', count: summary.criticalCount, active: priority === 'CRITICAL', onClick: () => setPriority('CRITICAL') },
            { key: 'BELOW_MIN', label: 'Dưới Min', count: summary.belowMinCount, active: priority === 'BELOW_MIN', onClick: () => setPriority('BELOW_MIN') }
          ]}
          extra={
            <div className="row">
              <select
                aria-label="Lọc theo Kho"
                value={warehouseId}
                onChange={(e) => setWarehouseId(e.target.value)}
                style={{ width: 'auto', minWidth: 185 }}
              >
                <option value="">Tất cả kho</option>
                {warehouses.map((w) => (
                  <option key={w.id} value={w.id}>{w.code} · {w.name}</option>
                ))}
              </select>
              <button type="button" className="btn ghost sm" onClick={loadPlan} disabled={loading} title="Làm mới">
                <RefreshCw size={14} />
              </button>
            </div>
          }
        />

        {loading ? (
          <VinaSkeletonTable rows={7} columns={9} />
        ) : items.length === 0 ? (
          <VinaEmptyState
            title="Tồn kho đang ở mức an toàn"
            description="Không có SKU nào dưới định mức tối ưu theo bộ lọc hiện tại."
            action={{ label: 'Xem lại toàn bộ tồn kho', onClick: () => nav('/stock') }}
          />
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th style={{ width: 34 }}>
                    <input
                      type="checkbox"
                      aria-label="Chọn tất cả SKU cần nhập"
                      checked={selectableItems.length > 0 && selectedKeys.length === selectableItems.length}
                      onChange={(e) => setSelectedKeys(e.target.checked ? selectableItems.map(rowKey) : [])}
                    />
                  </th>
                  <th>Kho</th>
                  <th>Hàng hóa / SKU</th>
                  <th className="right">Tồn / Giữ chỗ</th>
                  <th className="right">Đang về</th>
                  <th className="right">Min / Tối ưu / Max</th>
                  <th>Mức ưu tiên</th>
                  <th className="right" style={{ width: 112 }}>SL Đề xuất</th>
                  <th className="right">Dự toán nhập</th>
                </tr>
              </thead>
              <tbody>
                {items.map((r) => {
                  const k = rowKey(r)
                  const pMeta = priorityMeta(r.priority)
                  const editQty = Number(qtyEdits[k] ?? r.suggestedOrderQty) || 0
                  const estVal = editQty * Number(r.costPrice || 0)
                  const over50m = estVal > 50_000_000
                  const isChecked = selectedKeys.includes(k)
                  return (
                    <tr key={k}>
                      <td>
                        <input
                          type="checkbox"
                          disabled={editQty <= 0}
                          checked={isChecked}
                          onChange={() => setSelectedKeys((prev) => prev.includes(k) ? prev.filter((x) => x !== k) : [...prev, k])}
                        />
                      </td>
                      <td className="mono">
                        <b>{r.warehouseCode}</b>
                        <div className="muted" style={{ fontSize: 11 }}>{r.warehouseName}</div>
                      </td>
                      <td>
                        <div style={{ fontWeight: 600 }}>{r.productName}</div>
                        <div className="mono muted" style={{ fontSize: 11.5 }}>{r.productCode} · {r.uom}</div>
                      </td>
                      <td className="right tnum">
                        <b>{fmtNum(r.onHandQty)}</b>
                        {r.reservedQty > 0 && <div className="muted" style={{ fontSize: 11 }}>Giữ: {fmtNum(r.reservedQty)}</div>}
                      </td>
                      <td className="right tnum">{fmtNum(r.pendingInboundQty)}</td>
                      <td className="right mono tnum">
                        {fmtNum(r.minStock)} / {fmtNum(r.optimalStock)} / {fmtNum(r.maxStock)}
                      </td>
                      <td>
                        <span className={`badge ${pMeta.css}`}>{pMeta.label}</span>
                      </td>
                      <td className="right">
                        <input
                          type="number"
                          min="0"
                          value={qtyEdits[k] ?? r.suggestedOrderQty}
                          onChange={(e) => setQtyEdits((prev) => ({ ...prev, [k]: e.target.value }))}
                          style={{ textAlign: 'right', fontWeight: 700 }}
                        />
                      </td>
                      <td className="right tnum">
                        <b>{fmtMoney(estVal)}</b>
                        {over50m && (
                          <div><span className="badge warning" style={{ marginTop: 2 }}>Cần duyệt &gt;50M</span></div>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <VinaFloatingBulkBar
        selectedCount={selectedSummary.count}
        totalCount={selectableItems.length}
        unitLabel="SKU bổ sung"
        onClearSelection={() => setSelectedKeys([])}
        onSelectAll={() => setSelectedKeys(selectableItems.map(rowKey))}
        actions={[
          {
            key: 'create-po',
            label: `Tạo Phiếu Nhập (${fmtMoney(selectedSummary.totalVal)})`,
            variant: 'primary',
            loading: busy,
            onClick: handleCreateReceiptDraft
          }
        ]}
      />
    </div>
  )
}
