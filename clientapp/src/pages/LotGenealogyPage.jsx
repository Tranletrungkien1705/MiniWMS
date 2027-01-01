import { WmsPending } from '../components/wmsMotion.jsx'
/**
 * LotGenealogyPage.jsx — Truy vết Phả hệ Lô hàng / Serial đa chặng & Mô phỏng Thu hồi (Mock Recall & Quarantine Hold).
 * Routes: /genealogy & /mock-recall
 * Components: GenealogyGraph, BlastRadiusSummary, RecallSimulator, QuarantineActionModal
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import {
  AlertTriangle,
  ArrowRight,
  Boxes,
  CheckCircle2,
  GitBranch,
  Layers,
  Lock,
  Package,
  RefreshCw,
  Search,
  ShieldAlert,
  Truck,
  Warehouse
} from 'lucide-react'
import {
  api,
  exportTablePdf,
  exportTableXlsx,
  fmtDate,
  fmtDateTime,
  fmtMoney,
  fmtNum
} from '../api'
import { Flash, Modal } from '../components/UiKit'
import {
  VinaEmptyState,
  VinaKpiStrip,
  VinaSkeletonTable,
  useVinaPageExport
} from '../vinacore-ui/index.js'

const STAGE_META = {
  SUPPLIER_PO: { label: 'Nhà cung cấp', color: '#0284c7', bg: '#f0f9ff', border: '#bae6fd', order: 1 },
  RECEIVING_PNK: { label: 'Phiếu Nhập (PNK)', color: '#059669', bg: '#ecfdf5', border: '#a7f3d0', order: 2 },
  PUTAWAY_BIN: { label: 'Vị trí Bin / Kệ', color: '#0d9488', bg: '#f0fdfa', border: '#99f6e4', order: 3 },
  PALLET_SSCC: { label: 'Pallet / SSCC', color: '#4f46e5', bg: '#eef2ff', border: '#c7d2fe', order: 4 },
  PICK_WAVE: { label: 'Pick Wave', color: '#d97706', bg: '#fffbeb', border: '#fde68a', order: 5 },
  OUTBOUND_PXK: { label: 'Phiếu Xuất (PXK)', color: '#ea580c', bg: '#fff7ed', border: '#fed7aa', order: 6 },
  DEALER: { label: 'Đại lý / Xưởng', color: '#7c3aed', bg: '#f5f3ff', border: '#ddd6fe', order: 7 },
  QUARANTINE_HOLD: { label: 'Cách ly (Hold)', color: '#dc2626', bg: '#fef2f2', border: '#fecaca', order: 8 }
}

const SEVERITY_META = {
  CRITICAL: { label: 'Khẩn cấp (Critical)', cls: 'badge danger' },
  HIGH: { label: 'Cao (High)', cls: 'badge warning' },
  MEDIUM: { label: 'Trung bình', cls: 'badge info' },
  LOW: { label: 'Thấp', cls: 'badge secondary' }
}

const STATUS_META = {
  SIMULATED: { label: 'Đã mô phỏng', cls: 'badge info' },
  QUARANTINED: { label: 'Đã cách ly kho', cls: 'badge danger' },
  CLOSED: { label: 'Đã đóng', cls: 'badge success' }
}

export function BlastRadiusSummary({ blastRadius }) {
  if (!blastRadius) return null

  const kpis = [
    {
      label: 'Nút phả hệ ảnh hưởng',
      value: fmtNum(blastRadius.totalNodes || 0),
      sub: `${fmtNum(blastRadius.totalEdges || 0)} liên kết đa chặng`,
      tone: 'brand'
    },
    {
      label: 'Tồn kho tại Bin (Khả dụng)',
      value: `${fmtNum(blastRadius.inStockAvailableQty || 0)} / ${fmtNum(blastRadius.inStockTotalQty || 0)}`,
      sub: `${fmtNum(blastRadius.impactedBinsCount || 0)} vị trí Bin`,
      tone: 'ok'
    },
    {
      label: 'Đã cách ly (Quarantine)',
      value: fmtNum(blastRadius.quarantinedBlockQty || 0),
      sub: blastRadius.quarantinedBlockQty > 0 ? 'Đang khóa xuất kho' : 'Chưa phong tỏa',
      tone: blastRadius.quarantinedBlockQty > 0 ? 'danger' : 'neutral'
    },
    {
      label: 'Đã xuất Đại lý / Xưởng',
      value: fmtNum(blastRadius.shippedQty || 0),
      sub: `${fmtNum(blastRadius.impactedDealersCount || 0)} đại lý · ${fmtMoney(blastRadius.estimatedExposureValue || 0)}`,
      tone: 'warn'
    }
  ]

  const chips = [
    { title: 'Lô ảnh hưởng', items: blastRadius.impactedLots || [], color: '#00703c' },
    { title: 'Vị trí Bin', items: blastRadius.impactedBins || [], color: '#0d9488' },
    { title: 'Pallet / SSCC', items: blastRadius.impactedPallets || [], color: '#4f46e5' },
    { title: 'Chứng từ liên quan', items: blastRadius.impactedDocs || [], color: '#d97706' },
    { title: 'Đại lý / Khách nhận', items: blastRadius.impactedDealers || [], color: '#7c3aed' }
  ]

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
      <VinaKpiStrip items={kpis} />
      <div className="card" style={{ marginBottom: 0, padding: '14px 16px' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 8, marginBottom: 10 }}>
          <div style={{ fontWeight: 700, fontSize: 14, display: 'flex', alignItems: 'center', gap: 8 }}>
            <ShieldAlert size={16} color="#d97706" />
            <span>Phạm vi ảnh hưởng (Blast Radius) — {blastRadius.targetLotOrSerial || '—'}</span>
          </div>
          {blastRadius.productCode && (
            <span className="badge secondary mono">
              {blastRadius.productCode} · {blastRadius.productName}
            </span>
          )}
        </div>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 10 }}>
          {chips.map((group) => (
            <div key={group.title} style={{ background: '#f8fafc', border: '1px solid #e2e8f0', borderRadius: 10, padding: '10px 12px' }}>
              <div style={{ fontSize: 11.5, fontWeight: 700, color: '#475569', marginBottom: 6 }}>
                {group.title} ({group.items.length})
              </div>
              {group.items.length === 0 ? (
                <div className="muted" style={{ fontSize: 12 }}>Không ghi nhận</div>
              ) : (
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5 }}>
                  {group.items.map((val) => (
                    <span
                      key={val}
                      style={{
                        fontSize: 11.5,
                        fontWeight: 600,
                        padding: '2px 7px',
                        borderRadius: 6,
                        background: '#fff',
                        border: `1px solid ${group.color}33`,
                        color: group.color
                      }}
                    >
                      {val}
                    </span>
                  ))}
                </div>
              )}
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}

export function GenealogyGraph({ nodes = [], edges = [], selectedNodeKey, onSelectNode, onPivotTrace }) {
  const lanes = useMemo(() => {
    const grouped = new Map()
    for (const n of nodes) {
      const type = n.nodeType || 'OTHER'
      if (!grouped.has(type)) grouped.set(type, [])
      grouped.get(type).push(n)
    }
    return Array.from(grouped.entries()).sort((a, b) => {
      const oa = STAGE_META[a[0]]?.order ?? 99
      const ob = STAGE_META[b[0]]?.order ?? 99
      return oa - ob
    })
  }, [nodes])

  const selectedNode = useMemo(
    () => nodes.find((n) => n.nodeKey === selectedNodeKey) || nodes[0] || null,
    [nodes, selectedNodeKey]
  )

  if (!nodes.length) {
    return (
      <div className="card" style={{ marginBottom: 0 }}>
        <VinaEmptyState
          title="Chưa có dữ liệu đồ thị phả hệ"
          description="Nhập Số Lô (ví dụ: LOT-2607-A1, LOT-2608-B1) hoặc Số Serial (SN-ACQUY-2608-901) để truy vết ngược và xuôi dòng."
        />
      </div>
    )
  }

  return (
    <div className="card" style={{ marginBottom: 0 }}>
      <div className="card-header">
        <div>
          <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <GitBranch size={17} color="#00703c" />
            <span>Sơ đồ Phả hệ Lô hàng Đa chặng (Multi-Hop BFS)</span>
          </h3>
          <div className="muted">
            Bấm vào từng nút để xem chi tiết chứng từ, vị trí kệ Bin, Pallet/SSCC hoặc truy vết tiếp theo nút đó.
          </div>
        </div>
        <span className="badge info">{nodes.length} nút · {edges.length} chặng liên kết</span>
      </div>

      <div style={{ overflowX: 'auto', maxWidth: '100%', paddingBottom: 6 }}>
        <div style={{ display: 'flex', alignItems: 'stretch', gap: 12, minWidth: Math.max(640, lanes.length * 210) }}>
          {lanes.map(([stageType, stageNodes], idx) => {
            const meta = STAGE_META[stageType] || { label: stageType, color: '#334155', bg: '#f8fafc', border: '#cbd5e1' }
            return (
              <React.Fragment key={stageType}>
                <div
                  style={{
                    flex: '1 1 200px',
                    minWidth: 190,
                    background: '#f8fafc',
                    border: '1px solid #e2e8f0',
                    borderRadius: 12,
                    padding: 10,
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 8
                  }}
                >
                  <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', borderBottom: '1px solid #e2e8f0', paddingBottom: 6 }}>
                    <span style={{ fontSize: 11.5, fontWeight: 800, color: meta.color, textTransform: 'uppercase' }}>
                      {meta.label}
                    </span>
                    <span className="badge secondary">{stageNodes.length}</span>
                  </div>

                  {stageNodes.map((n) => {
                    const isSel = selectedNode?.nodeKey === n.nodeKey
                    return (
                      <button
                        key={n.nodeKey}
                        type="button"
                        onClick={() => onSelectNode && onSelectNode(n)}
                        style={{
                          textAlign: 'left',
                          width: '100%',
                          padding: '9px 10px',
                          borderRadius: 9,
                          border: `1.5px solid ${isSel ? meta.color : meta.border}`,
                          background: isSel ? meta.bg : '#ffffff',
                          boxShadow: isSel ? `0 0 0 2px ${meta.color}22` : 'none',
                          cursor: 'pointer',
                          display: 'flex',
                          flexDirection: 'column',
                          gap: 4
                        }}
                      >
                        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                          <span className="mono" style={{ fontSize: 12, fontWeight: 800, color: '#0f172a', wordBreak: 'break-word' }}>
                            {n.nodeId}
                          </span>
                          <span
                            style={{
                              fontSize: 10,
                              fontWeight: 700,
                              padding: '1px 5px',
                              borderRadius: 99,
                              background: n.hop === 0 ? '#00703c' : n.hop < 0 ? '#0284c7' : '#d97706',
                              color: '#fff'
                            }}
                          >
                            {n.hop === 0 ? 'Gốc' : n.hop > 0 ? `+${n.hop}` : `${n.hop}`}
                          </span>
                        </div>
                        <div style={{ fontSize: 12, color: '#334155', fontWeight: 600 }}>{n.label}</div>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: '#64748b' }}>
                          <span>Lô: {n.lotNo || '—'}</span>
                          <b className="tnum">{fmtNum(n.qty)}</b>
                        </div>
                      </button>
                    )
                  })}
                </div>
                {idx < lanes.length - 1 && (
                  <div style={{ display: 'grid', placeItems: 'center', color: '#94a3b8', flexShrink: 0 }}>
                    <ArrowRight size={18} />
                  </div>
                )}
              </React.Fragment>
            )
          })}
        </div>
      </div>

      {selectedNode && (
        <div
          style={{
            marginTop: 12,
            padding: '12px 14px',
            borderRadius: 10,
            background: '#f8fafc',
            border: '1px solid #e2e8f0',
            display: 'flex',
            flexWrap: 'wrap',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 10
          }}
        >
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 14, fontSize: 12.5 }}>
            <div><span className="muted">Nút đang chọn:</span> <b className="mono">{selectedNode.nodeId}</b> ({selectedNode.label})</div>
            <div><span className="muted">Lô / Serial:</span> <b className="mono">{selectedNode.lotNo || '—'}{selectedNode.serialNo ? ` · ${selectedNode.serialNo}` : ''}</b></div>
            <div><span className="muted">Bin / Pallet:</span> <b>{selectedNode.binCode || '—'}{selectedNode.palletCode ? ` / ${selectedNode.palletCode}` : ''}</b></div>
            <div><span className="muted">Chứng từ:</span> <b className="mono">{selectedNode.docCode || '—'}</b></div>
            <div><span className="muted">Số lượng chặng:</span> <b className="tnum">{fmtNum(selectedNode.qty)}</b></div>
          </div>
          {onPivotTrace && selectedNode.nodeId && (
            <button
              type="button"
              className="btn ghost xs"
              onClick={() => onPivotTrace(selectedNode.lotNo || selectedNode.nodeId)}
            >
              <Search size={13} /> Truy vết từ nút này
            </button>
          )}
        </div>
      )}

      {edges.length > 0 && (
        <div style={{ marginTop: 14 }}>
          <div style={{ fontSize: 12.5, fontWeight: 700, marginBottom: 6, color: '#334155' }}>
            Chi tiết đường đi đa chặng ({edges.length} bước)
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã chặng</th>
                  <th>Từ nút</th>
                  <th>Quan hệ</th>
                  <th>Đến nút</th>
                  <th>Số lô / Serial</th>
                  <th>Vị trí Bin</th>
                  <th>Pallet / Chứng từ</th>
                  <th style={{ textAlign: 'right' }}>Số lượng</th>
                  <th>Thời điểm</th>
                </tr>
              </thead>
              <tbody>
                {edges.map((e) => (
                  <tr key={e.edgeCode}>
                    <td className="mono">{e.edgeCode}</td>
                    <td><span className="badge secondary">{e.sourceNodeType}</span> <b className="mono">{e.sourceNodeId}</b></td>
                    <td><span className="badge info">{e.edgeRelation}</span></td>
                    <td><span className="badge secondary">{e.targetNodeType}</span> <b className="mono">{e.targetNodeId}</b></td>
                    <td className="mono">{e.lotNo}{e.serialNo ? ` / ${e.serialNo}` : ''}</td>
                    <td className="mono">{e.binCode || '—'}</td>
                    <td className="mono">{[e.palletCode, e.docCode].filter(Boolean).join(' · ') || '—'}</td>
                    <td style={{ textAlign: 'right' }} className="tnum"><b>{fmtNum(e.qty)}</b></td>
                    <td>{fmtDateTime(e.eventAtUtc)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  )
}

export function QuarantineActionModal({ open, campaign, binStocks = [], busy, onClose, onConfirm }) {
  const [selectedBins, setSelectedBins] = useState([])
  const [maxQtyPerBin, setMaxQtyPerBin] = useState('')
  const [reason, setReason] = useState('')

  useEffect(() => {
    if (!open) return
    const availBins = binStocks.filter((b) => Number(b.qtyAvailOk) > 0).map((b) => b.invCode)
    setSelectedBins(availBins)
    setMaxQtyPerBin('')
    setReason(campaign ? `Phong tỏa khẩn cấp theo chiến dịch ${campaign.campaignCode}` : '')
  }, [open, campaign, binStocks])

  if (!open || !campaign) return null

  const toggleBin = (code) => {
    setSelectedBins((cur) => (cur.includes(code) ? cur.filter((x) => x !== code) : [...cur, code]))
  }

  const handleSubmit = (e) => {
    e.preventDefault()
    onConfirm({
      binCodes: selectedBins.length > 0 ? selectedBins : null,
      maxQtyPerBin: maxQtyPerBin ? Number(maxQtyPerBin) : null,
      reason: reason.trim()
    })
  }

  return (
    <Modal
      title={`Kích hoạt Cách ly kho (Quarantine Hold) · ${campaign.campaignCode}`}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn ghost sm" onClick={onClose} disabled={busy}>Hủy</button>
          <button type="submit" form="quarantine-form" className="btn danger sm" disabled={busy}>
            <Lock size={14} /> {busy ? 'Đang phong tỏa...' : 'Xác nhận Cách ly tồn kho'}
          </button>
        </>
      }
    >
      <form id="quarantine-form" onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
        <div style={{ background: '#fef2f2', border: '1px solid #fecaca', borderRadius: 10, padding: '10px 12px', fontSize: 12.5, color: '#991b1b' }}>
          Thao tác này sẽ chạy trong <strong>giao dịch nguyên tử (Transaction)</strong>: chuyển toàn bộ hoặc phần tồn khả dụng (<code>QtyAvailOk</code>) của các Bin khớp lô <strong>{campaign.targetLotOrSerial}</strong> sang trạng thái tạm giữ cách ly (<code>QtyBlockOk</code>) và ghi nhật ký kiểm toán.
        </div>

        <div>
          <label>Chọn vị trí Bin cần phong tỏa ({selectedBins.length}/{binStocks.length})</label>
          {binStocks.length === 0 ? (
            <div className="muted">Không có dòng tồn kho Bin nào khả dụng cho lô này (chỉ cập nhật trạng thái chiến dịch).</div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6, maxHeight: 190, overflowY: 'auto', border: '1px solid #e2e8f0', borderRadius: 8, padding: 8 }}>
              {binStocks.map((b) => (
                <label key={b.balanceLotId} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8, margin: 0, cursor: 'pointer', fontSize: 12.5 }}>
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                    <input
                      type="checkbox"
                      checked={selectedBins.includes(b.invCode)}
                      onChange={() => toggleBin(b.invCode)}
                    />
                    <b className="mono">{b.invCode}</b>
                    <span className="muted">({b.warehouseCode} · {b.productLotNo})</span>
                  </span>
                  <span className="tnum">
                    Khả dụng: <b>{fmtNum(b.qtyAvailOk)}</b> · Đang khóa: <b>{fmtNum(b.qtyBlockOk)}</b>
                  </span>
                </label>
              ))}
            </div>
          )}
        </div>

        <div>
          <label>Giới hạn số lượng khóa mỗi Bin (để trống = khóa 100% khả dụng)</label>
          <input
            type="number"
            min="1"
            step="1"
            value={maxQtyPerBin}
            onChange={(e) => setMaxQtyPerBin(e.target.value)}
            placeholder="Để trống để cách ly toàn bộ QtyAvailOk"
            style={{ fontSize: 16 }}
          />
        </div>

        <div>
          <label>Lý do phong tỏa / Biên bản KCS *</label>
          <textarea
            rows={2}
            required
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            placeholder="Nhập lý do cách ly..."
            style={{ fontSize: 16 }}
          />
        </div>
      </form>
    </Modal>
  )
}

export function RecallSimulator({
  targetLotOrSerial,
  direction,
  campaigns = [],
  busy,
  onSimulate,
  onSelectCampaign,
  onOpenQuarantine
}) {
  const [title, setTitle] = useState('')
  const [severity, setSeverity] = useState('HIGH')
  const [reason, setReason] = useState('')

  const handleSubmit = async (e) => {
    e.preventDefault()
    await onSimulate({
      targetLotOrSerial,
      title: title.trim() || `Mô phỏng thu hồi ${targetLotOrSerial}`,
      severity,
      direction,
      reason: reason.trim() || `Kiểm tra phả hệ và phạm vi ảnh hưởng lô ${targetLotOrSerial}`
    })
    setTitle('')
    setReason('')
  }

  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(310px, 1fr))', gap: 16 }}>
      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header">
          <div>
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <AlertTriangle size={17} color="#d97706" />
              <span>Khởi tạo Mô phỏng Thu hồi (Mock Recall)</span>
            </h3>
            <div className="muted">Tính toán Blast Radius và lưu hồ sơ chiến dịch thu hồi giả lập.</div>
          </div>
        </div>
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          <div>
            <label>Lô / Serial mục tiêu</label>
            <input type="text" value={targetLotOrSerial} readOnly className="mono" style={{ background: '#f8fafc', fontWeight: 700, fontSize: 16 }} />
          </div>
          <div>
            <label>Tên kịch bản thu hồi</label>
            <input
              type="text"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder={`VD: Thu hồi khẩn lô ${targetLotOrSerial || 'LOT-2607-A1'}`}
              style={{ fontSize: 16 }}
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(140px, 1fr))', gap: 10 }}>
            <div>
              <label>Mức độ nghiêm trọng</label>
              <select value={severity} onChange={(e) => setSeverity(e.target.value)} style={{ fontSize: 16 }}>
                <option value="CRITICAL">CRITICAL · Khẩn cấp</option>
                <option value="HIGH">HIGH · Cao</option>
                <option value="MEDIUM">MEDIUM · Trung bình</option>
                <option value="LOW">LOW · Thấp</option>
              </select>
            </div>
            <div>
              <label>Chiều truy vết</label>
              <input type="text" value={direction} readOnly style={{ background: '#f8fafc', fontSize: 16 }} />
            </div>
          </div>
          <div>
            <label>Lý do / Sự cố chất lượng</label>
            <textarea
              rows={2}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="VD: Phát hiện lỗi gioăng cao su từ NCC, cần cô lập toàn bộ lô..."
              style={{ fontSize: 16 }}
            />
          </div>
          <button type="submit" className="btn warning" disabled={busy || !targetLotOrSerial}>
            <ShieldAlert size={15} /> {busy ? 'Đang chạy mô phỏng...' : 'Chạy Mô phỏng Thu hồi (Simulate)'}
          </button>
        </form>
      </div>

      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header">
          <div>
            <h3 className="card-title">Danh sách Chiến dịch Thu hồi ({campaigns.length})</h3>
            <div className="muted">Chọn chiến dịch để xem lại phả hệ hoặc thực thi Cách ly tồn kho.</div>
          </div>
        </div>
        {campaigns.length === 0 ? (
          <VinaEmptyState title="Chưa có chiến dịch thu hồi" description="Chạy mô phỏng thu hồi ở khung bên cạnh để tạo chiến dịch đầu tiên." />
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã chiến dịch</th>
                  <th>Lô / Serial</th>
                  <th>Mức độ</th>
                  <th>Trạng thái</th>
                  <th style={{ textAlign: 'right' }}>Tồn / Cách ly / Đã xuất</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {campaigns.map((c) => {
                  const sev = SEVERITY_META[c.severity] || { label: c.severity, cls: 'badge secondary' }
                  const st = STATUS_META[c.status] || { label: c.status, cls: 'badge secondary' }
                  return (
                    <tr key={c.id}>
                      <td>
                        <div className="mono" style={{ fontWeight: 700 }}>{c.campaignCode}</div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{c.title}</div>
                      </td>
                      <td className="mono"><b>{c.targetLotOrSerial}</b></td>
                      <td><span className={sev.cls}>{sev.label}</span></td>
                      <td><span className={st.cls}>{st.label}</span></td>
                      <td style={{ textAlign: 'right' }} className="tnum">
                        {fmtNum(c.inStockQty)} / <b style={{ color: '#dc2626' }}>{fmtNum(c.quarantinedQty)}</b> / {fmtNum(c.shippedQty)}
                      </td>
                      <td>
                        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                          <button type="button" className="btn ghost xs" onClick={() => onSelectCampaign(c)}>
                            Xem phả hệ
                          </button>
                          <button type="button" className="btn danger xs" onClick={() => onOpenQuarantine(c)}>
                            <Lock size={12} /> Cách ly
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
    </div>
  )
}

export default function LotGenealogyPage() {
  const loc = useLocation()
  const isMockRecallRoute = loc.pathname === '/mock-recall'

  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [queryInput, setQueryInput] = useState('LOT-2607-A1')
  const [direction, setDirection] = useState('BOTH')
  const [maxDepth, setMaxDepth] = useState(8)

  const [catalog, setCatalog] = useState({ quickTargets: [], lots: [], serials: [], campaigns: [] })
  const [trace, setTrace] = useState(null)
  const [selectedNodeKey, setSelectedNodeKey] = useState(null)
  const [quarantineTarget, setQuarantineTarget] = useState(null)

  const flash = useCallback((ok, text) => {
    setMsg({ ok, text })
    if (ok) {
      window.setTimeout(() => setMsg((cur) => (cur?.text === text ? null : cur)), 5500)
    }
  }, [])

  const runTrace = useCallback(async (targetCode, dir = direction, depth = maxDepth) => {
    const clean = (targetCode || '').trim()
    if (!clean) return
    setLoading(true)
    try {
      const res = await api.genealogy.trace(clean, { direction: dir, maxDepth: depth })
      setTrace(res)
      setSelectedNodeKey(res?.nodes?.[0]?.nodeKey || null)
    } catch (e) {
      flash(false, e?.message || 'Không truy vết được phả hệ lô hàng.')
    } finally {
      setLoading(false)
    }
  }, [direction, maxDepth, flash])

  const loadAll = useCallback(async (initialTarget = null) => {
    setLoading(true)
    try {
      const cat = await api.genealogy.catalog()
      setCatalog(cat || { quickTargets: [], lots: [], serials: [], campaigns: [] })
      const target = initialTarget || queryInput || cat?.quickTargets?.[0] || 'LOT-2607-A1'
      setQueryInput(target)
      const res = await api.genealogy.trace(target, { direction, maxDepth })
      setTrace(res)
      setSelectedNodeKey(res?.nodes?.[0]?.nodeKey || null)
    } catch (e) {
      flash(false, e?.message || 'Lỗi tải dữ liệu phả hệ lô hàng.')
    } finally {
      setLoading(false)
    }
  }, [direction, maxDepth, queryInput, flash])

  useEffect(() => {
    loadAll(isMockRecallRoute ? 'LOT-2608-B1' : 'LOT-2607-A1')
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isMockRecallRoute])

  const handleSimulate = async (payload) => {
    setBusy(true)
    try {
      const res = await api.genealogy.simulate(payload)
      flash(true, res?.msg || 'Đã chạy mô phỏng thu hồi thành công.')
      if (res?.trace) {
        setTrace(res.trace)
        setSelectedNodeKey(res.trace?.nodes?.[0]?.nodeKey || null)
      }
      const cat = await api.genealogy.catalog()
      setCatalog(cat || { quickTargets: [], lots: [], serials: [], campaigns: [] })
    } catch (e) {
      flash(false, e?.message || 'Mô phỏng thu hồi thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const handleQuarantineConfirm = async (reqBody) => {
    if (!quarantineTarget) return
    setBusy(true)
    try {
      const res = await api.genealogy.quarantine(quarantineTarget.id, reqBody)
      setQuarantineTarget(null)
      flash(true, res?.msg || 'Đã kích hoạt cách ly kho thành công.')
      await loadAll(quarantineTarget.targetLotOrSerial)
    } catch (e) {
      flash(false, e?.message || 'Thực thi cách ly thất bại.')
    } finally {
      setBusy(false)
    }
  }

  const exportRows = useMemo(() => {
    const edges = trace?.edges || []
    return edges.map((e) => ({
      MaChang: e.edgeCode,
      TuNut: `${e.sourceNodeType}:${e.sourceNodeId}`,
      QuanHe: e.edgeRelation,
      DenNut: `${e.targetNodeType}:${e.targetNodeId}`,
      SoLo: e.lotNo,
      Serial: e.serialNo || '',
      Bin: e.binCode || '',
      Pallet: e.palletCode || '',
      ChungTu: e.docCode || '',
      DaiLy: e.dealerName || '',
      SoLuong: e.qty,
      ThoiDiem: fmtDateTime(e.eventAtUtc)
    }))
  }, [trace])

  useVinaPageExport({
    title: isMockRecallRoute ? 'Mô phỏng Thu hồi & Cách ly Lô hàng' : 'Phả hệ Lô hàng Đa chặng',
    onExportExcel: async () => {
      await exportTableXlsx({
        title: `Phả hệ Lô hàng ${trace?.query || ''}`,
        subtitle: `Chiều truy vết: ${trace?.direction || direction}`,
        fileName: `PhaHeLo_${trace?.query || 'ALL'}.xlsx`,
        rows: exportRows
      })
    },
    onExportPdf: async () => {
      await exportTablePdf({
        title: `Báo cáo Truy vết Phả hệ Lô ${trace?.query || ''}`,
        subtitle: `Số nút: ${trace?.nodes?.length || 0} · Số chặng: ${trace?.edges?.length || 0}`,
        fileName: `PhaHeLo_${trace?.query || 'ALL'}.pdf`,
        rows: exportRows
      })
    }
  })

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
      {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}

      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header">
          <div>
            <h2 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <GitBranch size={19} color="#00703c" />
              <span>{isMockRecallRoute ? 'Mô phỏng Thu hồi (Mock Recall) & Cách ly Kho' : 'Truy vết Phả hệ Lô hàng & Serial Đa chặng'}</span>
            </h2>
            <div className="muted">
              Liên kết đa chặng: Nhập kho (PNK) → Putaway Bin → Pallet/SSCC → Pick Wave → Xuất kho (PXK) → Đại lý → Cách ly (Quarantine Hold).
            </div>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            <Link to="/audit-trail" className="btn ghost sm">Nhật ký Audit Diff</Link>
            <button type="button" className="btn ghost sm" data-suite-action="read" onClick={() => loadAll(queryInput)} disabled={loading}>
              <RefreshCw size={14} /> Làm mới
            </button>
          </div>
        </div>

        <form
          onSubmit={(e) => {
            e.preventDefault()
            runTrace(queryInput, direction, maxDepth)
          }}
          className="filter-bar"
          style={{ marginBottom: 10 }}
        >
          <div className="f-item" style={{ flex: 2, minWidth: 200 }}>
            <label>Số Lô (Lot) / Serial / Pallet / Số phiếu</label>
            <input
              type="text"
              value={queryInput}
              onChange={(e) => setQueryInput(e.target.value)}
              placeholder="Nhập LOT-2607-A1, SN-ACQUY-2608-901..."
              style={{ fontSize: 16 }}
            />
          </div>
          <div className="f-item" style={{ maxWidth: 200 }}>
            <label>Chiều truy vết BFS</label>
            <select value={direction} onChange={(e) => setDirection(e.target.value)} style={{ fontSize: 16 }}>
              <option value="BOTH">Cả hai chiều (2-way)</option>
              <option value="FORWARD">Xuôi dòng (Forward)</option>
              <option value="BACKWARD">Ngược dòng (Backward)</option>
            </select>
          </div>
          <div className="f-item" style={{ maxWidth: 130 }}>
            <label>Độ sâu tối đa</label>
            <input
              type="number"
              min={1}
              max={20}
              value={maxDepth}
              onChange={(e) => setMaxDepth(Number(e.target.value) || 8)}
              style={{ fontSize: 16 }}
            />
          </div>
          <button type="submit" className="btn" data-suite-action="read" disabled={loading}>
            <Search size={15} /> Truy vết Phả hệ
          </button>
        </form>

        {(catalog.quickTargets || []).length > 0 && (
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, alignItems: 'center' }}>
            <span className="muted" style={{ fontSize: 12 }}>Truy nhanh:</span>
            {catalog.quickTargets.slice(0, 10).map((t) => (
              <button
                key={t}
                type="button"
                className={`btn xs ${queryInput === t ? '' : 'ghost'}`}
                onClick={() => {
                  setQueryInput(t)
                  runTrace(t, direction, maxDepth)
                }}
              >
                {t}
              </button>
            ))}
          </div>
        )}
      </div>

      {loading ? (
        <WmsPending label="Đang truy vết các chặng lô hàng…" />
      ) : (
        <>
          <BlastRadiusSummary blastRadius={trace?.blastRadius} />

          <GenealogyGraph
            nodes={trace?.nodes || []}
            edges={trace?.edges || []}
            selectedNodeKey={selectedNodeKey}
            onSelectNode={(n) => setSelectedNodeKey(n.nodeKey)}
            onPivotTrace={(code) => {
              setQueryInput(code)
              runTrace(code, direction, maxDepth)
            }}
          />

          <div className="card" style={{ marginBottom: 0 }}>
            <div className="card-header">
              <div>
                <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <Warehouse size={17} color="#00703c" />
                  <span>Tồn kho tại Bin khớp Lô ({(trace?.binStocks || []).length} vị trí)</span>
                </h3>
                <div className="muted">Số liệu tồn thực tế từ bảng InvBalanceLots (Khả dụng vs Đang cách ly BlockOk).</div>
              </div>
            </div>
            {(trace?.binStocks || []).length === 0 ? (
              <VinaEmptyState title="Không còn tồn kho tại Bin" description="Lô hàng này chưa có số dư tại Bin hoặc đã xuất hết khỏi kho." />
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Kho</th>
                      <th>Vị trí Bin</th>
                      <th>Mã hàng</th>
                      <th>Số lô</th>
                      <th style={{ textAlign: 'right' }}>Tổng OK</th>
                      <th style={{ textAlign: 'right' }}>Khả dụng</th>
                      <th style={{ textAlign: 'right' }}>Đang Cách ly (Block)</th>
                      <th>Hạn dùng</th>
                    </tr>
                  </thead>
                  <tbody>
                    {trace.binStocks.map((b) => (
                      <tr key={b.balanceLotId}>
                        <td><b>{b.warehouseCode}</b> · {b.warehouseName}</td>
                        <td className="mono"><b>{b.invCode}</b></td>
                        <td><span className="mono">{b.productCode}</span> — {b.productName}</td>
                        <td className="mono"><b>{b.productLotNo}</b></td>
                        <td style={{ textAlign: 'right' }} className="tnum">{fmtNum(b.qtyTotalOk)}</td>
                        <td style={{ textAlign: 'right' }} className="tnum"><b style={{ color: '#059669' }}>{fmtNum(b.qtyAvailOk)}</b></td>
                        <td style={{ textAlign: 'right' }} className="tnum">
                          <span className={`badge ${b.qtyBlockOk > 0 ? 'danger' : 'secondary'}`}>{fmtNum(b.qtyBlockOk)}</span>
                        </td>
                        <td>{fmtDate(b.expiredDate)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <RecallSimulator
            targetLotOrSerial={queryInput}
            direction={direction}
            campaigns={catalog.campaigns || []}
            busy={busy}
            onSimulate={handleSimulate}
            onSelectCampaign={(c) => {
              setQueryInput(c.targetLotOrSerial)
              runTrace(c.targetLotOrSerial, c.direction || 'BOTH', maxDepth)
            }}
            onOpenQuarantine={(c) => setQuarantineTarget(c)}
          />
        </>
      )}

      <QuarantineActionModal
        open={!!quarantineTarget}
        campaign={quarantineTarget}
        binStocks={trace?.binStocks || []}
        busy={busy}
        onClose={() => setQuarantineTarget(null)}
        onConfirm={handleQuarantineConfirm}
      />
    </div>
  )
}
