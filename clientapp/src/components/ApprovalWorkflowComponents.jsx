import React, { useEffect, useState } from 'react'
import {
  AlertTriangle,
  ArrowRight,
  CheckCircle2,
  Clock,
  Forward,
  Plus,
  RotateCcw,
  Send,
  ShieldCheck,
  Trash2,
  UserCheck,
  XCircle
} from 'lucide-react'
import { fmtDateTime, fmtMoney } from '../api'
import { Modal } from './UiKit'

export const DOC_TYPE_LABELS = {
  PNK: 'Phiếu Nhập kho (PNK)',
  PXK: 'Phiếu Xuất kho (PXK)',
  KIEM_KE: 'Kiểm kê chênh lệch',
  HUY_HANG: 'Hủy hàng / Thanh lý',
  CHUYEN_KHO: 'Điều chuyển kho'
}

export const APPROVAL_ROLE_OPTIONS = [
  'Thủ kho',
  'QL Kho vận',
  'Kế toán trưởng',
  'Giám đốc',
  'Ban Tổng Giám đốc'
]

export const DELEGATE_CANDIDATES = [
  'phogiamdoc.kho@vinawms.vn',
  'qlkho.ca2@vinawms.vn',
  'ketoantruong.thaythe@vinawms.vn',
  'truongbophan.kcs@vinawms.vn'
]

export function docTypeLabel(docType) {
  return DOC_TYPE_LABELS[String(docType || '').toUpperCase()] || docType || 'Chứng từ'
}

export function formatSlaRemaining(dueAtUtc, status) {
  if (!dueAtUtc || String(status || '').toUpperCase() !== 'PENDING') return null
  const due = new Date(dueAtUtc).getTime()
  if (Number.isNaN(due)) return null
  const diffMs = due - Date.now()
  const absHours = Math.round(Math.abs(diffMs) / 3600000)
  const absMins = Math.round(Math.abs(diffMs) / 60000)
  if (diffMs < 0) {
    return {
      overdue: true,
      label: absHours >= 1 ? `Quá hạn ${absHours} giờ` : `Quá hạn ${Math.max(1, absMins)} phút`
    }
  }
  return {
    overdue: false,
    label: absHours >= 1 ? `Còn ${absHours} giờ SLA` : `Còn ${Math.max(1, absMins)} phút SLA`
  }
}

export function ApprovalStatusBadge({ status, isOverdue }) {
  const st = String(status || 'PENDING').toUpperCase()
  if (st === 'APPROVED') return <span className="badge success">Đã duyệt hoàn tất</span>
  if (st === 'REJECTED') return <span className="badge danger">Đã từ chối</span>
  if (st === 'RETURNED') return <span className="badge warning">Trả lại chỉnh sửa</span>
  if (isOverdue) return <span className="badge danger">Quá hạn SLA · Chờ duyệt</span>
  return <span className="badge info">Đang chờ duyệt</span>
}

/**
 * Thanh tiến trình phê duyệt nhiều cấp theo Ma trận Phân quyền (ApprovalProgressStepper).
 * Hiển thị toàn bộ các cấp, vai trò đảm nhiệm, trạng thái SLA và thao tác duyệt trực tiếp.
 */
export function ApprovalProgressStepper({
  instance = null,
  matchedRule = null,
  docAmount = 0,
  compact = false,
  busy = false,
  canSubmit = false,
  onSubmit = null,
  onApprove = null,
  onOpenReasonModal = null,
  onOpenDelegate = null,
  inboxLink = null
}) {
  if (!instance && !matchedRule) return null

  const steps = instance?.steps?.length
    ? instance.steps
    : (matchedRule?.steps?.length ? matchedRule.steps : [{ level: 1, role: 'QL Kho vận', timeoutHours: 24, escalateToRole: 'Giám đốc' }])

  const status = String(instance?.status || 'NOT_SUBMITTED').toUpperCase()
  const currentLevel = Number(instance?.currentLevel || 1)
  const isPending = status === 'PENDING'
  const sla = formatSlaRemaining(instance?.dueAtUtc, status)

  const getStepState = (stepLevel) => {
    if (!instance) return 'preview'
    if (status === 'APPROVED') return 'done'
    if (status === 'REJECTED' || status === 'RETURNED') {
      if (stepLevel < currentLevel) return 'done'
      if (stepLevel === currentLevel) return 'rejected'
      return 'pending'
    }
    if (stepLevel < currentLevel) return 'done'
    if (stepLevel === currentLevel) return instance.isOverdue ? 'overdue' : 'active'
    return 'pending'
  }

  return (
    <div
      className="approval-stepper-box"
      style={{
        border: '1px solid #e2e8f0',
        borderRadius: 12,
        padding: compact ? '12px 14px' : '14px 16px',
        background: '#f8fafc',
        marginTop: compact ? 10 : 0
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10, flexWrap: 'wrap', marginBottom: 10 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
          <span
            style={{
              display: 'inline-flex',
              alignItems: 'center',
              gap: 5,
              padding: '2px 9px',
              borderRadius: 999,
              fontSize: 11.5,
              fontWeight: 700,
              background: '#ecfdf5',
              color: '#00703c',
              border: '1px solid #a7f3d0'
            }}
          >
            <ShieldCheck size={13} /> Ma trận Phê duyệt {steps.length} cấp
          </span>
          <strong style={{ fontSize: 13.5, color: '#0f172a' }}>
            {instance?.ruleName || matchedRule?.ruleName || 'Quy tắc phê duyệt mặc định'}
          </strong>
          {instance ? (
            <ApprovalStatusBadge status={instance.status} isOverdue={instance.isOverdue} />
          ) : (
            <span className="badge secondary">Chưa trình duyệt ({fmtMoney(docAmount)})</span>
          )}
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
          {sla && (
            <span
              className={`badge ${sla.overdue ? 'danger' : 'warning'}`}
              title={`Hạn chót SLA: ${fmtDateTime(instance?.dueAtUtc)}`}
            >
              <Clock size={12} /> {sla.label}
            </span>
          )}
          {instance?.delegatedTo && (
            <span className="badge primary">
              <UserCheck size={12} /> Ủy quyền: {instance.delegatedTo}
            </span>
          )}
          {instance?.escalatedCount > 0 && (
            <span className="badge warning">
              <AlertTriangle size={12} /> Đã leo thang ({instance.escalatedCount}x)
            </span>
          )}
        </div>
      </div>

      {/* Multi-level horizontal step cards */}
      <div
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))',
          gap: 8
        }}
      >
        {steps.map((s) => {
          const state = getStepState(s.level)
          const roleDisplay = instance && s.level === currentLevel && instance.currentStepRole
            ? instance.currentStepRole
            : s.role
          const logForStep = (instance?.decisionLogs || [])
            .filter((l) => l.level === s.level && (l.decision === 'APPROVE' || l.decision === 'REJECT' || l.decision === 'RETURN'))
            .slice(-1)[0]

          const palette = state === 'done'
            ? { bg: '#ecfdf5', bd: '#86efac', fg: '#065f46', dotBg: '#059669', dotFg: '#fff', tag: 'Đã duyệt' }
            : state === 'overdue'
              ? { bg: '#fef2f2', bd: '#fca5a5', fg: '#991b1b', dotBg: '#dc2626', dotFg: '#fff', tag: 'Quá hạn SLA' }
              : state === 'rejected'
                ? { bg: '#fef2f2', bd: '#fca5a5', fg: '#991b1b', dotBg: '#dc2626', dotFg: '#fff', tag: status === 'RETURNED' ? 'Trả lại' : 'Từ chối' }
                : state === 'active'
                  ? { bg: '#ffffff', bd: '#00703c', fg: '#0f172a', dotBg: '#00703c', dotFg: '#fff', tag: 'Đang chờ xử lý' }
                  : { bg: '#ffffff', bd: '#e2e8f0', fg: '#64748b', dotBg: '#e2e8f0', dotFg: '#475569', tag: state === 'preview' ? 'Dự kiến' : 'Chờ tới lượt' }

          return (
            <div
              key={s.level}
              style={{
                background: palette.bg,
                border: `1.5px solid ${palette.bd}`,
                borderRadius: 10,
                padding: '9px 11px',
                display: 'flex',
                flexDirection: 'column',
                gap: 4,
                minWidth: 0
              }}
            >
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                  <span
                    style={{
                      width: 22,
                      height: 22,
                      borderRadius: '50%',
                      background: palette.dotBg,
                      color: palette.dotFg,
                      display: 'inline-grid',
                      placeItems: 'center',
                      fontSize: 11,
                      fontWeight: 800,
                      flexShrink: 0
                    }}
                  >
                    {state === 'done' ? '✓' : s.level}
                  </span>
                  <strong style={{ fontSize: 12.5, color: '#0f172a' }}>Cấp {s.level}: {roleDisplay}</strong>
                </div>
                <span style={{ fontSize: 10.5, fontWeight: 700, color: palette.fg }}>{palette.tag}</span>
              </div>

              <div className="muted" style={{ fontSize: 11.5 }}>
                SLA: {s.timeoutHours}h · Leo thang → <b>{s.escalateToRole}</b>
              </div>

              {logForStep && (
                <div style={{ fontSize: 11, color: '#334155', marginTop: 2 }}>
                  <b>{logForStep.actorId}</b> · {fmtDateTime(logForStep.decidedAtUtc)}
                </div>
              )}
            </div>
          )
        })}
      </div>

      {/* Inline Actions */}
      {(canSubmit || isPending || inboxLink) && (
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center', marginTop: 10 }}>
          {!instance && canSubmit && onSubmit && (
            <button type="button" className="btn sm" disabled={busy} onClick={onSubmit}>
              <Send size={14} /> Trình duyệt Ma trận ({steps.length} cấp)
            </button>
          )}

          {instance && isPending && onApprove && (
            <button type="button" className="btn success sm" disabled={busy} onClick={onApprove}>
              <CheckCircle2 size={14} /> Phê duyệt Cấp {currentLevel}/{instance.totalLevels}
            </button>
          )}

          {instance && isPending && onOpenReasonModal && (
            <>
              <button type="button" className="btn danger sm" disabled={busy} onClick={() => onOpenReasonModal('Reject')}>
                <XCircle size={14} /> Từ chối
              </button>
              <button type="button" className="btn warning sm" disabled={busy} onClick={() => onOpenReasonModal('Return')}>
                <RotateCcw size={14} /> Trả lại
              </button>
            </>
          )}

          {instance && isPending && onOpenDelegate && (
            <button type="button" className="btn ghost sm" disabled={busy} onClick={onOpenDelegate}>
              <Forward size={14} /> Ủy quyền duyệt
            </button>
          )}

          {inboxLink && (
            <span style={{ marginLeft: 'auto' }}>{inboxLink}</span>
          )}
        </div>
      )}
    </div>
  )
}

/**
 * Dòng thời gian lịch sử quyết định phê duyệt (ApprovalStepTimeline).
 */
export function ApprovalStepTimeline({ instance }) {
  const logs = instance?.decisionLogs || []
  if (logs.length === 0) {
    return <div className="muted" style={{ padding: 10 }}>Chưa có nhật ký quyết định nào cho hồ sơ này.</div>
  }

  const badgeFor = (decision) => {
    switch (String(decision || '').toUpperCase()) {
      case 'APPROVE': return { css: 'success', text: 'Phê duyệt' }
      case 'REJECT': return { css: 'danger', text: 'Từ chối' }
      case 'RETURN': return { css: 'warning', text: 'Trả lại' }
      case 'DELEGATE': return { css: 'primary', text: 'Ủy quyền' }
      case 'ESCALATE': return { css: 'danger', text: 'Leo thang SLA' }
      default: return { css: 'info', text: 'Trình duyệt' }
    }
  }

  return (
    <div className="audit-timeline">
      {logs.map((l) => {
        const meta = badgeFor(l.decision)
        return (
          <div key={l.id} className="audit-event">
            <div className={`audit-dot ${meta.css === 'success' ? 'success' : meta.css === 'danger' ? 'danger' : 'primary'}`} />
            <div className="audit-event-body">
              <div className="audit-event-head">
                <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
                  <span className={`badge ${meta.css}`}>{meta.text}</span>
                  <strong>{l.level > 0 ? `Cấp ${l.level}` : 'Khởi tạo'} · {l.actorId}</strong>
                </div>
                <span className="muted mono" style={{ fontSize: 11.5 }}>{fmtDateTime(l.decidedAtUtc)}</span>
              </div>
              <div style={{ fontSize: 13, color: '#334155', marginTop: 2 }}>{l.comment || '—'}</div>
            </div>
          </div>
        )
      })}
    </div>
  )
}

/**
 * Trình dựng chuỗi phê duyệt nhiều cấp (ApprovalChainBuilder) cho quy tắc Ma trận.
 */
export function ApprovalChainBuilder({ steps = [], onChange }) {
  const updateStep = (idx, patch) => {
    const next = steps.map((s, i) => (i === idx ? { ...s, ...patch, level: i + 1 } : { ...s, level: i + 1 }))
    onChange(next)
  }

  const addStep = () => {
    const nextLevel = steps.length + 1
    const defaultRole = APPROVAL_ROLE_OPTIONS[Math.min(nextLevel, APPROVAL_ROLE_OPTIONS.length - 1)]
    onChange([
      ...steps,
      { level: nextLevel, role: defaultRole, timeoutHours: 24, escalateToRole: 'Ban Tổng Giám đốc' }
    ])
  }

  const removeStep = (idx) => {
    if (steps.length <= 1) return
    const next = steps.filter((_, i) => i !== idx).map((s, i) => ({ ...s, level: i + 1 }))
    onChange(next)
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
        <label style={{ margin: 0 }}>Chuỗi cấp phê duyệt &amp; Leo thang quá hạn (SLA)</label>
        <button type="button" className="btn ghost xs" onClick={addStep}>
          <Plus size={13} /> Thêm cấp duyệt
        </button>
      </div>

      {steps.map((s, idx) => (
        <div
          key={idx}
          className="approval-chain-row"
        >
          <div>
            <label>Cấp</label>
            <div className="mono" style={{ padding: '7px 8px', background: '#fff', border: '1px solid #cbd5e1', borderRadius: 7, fontWeight: 700, textAlign: 'center' }}>
              L{idx + 1}
            </div>
          </div>
          <div>
            <label>Vai trò duyệt *</label>
            <select value={s.role} onChange={(e) => updateStep(idx, { role: e.target.value })}>
              {APPROVAL_ROLE_OPTIONS.map((r) => <option key={r} value={r}>{r}</option>)}
            </select>
          </div>
          <div>
            <label>SLA (giờ)</label>
            <input
              type="number"
              min="1"
              max="720"
              value={s.timeoutHours}
              onChange={(e) => updateStep(idx, { timeoutHours: Number(e.target.value) || 24 })}
            />
          </div>
          <div>
            <label>Leo thang tới</label>
            <select value={s.escalateToRole} onChange={(e) => updateStep(idx, { escalateToRole: e.target.value })}>
              {APPROVAL_ROLE_OPTIONS.map((r) => <option key={r} value={r}>{r}</option>)}
            </select>
          </div>
          <button
            type="button"
            className="btn danger xs"
            disabled={steps.length <= 1}
            onClick={() => removeStep(idx)}
            title="Xóa cấp này"
            style={{ height: 34 }}
          >
            <Trash2 size={13} />
          </button>
        </div>
      ))}

      <div className="muted" style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap', fontSize: 12 }}>
        <span>Luồng trực quan:</span>
        {steps.map((s, idx) => (
          <React.Fragment key={idx}>
            <span className="pill">L{idx + 1}: {s.role} ({s.timeoutHours}h)</span>
            {idx < steps.length - 1 && <ArrowRight size={12} />}
          </React.Fragment>
        ))}
      </div>
    </div>
  )
}

/**
 * Modal Ủy quyền phê duyệt (DelegateApproverModal).
 */
export function DelegateApproverModal({ open, instance, onClose, onConfirm, busy = false }) {
  const [delegateTo, setDelegateTo] = useState(DELEGATE_CANDIDATES[0])
  const [comment, setComment] = useState('')

  useEffect(() => {
    if (open) {
      setDelegateTo(instance?.delegatedTo || DELEGATE_CANDIDATES[0])
      setComment('')
    }
  }, [open, instance])

  if (!open || !instance) return null

  const submit = (e) => {
    e.preventDefault()
    if (!delegateTo.trim()) return
    onConfirm(delegateTo.trim(), comment.trim())
  }

  return (
    <Modal
      title={`Ủy quyền phê duyệt — ${instance.docCode}`}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray sm" onClick={onClose}>Hủy</button>
          <button type="submit" form="delegate-form" className="btn sm" disabled={busy || !delegateTo.trim()}>
            <Forward size={14} /> {busy ? 'Đang chuyển...' : 'Xác nhận Ủy quyền'}
          </button>
        </>
      }
    >
      <form id="delegate-form" onSubmit={submit} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
        <div className="dl" style={{ marginBottom: 0 }}>
          <div className="dl-item"><span className="k">Chứng từ</span><span className="v mono">{instance.docCode}</span></div>
          <div className="dl-item"><span className="k">Cấp hiện tại</span><span className="v">Cấp {instance.currentLevel}/{instance.TotalLevels || instance.totalLevels} · {instance.currentStepRole}</span></div>
        </div>
        <div>
          <label>Chọn nhanh người nhận ủy quyền</label>
          <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginBottom: 8 }}>
            {DELEGATE_CANDIDATES.map((c) => (
              <button
                key={c}
                type="button"
                className={`btn xs ${delegateTo === c ? '' : 'ghost'}`}
                onClick={() => setDelegateTo(c)}
              >
                {c}
              </button>
            ))}
          </div>
          <label>Email / Tài khoản người nhận ủy quyền *</label>
          <input
            required
            value={delegateTo}
            onChange={(e) => setDelegateTo(e.target.value)}
            placeholder="vd: phogiamdoc.kho@vinawms.vn"
          />
        </div>
        <div>
          <label>Ghi chú ủy quyền</label>
          <textarea
            rows={3}
            value={comment}
            onChange={(e) => setComment(e.target.value)}
            placeholder="VD: Ủy quyền xử lý trong thời gian đi công tác..."
          />
        </div>
      </form>
    </Modal>
  )
}

/**
 * Modal nhập lý do bắt buộc khi Từ chối (Reject) hoặc Trả lại (Return).
 */
export function DecisionReasonModal({ open, action = 'Reject', instance, onClose, onConfirm, busy = false }) {
  const [comment, setComment] = useState('')
  const [err, setErr] = useState('')

  useEffect(() => {
    if (open) {
      setComment('')
      setErr('')
    }
  }, [open, action, instance])

  if (!open || !instance) return null

  const isReject = action === 'Reject'
  const title = isReject ? `Từ chối chứng từ — ${instance.docCode}` : `Trả lại chỉnh sửa — ${instance.docCode}`

  const submit = (e) => {
    e.preventDefault()
    if (!comment.trim()) {
      setErr('Vui lòng nhập lý do cụ thể trước khi xác nhận.')
      return
    }
    onConfirm(comment.trim())
  }

  return (
    <Modal
      title={title}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
          <button type="submit" form="decision-reason-form" className={`btn sm ${isReject ? 'danger' : 'warning'}`} disabled={busy}>
            {isReject ? <XCircle size={14} /> : <RotateCcw size={14} />}
            {busy ? 'Đang xử lý...' : (isReject ? 'Xác nhận Từ chối' : 'Xác nhận Trả lại')}
          </button>
        </>
      }
    >
      <form id="decision-reason-form" onSubmit={submit} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
        {err && <div className="flash err" style={{ marginBottom: 0 }}>{err}</div>}
        <div className="muted">
          Hồ sơ <b>{instance.docCode}</b> ({fmtMoney(instance.Amount ?? instance.amount)}) đang ở <b>Cấp {instance.currentLevel}/{instance.totalLevels}</b> ({instance.currentStepRole}).
        </div>
        <div>
          <label>Lý do {isReject ? 'từ chối' : 'trả lại'} (bắt buộc) *</label>
          <textarea
            rows={4}
            autoFocus
            required
            value={comment}
            onChange={(e) => { setComment(e.target.value); setErr('') }}
            placeholder={isReject ? 'Nêu rõ lý do từ chối phê duyệt để lưu nhật ký kiểm toán...' : 'Nêu rõ hạng mục cần điều chỉnh trước khi trình lại...'}
          />
        </div>
      </form>
    </Modal>
  )
}
