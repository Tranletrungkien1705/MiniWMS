import React, { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  AlertTriangle,
  CheckCircle2,
  ClipboardCheck,
  History,
  Send,
  ShieldCheck
} from 'lucide-react'
import { api, apiFetch, fmtMoney, fmtNum } from '../api'
import { DetailDrawer, Flash, StatusBadge } from './UiKit'
import { ApprovalProgressStepper } from './ApprovalWorkflowComponents'

/**
 * VarianceReconcileDrawer — Ngăn kéo đối soát & xử lý chênh lệch kiểm kê chuyên sâu.
 * Hỗ trợ 2 chế độ:
 * - mode="audit": đối soát Phiếu kiểm kê kho InvAudit (dữ liệu từ /api/v1/inv-audit/{id})
 * - mode="fefo": đối soát các vị trí Bin/Rack kiểm kê mù ABC & FEFO (dữ liệu từ /api/v1/cycle-count-fefo/bins)
 */
export default function VarianceReconcileDrawer({
  open = false,
  mode = 'audit',
  auditId = null,
  fefoBins = [],
  focusBin = null,
  onClose,
  onSuccess,
  onOpenAuditDiff = null
}) {
  const [loading, setLoading] = useState(false)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)
  const [auditDoc, setAuditDoc] = useState(null)
  const [lineEdits, setLineEdits] = useState({})
  const [varianceNote, setVarianceNote] = useState('')
  const [selectedBinIds, setSelectedBinIds] = useState([])
  const [approvalInst, setApprovalInst] = useState(null)
  const [matchedRule, setMatchedRule] = useState(null)

  const flash = (ok, text) => setMsg({ ok, text })

  const varianceBins = useMemo(() => {
    if (mode !== 'fefo') return []
    if (focusBin) return [focusBin]
    return (fefoBins || []).filter((b) => b.status === 'COUNTED_VARIANCE' || b.status === 'COUNTED_MATCH')
  }, [mode, fefoBins, focusBin])

  const loadData = async () => {
    if (!open) return
    setMsg(null)
    if (mode === 'audit' && auditId) {
      setLoading(true)
      try {
        const d = await api.auditGet(auditId)
        setAuditDoc(d)
        const edits = {}
        ;(d?.lines || []).forEach((l) => { edits[l.id] = l.qtyActual })
        setLineEdits(edits)
        setVarianceNote(d?.varianceNote || d?.remark || '')

        const absVal = Math.abs(Number(d?.totalVarianceValue) || (d?.lines || []).reduce((s, l) => {
          const diff = Number(l.qtyActual ?? 0) - Number(l.qtyInit ?? 0)
          return s + diff * Number(l.upAudit || 0)
        }, 0))
        const [byDoc, mr] = await Promise.all([
          api.approvalMatrix.byDoc('KIEM_KE', String(auditId), d?.ifInvAudNo || '').catch(() => null),
          api.approvalMatrix.matchRule('KIEM_KE', absVal).catch(() => null)
        ])
        setApprovalInst(byDoc?.instance || null)
        setMatchedRule(mr?.rule || null)
      } catch (e) {
        flash(false, e?.message || 'Không tải được chi tiết phiếu kiểm kê.')
      } finally {
        setLoading(false)
      }
    } else if (mode === 'fefo') {
      const ids = varianceBins.filter((b) => b.status !== 'APPROVED').map((b) => b.id)
      setSelectedBinIds(ids)
      const totalAbs = varianceBins.reduce((s, b) => s + Math.abs(Number(b.varianceValue) || 0), 0)
      const docKey = focusBin ? `FEFO-${focusBin.binCode}` : 'FEFO-BATCH'
      Promise.all([
        api.approvalMatrix.byDoc('KIEM_KE', docKey, docKey).catch(() => null),
        api.approvalMatrix.matchRule('KIEM_KE', totalAbs).catch(() => null)
      ]).then(([byDoc, mr]) => {
        setApprovalInst(byDoc?.instance || null)
        setMatchedRule(mr?.rule || null)
      })
    }
  }

  useEffect(() => {
    loadData()
  }, [open, mode, auditId, focusBin?.id])

  const auditSummary = useMemo(() => {
    if (!auditDoc) return { totalInit: 0, totalActual: 0, diffQty: 0, absVarianceVal: 0, netVarianceVal: 0 }
    const lines = auditDoc.lines || []
    let totalInit = 0
    let totalActual = 0
    let absVarianceVal = 0
    let netVarianceVal = 0
    for (const l of lines) {
      const init = Number(l.qtyInit || 0)
      const act = Number(lineEdits[l.id] ?? l.qtyActual ?? 0)
      const diff = act - init
      const price = Number(l.upAudit || 0)
      totalInit += init
      totalActual += act
      netVarianceVal += diff * price
      absVarianceVal += Math.abs(diff * price)
    }
    return {
      totalInit,
      totalActual,
      diffQty: totalActual - totalInit,
      absVarianceVal,
      netVarianceVal
    }
  }, [auditDoc, lineEdits])

  const fefoSummary = useMemo(() => {
    const picked = varianceBins.filter((b) => selectedBinIds.includes(b.id))
    const target = picked.length > 0 ? picked : varianceBins
    return {
      count: target.length,
      netQty: target.reduce((s, b) => s + (Number(b.varianceQty) || 0), 0),
      absValue: target.reduce((s, b) => s + Math.abs(Number(b.varianceValue) || 0), 0),
      netValue: target.reduce((s, b) => s + (Number(b.varianceValue) || 0), 0)
    }
  }, [varianceBins, selectedBinIds])

  const handleSaveAuditCounts = async () => {
    if (!auditDoc) return
    setBusy(true); setMsg(null)
    try {
      const payload = (auditDoc.lines || []).map((l) => ({
        lineId: l.id,
        productId: l.productId,
        productCode: l.productCode,
        invCodeActual: l.invCodeActual || auditDoc.invCodeAudit,
        qtyActual: Number(lineEdits[l.id] ?? l.qtyActual ?? 0),
        flagAudit: true
      }))
      const r = await api.auditAction(auditDoc.id, { lines: payload })
      flash(true, r?.msg || 'Đã lưu kết quả đối soát kiểm đếm.')
      await loadData()
      onSuccess?.()
    } catch (e) {
      flash(false, e?.message || 'Lưu đối soát thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleApproveAndFinishAudit = async () => {
    if (!auditDoc) return
    setBusy(true); setMsg(null)
    try {
      if (auditDoc.ifInvAuditStatus === 'PENDING') {
        await api.auditApprove(auditDoc.id)
      }
      const fin = await api.auditFinish(auditDoc.id)
      flash(true, fin?.msg || 'Đã phê duyệt & điều chỉnh tồn kho theo kết quả kiểm kê.')
      await loadData()
      onSuccess?.()
    } catch (e) {
      flash(false, e?.message || 'Phê duyệt chênh lệch thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleSubmitApprovalMatrix = async () => {
    setBusy(true); setMsg(null)
    try {
      if (mode === 'audit' && auditDoc) {
        const res = await api.approvalMatrix.submit({
          docType: 'KIEM_KE',
          docId: String(auditDoc.id),
          docCode: auditDoc.ifInvAudNo || `KK-${auditDoc.id}`,
          amount: auditSummary.absVarianceVal,
          metadata: {
            warehouse: auditDoc.invCodeAudit,
            diffQty: auditSummary.diffQty,
            netVarianceValue: auditSummary.netVarianceVal,
            note: varianceNote || auditDoc.remark || 'Đối soát chênh lệch kiểm kê'
          }
        })
        setApprovalInst(res?.instance || null)
        flash(true, res?.msg || 'Đã trình duyệt chênh lệch kiểm kê lên Ma trận.')
      } else if (mode === 'fefo') {
        const docKey = focusBin ? `FEFO-${focusBin.binCode}` : `FEFO-BATCH-${new Date().toISOString().slice(0, 10)}`
        const res = await api.approvalMatrix.submit({
          docType: 'KIEM_KE',
          docId: docKey,
          docCode: docKey,
          amount: fefoSummary.absValue,
          metadata: {
            binCount: fefoSummary.count,
            netVarianceQty: fefoSummary.netQty,
            netVarianceValue: fefoSummary.netValue,
            note: varianceNote || 'Trình duyệt chênh lệch kiểm kê mù ABC & FEFO'
          }
        })
        setApprovalInst(res?.instance || null)
        flash(true, res?.msg || 'Đã trình duyệt chênh lệch FEFO lên Ma trận.')
      }
    } catch (e) {
      flash(false, e?.message || 'Trình duyệt Ma trận thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleReconcileFefoBins = async () => {
    const valid = selectedBinIds.filter((id) => varianceBins.some((b) => b.id === id && b.status !== 'APPROVED'))
    if (valid.length === 0) return flash(false, 'Chọn ít nhất 1 vị trí Bin có chênh lệch chưa chốt sổ.')
    setBusy(true); setMsg(null)
    try {
      const res = await apiFetch('/cycle-count-fefo/bins/batch-approve', {
        method: 'POST',
        body: {
          ids: valid,
          note: varianceNote.trim() || `Đối soát & chốt điều chỉnh ${valid.length} vị trí Bin FEFO`
        }
      })
      flash(true, `Đã chốt đối soát & cập nhật tồn kho sổ sách cho ${res?.approvedCount || valid.length} vị trí Bin.`)
      onSuccess?.(res)
    } catch (e) {
      flash(false, e?.message || 'Chốt đối soát FEFO thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const title = mode === 'audit'
    ? `Đối soát Chênh lệch — ${auditDoc?.ifInvAudNo || `#${auditId || ''}`}`
    : (focusBin ? `Đối soát Chênh lệch Bin ${focusBin.binCode}` : `Đối soát Chênh lệch Kiểm kê FEFO (${varianceBins.length} vị trí)`)

  const subtitle = mode === 'audit'
    ? `${auditDoc?.invCodeAudit || ''} · ${auditDoc?.invNameAudit || ''}`
    : 'Kiểm tra chênh lệch số lượng, tác động giá vốn và trình duyệt Ma trận khi > 10M VNĐ'

  const absVal = mode === 'audit' ? auditSummary.absVarianceVal : fefoSummary.absValue

  return (
    <DetailDrawer
      open={open}
      title={title}
      subtitle={subtitle}
      badge={mode === 'audit' && auditDoc ? <StatusBadge value={auditDoc.ifInvAuditStatus} /> : <span className="badge warning">Đối soát chênh lệch</span>}
      size="wide"
      onClose={onClose}
      footer={
        <>
          {onOpenAuditDiff && (
            <button type="button" className="btn ghost sm" onClick={() => onOpenAuditDiff(auditDoc)}>
              <History size={14} /> Xem Audit Diff
            </button>
          )}
          {absVal > 10_000_000 && !approvalInst && (
            <button type="button" className="btn warning sm" disabled={busy} onClick={handleSubmitApprovalMatrix}>
              <Send size={14} /> Trình duyệt Ma trận (&gt;10M)
            </button>
          )}
          {mode === 'audit' && auditDoc && auditDoc.ifInvAuditStatus === 'PENDING' && (
            <button type="button" className="btn ghost sm" disabled={busy} onClick={handleSaveAuditCounts}>
              Lưu số đếm
            </button>
          )}
          {mode === 'audit' && auditDoc && (auditDoc.ifInvAuditStatus === 'PENDING' || auditDoc.ifInvAuditStatus === 'APPROVE') && (
            <button type="button" className="btn success sm" disabled={busy} onClick={handleApproveAndFinishAudit}>
              <CheckCircle2 size={14} /> Phê duyệt &amp; Điều chỉnh tồn
            </button>
          )}
          {mode === 'fefo' && varianceBins.some((b) => b.status !== 'APPROVED') && (
            <button type="button" className="btn success sm" disabled={busy} onClick={handleReconcileFefoBins}>
              <CheckCircle2 size={14} /> Chốt đối soát ({selectedBinIds.length} Bin)
            </button>
          )}
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </>
      }
    >
      <Flash msg={msg} onClose={() => setMsg(null)} />

      {loading ? (
        <div className="muted" style={{ padding: 20 }}>Đang tải dữ liệu đối soát chênh lệch...</div>
      ) : (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
          {/* Summary KPIs */}
          <div className="dl" style={{ marginBottom: 0 }}>
            {mode === 'audit' ? (
              <>
                <div className="dl-item"><span className="k">Tồn sổ sách</span><span className="v tnum">{fmtNum(auditSummary.totalInit)}</span></div>
                <div className="dl-item"><span className="k">Thực đếm</span><span className="v tnum">{fmtNum(auditSummary.totalActual)}</span></div>
                <div className="dl-item">
                  <span className="k">Chênh lệch SL</span>
                  <span className="v tnum" style={{ color: auditSummary.diffQty === 0 ? 'var(--ok)' : auditSummary.diffQty < 0 ? 'var(--err)' : 'var(--warn)' }}>
                    {auditSummary.diffQty > 0 ? `+${fmtNum(auditSummary.diffQty)}` : fmtNum(auditSummary.diffQty)}
                  </span>
                </div>
                <div className="dl-item"><span className="k">Tổng giá trị lệch tuyệt đối</span><span className="v tnum" style={{ color: '#00703c' }}>{fmtMoney(auditSummary.absVarianceVal)}</span></div>
              </>
            ) : (
              <>
                <div className="dl-item"><span className="k">Số vị trí đối soát</span><span className="v tnum">{fefoSummary.count}</span></div>
                <div className="dl-item"><span className="k">Tổng lệch SL ròng</span><span className="v tnum">{fefoSummary.netQty > 0 ? `+${fefoSummary.netQty}` : fefoSummary.netQty}</span></div>
                <div className="dl-item"><span className="k">Giá trị lệch tuyệt đối</span><span className="v tnum" style={{ color: '#00703c' }}>{fmtMoney(fefoSummary.absValue)}</span></div>
                <div className="dl-item"><span className="k">Tác động giá vốn ròng</span><span className="v tnum">{fmtMoney(fefoSummary.netValue)}</span></div>
              </>
            )}
          </div>

          {absVal > 10_000_000 && (
            <div className="flash err" style={{ marginBottom: 0, background: '#fffbeb', color: '#92400e', borderColor: '#fde68a' }}>
              <span>
                <AlertTriangle size={14} style={{ verticalAlign: -2, marginRight: 6 }} />
                Giá trị chênh lệch vượt ngưỡng <b>10.000.000 đ</b> — hệ thống khuyến nghị trình duyệt qua <b>Ma trận 2 cấp</b> (QL Kho vận → Kế toán trưởng).
              </span>
              {!approvalInst && (
                <button type="button" className="btn warning xs" disabled={busy} onClick={handleSubmitApprovalMatrix}>
                  <Send size={12} /> Trình duyệt ngay
                </button>
              )}
            </div>
          )}

          {(approvalInst || matchedRule) && (
            <ApprovalProgressStepper
              instance={approvalInst}
              matchedRule={matchedRule}
              docAmount={absVal}
              compact
              busy={busy}
              canSubmit={!approvalInst}
              onSubmit={handleSubmitApprovalMatrix}
              inboxLink={
                <Link to="/approval-matrix" className="btn ghost xs">
                  <ShieldCheck size={12} /> Mở Hộp thư Phê duyệt
                </Link>
              }
            />
          )}

          <div>
            <label>Giải trình / Biên bản đối soát chênh lệch</label>
            <input
              value={varianceNote}
              onChange={(e) => setVarianceNote(e.target.value)}
              placeholder="VD: Đã kiểm đếm lại lần 2, xác nhận hao hụt tự nhiên / xuất nhầm lô..."
            />
          </div>

          {/* Lines Table */}
          {mode === 'audit' && auditDoc && (
            <div className="table-wrap" data-no-row-detail="true">
              <table>
                <thead>
                  <tr>
                    <th>Mã hàng</th>
                    <th>Tên hàng hóa</th>
                    <th>Vị trí</th>
                    <th className="right">Sổ sách</th>
                    <th className="right" style={{ width: 110 }}>Thực đếm</th>
                    <th className="right">Chênh lệch</th>
                    <th className="right">Giá trị lệch</th>
                  </tr>
                </thead>
                <tbody>
                  {(auditDoc.lines || []).length === 0 && (
                    <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có dòng kiểm kê.</td></tr>
                  )}
                  {(auditDoc.lines || []).map((l) => {
                    const init = Number(l.qtyInit || 0)
                    const act = Number(lineEdits[l.id] ?? l.qtyActual ?? 0)
                    const diff = act - init
                    const valDiff = diff * Number(l.upAudit || 0)
                    const canEdit = auditDoc.ifInvAuditStatus === 'PENDING'
                    return (
                      <tr key={l.id} style={diff !== 0 ? { background: '#fffbeb66' } : undefined}>
                        <td className="mono"><b>{l.productCode}</b></td>
                        <td>{l.productName}</td>
                        <td className="mono">{l.invCodeActual || l.invCodeInit || auditDoc.invCodeAudit}</td>
                        <td className="right tnum">{fmtNum(init)}</td>
                        <td className="right">
                          {canEdit ? (
                            <input
                              type="number"
                              min="0"
                              value={lineEdits[l.id] ?? l.qtyActual}
                              onChange={(e) => setLineEdits((prev) => ({ ...prev, [l.id]: e.target.value }))}
                            />
                          ) : <b>{fmtNum(act)}</b>}
                        </td>
                        <td className="right tnum">
                          <b style={{ color: diff === 0 ? 'var(--ok)' : diff < 0 ? 'var(--err)' : 'var(--warn)' }}>
                            {diff > 0 ? `+${fmtNum(diff)}` : fmtNum(diff)}
                          </b>
                        </td>
                        <td className="right tnum">{fmtMoney(valDiff)}</td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}

          {mode === 'fefo' && (
            <div className="table-wrap" data-no-row-detail="true">
              <table>
                <thead>
                  <tr>
                    <th style={{ width: 34 }}>
                      <input
                        type="checkbox"
                        checked={varianceBins.filter((b) => b.status !== 'APPROVED').length > 0 && selectedBinIds.length === varianceBins.filter((b) => b.status !== 'APPROVED').length}
                        onChange={(e) => setSelectedBinIds(e.target.checked ? varianceBins.filter((b) => b.status !== 'APPROVED').map((b) => b.id) : [])}
                      />
                    </th>
                    <th>Vị trí Bin</th>
                    <th>SKU &amp; Lô</th>
                    <th className="right">Sổ sách</th>
                    <th className="right">Thực đếm mù</th>
                    <th className="right">Chênh lệch</th>
                    <th className="right">Giá trị lệch</th>
                  </tr>
                </thead>
                <tbody>
                  {varianceBins.length === 0 && (
                    <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Không có vị trí Bin nào có chênh lệch chờ đối soát.</td></tr>
                  )}
                  {varianceBins.map((b) => {
                    const disabled = b.status === 'APPROVED'
                    const checked = selectedBinIds.includes(b.id)
                    return (
                      <tr key={b.id}>
                        <td>
                          <input
                            type="checkbox"
                            disabled={disabled}
                            checked={checked}
                            onChange={() => setSelectedBinIds((prev) => prev.includes(b.id) ? prev.filter((x) => x !== b.id) : [...prev, b.id])}
                          />
                        </td>
                        <td className="mono"><b>{b.binCode}</b><div className="muted" style={{ fontSize: 11 }}>{b.warehouseName}</div></td>
                        <td><div>{b.productName}</div><div className="mono muted" style={{ fontSize: 11 }}>{b.sku} · {b.lotNo}</div></td>
                        <td className="right tnum">{fmtNum(b.bookQty)}</td>
                        <td className="right tnum"><b>{fmtNum(b.blindCountedQty)}</b></td>
                        <td className="right tnum">
                          <b style={{ color: b.varianceQty === 0 ? '#15803d' : b.varianceQty < 0 ? '#b91c1c' : '#b45309' }}>
                            {b.varianceQty > 0 ? `+${fmtNum(b.varianceQty)}` : fmtNum(b.varianceQty)}
                          </b>
                        </td>
                        <td className="right tnum">{fmtMoney(b.varianceValue)}</td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </DetailDrawer>
  )
}
