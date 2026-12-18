import React, { useCallback, useEffect, useMemo, useState } from 'react'
import {
  AlertTriangle,
  CheckCircle2,
  Clock,
  Forward,
  Inbox,
  Pencil,
  Plus,
  RefreshCw,
  Send,
  Settings2,
  ShieldCheck,
  Trash2,
  UserCheck
} from 'lucide-react'
import {
  api,
  exportTablePdf,
  exportTableXlsx,
  fmtDateTime,
  fmtMoney,
  fmtNum
} from '../api'
import { Flash, Modal } from '../components/UiKit'
import {
  ApprovalChainBuilder,
  ApprovalProgressStepper,
  ApprovalStatusBadge,
  ApprovalStepTimeline,
  DecisionReasonModal,
  DelegateApproverModal,
  DOC_TYPE_LABELS,
  docTypeLabel,
  formatSlaRemaining
} from '../components/ApprovalWorkflowComponents'
import {
  VinaEmptyState,
  VinaKpiStrip,
  VinaListToolbar,
  VinaSkeletonTable,
  useVinaPageExport
} from '../vinacore-ui/index.js'

const DEFAULT_STEPS = [
  { level: 1, role: 'QL Kho vận', timeoutHours: 12, escalateToRole: 'Kế toán trưởng' },
  { level: 2, role: 'Kế toán trưởng', timeoutHours: 24, escalateToRole: 'Giám đốc' }
]

const EMPTY_RULE_FORM = {
  id: 0,
  docType: 'PNK',
  ruleName: '',
  minAmount: 0,
  maxAmount: '',
  isActive: true,
  steps: DEFAULT_STEPS
}

export default function ApprovalMatrixPage() {
  const [tab, setTab] = useState('inbox') // 'inbox' | 'rules'
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  // Inbox state
  const [scope, setScope] = useState('all')
  const [docTypeFilter, setDocTypeFilter] = useState('ALL')
  const [searchQ, setSearchQ] = useState('')
  const [inboxItems, setInboxItems] = useState([])
  const [summary, setSummary] = useState({
    total: 0,
    pendingMe: 0,
    delegated: 0,
    overdue: 0,
    approved: 0,
    rejected: 0
  })
  const [selectedId, setSelectedId] = useState(null)

  // Rules state
  const [rules, setRules] = useState([])
  const [ruleModal, setRuleModal] = useState(null)

  // Modals
  const [delegateModal, setDelegateModal] = useState(false)
  const [reasonModal, setReasonModal] = useState({ open: false, action: 'Reject' })
  const [submitModal, setSubmitModal] = useState(false)
  const [submitDraft, setSubmitDraft] = useState({
    docType: 'PNK',
    docCode: '',
    amount: 75000000,
    warehouse: 'KHO-HN',
    note: ''
  })

  const flash = useCallback((ok, text) => {
    setMsg({ ok, text })
    if (ok) {
      window.setTimeout(() => setMsg((cur) => (cur?.text === text ? null : cur)), 5500)
    }
  }, [])

  const loadInbox = useCallback(async () => {
    setLoading(true)
    try {
      const res = await api.approvalMatrix.inbox({
        scope,
        docType: docTypeFilter !== 'ALL' ? docTypeFilter : '',
        q: searchQ
      })
      const items = res?.items || []
      setInboxItems(items)
      if (res?.summary) setSummary(res.summary)
      setSelectedId((cur) => {
        if (cur && items.some((x) => x.id === cur)) return cur
        return items[0]?.id || null
      })
    } catch (e) {
      flash(false, e?.message || 'Không tải được hộp thư phê duyệt.')
    } finally {
      setLoading(false)
    }
  }, [scope, docTypeFilter, searchQ, flash])

  const loadRules = useCallback(async () => {
    setLoading(true)
    try {
      const res = await api.approvalMatrix.rules(docTypeFilter !== 'ALL' ? docTypeFilter : '')
      setRules(res?.items || [])
    } catch (e) {
      flash(false, e?.message || 'Không tải được ma trận ngưỡng phê duyệt.')
    } finally {
      setLoading(false)
    }
  }, [docTypeFilter, flash])

  useEffect(() => {
    if (tab === 'inbox') loadInbox()
    else loadRules()
  }, [tab, loadInbox, loadRules])

  const selectedInstance = useMemo(
    () => inboxItems.find((i) => i.id === selectedId) || inboxItems[0] || null,
    [inboxItems, selectedId]
  )

  const handleApproveOneClick = async () => {
    if (!selectedInstance) return
    setBusy(true)
    try {
      const res = await api.approvalMatrix.decide(selectedInstance.id, {
        action: 'Approve',
        comment: `Phê duyệt cấp ${selectedInstance.currentLevel} qua Hộp thư hợp nhất`
      })
      flash(true, res?.msg || 'Đã phê duyệt thành công.')
      await loadInbox()
    } catch (e) {
      flash(false, e?.message || 'Phê duyệt thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleReasonConfirm = async (comment) => {
    if (!selectedInstance) return
    setBusy(true)
    try {
      const res = await api.approvalMatrix.decide(selectedInstance.id, {
        action: reasonModal.action,
        comment
      })
      setReasonModal({ open: false, action: 'Reject' })
      flash(true, res?.msg || 'Đã cập nhật quyết định phê duyệt.')
      await loadInbox()
    } catch (e) {
      flash(false, e?.message || 'Thao tác thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleDelegateConfirm = async (delegateTo, comment) => {
    if (!selectedInstance) return
    setBusy(true)
    try {
      const res = await api.approvalMatrix.decide(selectedInstance.id, {
        action: 'Delegate',
        delegateTo,
        comment
      })
      setDelegateModal(false)
      flash(true, res?.msg || 'Đã ủy quyền phê duyệt.')
      await loadInbox()
    } catch (e) {
      flash(false, e?.message || 'Ủy quyền thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleEscalateOverdue = async () => {
    setBusy(true)
    try {
      const res = await api.approvalMatrix.escalateOverdue()
      flash(true, res?.msg || `Đã leo thang ${res?.escalatedCount || 0} hồ sơ quá hạn.`)
      await loadInbox()
    } catch (e) {
      flash(false, e?.message || 'Leo thang quá hạn thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleSubmitManual = async (e) => {
    e.preventDefault()
    if (!submitDraft.docCode.trim()) return flash(false, 'Vui lòng nhập mã chứng từ.')
    setBusy(true)
    try {
      const res = await api.approvalMatrix.submit({
        docType: submitDraft.docType,
        docId: submitDraft.docCode.trim(),
        docCode: submitDraft.docCode.trim(),
        amount: Number(submitDraft.amount) || 0,
        metadata: {
          warehouse: submitDraft.warehouse,
          note: submitDraft.note || 'Trình duyệt từ Ma trận Phê duyệt'
        }
      })
      setSubmitModal(false)
      setSubmitDraft({ docType: 'PNK', docCode: '', amount: 75000000, warehouse: 'KHO-HN', note: '' })
      flash(true, res?.msg || 'Đã trình duyệt chứng từ.')
      setTab('inbox')
      setScope('all')
      await loadInbox()
      if (res?.instance?.id) setSelectedId(res.instance.id)
    } catch (e2) {
      flash(false, e2?.message || 'Trình duyệt thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleSaveRule = async (e) => {
    e.preventDefault()
    if (!ruleModal) return
    if (!ruleModal.ruleName.trim()) return flash(false, 'Vui lòng nhập tên quy tắc.')
    setBusy(true)
    try {
      const payload = {
        docType: ruleModal.docType,
        ruleName: ruleModal.ruleName.trim(),
        minAmount: Number(ruleModal.minAmount) || 0,
        maxAmount: ruleModal.maxAmount === '' || ruleModal.maxAmount === null ? null : Number(ruleModal.maxAmount),
        isActive: Boolean(ruleModal.isActive),
        steps: ruleModal.steps
      }
      const res = ruleModal.id > 0
        ? await api.approvalMatrix.updateRule(ruleModal.id, payload)
        : await api.approvalMatrix.createRule(payload)
      setRuleModal(null)
      flash(true, res?.msg || 'Đã lưu quy tắc ma trận phê duyệt.')
      await loadRules()
    } catch (err) {
      flash(false, err?.message || 'Lưu quy tắc thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleDeleteRule = async (r) => {
    if (!window.confirm(`Xóa quy tắc "${r.ruleName}"?`)) return
    setBusy(true)
    try {
      await api.approvalMatrix.deleteRule(r.id)
      flash(true, `Đã xóa quy tắc "${r.ruleName}".`)
      await loadRules()
    } catch (err) {
      flash(false, err?.message || 'Xóa quy tắc thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const exportRows = useMemo(() => {
    if (tab === 'rules') {
      return rules.map((r) => ({
        'Loại chứng từ': docTypeLabel(r.docType),
        'Tên quy tắc': r.ruleName,
        'Ngưỡng từ (VNĐ)': r.minAmount,
        'Ngưỡng đến (VNĐ)': r.maxAmount ?? 'Không giới hạn',
        'Số cấp': (r.steps || []).length,
        'Chuỗi duyệt': (r.steps || []).map((s) => `L${s.level}:${s.role}(${s.timeoutHours}h)`).join(' -> '),
        'Trạng thái': r.isActive ? 'Đang bật' : 'Tạm ngưng'
      }))
    }
    return inboxItems.map((i) => ({
      'Mã chứng từ': i.docCode,
      'Loại': docTypeLabel(i.docType),
      'Quy tắc áp dụng': i.ruleName,
      'Giá trị (VNĐ)': i.amount,
      'Cấp hiện tại': `${i.currentLevel}/${i.totalLevels}`,
      'Vai trò đang chờ': i.currentStepRole,
      'Ủy quyền': i.delegatedTo || '—',
      'Người trình': i.requestedBy,
      'Hạn SLA': fmtDateTime(i.dueAtUtc),
      'Trạng thái': i.status
    }))
  }, [tab, rules, inboxItems])

  useVinaPageExport({
    title: tab === 'rules' ? 'Ma trận Ngưỡng Phê duyệt' : 'Hộp thư Phê duyệt Hợp nhất',
    onExportExcel: () => exportTableXlsx({
      title: tab === 'rules' ? 'Ma trận Ngưỡng Phê duyệt' : 'Hộp thư Phê duyệt Hợp nhất',
      subtitle: `Tổng số bản ghi: ${exportRows.length}`,
      fileName: tab === 'rules' ? 'ma-tran-phe-duyet.xlsx' : 'hop-thu-phe-duyet.xlsx',
      rows: exportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: tab === 'rules' ? 'Ma trận Ngưỡng Phê duyệt' : 'Hộp thư Phê duyệt Hợp nhất',
      subtitle: `Tổng số bản ghi: ${exportRows.length}`,
      fileName: tab === 'rules' ? 'ma-tran-phe-duyet.pdf' : 'hop-thu-phe-duyet.pdf',
      rows: exportRows
    })
  }, [tab, exportRows])

  const kpiItems = useMemo(() => [
    {
      key: 'pending_me',
      label: 'Chờ tôi phê duyệt',
      value: fmtNum(summary.pendingMe),
      delta: 'Ưu tiên xử lý',
      deltaType: summary.pendingMe > 0 ? 'down' : 'up',
      tone: 'brand',
      icon: <Inbox size={16} />,
      active: tab === 'inbox' && scope === 'pending_me',
      onClick: () => { setTab('inbox'); setScope('pending_me') }
    },
    {
      key: 'overdue',
      label: 'Quá hạn SLA (Cần leo thang)',
      value: fmtNum(summary.overdue),
      delta: summary.overdue > 0 ? 'Quá hạn' : 'Đúng hạn',
      deltaType: summary.overdue > 0 ? 'down' : 'up',
      tone: summary.overdue > 0 ? 'danger' : 'success',
      icon: <AlertTriangle size={16} />,
      active: tab === 'inbox' && scope === 'overdue',
      onClick: () => { setTab('inbox'); setScope('overdue') }
    },
    {
      key: 'delegated',
      label: 'Đang ủy quyền duyệt',
      value: fmtNum(summary.delegated),
      subtext: 'Chuyển tiếp vai trò thay thế',
      tone: 'info',
      icon: <UserCheck size={16} />,
      active: tab === 'inbox' && scope === 'delegated',
      onClick: () => { setTab('inbox'); setScope('delegated') }
    },
    {
      key: 'approved',
      label: 'Đã duyệt hoàn tất',
      value: fmtNum(summary.approved),
      subtext: `Từ chối / Trả lại: ${summary.rejected}`,
      tone: 'success',
      icon: <CheckCircle2 size={16} />,
      active: tab === 'inbox' && scope === 'all',
      onClick: () => { setTab('inbox'); setScope('all') }
    }
  ], [summary, tab, scope])

  const metadataEntries = useMemo(() => {
    const m = selectedInstance?.metadata
    if (!m || typeof m !== 'object') return []
    return Object.entries(m).filter(([, v]) => v !== null && v !== undefined && typeof v !== 'object')
  }, [selectedInstance])

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
      {/* Header Banner */}
      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header" style={{ marginBottom: 10 }}>
          <div>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
              <span className="badge primary">
                <ShieldCheck size={13} /> ERP Multi-Step Approval Matrix
              </span>
              <h1 className="card-title">Ma trận Phê duyệt Nhiều cấp &amp; Hộp thư Hợp nhất</h1>
            </div>
            <div className="muted" style={{ marginTop: 4 }}>
              Cấu hình ngưỡng giá trị phê duyệt (PNK/PXK &gt; 50M, Kiểm kê/Hủy hàng &gt; 10M), tự động leo thang SLA quá hạn, ủy quyền duyệt và xử lý 1 chạm.
            </div>
          </div>

          <div className="row">
            <button type="button" className="btn ghost sm" disabled={busy} onClick={() => setSubmitModal(true)}>
              <Send size={14} /> Trình duyệt nhanh
            </button>
            <button
              type="button"
              className={`btn sm ${summary.overdue > 0 ? 'warning' : 'ghost'}`}
              disabled={busy}
              onClick={handleEscalateOverdue}
            >
              <AlertTriangle size={14} /> Leo thang Quá hạn ({summary.overdue})
            </button>
          </div>
        </div>

        <div className="tabs" style={{ marginBottom: 0 }}>
          <button type="button" className={`tab-btn ${tab === 'inbox' ? 'active' : ''}`} onClick={() => setTab('inbox')}>
            <Inbox size={14} style={{ verticalAlign: -2, marginRight: 5 }} /> Hộp thư Phê duyệt ({summary.total})
          </button>
          <button type="button" className={`tab-btn ${tab === 'rules' ? 'active' : ''}`} onClick={() => setTab('rules')}>
            <Settings2 size={14} style={{ verticalAlign: -2, marginRight: 5 }} /> Ma trận Ngưỡng &amp; Chuỗi duyệt ({rules.length || 10})
          </button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <VinaKpiStrip items={kpiItems} loading={loading && inboxItems.length === 0 && rules.length === 0} />

      {/* ════════ TAB 1: UNIFIED APPROVAL INBOX (SPLIT PANE) ════════ */}
      {tab === 'inbox' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <VinaListToolbar
            searchValue={searchQ}
            onSearchChange={setSearchQ}
            searchPlaceholder="Tìm mã chứng từ (PN-, PX-, KK-, HY-), quy tắc, người trình..."
            filters={[
              { key: 'pending_me', label: 'Chờ tôi duyệt', count: summary.pendingMe, active: scope === 'pending_me', onClick: () => setScope('pending_me') },
              { key: 'delegated', label: 'Đang ủy quyền', count: summary.delegated, active: scope === 'delegated', onClick: () => setScope('delegated') },
              { key: 'overdue', label: 'Quá hạn SLA', count: summary.overdue, active: scope === 'overdue', onClick: () => setScope('overdue') },
              { key: 'all', label: 'Tất cả hồ sơ', count: summary.total, active: scope === 'all', onClick: () => setScope('all') }
            ]}
            extra={
              <div className="row">
                <select
                  aria-label="Lọc loại chứng từ"
                  value={docTypeFilter}
                  onChange={(e) => setDocTypeFilter(e.target.value)}
                  style={{ width: 'auto', minWidth: 165 }}
                >
                  <option value="ALL">Tất cả loại chứng từ</option>
                  {Object.entries(DOC_TYPE_LABELS).map(([k, v]) => (
                    <option key={k} value={k}>{v}</option>
                  ))}
                </select>
                <button type="button" className="btn ghost sm" onClick={loadInbox} disabled={loading} title="Làm mới">
                  <RefreshCw size={14} />
                </button>
              </div>
            }
          />

          {loading ? (
            <VinaSkeletonTable rows={6} columns={5} />
          ) : inboxItems.length === 0 ? (
            <VinaEmptyState
              title="Không có hồ sơ phê duyệt khớp bộ lọc"
              description="Thử chuyển sang mục Tất cả hồ sơ hoặc bấm Trình duyệt nhanh để khởi tạo luồng mới."
              action={{ label: 'Xem tất cả hồ sơ', onClick: () => { setScope('all'); setDocTypeFilter('ALL'); setSearchQ('') } }}
            />
          ) : (
            <div className="approval-split-pane">
              {/* Left Queue Pane */}
              <div className="approval-queue-list" role="listbox" aria-label="Danh sách hồ sơ chờ phê duyệt">
                {inboxItems.map((item) => {
                  const isSelected = selectedInstance?.id === item.id
                  const sla = formatSlaRemaining(item.dueAtUtc, item.status)
                  return (
                    <button
                      key={item.id}
                      type="button"
                      role="option"
                      aria-selected={isSelected}
                      className={`approval-queue-item ${isSelected ? 'is-selected' : ''}`}
                      onClick={() => setSelectedId(item.id)}
                    >
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
                        <span className="mono" style={{ fontWeight: 800, fontSize: 14, color: '#0f172a' }}>{item.docCode}</span>
                        <ApprovalStatusBadge status={item.status} isOverdue={item.isOverdue} />
                      </div>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, fontSize: 12.5 }}>
                        <span className="pill">{docTypeLabel(item.docType)}</span>
                        <strong className="tnum" style={{ color: '#00703c' }}>{fmtMoney(item.amount)}</strong>
                      </div>
                      <div className="muted" style={{ fontSize: 12, display: 'flex', justifyContent: 'space-between', gap: 6, flexWrap: 'wrap' }}>
                        <span>Cấp {item.currentLevel}/{item.totalLevels}: <b>{item.currentStepRole}</b></span>
                        {sla && (
                          <span style={{ color: sla.overdue ? '#dc2626' : '#d97706', fontWeight: 700 }}>
                            <Clock size={11} style={{ verticalAlign: -1, marginRight: 3 }} />{sla.label}
                          </span>
                        )}
                      </div>
                      {item.delegatedTo && (
                        <div style={{ fontSize: 11.5, color: '#0284c7', fontWeight: 600 }}>
                          Ủy quyền tới: {item.delegatedTo}
                        </div>
                      )}
                    </button>
                  )
                })}
              </div>

              {/* Right Detail & Decision Pane */}
              {selectedInstance && (
                <div
                  style={{
                    border: '1px solid #e2e8f0',
                    borderRadius: 12,
                    padding: 16,
                    background: '#ffffff',
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 14
                  }}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 12, flexWrap: 'wrap', borderBottom: '1px solid #f1f5f9', paddingBottom: 12 }}>
                    <div>
                      <div className="muted" style={{ fontSize: 12 }}>{docTypeLabel(selectedInstance.docType)} · Hồ sơ #{selectedInstance.id}</div>
                      <h2 style={{ margin: '2px 0 4px', fontSize: 18, fontWeight: 800 }}>
                        {selectedInstance.docCode}
                      </h2>
                      <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                        <ApprovalStatusBadge status={selectedInstance.status} isOverdue={selectedInstance.isOverdue} />
                        <span className="pill">{selectedInstance.ruleName}</span>
                      </div>
                    </div>

                    <div style={{ textAlign: 'right' }}>
                      <div className="muted" style={{ fontSize: 11.5 }}>Giá trị chứng từ</div>
                      <div className="tnum" style={{ fontSize: 20, fontWeight: 800, color: '#00703c' }}>
                        {fmtMoney(selectedInstance.amount)}
                      </div>
                    </div>
                  </div>

                  {/* Document Summary Grid */}
                  <div className="dl" style={{ marginBottom: 0 }}>
                    <div className="dl-item"><span className="k">Người đề xuất</span><span className="v">{selectedInstance.requestedBy}</span></div>
                    <div className="dl-item"><span className="k">Thời điểm trình</span><span className="v">{fmtDateTime(selectedInstance.createdAtUtc)}</span></div>
                    <div className="dl-item"><span className="k">Hạn chót SLA cấp {selectedInstance.currentLevel}</span><span className="v">{fmtDateTime(selectedInstance.dueAtUtc)}</span></div>
                    <div className="dl-item"><span className="k">Vai trò đang xử lý</span><span className="v">{selectedInstance.currentStepRole}</span></div>
                    {metadataEntries.map(([k, v]) => (
                      <div className="dl-item" key={k}>
                        <span className="k">{k}</span>
                        <span className="v">{String(v)}</span>
                      </div>
                    ))}
                  </div>

                  {/* Multi-level Approval Progress Stepper + 1-click Actions */}
                  <ApprovalProgressStepper
                    instance={selectedInstance}
                    busy={busy}
                    onApprove={handleApproveOneClick}
                    onOpenReasonModal={(act) => setReasonModal({ open: true, action: act })}
                    onOpenDelegate={() => setDelegateModal(true)}
                  />

                  {/* Chronological Decision Timeline */}
                  <div>
                    <div className="section-h" style={{ marginTop: 4 }}>
                      <span>Lịch sử Phê duyệt &amp; Leo thang ({(selectedInstance.decisionLogs || []).length} sự kiện)</span>
                    </div>
                    <ApprovalStepTimeline instance={selectedInstance} />
                  </div>
                </div>
              )}
            </div>
          )}
        </div>
      )}

      {/* ════════ TAB 2: APPROVAL MATRIX RULES TABLE ════════ */}
      {tab === 'rules' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">Bảng Ma trận Ngưỡng Phê duyệt theo Loại chứng từ</h2>
              <div className="muted">Tự động chọn chuỗi phê duyệt tương ứng khi chứng từ vượt ngưỡng giá trị quy định.</div>
            </div>
            <div className="row">
              <select
                aria-label="Lọc theo loại chứng từ"
                value={docTypeFilter}
                onChange={(e) => setDocTypeFilter(e.target.value)}
                style={{ width: 'auto', minWidth: 165 }}
              >
                <option value="ALL">Tất cả loại chứng từ</option>
                {Object.entries(DOC_TYPE_LABELS).map(([k, v]) => (
                  <option key={k} value={k}>{v}</option>
                ))}
              </select>
              <button
                type="button"
                className="btn sm"
                onClick={() => setRuleModal({ ...EMPTY_RULE_FORM, steps: DEFAULT_STEPS.map((s) => ({ ...s })) })}
              >
                <Plus size={14} /> Thêm quy tắc Ma trận
              </button>
            </div>
          </div>

          {loading ? (
            <VinaSkeletonTable rows={6} columns={7} />
          ) : rules.length === 0 ? (
            <VinaEmptyState
              title="Chưa có quy tắc ma trận phê duyệt"
              description="Tạo quy tắc ngưỡng giá trị đầu tiên để kích hoạt luồng duyệt nhiều cấp."
              action={{ label: '+ Thêm quy tắc', onClick: () => setRuleModal({ ...EMPTY_RULE_FORM }) }}
            />
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Loại chứng từ</th>
                    <th>Tên quy tắc</th>
                    <th className="right">Từ ngưỡng (VNĐ)</th>
                    <th className="right">Đến ngưỡng (VNĐ)</th>
                    <th>Chuỗi cấp duyệt &amp; Leo thang SLA</th>
                    <th>Trạng thái</th>
                    <th style={{ width: 130 }}>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {rules.map((r) => (
                    <tr key={r.id}>
                      <td><span className="pill">{docTypeLabel(r.docType)}</span></td>
                      <td><strong>{r.ruleName}</strong></td>
                      <td className="right mono tnum">{fmtMoney(r.minAmount)}</td>
                      <td className="right mono tnum">{r.maxAmount !== null && r.maxAmount !== undefined ? fmtMoney(r.maxAmount) : 'Không giới hạn'}</td>
                      <td>
                        <div style={{ display: 'flex', gap: 5, flexWrap: 'wrap' }}>
                          {(r.steps || []).map((s) => (
                            <span key={s.level} className="badge primary">
                              L{s.level}: {s.role} ({s.timeoutHours}h → {s.escalateToRole})
                            </span>
                          ))}
                        </div>
                      </td>
                      <td>
                        <span className={`badge ${r.isActive ? 'success' : 'secondary'}`}>
                          {r.isActive ? 'Đang áp dụng' : 'Tạm ngưng'}
                        </span>
                      </td>
                      <td>
                        <div className="row">
                          <button
                            type="button"
                            className="btn ghost xs"
                            onClick={() => setRuleModal({
                              id: r.id,
                              docType: r.docType,
                              ruleName: r.ruleName,
                              minAmount: r.minAmount,
                              maxAmount: r.maxAmount ?? '',
                              isActive: r.isActive,
                              steps: (r.steps || []).map((s) => ({ ...s }))
                            })}
                          >
                            <Pencil size={12} /> Sửa
                          </button>
                          <button type="button" className="btn danger xs" onClick={() => handleDeleteRule(r)}>
                            <Trash2 size={12} />
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {/* Rule Create / Edit Modal with ApprovalChainBuilder */}
      {ruleModal && (
        <Modal
          title={ruleModal.id > 0 ? `Sửa quy tắc Ma trận — ${ruleModal.ruleName}` : 'Thêm quy tắc Ma trận Phê duyệt'}
          size="wide"
          onClose={() => setRuleModal(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setRuleModal(null)}>Hủy</button>
              <button type="submit" form="approval-rule-form" className="btn sm" disabled={busy}>
                {busy ? 'Đang lưu...' : 'Lưu quy tắc Ma trận'}
              </button>
            </>
          }
        >
          <form id="approval-rule-form" onSubmit={handleSaveRule} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div className="form-grid">
              <div>
                <label>Loại chứng từ *</label>
                <select value={ruleModal.docType} onChange={(e) => setRuleModal({ ...ruleModal, docType: e.target.value })}>
                  {Object.entries(DOC_TYPE_LABELS).map(([k, v]) => (
                    <option key={k} value={k}>{v}</option>
                  ))}
                </select>
              </div>
              <div>
                <label>Tên quy tắc *</label>
                <input
                  required
                  value={ruleModal.ruleName}
                  onChange={(e) => setRuleModal({ ...ruleModal, ruleName: e.target.value })}
                  placeholder="VD: PNK Giá trị cao (> 50M VND)"
                />
              </div>
              <div>
                <label>Ngưỡng tối thiểu (VNĐ) *</label>
                <input
                  type="number"
                  min="0"
                  required
                  value={ruleModal.minAmount}
                  onChange={(e) => setRuleModal({ ...ruleModal, minAmount: e.target.value })}
                />
              </div>
              <div>
                <label>Ngưỡng tối đa (để trống = không giới hạn)</label>
                <input
                  type="number"
                  min="0"
                  value={ruleModal.maxAmount}
                  onChange={(e) => setRuleModal({ ...ruleModal, maxAmount: e.target.value })}
                  placeholder="Không giới hạn"
                />
              </div>
            </div>

            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
              <input
                type="checkbox"
                checked={ruleModal.isActive}
                onChange={(e) => setRuleModal({ ...ruleModal, isActive: e.target.checked })}
              />
              <span>Kích hoạt áp dụng quy tắc này ngay</span>
            </label>

            <ApprovalChainBuilder
              steps={ruleModal.steps}
              onChange={(steps) => setRuleModal({ ...ruleModal, steps })}
            />
          </form>
        </Modal>
      )}

      {/* Quick Submit Modal */}
      {submitModal && (
        <Modal
          title="Trình duyệt chứng từ theo Ma trận"
          onClose={() => setSubmitModal(false)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setSubmitModal(false)}>Đóng</button>
              <button type="submit" form="quick-submit-approval" className="btn sm" disabled={busy}>
                <Send size={14} /> {busy ? 'Đang trình...' : 'Trình duyệt ngay'}
              </button>
            </>
          }
        >
          <form id="quick-submit-approval" onSubmit={handleSubmitManual} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div className="form-grid">
              <div>
                <label>Loại chứng từ *</label>
                <select value={submitDraft.docType} onChange={(e) => setSubmitDraft({ ...submitDraft, docType: e.target.value })}>
                  {Object.entries(DOC_TYPE_LABELS).map(([k, v]) => (
                    <option key={k} value={k}>{v}</option>
                  ))}
                </select>
              </div>
              <div>
                <label>Mã chứng từ *</label>
                <input
                  required
                  value={submitDraft.docCode}
                  onChange={(e) => setSubmitDraft({ ...submitDraft, docCode: e.target.value })}
                  placeholder="VD: PN-2026-099"
                />
              </div>
              <div>
                <label>Giá trị chứng từ (VNĐ) *</label>
                <input
                  type="number"
                  min="0"
                  required
                  value={submitDraft.amount}
                  onChange={(e) => setSubmitDraft({ ...submitDraft, amount: e.target.value })}
                />
              </div>
              <div>
                <label>Kho liên quan</label>
                <input
                  value={submitDraft.warehouse}
                  onChange={(e) => setSubmitDraft({ ...submitDraft, warehouse: e.target.value })}
                />
              </div>
            </div>
            <div>
              <label>Ghi chú trình duyệt</label>
              <textarea
                rows={2}
                value={submitDraft.note}
                onChange={(e) => setSubmitDraft({ ...submitDraft, note: e.target.value })}
                placeholder="Nội dung chứng từ cần phê duyệt..."
              />
            </div>
          </form>
        </Modal>
      )}

      <DelegateApproverModal
        open={delegateModal}
        instance={selectedInstance}
        busy={busy}
        onClose={() => setDelegateModal(false)}
        onConfirm={handleDelegateConfirm}
      />

      <DecisionReasonModal
        open={reasonModal.open}
        action={reasonModal.action}
        instance={selectedInstance}
        busy={busy}
        onClose={() => setReasonModal({ open: false, action: 'Reject' })}
        onConfirm={handleReasonConfirm}
      />
    </div>
  )
}
