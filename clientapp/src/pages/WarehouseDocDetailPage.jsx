import { WmsPending } from '../components/wmsMotion.jsx'
/**
 * WarehouseDocDetailPage.jsx — Không gian Chứng từ Kho Toàn Trang (Full-Page Workspace)
 * Phủ toàn bộ 4 chứng từ lõi Tier-A:
 *   - /inv-in/new, /inv-in/:id       (Phiếu Nhập kho — InvF_InventoryIn + InvInLot + InvInSerial + InvInQr)
 *   - /inv-out/new, /inv-out/:id     (Phiếu Xuất kho — InvF_InventoryOut + TonKho/FEFO + InvOutQr)
 *   - /inv-audit/new, /inv-audit/:id (Phiếu Kiểm kê kho — InvF_InvAudit + InvAuditLot + InvAuditSerial)
 *   - /inv-move/new, /inv-move/:id   (Lệnh Điều chuyển kho — InvF_MoveOrd + InvMoveOrdLot + InvMoveOrdSerial)
 */
import QRCode from 'qrcode'
import JsBarcode from 'jsbarcode'
import React, { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import {
  ArrowLeft,
  Barcode,
  Boxes,
  CheckCircle2,
  ClipboardCheck,
  Clock,
  FileSpreadsheet,
  History,
  Layers,
  Pencil,
  Plus,
  Printer,
  QrCode,
  Save,
  Trash2,
  XCircle
} from 'lucide-react'
import {
  api,
  apiFetch,
  qs,
  exportTableXlsx,
  fetchExportBlob,
  fmtDate,
  fmtDateTime,
  fmtMoney,
  fmtNum,
  postTablePdfBlob,
  todayIso
} from '../api'
import { Flash, Modal, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import InvInAllocationWorkspace from '../components/InvInAllocationWorkspace.jsx'
import { actorKey, importHashOwnsRoute, inspectDocument, readPending } from '../components/invInAllocation.js'
import { SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import {
  ApprovalProgressStepper,
  DecisionReasonModal,
  DelegateApproverModal
} from '../components/ApprovalWorkflowComponents'
import { VinaAuditDiffDrawer, openVinaMediaZoom, openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui/index.js'

const DOC_DIFF_LABELS = {
  code: 'Số chứng từ',
  status: 'Trạng thái',
  warehouseCode: 'Kho chính',
  toWarehouseCode: 'Kho nhận',
  partnerCode: 'Mã đối tác',
  partnerName: 'Tên đối tác',
  invoiceNo: 'Số hóa đơn VAT',
  refNo: 'Số tham chiếu SO/RO',
  lineCount: 'Số dòng hàng',
  totalQty: 'Tổng số lượng',
  totalValue: 'Tổng giá trị (VNĐ)',
  approvalLevel: 'Cấp duyệt ma trận',
  approvalRole: 'Vai trò duyệt',
  delegatedTo: 'Ủy quyền duyệt',
  postedDocCode: 'Chứng từ ghi sổ',
  approvedBy: 'Người duyệt',
  remark: 'Ghi chú'
}

const DOC_META = {
  'inv-in': {
    title: 'Phiếu Nhập kho',
    newTitle: 'Lập Phiếu Nhập kho mới',
    listLabel: 'Phiếu Nhập kho',
    listPath: '/inv-in',
    baseRoute: '/inv-in',
    codePlaceholder: 'Tự sinh PN...',
    approveLabel: 'Duyệt & Ghi sổ nhập',
    cancelLabel: 'Hủy phiếu',
    filePrefix: 'PhieuNhapKho'
  },
  'inv-out': {
    title: 'Phiếu Xuất kho',
    newTitle: 'Lập Phiếu Xuất kho mới',
    listLabel: 'Phiếu Xuất kho',
    listPath: '/inv-out',
    baseRoute: '/inv-out',
    codePlaceholder: 'Tự sinh PX...',
    approveLabel: 'Duyệt & Ghi sổ xuất',
    cancelLabel: 'Hủy phiếu',
    filePrefix: 'PhieuXuatKho'
  },
  'inv-audit': {
    title: 'Phiếu Kiểm kê kho',
    newTitle: 'Lập Phiếu Kiểm kê kho mới',
    listLabel: 'Kiểm kê kho',
    listPath: '/inv-audit',
    baseRoute: '/inv-audit',
    codePlaceholder: 'Tự sinh KK...',
    approveLabel: 'Duyệt kiểm kê',
    cancelLabel: 'Hủy phiếu',
    filePrefix: 'PhieuKiemKe'
  },
  'inv-move': {
    title: 'Lệnh Điều chuyển kho',
    newTitle: 'Lập Lệnh Điều chuyển kho mới',
    listLabel: 'Lệnh Điều chuyển kho',
    listPath: '/move-ord',
    baseRoute: '/inv-move',
    codePlaceholder: 'Tự sinh MO...',
    approveLabel: 'Duyệt điều chuyển',
    cancelLabel: 'Hủy lệnh',
    filePrefix: 'LenhChuyenKho'
  }
}

const emptyLineFor = (docType) => {
  if (docType === 'inv-out') {
    return {
      productId: '', productCode: '', productName: '', unitCode: 'cái',
      qtyInv: 0, qty: 1, upOut: 0, vat: 10, invCodeOutActual: '', lotNo: '', serialNo: '', remark: ''
    }
  }
  if (docType === 'inv-move') {
    return {
      productId: '', productCode: '', productName: '', unitCode: 'cái',
      qty: 1, upMove: 0, vatRate: 0, invCodeOut: '', invCodeIn: '', remark: ''
    }
  }
  if (docType === 'inv-audit') {
    return {
      productId: '', productCode: '', productName: '', unitCode: 'cái',
      invCodeActual: '', qtyInit: 0, qtyActual: 0, upAudit: 0, remark: ''
    }
  }
  return {
    productId: '', productCode: '', productName: '', unitCode: 'cái',
    qty: 1, upIn: 0, vat: 10, invCodeInActual: '', lotNo: '', serialNo: '', remark: ''
  }
}

function daysUntilExpiry(expiredDate, fallbackDays) {
  if (expiredDate) {
    const dt = new Date(expiredDate)
    if (!Number.isNaN(dt.getTime())) {
      const today = new Date()
      today.setHours(0, 0, 0, 0)
      dt.setHours(0, 0, 0, 0)
      return Math.round((dt.getTime() - today.getTime()) / 86400000)
    }
  }
  if (typeof fallbackDays === 'number' && !Number.isNaN(fallbackDays) && fallbackDays !== 0) {
    return fallbackDays
  }
  return null
}

function ExpiryBadge({ expiredDate, valDateExpired }) {
  const days = daysUntilExpiry(expiredDate, valDateExpired)
  if (days === null) return <span className="badge secondary">Chưa có HSD</span>
  if (days < 0) return <span className="badge danger">Hết hạn ({Math.abs(days)} ngày)</span>
  if (days <= 30) return <span className="badge warning">Sắp hết hạn ({days} ngày)</span>
  if (days <= 90) return <span className="badge info">Còn {days} ngày</span>
  return <span className="badge success">Còn hạn ({days} ngày)</span>
}

/** Mã QR quét được thật (chuẩn ISO 18004), không phải hình minh họa. */
function buildQrSvgMarkup(code) {
  const qr = QRCode.create(String(code || ' '), { errorCorrectionLevel: 'M' }).modules
  const pad = 4
  const total = qr.size + pad * 2
  let path = ''
  for (let r = 0; r < qr.size; r++) for (let c = 0; c < qr.size; c++) if (qr.get(r, c)) path += `M${c + pad} ${r + pad}h1v1h-1z`
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${total} ${total}" width="${total * 8}" height="${total * 8}" shape-rendering="crispEdges"><rect width="${total}" height="${total}" fill="#ffffff"/><path d="${path}" fill="#0f172a"/></svg>`
}

function buildBarcodeSvgMarkup(code) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg')
  JsBarcode(svg, String(code || 'SN-0000').replace(/[^\x20-\x7e]/g, '?'), { format: 'CODE128', width: 2, height: 56, fontSize: 12, margin: 12 })
  svg.setAttribute('viewBox', `0 0 ${parseFloat(svg.getAttribute('width'))} ${parseFloat(svg.getAttribute('height'))}`)
  return new XMLSerializer().serializeToString(svg)
}

function ZoomableCodeBadge({ code, mode = 'qr', subtitle = '' }) {
  if (!code) return <span className="muted">—</span>
  const markup = useMemo(
    () => (mode === 'barcode' ? buildBarcodeSvgMarkup(code) : buildQrSvgMarkup(code)),
    [code, mode]
  )
  const dataUrl = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(markup)}`
  const handleZoom = (e) => {
    e.stopPropagation()
    openVinaMediaZoom({
      src: dataUrl,
      title: `${mode === 'barcode' ? 'Mã vạch Serial' : 'Mã QR xác thực'}: ${code}`,
      subtitle: subtitle || 'Khung tương phản cao — Sẵn sàng quét bằng máy quét hoặc camera điện thoại',
      kind: mode === 'barcode' ? 'barcode' : 'qr',
      downloadName: `${mode}-${String(code).replace(/[^a-zA-Z0-9-_]/g, '_')}.svg`
    })
  }
  return (
    <button
      type="button"
      className="qr-thumb-btn"
      data-custom-zoom="1"
      onClick={handleZoom}
      title={`Bấm để phóng to ${mode === 'barcode' ? 'mã vạch' : 'mã QR'} (${code})`}
    >
      <img
        src={dataUrl}
        alt={`${mode === 'barcode' ? 'Barcode' : 'QR'} ${code}`}
        data-no-zoom="1"
        style={mode === 'barcode' ? { width: 76, height: 28, objectFit: 'contain' } : { width: 32, height: 32 }}
      />
    </button>
  )
}

/**
 * Bộ chọn Đơn hàng bán ngoài (SO) / Lệnh sửa chữa (RO) dùng trong Phiếu Xuất kho.
 */
function RefOrderPickerModal({ mode, warehouseId, initialOrderNo = '', onClose, onPickLines }) {
  const isRo = mode === 'RO'
  const [step, setStep] = useState(initialOrderNo ? 'lines' : 'orders')
  const [filter, setFilter] = useState({ Q: '', From: '', To: '', PlateOrVin: '', CustomerName: '' })
  const [orders, setOrders] = useState([])
  const [selectedOrder, setSelectedOrder] = useState(initialOrderNo ? { orderNo: initialOrderNo } : null)
  const [lines, setLines] = useState([])
  const [checked, setChecked] = useState({})
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')

  const searchOrders = async () => {
    setLoading(true); setErr('')
    try {
      if (isRo) {
        const res = await api.invOutSerRo({
          RoNo: filter.Q,
          PlateNo: filter.PlateOrVin,
          CustomerName: filter.CustomerName,
          CheckInDTimeFrom: filter.From,
          CheckInDTimeTo: filter.To,
          Page: 1,
          PageSize: 30
        })
        setOrders(res.items || [])
      } else {
        const res = await api.invOutOrdersSo({
          OrderNo: filter.Q,
          Vin: filter.PlateOrVin,
          CustomerName: filter.CustomerName,
          ApprDTimeFrom: filter.From,
          ApprDTimeTo: filter.To,
          Page: 1,
          PageSize: 30
        })
        setOrders(res.items || [])
      }
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  const loadOrderLines = async (ord) => {
    const code = isRo ? ord.roNo : ord.orderNo
    setSelectedOrder({ ...ord, orderNo: code })
    setStep('lines')
    setLoading(true); setErr(''); setChecked({})
    try {
      const res = isRo
        ? await api.invOutSerRoLines(code, warehouseId)
        : await api.invOutOrderSoLines(code, warehouseId)
      const items = res.items || []
      setLines(items)
      const init = {}
      items.forEach((l, i) => { if ((l.qtyRemain ?? l.qtyRequest) > 0) init[i] = true })
      setChecked(init)
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    if (initialOrderNo) loadOrderLines({ orderNo: initialOrderNo, roNo: initialOrderNo })
    else searchOrders()
  }, [mode])

  const allChecked = lines.length > 0 && lines.every((_, i) => Boolean(checked[i]))
  const toggleAll = (v) => {
    const next = {}
    if (v) lines.forEach((_, i) => { next[i] = true })
    setChecked(next)
  }

  const confirm = () => {
    const picked = lines.filter((_, i) => Boolean(checked[i]))
    if (picked.length === 0) return setErr('Vui lòng tick chọn ít nhất 1 dòng vật tư.')
    onPickLines(picked, selectedOrder)
    onClose()
  }

  return (
    <Modal
      title={
        step === 'orders'
          ? (isRo ? 'Tìm kiếm Lệnh sửa chữa (RO)' : 'Tìm kiếm Đơn hàng bán ngoài (SO)')
          : (isRo ? `Vật tư trong Lệnh sửa chữa ${selectedOrder?.orderNo}` : `Vật tư trong Đơn hàng ${selectedOrder?.orderNo}`)
      }
      size="xl"
      top
      onClose={onClose}
      footer={
        <>
          {step === 'lines' && !initialOrderNo && (
            <button type="button" className="btn ghost" onClick={() => setStep('orders')}>← Quay lại danh sách</button>
          )}
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          {step === 'lines' && (
            <button type="button" className="btn" onClick={confirm}>Chọn vật tư vào phiếu xuất</button>
          )}
        </>
      }
    >
      <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />
      {step === 'orders' && (
        <>
          <div className="filter-bar">
            <div className="f-item">
              <label>{isRo ? 'Số RO' : 'Số Đơn hàng'}</label>
              <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })} placeholder={isRo ? 'RO-...' : 'SO...'} />
            </div>
            <div className="f-item">
              <label>{isRo ? 'Biển số xe' : 'Số VIN'}</label>
              <input value={filter.PlateOrVin} onChange={e => setFilter({ ...filter, PlateOrVin: e.target.value })} />
            </div>
            <div className="f-item">
              <label>Tên khách hàng</label>
              <input value={filter.CustomerName} onChange={e => setFilter({ ...filter, CustomerName: e.target.value })} />
            </div>
            <button type="button" className="btn sm" onClick={searchOrders}>Tìm kiếm</button>
          </div>
          <div className="table-wrap" data-no-row-detail="true">
            <table>
              <thead>
                <tr>
                  <th>{isRo ? 'Số RO' : 'Số Đơn hàng'}</th>
                  <th>Khách hàng</th>
                  <th>{isRo ? 'Biển số / Model' : 'Số VIN / HĐ'}</th>
                  <th>Ngày</th>
                  <th>Trạng thái</th>
                  <th style={{ width: 120 }}>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {loading && <SkeletonRows cols={6} rows={4} />}
                {!loading && orders.length === 0 && <tr><td colSpan={6} className="center muted" style={{ padding: 20 }}>Không tìm thấy chứng từ phù hợp.</td></tr>}
                {!loading && orders.map((o, idx) => (
                  <tr key={idx} className="clickable" onClick={() => loadOrderLines(o)}>
                    <td className="mono"><b>{isRo ? o.roNo : o.orderNo}</b></td>
                    <td><b>{o.customerCode}</b> · {o.customerName}</td>
                    <td className="mono">{isRo ? `${o.plateNo || '—'} · ${o.productGrpName || ''}` : `${o.orderCF03 || '—'} · ${o.orderCF01 || ''}`}</td>
                    <td>{fmtDate(isRo ? o.checkInDTimeUTC : (o.apprDTimeUTC || o.orderDate))}</td>
                    <td><StatusBadge value={isRo ? o.roStatus : o.status} /></td>
                    <td><button type="button" className="btn xs" onClick={e => { e.stopPropagation(); loadOrderLines(o) }}>Chọn vật tư →</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {step === 'lines' && (
        <div className="table-wrap" data-no-row-detail="true">
          <table>
            <thead>
              <tr>
                <th className="center" style={{ width: 42 }}>
                  <input type="checkbox" checked={allChecked} onChange={e => toggleAll(e.target.checked)} />
                </th>
                <th style={{ width: 40 }}>STT</th>
                <th>Mã vật tư</th>
                <th>Tên vật tư</th>
                <th>ĐVT</th>
                <th className="right">SL YC</th>
                <th className="right">Đã xuất</th>
                <th className="right">Chưa xuất</th>
                <th className="right">Tồn kho</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={9} rows={4} />}
              {!loading && lines.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chứng từ này chưa có dòng vật tư.</td></tr>}
              {!loading && lines.map((l, idx) => (
                <tr key={idx} className="clickable" onClick={() => setChecked(p => ({ ...p, [idx]: !p[idx] }))}>
                  <td className="center" onClick={e => e.stopPropagation()}>
                    <input type="checkbox" checked={Boolean(checked[idx])} onChange={() => setChecked(p => ({ ...p, [idx]: !p[idx] }))} />
                  </td>
                  <td className="center">{idx + 1}</td>
                  <td className="mono"><b>{l.productCode}</b></td>
                  <td>{l.productName}</td>
                  <td>{l.unitCode}</td>
                  <td className="right tnum">{fmtNum(l.qtyRequest)}</td>
                  <td className="right tnum muted">{fmtNum(l.qtyOut)}</td>
                  <td className="right tnum"><b>{fmtNum(l.qtyRemain)}</b></td>
                  <td className="right tnum" style={{ color: l.qtyInv >= l.qtyRemain ? 'var(--ok)' : 'var(--err)' }}><b>{fmtNum(l.qtyInv)}</b></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Modal>
  )
}

// Only the existing native document routes, not list screens. Path digits are
// validated before Number conversion so a malformed detail cannot become a draft.
export function warehouseDocOwner(pathname) {
  if (typeof pathname !== 'string') return null
  const match = /^\/(inv-in|inv-out|inv-audit|inv-move|move-ord)\/(.+)$/i.exec(pathname.replace(/\/+$/, ''))
  if (!match) return null
  const family = match[1].toLowerCase()
  const docType = family === 'move-ord' ? 'inv-move' : family
  const raw = match[2]
  const isNew = raw.toLowerCase() === 'new'
  const id = /^\d+$/.test(raw) ? Number(raw) : null
  const valid = isNew || (Number.isSafeInteger(id) && id > 0 && id <= 2147483647)
  return { docType, isNew, id: valid && !isNew ? id : null, valid,
    key: valid ? docType + ':' + (isNew ? 'new' : id) : null,
    rawKey: valid ? docType + ':' + (isNew ? 'new' : raw) : null }
}
export function warehouseDocHashOwner(hash) {
  return typeof hash === 'string' && hash.startsWith('#/') ? warehouseDocOwner(hash.slice(1).split(/[?#]/, 1)[0]) : null
}
export function warehouseDocExportKey(owner, locationKey) {
  if (!owner?.valid) return null
  // The saved-import verifier keeps its exact original route ownership contract.
  if (owner.docType === 'inv-in' && !owner.isNew) return owner.rawKey
  return typeof locationKey === 'string' && locationKey ? 'warehouse-doc:' + owner.key + ':' + locationKey : null
}
const nativeDocFields = {
  'inv-in': ['ifInvInNo', 'ifInvInStatus', ['PENDING','APPROVE','CANCEL']],
  'inv-out': ['ifInvOutNo', 'ifInvOutStatus', ['PENDING','APPROVE','CANCEL']],
  'inv-audit': ['ifInvAudNo', 'ifInvAuditStatus', ['PENDING','APPROVE','CANCEL','FINISH','ERROR']],
  'inv-move': ['ifMoNo', 'status', ['PENDING','APPROVE','CANCEL','FINISH','ERROR']]
}
export function exactWarehouseDoc(docType, id, doc) {
  const fields = nativeDocFields[docType]
  return Boolean(Object.hasOwn(nativeDocFields,docType) && Number.isSafeInteger(id) && id > 0 && id <= 2147483647 && doc && doc.id === id &&
    typeof doc.orgId === 'string' && /^[a-f\d]{8}-[a-f\d]{4}-[a-f\d]{4}-[a-f\d]{4}-[a-f\d]{12}$/i.test(doc.orgId) && doc.orgId !== '00000000-0000-0000-0000-000000000000' &&
    typeof doc[fields[0]] === 'string' && doc[fields[0]].trim() && fields[2].includes(doc[fields[1]]) &&
    Array.isArray(doc.lines) && doc.lines.every(line=>line && Number.isSafeInteger(line.id) && line.id > 0 && Number.isSafeInteger(line.productId) && line.productId > 0))
}
const nativeDocCode = (type, doc) => doc?.[nativeDocFields[type]?.[0]]
const nativeDocStatus = (type, doc) => doc?.[nativeDocFields[type]?.[1]]
const approvalTypes = {'inv-in':'PNK','inv-out':'PXK','inv-audit':'KIEM_KE','inv-move':'CHUYEN_KHO'}
function WarehouseDocReadHold({ meta, id, loading = false, retry, invalid = false }) {
  return <div className="doc-workspace" data-doc-read-hold={invalid ? 'invalid' : loading ? 'loading' : 'unverified'}>
    <div className="card" aria-busy={loading}>
      <div className="doc-title-row"><Link to={meta.listPath} className="btn ghost sm"><ArrowLeft size={15}/> Quay lại danh sách</Link><h1 className="doc-main-title">{meta.title}{id ? ' #' + id : ''}</h1></div>
      {loading && !invalid ? <WmsPending compact label={'Đang đọc chứng từ từ máy chủ…'} /> : <p role="status">{invalid ? 'Định danh chứng từ không hợp lệ. Hãy chọn lại từ danh sách.' : 'Chưa đọc được chứng từ đúng định danh. Dữ liệu chứng từ trước không được hiển thị.'}</p>}
      {!loading && !invalid && <button type="button" className="btn" onClick={retry}>Đọc lại chứng từ</button>}
    </div>
  </div>
}

export default function WarehouseDocDetailPage({ docType = 'inv-in' }) {
  const location = useLocation()
  const owner = warehouseDocOwner(location.pathname)
  if (!owner?.valid || owner.docType !== docType) return <WarehouseDocReadHold meta={DOC_META[docType] || DOC_META['inv-in']} invalid />
  return <WarehouseDocWorkspace key={owner.key} docType={docType} owner={owner} />
}

function WarehouseDocWorkspace({ docType, owner }) {
  const { id } = useParams()
  const location = useLocation()
  const nav = useNavigate()
  const meta = DOC_META[docType] || DOC_META['inv-in']
  const { isNew, id: numericId } = owner

  const [tab, setTab] = useState('info')
  const [doc, setDoc] = useState(null)
  const [loading, setLoading] = useState(!isNew)
  const [busy, setBusy] = useState(false)
  const routeKey = docType + ':' + (id || 'new')
  const routeRef = useRef(routeKey)
  const routeEpoch = useRef(0)
  const acceptedImport = useRef(null)
  const acceptedDetail = useRef(null)
  if (routeRef.current !== routeKey) { routeRef.current = routeKey; routeEpoch.current++; acceptedImport.current = null; acceptedDetail.current = null }
  const loadSeq = useRef(0)
  const mounted = useRef(true)
  useLayoutEffect(() => { mounted.current = true; return () => { mounted.current = false; loadSeq.current++ } }, [])
  const exportLive = useRef(null)
  const allocationRef = useRef({ key: '', phase: 'idle' })
  const [, renderAllocationState] = useState(0)
  const savedImport = docType === 'inv-in' && !isNew && Number.isSafeInteger(numericId) && numericId > 0
  const pendingAllocation = savedImport ? readPending(numericId) : null
  const allocationPhase = allocationRef.current.key === routeKey ? allocationRef.current.phase : 'idle'
  const allocationBlocked = savedImport && (allocationPhase !== 'idle' || Boolean(pendingAllocation))
  const isCurrentRoute = useCallback(key => {
    if (!mounted.current || routeRef.current !== key) return false
    if (key.startsWith('inv-in:')) return importHashOwnsRoute(key, window.location.hash)
    const current = warehouseDocHashOwner(window.location.hash)
    return current?.valid && current.rawKey === key
  }, [])
  const onAllocationPhase = useCallback((key, phase) => {
    if (routeRef.current !== key) return
    if (allocationRef.current.key !== key || allocationRef.current.phase !== phase) {
      allocationRef.current = { key, phase }
      renderAllocationState(n => n + 1)
    }
  }, [])
  const [editing, setEditing] = useState(isNew)
  const [msg, setMsg] = useState(null)
  const [importLoadError, setImportLoadError] = useState(null)
  const [secondaryIssues, setSecondaryIssues] = useState({})
  const priorEffectRoute = useRef(routeKey)
  const [warehouses, setWarehouses] = useState([])
  const [approvalInst, setApprovalInst] = useState(null)
  const [matchedRule, setMatchedRule] = useState(null)
  const [auditDiffOpen, setAuditDiffOpen] = useState(false)
  const [delegateModalOpen, setDelegateModalOpen] = useState(false)
  const [reasonModal, setReasonModal] = useState({ open: false, action: 'Reject' })

  // Header & Lines form state (create / edit)
  const [form, setForm] = useState(() => ({
    code: '',
    invType: docType === 'inv-out' ? 'XUAT_BAN' : docType === 'inv-move' ? 'CHUYEN_KHO' : 'NHAP_MUA',
    warehouseId: '',
    warehouseDisplay: '',
    fromWarehouseId: '',
    fromWarehouseDisplay: '',
    fromCode: '',
    toWarehouseId: '',
    toWarehouseDisplay: '',
    toCode: '',
    customerCode: docType === 'inv-out' ? 'KH-XDV-HN' : 'NCC-HTC',
    customerName: docType === 'inv-out' ? 'Xưởng DV Hà Nội' : 'Hyundai Thành Công',
    customerAddress: '',
    invoiceNo: '',
    invoiceSign: '',
    refNo: '',
    refType: '',
    userDeliver: '',
    useReceive: '',
    autoPopulate: true,
    remark: ''
  }))
  const [lines, setLines] = useState(() => (docType === 'inv-audit' ? [] : [emptyLineFor(docType)]))
  const [auditEdits, setAuditEdits] = useState({})
  const [newAuditLine, setNewAuditLine] = useState({ productId: 0, productCode: '', qtyActual: 1, remark: '' })
  const [rowPickerIdx, setRowPickerIdx] = useState(null)
  const [multiPicker, setMultiPicker] = useState(false)
  const [refPicker, setRefPicker] = useState(null)

  // Real backend Lot tables state
  const [lots, setLots] = useState([])
  const [availableLots, setAvailableLots] = useState([]) // for inv-move / inv-out FEFO
  const [outTonKho, setOutTonKho] = useState([]) // for inv-out bin allocation
  const [lotForm, setLotForm] = useState({
    productId: '',
    productLotNo: '',
    invCodeActual: '',
    invCodeOut: '',
    invCodeIn: '',
    qty: 1,
    qtyInit: 0,
    productionDate: todayIso(),
    expiredDate: '',
    remark: ''
  })

  // Real backend Serial / QR tables state
  const [serials, setSerials] = useState([])
  const [qrs, setQrs] = useState([])
  const [serialForm, setSerialForm] = useState({
    productId: '',
    productCode: '',
    serialNo: '',
    invCodeActual: '',
    productLotNo: ''
  })
  const [qrForm, setQrForm] = useState({
    productId: '',
    productCode: '',
    qrCode: '',
    qrType: 'TEM',
    boxNo: '',
    canNo: '',
    productLotNo: ''
  })

  const flash = useCallback((ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(cur => (cur?.text === text ? null : cur)), 5000)
  }, [])

  const currentImportIdentity = !savedImport || (!loading && acceptedImport.current?.key === routeKey && acceptedImport.current.epoch === routeEpoch.current && acceptedImport.current.doc === doc && doc?.id === numericId && ['PENDING','APPROVE','CANCEL'].includes(doc.ifInvInStatus))
  const currentDetailIdentity = isNew || (savedImport ? currentImportIdentity : (!loading && acceptedDetail.current?.key === routeKey && acceptedDetail.current.epoch === routeEpoch.current && acceptedDetail.current.doc === doc && exactWarehouseDoc(docType, numericId, doc)))
  const documentExportKey = warehouseDocExportKey(owner, location.key)
  exportLive.current = { key:routeKey, doc, ready:currentImportIdentity && !editing, epoch:routeEpoch.current, generation:loadSeq.current, documentExportKey, documentReady:currentDetailIdentity }
  const allocationBlocksNow = () => {
    if (!savedImport) return false
    const marker = readPending(numericId)
    return Boolean(marker || (allocationRef.current.key === routeKey && allocationRef.current.phase !== 'idle'))
  }
  const guardCurrentWrite = () => {
    if (!savedImport && isCurrentRoute(routeKey) && (isNew || (currentDetailIdentity && acceptedDetail.current?.doc===doc && acceptedDetail.current?.epoch===routeEpoch.current))) return true
    if (savedImport && currentImportIdentity && isCurrentRoute(routeKey) && acceptedImport.current?.doc === doc && acceptedImport.current.epoch === routeEpoch.current && !allocationBlocksNow()) return true
    flash(false, 'Cần đọc đúng phiếu hoặc kết thúc bản nháp/đối chiếu phân bổ trước khi thao tác.')
    return false
  }
  const capturedActionScope = () => {
    const epoch = routeEpoch.current
    return () => isCurrentRoute(routeKey) && routeEpoch.current === epoch
  }
  const requestTab = next => {
    const phase = allocationRef.current.key === routeKey ? allocationRef.current.phase : 'idle'
    if (savedImport && next !== tab && ['draft','saving'].includes(phase)) {
      return
    }
    setTab(next)
  }
  const guardLeave = event => {
    const phase = allocationRef.current.key === routeKey ? allocationRef.current.phase : 'idle'
    if (!savedImport || !['draft','saving'].includes(phase)) return true
    event?.preventDefault()
    return false
  }

  // Load warehouses once
  useEffect(() => {
    api.warehouses().then(r => {
      const items = r.items || []
      setWarehouses(items)
      if (isNew && items.length > 0) {
        const w1 = items[0]
        const w2 = items[1] || items[0]
        setForm(f => ({
          ...f,
          warehouseId: f.warehouseId || String(w1.id),
          warehouseDisplay: f.warehouseDisplay || `${w1.id} (${w1.code} · ${w1.name})`,
          fromWarehouseId: f.fromWarehouseId || String(w1.id),
          fromWarehouseDisplay: f.fromWarehouseDisplay || `${w1.id} (${w1.code} · ${w1.name})`,
          fromCode: f.fromCode || w1.code,
          toWarehouseId: f.toWarehouseId || String(w2.id),
          toWarehouseDisplay: f.toWarehouseDisplay || `${w2.id} (${w2.code} · ${w2.name})`,
          toCode: f.toCode || w2.code
        }))
      }
    }).catch(() => {})
  }, [isNew])

  const syncFormFromDoc = useCallback((d) => {
    if (!d) return
    if (docType === 'inv-in') {
      setForm(f => ({
        ...f,
        code: d.ifInvInNo || '',
        invType: d.invInType || 'NHAP_MUA',
        warehouseId: String(d.warehouseId || ''),
        warehouseDisplay: d.warehouseId ? `${d.warehouseId} (${d.invCodeIn || ''} · ${d.invNameIn || ''})` : '',
        customerCode: d.customerCode || '',
        customerName: d.customerName || '',
        customerAddress: d.customerAddress || '',
        invoiceNo: d.invoiceNo || '',
        invoiceSign: d.invoiceSign || '',
        userDeliver: d.userDeliver || '',
        remark: d.remark || ''
      }))
      setLines((d.lines || []).map(l => ({
        id: l.id,
        productId: l.productId,
        productCode: l.productCode || '',
        productName: l.productName || '',
        unitCode: l.unitCode || 'cái',
        qty: l.qty || 1,
        upIn: l.upIn ?? 0,
        vat: l.vat ?? 10,
        invCodeInActual: l.invCodeInActual || '',
        lotNo: l.lotNo || '',
        serialNo: l.serialNo || '',
        remark: l.remark || ''
      })))
    } else if (docType === 'inv-out') {
      setForm(f => ({
        ...f,
        code: d.ifInvOutNo || '',
        invType: d.invOutType || 'XUAT_BAN',
        warehouseId: String(d.warehouseId || ''),
        warehouseDisplay: d.warehouseId ? `${d.warehouseId} (${d.invCodeOut || ''} · ${d.invNameOut || ''})` : '',
        customerCode: d.customerCode || '',
        customerName: d.customerName || '',
        customerAddress: d.customerAddress || '',
        refNo: d.refNo || '',
        refType: d.refType || '',
        useReceive: d.useReceive || '',
        remark: d.remark || ''
      }))
      setLines((d.lines || []).map(l => ({
        id: l.id,
        productId: l.productId,
        productCode: l.productCode || '',
        productName: l.productName || '',
        unitCode: l.unitCode || 'cái',
        qtyInv: Number(l.qtyInv ?? 0),
        qty: l.qty || 1,
        upOut: l.upOut ?? 0,
        vat: l.vat ?? 10,
        invCodeOutActual: l.invCodeOutActual || '',
        lotNo: l.lotNo || '',
        serialNo: l.serialNo || '',
        remark: l.remark || ''
      })))
    } else if (docType === 'inv-move') {
      setForm(f => ({
        ...f,
        code: d.ifMoNo || '',
        invType: d.moveOrdType || 'CHUYEN_KHO',
        fromWarehouseId: String(d.fromWarehouseId || ''),
        fromWarehouseDisplay: d.fromWarehouseId ? `${d.fromWarehouseId} (${d.fromWarehouseCode || ''} · ${d.fromWarehouseName || ''})` : '',
        fromCode: d.fromWarehouseCode || '',
        toWarehouseId: String(d.toWarehouseId || ''),
        toWarehouseDisplay: d.toWarehouseId ? `${d.toWarehouseId} (${d.toWarehouseCode || ''} · ${d.toWarehouseName || ''})` : '',
        toCode: d.toWarehouseCode || '',
        remark: d.remark || ''
      }))
      setLines((d.lines || []).map(l => ({
        id: l.id,
        productId: l.productId,
        productCode: l.productCode || '',
        productName: l.productName || '',
        unitCode: l.unitCode || 'cái',
        qty: l.qty || 1,
        upMove: l.upMove ?? 0,
        vatRate: l.vatRate ?? 0,
        invCodeOut: l.invCodeOut || '',
        invCodeIn: l.invCodeIn || '',
        remark: l.remark || ''
      })))
    } else if (docType === 'inv-audit') {
      setForm(f => ({
        ...f,
        code: d.ifInvAudNo || '',
        warehouseId: String(d.warehouseId || ''),
        warehouseDisplay: d.warehouseId ? `${d.warehouseId} (${d.invCodeAudit || ''} · ${d.invNameAudit || ''})` : '',
        remark: d.remark || ''
      }))
      const map = {}
      ;(d.lines || []).forEach(l => { map[l.id] = l.qtyActual })
      setAuditEdits(map)
    }
  }, [docType])

  const onAllocationVerified = useCallback((key, kind, snapshot) => {
    if (!isCurrentRoute(key) || snapshot.document.id !== numericId) return
    acceptedImport.current = { key, epoch:routeEpoch.current, doc:snapshot.document.doc }
    setDoc(snapshot.document.doc)
    syncFormFromDoc(snapshot.document.doc)
    setLots(kind === 'lots' ? snapshot.children.rawItems : snapshot.otherChildren.rawItems)
    setSerials(kind === 'serials' ? snapshot.children.rawItems : snapshot.otherChildren.rawItems)
    setQrs(snapshot.qr.rawItems)
  }, [numericId, syncFormFromDoc, isCurrentRoute])

  // Load main document + real backend lots + serials/QRs
  const loadDocument = useCallback(async () => {
    if (!isCurrentRoute(routeKey)) return
    const generation = ++loadSeq.current, epoch = routeEpoch.current
    const currentLoad = () => isCurrentRoute(routeKey) && routeEpoch.current === epoch && loadSeq.current === generation
    if (docType === 'inv-in') { acceptedImport.current = null; setImportLoadError(null) }
    else { acceptedDetail.current = null; setApprovalInst(null); setMatchedRule(null); setSecondaryIssues({}) }
    if (isNew) {
      setDoc(null)
      setLots([])
      setAvailableLots([])
      setOutTonKho([])
      setSerials([])
      setQrs([])
      setEditing(true)
      setLoading(false)
      return
    }
    setLoading(true)
    try {
      let d = null
      const issues = {}
      const fresh = {cache:'no-store'}
      const checkDetail = value => { if (!exactWarehouseDoc(docType, numericId, value)) throw new Error('Chứng từ trả về không khớp định danh, loại hoặc trạng thái.') }
      if (docType === 'inv-in') {
        const fresh = { cache: 'no-store' }
        d = await apiFetch('/inv-in/' + numericId, fresh)
        if (!currentLoad()) return
        if (d?.id !== numericId || typeof d.ifInvInNo !== 'string' || !['PENDING','APPROVE','CANCEL'].includes(d.ifInvInStatus)) throw new Error('Phiếu nhập trả về không đúng định danh hoặc trạng thái.')
        checkDetail(d)
        const [lotsRes, sersRes, qrRes] = await Promise.all([
          apiFetch('/inv-in/' + numericId + '/lots', fresh),
          apiFetch('/inv-in/' + numericId + '/serials', fresh),
          apiFetch('/inv-in/' + numericId + '/qr', fresh)
        ])
        if (!currentLoad()) return
        if ([lotsRes,sersRes,qrRes].some(r => r?.docId !== numericId || r.ifInvInNo !== d.ifInvInNo || r.status !== d.ifInvInStatus || !Array.isArray(r.items))) throw new Error('Phân bổ trả về không khớp phiếu nhập.')
        acceptedImport.current = { key:routeKey, epoch, doc:d }
        setDoc(d)
        syncFormFromDoc(d)
        setLots(lotsRes.items)
        setSerials(sersRes.items)
        setQrs(qrRes.items || [])
      } else if (docType === 'inv-out') {
        d = await apiFetch('/inv-out/' + numericId, fresh)
        if (!currentLoad()) return
        checkDetail(d)
        setDoc(d)
        syncFormFromDoc(d)
        const firstProdId = d.lines?.[0]?.productId
        const qty = d.lines?.[0]?.qty
        const productKnown = Number.isSafeInteger(firstProdId) && firstProdId > 0
        const previewKnown = productKnown && Number.isSafeInteger(d.warehouseId) && d.warehouseId > 0 && typeof qty === 'number' && Number.isFinite(qty) && qty > 0
        const [tonKhoRes, qrRes, fefoRes] = await Promise.all([
          productKnown ? apiFetch('/inv-out/' + numericId + '/ton-kho' + qs({productId:firstProdId}),fresh).catch(() => null) : Promise.resolve(null),
          apiFetch('/w7/inv-out/qr' + qs({ifInvOutNo:d.ifInvOutNo}),fresh).catch(() => null),
          previewKnown ? apiFetch('/wms-pro/fefo-preview' + qs({warehouseId:d.warehouseId,productId:firstProdId,qty}),fresh).catch(() => null) : Promise.resolve(null)
        ])
        if (!currentLoad()) return
        const tonOwner = tonKhoRes?.docId === numericId && tonKhoRes.ifInvOutNo === d.ifInvOutNo && tonKhoRes.status === d.ifInvOutStatus && tonKhoRes.productId === firstProdId && Array.isArray(tonKhoRes.locations)
        const fefoOwner = previewKnown && fefoRes?.warehouseId === d.warehouseId && fefoRes.productId === firstProdId && fefoRes.requestedQty === qty && Array.isArray(fefoRes.slices)
        if (!tonOwner || !fefoOwner) issues.lots = true
        const qrOwner = typeof d.orgId === 'string' && qrRes?.iF_InvOutNo === d.ifInvOutNo && qrRes.status === d.ifInvOutStatus && Array.isArray(qrRes.items) && qrRes.items.every(q=>q?.iF_InvOutNo===d.ifInvOutNo && q.orgId===d.orgId)
        if (!qrOwner) issues.serials = true
        setOutTonKho(tonOwner ? tonKhoRes.locations : [])
        const fefoLots = fefoOwner ? (fefoRes.allocations || fefoRes.availableLots || fefoRes.lots || []) : []
        setAvailableLots(Array.isArray(fefoLots) ? fefoLots : [])
        // Derive line-level lots & serials + real backend InvOutQr
        const lineLots = (d.lines || [])
          .filter(l => l.lotNo || l.invCodeOutActual)
          .map(l => ({
            id: `line-${l.id}`,
            productId: l.productId,
            productCode: l.productCode,
            productName: l.productName,
            productLotNo: l.lotNo || 'AUTO-FEFO',
            invCodeOut: l.invCodeOutActual || d.invCodeOut || '',
            qty: l.qty
          }))
        setLots(lineLots)
        const lineSerials = (d.lines || [])
          .filter(l => l.serialNo)
          .map(l => ({
            id: `line-${l.id}`,
            productId: l.productId,
            productCode: l.productCode,
            productName: l.productName,
            serialNo: l.serialNo,
            productLotNo: l.lotNo || '',
            invCodeOut: l.invCodeOutActual || d.invCodeOut || ''
          }))
        setSerials(lineSerials)
        setQrs(qrOwner ? qrRes.items : [])
      } else if (docType === 'inv-audit') {
        d = await apiFetch('/inv-audit/' + numericId, fresh)
        if (!currentLoad()) return
        checkDetail(d)
        setDoc(d)
        syncFormFromDoc(d)
        const [lotsRes, sersRes] = await Promise.all([
          apiFetch('/inv-audit/' + numericId + '/lots',fresh).catch(() => null),
          apiFetch('/inv-audit/' + numericId + '/serials',fresh).catch(() => null)
        ])
        if (!currentLoad()) return
        const exactAuditRows = rows => Array.isArray(rows) && rows.every(row=>row?.auditId===numericId)
        const auditLots = lotsRes === null ? d.lots : lotsRes, auditSerials = sersRes === null ? d.serials : sersRes
        if (!exactAuditRows(auditLots)) issues.lots = true
        if (!exactAuditRows(auditSerials)) issues.serials = true
        setLots(issues.lots ? [] : auditLots)
        setSerials(issues.serials ? [] : auditSerials)
        setQrs([])
      } else if (docType === 'inv-move') {
        d = await apiFetch('/inv-move-ord/' + numericId, fresh)
        if (!currentLoad()) return
        checkDetail(d)
        setDoc(d)
        syncFormFromDoc(d)
        const lotsView = await apiFetch('/inv-move-ord/' + numericId + '/lots',fresh).catch(() => null)
        if (!currentLoad()) return
        const lotsOwner = lotsView?.moveOrdId===numericId && lotsView.ifMoNo===d.ifMoNo && lotsView.status===d.status && Array.isArray(lotsView.assignedLots) && lotsView.assignedLots.every(l=>l?.moveOrdId===numericId) && Array.isArray(lotsView.availableLots)
        if (!lotsOwner) issues.lots = true
        if (!Array.isArray(d.serials)) issues.serials = true
        setLots(lotsOwner ? lotsView.assignedLots : [])
        setAvailableLots(lotsOwner ? lotsView.availableLots : [])
        setSerials(issues.serials ? [] : d.serials)
        setQrs([])
      }
      if (!currentLoad()) return
      if (docType !== 'inv-in') { acceptedDetail.current = {key:routeKey, epoch, doc:d}; setSecondaryIssues(issues) }
      // Pre-select first product in Lot / Serial quick-add forms
      const firstLine = d?.lines?.[0]
      if (firstLine) {
        setLotForm(prev => ({
          ...prev,
          productId: prev.productId || String(firstLine.productId),
          invCodeActual: prev.invCodeActual || d.invCodeIn || d.invCodeAudit || d.fromWarehouseCode || '',
          invCodeOut: prev.invCodeOut || d.fromWarehouseCode || '',
          invCodeIn: prev.invCodeIn || d.toWarehouseCode || ''
        }))
        setSerialForm(prev => ({
          ...prev,
          productId: prev.productId || String(firstLine.productId),
          productCode: prev.productCode || firstLine.productCode || '',
          invCodeActual: prev.invCodeActual || d.invCodeIn || d.invCodeAudit || d.fromWarehouseCode || ''
        }))
        setQrForm(prev => {
          const valid = (d.lines || []).find(l=>String(l.productId)===String(prev.productId))
          if (docType === 'inv-in') return {...prev,productId:String((valid || firstLine).productId),productCode:(valid || firstLine).productCode || ''}
          return {...prev,productId:prev.productId || String(firstLine.productId),productCode:prev.productCode || firstLine.productCode || ''}
        })
      }

      // Load live Multi-Step Approval Matrix status & matched threshold rule
      if (d) {
        const dCode = nativeDocCode(docType, d)
        const dAmount = docType === 'inv-in'
          ? Number(d.totalValInAfterDesc ?? 0)
          : docType === 'inv-out'
            ? Number(d.totalValOutAfterVat ?? 0)
            : docType === 'inv-move'
              ? Number(d.totalValMove ?? 0)
              : Math.abs((d.lines || []).reduce((s, l) => s + (Number(l.qtyActual ?? 0) - Number(l.qtyInit ?? 0)) * Number(l.upAudit ?? 0), 0))
        Promise.all([
          (docType === 'inv-in' ? api.approvalMatrix.byDoc(docType, String(numericId), dCode) : apiFetch('/approvals/by-doc' + qs({docType,docId:String(numericId),docCode:dCode}),fresh)).catch(() => null),
          (docType === 'inv-in' ? api.approvalMatrix.matchRule(docType, dAmount) : apiFetch('/approvals/match-rule' + qs({docType,amount:dAmount}),fresh)).catch(() => null)
        ]).then(([byDoc, mr]) => {
          if (!currentLoad()) return
          if (docType === 'inv-in') { setApprovalInst(byDoc?.instance || null); setMatchedRule(mr?.rule || null); return }
          const expectedType = approvalTypes[docType], inst = byDoc?.instance, rule = mr?.rule
          const correct = byDoc?.docType===expectedType && Object.hasOwn(byDoc,'instance') && (!inst || (inst.docType===expectedType && inst.docId===String(numericId) && inst.docCode===dCode)) && mr && Object.hasOwn(mr,'rule') && (!rule || rule.docType===expectedType)
          setSecondaryIssues(prev=>({...prev,approval:!correct}))
          setApprovalInst(correct ? inst || null : null)
          setMatchedRule(correct ? rule || null : null)
        })
      }
    } catch (e) {
      if (currentLoad()) {
        if (docType === 'inv-in') { setDoc(null); setLots([]); setSerials([]); setQrs([]); setApprovalInst(null); setMatchedRule(null); setImportLoadError({key:routeKey,epoch,text:e.message}) }
        else { acceptedDetail.current=null; setDoc(null); setLots([]); setSerials([]); setQrs([]); setAvailableLots([]); setOutTonKho([]); setApprovalInst(null); setMatchedRule(null); flash(false, e.message) }
      }
    } finally {
      if (currentLoad()) setLoading(false)
    }
  }, [docType, isNew, numericId, routeKey, syncFormFromDoc, flash, isCurrentRoute])

  useEffect(() => {
    const previous = priorEffectRoute.current
    priorEffectRoute.current = routeKey
    if (docType === 'inv-in' || previous.startsWith('inv-in:')) {
      setBusy(false); setMsg(null); setAuditDiffOpen(false); setDelegateModalOpen(false); setReasonModal({open:false,action:'Reject'})
      if (docType === 'inv-in') setQrForm({productId:'',productCode:'',qrCode:'',qrType:'TEM',boxNo:'',canNo:'',productLotNo:''})
    }
    setEditing(isNew)
    setTab('info')
    if (docType === 'inv-in') { setDoc(null); setLots([]); setSerials([]); setQrs([]); setApprovalInst(null); setMatchedRule(null) }
    loadDocument()
  }, [docType, id, isNew, loadDocument])

  // Derived document properties
  const docCode = isNew
    ? (form.code || 'Bản nháp mới')
    : (nativeDocCode(docType, doc) || `#${numericId}`)

  const docStatus = isNew
    ? 'DRAFT'
    : (currentDetailIdentity ? (nativeDocStatus(docType,doc) || 'UNKNOWN') : 'UNKNOWN')

  const isPending = docStatus === 'PENDING'
  const canAuditEdit = docType === 'inv-audit' && (docStatus === 'PENDING' || docStatus === 'APPROVE')
  const docLines = isNew || editing ? lines : (doc?.lines || [])

  const docProductOptions = useMemo(() => {
    const map = new Map()
    ;(doc?.lines || lines || []).forEach(l => {
      if (l.productId && !map.has(Number(l.productId))) {
        map.set(Number(l.productId), {
          productId: Number(l.productId),
          productCode: l.productCode || `SP-${l.productId}`,
          productName: l.productName || ''
        })
      }
    })
    return Array.from(map.values())
  }, [doc, lines])

  // KPI calculations
  const kpiStats = useMemo(() => {
    const lineCount = docLines.length
    const totalQty = docType === 'inv-audit'
      ? (doc?.lines || []).reduce((s, l) => s + Number(auditEdits[l.id] ?? l.qtyActual ?? 0), 0)
      : docLines.reduce((s, l) => s + (Number(l.qty) || 0), 0)
    const totalInitQty = docType === 'inv-audit'
      ? (doc?.lines || []).reduce((s, l) => s + Number(l.qtyInit || 0), 0)
      : 0
    const diffQty = totalQty - totalInitQty

    let totalValue = 0
    if (docType === 'inv-in') {
      totalValue = isNew || editing
        ? lines.reduce((s, l) => s + (Number(l.qty) || 0) * (Number(l.upIn) || 0) * (1 + (Number(l.vat) || 0) / 100), 0)
        : Number(doc?.totalValInAfterDesc ?? 0)
    } else if (docType === 'inv-out') {
      totalValue = isNew || editing
        ? lines.reduce((s, l) => s + (Number(l.qty) || 0) * (Number(l.upOut) || 0) * (1 + (Number(l.vat) || 0) / 100), 0)
        : Number(doc?.totalValOutAfterVat ?? 0)
    } else if (docType === 'inv-move') {
      totalValue = isNew || editing
        ? lines.reduce((s, l) => s + (Number(l.qty) || 0) * (Number(l.upMove) || 0), 0)
        : Number(doc?.totalValMove ?? 0)
    } else if (docType === 'inv-audit') {
      totalValue = (doc?.lines || []).reduce((s, l) => s + Number(l.valAudit || 0), 0)
    }

    const expiringLots = lots.filter(l => {
      const d = daysUntilExpiry(l.expiredDate, l.valDateExpired)
      return d !== null && d <= 30
    }).length

    return {
      lineCount,
      totalQty,
      totalInitQty,
      diffQty,
      totalValue,
      lotCount: lots.length,
      expiringLots,
      serialQrCount: serials.length + qrs.length
    }
  }, [docType, doc, docLines, lines, isNew, editing, auditEdits, lots, serials, qrs])

  // Export & Print handlers (A4 Preview via openVinaPdfPreview)
  const buildExportLineRows = useCallback((source = doc) => {
    return (source?.lines || lines || []).map((l, idx) => {
      if (docType === 'inv-audit') {
        return {
          'STT': idx + 1,
          'Mã SP': l.productCode || '',
          'Tên hàng hóa': l.productName || '',
          'ĐVT': l.unitCode || 'cái',
          'Vị trí': l.invCodeActual || l.invCodeInit || '',
          'Tồn sổ sách': l.qtyInit ?? 0,
          'SL thực tế': Number(auditEdits[l.id] ?? l.qtyActual ?? 0),
          'Chênh lệch': Number(auditEdits[l.id] ?? l.qtyActual ?? 0) - Number(l.qtyInit || 0)
        }
      }
      if (docType === 'inv-move') {
        return {
          'STT': idx + 1,
          'Mã SP': l.productCode || '',
          'Tên hàng hóa': l.productName || '',
          'ĐVT': l.unitCode || 'cái',
          'Từ vị trí': l.invCodeOut || doc?.fromWarehouseCode || '',
          'Đến vị trí': l.invCodeIn || doc?.toWarehouseCode || '',
          'SL chuyển': l.qty ?? 0,
          'Đơn giá vốn': l.upMove ?? 0,
          'Thành tiền': l.valMove ?? ((Number(l.qty) || 0) * (Number(l.upMove) || 0))
        }
      }
      const price = docType === 'inv-out' ? (l.upOut ?? 0) : (l.upIn ?? 0)
      const val = docType === 'inv-out'
        ? (l.valOutAfterVat ?? ((Number(l.qty) || 0) * Number(price) * (1 + (Number(l.vat) || 0) / 100)))
        : (l.valInAfterDesc ?? ((Number(l.qty) || 0) * Number(price) * (1 + (Number(l.vat) || 0) / 100)))
      return {
        'STT': idx + 1,
        'Mã SP': l.productCode || '',
        'Tên hàng hóa': l.productName || '',
        'ĐVT': l.unitCode || 'cái',
        'Số lô': l.lotNo || '',
        'Số lượng': l.qty ?? 0,
        'Đơn giá': price,
        'VAT %': l.vat ?? 0,
        'Thành tiền sau VAT': val
      }
    })
  }, [doc, lines, docType, auditEdits])

  const importExportGeneration = loadSeq.current, importExportEpoch = routeEpoch.current
  const assertImportExport = () => {
    const now = exportLive.current
    if (!savedImport || !isCurrentRoute(routeKey) || !now?.ready || now.key !== routeKey || now.doc !== doc ||
        routeEpoch.current !== importExportEpoch || loadSeq.current !== importExportGeneration || !acceptedImport.current || acceptedImport.current.doc !== doc || allocationBlocksNow()) {
      throw new Error('Phiếu hoặc phiên thao tác đã thay đổi. Không mở hay xuất dữ liệu cũ.')
    }
  }
  const assertDocumentExport = () => {
    const now = exportLive.current
    if (!documentExportKey || !isCurrentRoute(routeKey) || now?.documentExportKey!==documentExportKey || !now.documentReady || now.doc!==doc || now.epoch!==importExportEpoch || now.generation!==importExportGeneration || routeEpoch.current!==importExportEpoch || loadSeq.current!==importExportGeneration || (!isNew && acceptedDetail.current?.doc!==doc)) {
      const error = new Error('Chứng từ đã thay đổi. Không xuất dữ liệu của màn hình trước.'); error.ownerChanged = true; throw error
    }
  }
  const verifyImportExport = async () => {
    const opts = { cache:'no-store', _vcRefreshRetried:true }
    assertImportExport()
    const actor = actorKey(await apiFetch('/api/whoami', opts))
    assertImportExport()
    const fresh = await apiFetch('/inv-in/' + numericId, opts)
    assertImportExport()
    if (inspectDocument(fresh,numericId).revision !== inspectDocument(doc,numericId).revision || actor !== actorKey(await apiFetch('/api/whoami',opts))) throw new Error('Phiếu hoặc phiên đã thay đổi. Hãy đọc lại phiếu trước khi xuất.')
    assertImportExport()
    const beforeDownload = async () => {
      assertImportExport()
      const finalDoc = await apiFetch('/inv-in/' + numericId,opts)
      assertImportExport()
      const finalActor = actorKey(await apiFetch('/api/whoami',opts))
      assertImportExport()
      if (actor !== finalActor || inspectDocument(finalDoc,numericId).revision !== inspectDocument(fresh,numericId).revision) throw new Error('Phiên xuất dữ liệu đã thay đổi.')
    }
    return { fresh, fetchOptions:opts, beforeDownload }
  }

  const handlePrintA4 = useCallback(async () => {
    if (isNew) {
      flash(false, 'Vui lòng lưu chứng từ trước khi in phiếu A4.')
      return
    }
    let changedBusy = false
    try {
      if (savedImport) assertImportExport()
      else assertDocumentExport()
      setBusy(true); changedBusy = true
      const safeName = `${meta.filePrefix}-${docCode}.pdf`
      const title = `${meta.title} — ${docCode}`
      if (docType === 'inv-in') {
        const verified = await verifyImportExport()
        const { blob, fileName } = await fetchExportBlob(`/api/v1/export/invin/${numericId}/slip.pdf`, verified.fetchOptions)
        await verified.beforeDownload()
        openVinaPdfPreview(blob, title, fileName || safeName)
        return true
      } else if (docType === 'inv-out') {
        const { blob, fileName } = await fetchExportBlob(`/api/v1/export/invout/${numericId}/slip.pdf`)
        assertDocumentExport()
        openVinaPdfPreview(blob, title, fileName || safeName)
      } else {
        const subtitle = docType === 'inv-move'
          ? `Từ kho: ${doc?.fromWarehouseCode || ''} → Đến kho: ${doc?.toWarehouseCode || ''} · Trạng thái: ${docStatus}`
          : `Kho kiểm kê: ${doc?.invCodeAudit || ''} · Trạng thái: ${docStatus}`
        const { blob, fileName } = await postTablePdfBlob({
          title,
          subtitle,
          fileName: safeName,
          rows: buildExportLineRows()
        })
        assertDocumentExport()
        openVinaPdfPreview(blob, title, fileName || safeName)
      }
    } catch (e) {
      if (!savedImport || (isCurrentRoute(routeKey) && routeEpoch.current===importExportEpoch)) flash(false, e.message)
      if (savedImport || e.ownerChanged) throw e
    } finally {
      if (changedBusy && (!savedImport || (isCurrentRoute(routeKey) && routeEpoch.current===importExportEpoch))) setBusy(false)
    }
  }, [isNew, docType, numericId, docCode, doc, docStatus, meta, buildExportLineRows, flash, savedImport, routeKey, id, importExportEpoch, importExportGeneration, currentImportIdentity, editing, allocationBlocked, documentExportKey, currentDetailIdentity])

  const handleExportExcel = useCallback(async () => {
    try {
      const verified = savedImport ? await verifyImportExport() : null
      if (!savedImport) assertDocumentExport()
      await exportTableXlsx({
        title: `${meta.title} — ${docCode}`,
        subtitle: `Trạng thái: ${docStatus} · Số dòng: ${docLines.length}`,
        fileName: `${meta.filePrefix}-${docCode}.xlsx`,
        rows: buildExportLineRows(verified?.fresh || doc)
      }, verified ? { fetchOptions:verified.fetchOptions, beforeDownload:verified.beforeDownload } : {beforeDownload:assertDocumentExport})
      flash(true, `Đã xuất Excel cho ${docCode}.`)
      if (savedImport) return true
    } catch (e) {
      if (!savedImport || (isCurrentRoute(routeKey) && routeEpoch.current===importExportEpoch)) flash(false, e.message)
      if (savedImport || e.ownerChanged) throw e
    }
  }, [meta, docCode, doc, docStatus, docLines.length, buildExportLineRows, flash, savedImport, routeKey, numericId, id, importExportEpoch, importExportGeneration, currentImportIdentity, editing, allocationBlocked, documentExportKey, currentDetailIdentity])

  useVinaPageExport(!documentExportKey || !currentDetailIdentity || (savedImport && (!currentImportIdentity || allocationBlocked || editing || busy)) ? null : {
    screenKey: documentExportKey,
    title: `${meta.title} — ${docCode}`,
    onExportExcel: handleExportExcel,
    onExportPdf: handlePrintA4
  }, [handleExportExcel, handlePrintA4, meta.title, docCode])

  // Line helpers
  const setLine = (idx, patch) => setLines(prev => prev.map((l, i) => (i === idx ? { ...l, ...patch } : l)))

  const pickProductIntoRow = (idx, p) => {
    if (docType === 'inv-out') {
      setLine(idx, {
        productId: p.id,
        productCode: p.productCode || p.code || '',
        productName: p.productName || p.name || '',
        unitCode: p.unitCode || p.uom || 'cái',
        qtyInv: Number(p.qtyTotalOk ?? 0),
        upOut: Number(p.upSell ?? p.salePrice ?? 0),
        vat: Number(p.vatRate ?? 10)
      })
    } else if (docType === 'inv-move') {
      setLine(idx, {
        productId: p.id,
        productCode: p.productCode || p.code || '',
        productName: p.productName || p.name || '',
        unitCode: p.unitCode || p.uom || 'cái',
        upMove: Number(p.upBuy ?? p.costPrice ?? 0)
      })
    } else {
      setLine(idx, {
        productId: p.id,
        productCode: p.productCode || p.code || '',
        productName: p.productName || p.name || '',
        unitCode: p.unitCode || p.uom || 'cái',
        upIn: Number(p.upBuy ?? p.costPrice ?? 0),
        vat: Number(p.vatRate ?? 10)
      })
    }
  }

  const pickMultiProducts = (prods) => {
    const mapped = prods.map(p => {
      if (docType === 'inv-out') {
        return {
          ...emptyLineFor('inv-out'),
          productId: p.id,
          productCode: p.productCode || p.code || '',
          productName: p.productName || p.name || '',
          unitCode: p.unitCode || p.uom || 'cái',
          qtyInv: Number(p.qtyTotalOk ?? 0),
          upOut: Number(p.upSell ?? p.salePrice ?? 0),
          vat: Number(p.vatRate ?? 10)
        }
      }
      if (docType === 'inv-move') {
        return {
          ...emptyLineFor('inv-move'),
          productId: p.id,
          productCode: p.productCode || p.code || '',
          productName: p.productName || p.name || '',
          unitCode: p.unitCode || p.uom || 'cái',
          upMove: Number(p.upBuy ?? p.costPrice ?? 0)
        }
      }
      if (docType === 'inv-audit') {
        return {
          ...emptyLineFor('inv-audit'),
          productId: p.id,
          productCode: p.productCode || p.code || '',
          productName: p.productName || p.name || '',
          unitCode: p.unitCode || p.uom || 'cái',
          upAudit: Number(p.upBuy ?? p.costPrice ?? 0)
        }
      }
      return {
        ...emptyLineFor('inv-in'),
        productId: p.id,
        productCode: p.productCode || p.code || '',
        productName: p.productName || p.name || '',
        unitCode: p.unitCode || p.uom || 'cái',
        upIn: Number(p.upBuy ?? p.costPrice ?? 0),
        vat: Number(p.vatRate ?? 10)
      }
    })
    setLines(prev => [...prev.filter(l => l.productId), ...mapped])
  }

  const applyOrderLines = (picked, ord) => {
    const mapped = picked.map(l => ({
      ...emptyLineFor('inv-out'),
      productId: l.productId,
      productCode: l.productCode,
      productName: l.productName,
      unitCode: l.unitCode || 'cái',
      qtyInv: Number(l.qtyInv ?? 0),
      qty: Math.max(1, Number(l.qtyRemain > 0 ? l.qtyRemain : l.qtyRequest) || 1),
      upOut: Number(l.upSell ?? 0),
      vat: Number(l.vatRate ?? 10),
      remark: l.remark || ''
    }))
    setLines(prev => [...prev.filter(l => l.productId), ...mapped])
    const first = picked[0]
    setForm(f => ({
      ...f,
      refNo: ord?.orderNo || first?.orderNo || f.refNo,
      refType: first?.orderType || f.refType,
      customerCode: ord?.customerCode || first?.customerCode || f.customerCode,
      customerName: ord?.customerName || first?.customerName || f.customerName
    }))
  }

  // Save (create or update)
  const handleSave = async (e) => {
    if (e) e.preventDefault()
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    setMsg(null)
    setBusy(true)
    // Máy chủ ghi đè cả phiếu: gửi kèm trường màn hình này không sửa (hóa đơn, đơn hàng, chiết khấu, cờ lô) để không mất.
    const keep = isNew ? {} : (doc || {})
    const lineKeep = (l) => (keep.lines || []).find(x => l.id && x.id === l.id) || {}
    try {
      if (docType === 'inv-in') {
        if (!form.warehouseId) throw new Error('Vui lòng chọn Kho nhập.')
        if (!form.customerCode.trim()) throw new Error('Vui lòng chọn Nhà cung cấp.')
        const validLines = lines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
        if (validLines.length === 0) throw new Error('Vui lòng chọn ít nhất 1 dòng hàng hóa có số lượng > 0.')
        const payload = {
          ...keep,
          ifInvInNo: form.code || undefined,
          invInType: form.invType || 'NHAP_MUA',
          warehouseId: Number(form.warehouseId),
          customerCode: form.customerCode.trim(),
          customerName: form.customerName.trim() || form.customerCode.trim(),
          customerAddress: form.customerAddress,
          invoiceNo: form.invoiceNo,
          invoiceSign: form.invoiceSign,
          userDeliver: form.userDeliver,
          remark: form.remark,
          lines: validLines.map(l => ({
            ...lineKeep(l),
            productId: Number(l.productId),
            qty: Number(l.qty),
            upIn: Number(l.upIn) || 0,
            vat: Number(l.vat) || 0,
            invCodeInActual: l.invCodeInActual || undefined,
            unitCode: l.unitCode || 'cái',
            lotNo: l.lotNo || undefined,
            serialNo: l.serialNo || undefined,
            remark: l.remark || undefined
          }))
        }
        if (isNew) {
          const res = await api.invInCreate(payload)
          if (!actionCurrent()) return
          flash(true, `Đã tạo phiếu nhập ${res?.code || ''} thành công!`)
          nav(`/inv-in/${res.id}`, { replace: true })
        } else {
          const res = await api.invInUpdate(numericId, payload)
          if (!actionCurrent()) return
          setDoc(res.data || res)
          setEditing(false)
          flash(true, `Đã cập nhật phiếu nhập ${form.code} thành công!`)
          await loadDocument()
        }
      } else if (docType === 'inv-out') {
        if (!form.warehouseId) throw new Error('Vui lòng chọn Kho xuất.')
        if (!form.customerCode.trim()) throw new Error('Vui lòng chọn Khách hàng.')
        const validLines = lines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
        if (validLines.length === 0) throw new Error('Vui lòng chọn ít nhất 1 dòng hàng hóa có số lượng > 0.')
        const payload = {
          ...keep,
          ifInvOutNo: form.code || undefined,
          invOutType: form.invType || 'XUAT_BAN',
          warehouseId: Number(form.warehouseId),
          customerCode: form.customerCode.trim(),
          customerName: form.customerName.trim() || form.customerCode.trim(),
          customerAddress: form.customerAddress,
          refNo: form.refNo || undefined,
          refNoSys: form.refNo ? (form.refNo === keep.refNo && keep.refNoSys) || form.refNo : undefined,
          refType: form.refType || (form.refNo ? 'ORDERSO' : undefined),
          useReceive: form.useReceive,
          remark: form.remark,
          lines: validLines.map(l => ({
            ...lineKeep(l),
            productId: Number(l.productId),
            qty: Number(l.qty),
            upOut: Number(l.upOut) || 0,
            vat: Number(l.vat) || 0,
            invCodeOutActual: l.invCodeOutActual || undefined,
            unitCode: l.unitCode || 'cái',
            lotNo: l.lotNo || undefined,
            serialNo: l.serialNo || undefined,
            remark: l.remark || undefined
          }))
        }
        if (isNew) {
          const res = await api.invOutCreate(payload)
          if (!actionCurrent()) return
          flash(true, `Đã tạo phiếu xuất ${res?.code || ''} thành công!`)
          nav(`/inv-out/${res.id}`, { replace: true })
        } else {
          const res = await api.invOutUpdate(numericId, payload)
          if (!actionCurrent()) return
          setDoc(res.data || res)
          setEditing(false)
          flash(true, `Đã cập nhật phiếu xuất ${form.code} thành công!`)
          await loadDocument()
        }
      } else if (docType === 'inv-move') {
        if (!form.fromWarehouseId || !form.toWarehouseId) throw new Error('Vui lòng chọn cả Kho xuất và Kho nhận.')
        if (form.fromWarehouseId === form.toWarehouseId) throw new Error('Kho xuất và Kho nhận phải khác nhau.')
        const validLines = lines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
        if (validLines.length === 0) throw new Error('Vui lòng chọn ít nhất 1 dòng hàng hóa có số lượng > 0.')
        const payload = {
          ifMoNo: form.code || undefined,
          moveOrdType: form.invType || 'CHUYEN_KHO',
          fromWarehouseId: Number(form.fromWarehouseId),
          toWarehouseId: Number(form.toWarehouseId),
          invCodeOut: form.fromCode || undefined,
          invCodeIn: form.toCode || undefined,
          remark: form.remark,
          lines: validLines.map(l => ({
            productId: Number(l.productId),
            qty: Number(l.qty),
            upMove: Number(l.upMove) || 0,
            vatRate: Number(l.vatRate) || 0,
            unitCode: l.unitCode || 'cái',
            invCodeOutActual: l.invCodeOut || undefined,
            invCodeInActual: l.invCodeIn || undefined,
            remark: l.remark || undefined
          }))
        }
        if (isNew) {
          const res = await api.moveOrdCreate(payload)
          if (!actionCurrent()) return
          flash(true, `Đã tạo lệnh chuyển kho ${res?.code || ''} thành công!`)
          nav(`/inv-move/${res.id}`, { replace: true })
        } else {
          const res = await api.moveOrdUpdate(numericId, payload)
          if (!actionCurrent()) return
          setDoc(res.data || res)
          setEditing(false)
          flash(true, `Đã cập nhật lệnh chuyển kho ${form.code} thành công!`)
          await loadDocument()
        }
      } else if (docType === 'inv-audit') {
        if (!form.warehouseId) throw new Error('Vui lòng chọn Kho kiểm kê.')
        const res = await api.auditCreate({
          code: form.code || undefined,
          warehouseId: Number(form.warehouseId),
          remark: form.remark,
          autoPopulateFromStock: form.autoPopulate,
          lines: lines.length > 0 ? lines.filter(l => Number(l.productId) > 0).map(l => ({
            productId: Number(l.productId),
            qtyInit: Number(l.qtyInit) || 0,
            qtyActual: Number(l.qtyActual) || 0,
            upAudit: Number(l.upAudit) || 0,
            flagExist: true
          })) : undefined
        })
        if (!actionCurrent()) return
        flash(true, `Đã tạo phiếu kiểm kê ${res?.code || ''} thành công!`)
        nav(`/inv-audit/${res.id}`, { replace: true })
      }
    } catch (ex) {
      if (actionCurrent()) flash(false, ex.message)
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  // Workflow actions
  const runDocAction = async (fn, label) => {
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    setBusy(true); setMsg(null)
    try {
      const r = await fn(numericId)
      if (!actionCurrent()) return
      flash(true, r?.msg || `${label} thành công!`)
      await loadDocument()
    } catch (e) {
      if (!actionCurrent()) return
      flash(false, e.message)
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  const saveAuditCounts = async () => {
    if (!doc) return
    setBusy(true); setMsg(null)
    try {
      const payload = (doc.lines || []).map(l => ({
        lineId: l.id,
        productId: l.productId,
        productCode: l.productCode,
        invCodeActual: l.invCodeActual || doc.invCodeAudit,
        qtyActual: Number(auditEdits[l.id] ?? l.qtyActual),
        flagAudit: true
      }))
      const r = await api.auditAction(numericId, { lines: payload })
      flash(true, r?.msg || 'Đã lưu kết quả kiểm đếm thực tế!')
      await loadDocument()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  const addAuditLine = async (e) => {
    e.preventDefault()
    if (!newAuditLine.productId && !newAuditLine.productCode.trim()) {
      return flash(false, 'Vui lòng chọn hoặc nhập mã hàng hóa cần thêm.')
    }
    setBusy(true); setMsg(null)
    try {
      await api.auditAddLine(numericId, {
        productId: Number(newAuditLine.productId) || 0,
        productCode: newAuditLine.productCode.trim(),
        invCodeActual: doc?.invCodeAudit || '',
        qtyActual: Number(newAuditLine.qtyActual) || 0,
        flagAudit: true,
        isScanAdd: false,
        remark: newAuditLine.remark || undefined
      })
      setNewAuditLine({ productId: 0, productCode: '', qtyActual: 1, remark: '' })
      flash(true, 'Đã bổ sung dòng hàng vào phiếu kiểm kê!')
      await loadDocument()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  // ── Real Backend Lot Handlers (Tab 2) ──
  const handleAddLot = async (e) => {
    e.preventDefault()
    if (docType === 'inv-in') return flash(false, 'Phiếu nhập dùng bản nháp phân bổ đầy đủ và xác nhận mới.')
    if (isNew || !numericId) return flash(false, 'Hãy lưu phiếu trước khi phân bổ lô chi tiết.')
    const prodId = Number(lotForm.productId || docProductOptions[0]?.productId || 0)
    if (!prodId) return flash(false, 'Vui lòng chọn Hàng hóa thuộc chứng từ.')
    if (!lotForm.productLotNo.trim()) return flash(false, 'Vui lòng nhập Số lô (LOT).')

    setBusy(true); setMsg(null)
    try {
      if (docType === 'inv-in') {
        const existingForProd = lots
          .filter(x => Number(x.productId) === prodId)
          .map(x => ({
            productId: prodId,
            invCodeInActual: x.invCodeInActual || doc?.invCodeIn || '',
            productLotNo: x.productLotNo,
            qty: Number(x.qty) || 1,
            productionDate: x.productionDate || null,
            expiredDate: x.expiredDate || null,
            remark: x.remark || ''
          }))
        existingForProd.push({
          productId: prodId,
          invCodeInActual: lotForm.invCodeActual || doc?.invCodeIn || '',
          productLotNo: lotForm.productLotNo.trim(),
          qty: Number(lotForm.qty) || 1,
          productionDate: lotForm.productionDate || null,
          expiredDate: lotForm.expiredDate || null,
          remark: lotForm.remark || ''
        })
        await api.invInLotsSave(numericId, { productId: prodId, lots: existingForProd })
        flash(true, `Đã lưu phân bổ lô ${lotForm.productLotNo.trim()} vào InvInLot!`)
      } else if (docType === 'inv-audit') {
        const existingForProd = lots
          .filter(x => Number(x.productId) === prodId)
          .map(x => ({
            id: x.id,
            invCodeInit: x.invCodeInit || doc?.invCodeAudit || '',
            invCodeActual: x.invCodeActual || doc?.invCodeAudit || '',
            productLotNo: x.productLotNo,
            productLotNoActual: x.productLotNoActual || x.productLotNo,
            qtyInit: Number(x.qtyInit) || 0,
            qtyActual: Number(x.qtyActual) || 0,
            productionDate: x.productionDate || null,
            expiredDate: x.expiredDate || null,
            flagExist: x.flagExist ?? true
          }))
        existingForProd.push({
          id: 0,
          invCodeInit: doc?.invCodeAudit || '',
          invCodeActual: lotForm.invCodeActual || doc?.invCodeAudit || '',
          productLotNo: lotForm.productLotNo.trim(),
          productLotNoActual: lotForm.productLotNo.trim(),
          qtyInit: Number(lotForm.qtyInit) || 0,
          qtyActual: Number(lotForm.qty) || 0,
          productionDate: lotForm.productionDate || null,
          expiredDate: lotForm.expiredDate || null,
          flagExist: true
        })
        await api.auditLotsSave(numericId, { productId: prodId, viewOnly: false, lots: existingForProd })
        flash(true, `Đã lưu lô kiểm kê ${lotForm.productLotNo.trim()} vào InvAuditLot!`)
      } else if (docType === 'inv-move') {
        const existingForProd = lots
          .filter(x => Number(x.productId) === prodId)
          .map(x => ({
            productId: prodId,
            invCodeOut: x.invCodeOut || doc?.fromWarehouseCode || '',
            invCodeIn: x.invCodeIn || doc?.toWarehouseCode || '',
            productLotNo: x.productLotNo,
            qty: Number(x.qty) || 1
          }))
        existingForProd.push({
          productId: prodId,
          invCodeOut: lotForm.invCodeOut || doc?.fromWarehouseCode || '',
          invCodeIn: lotForm.invCodeIn || doc?.toWarehouseCode || '',
          productLotNo: lotForm.productLotNo.trim(),
          qty: Number(lotForm.qty) || 1
        })
        await api.moveOrdLotsSave(numericId, { productId: prodId, lots: existingForProd })
        flash(true, `Đã phân bổ lô ${lotForm.productLotNo.trim()} vào InvMoveOrdLot!`)
      } else if (docType === 'inv-out') {
        await api.invOutTonKhoAlloc(numericId, {
          productId: prodId,
          allocations: [{ invCode: lotForm.invCodeActual || doc?.invCodeOut || '', qtyOut: Number(lotForm.qty) || 1 }]
        })
        flash(true, 'Đã cập nhật phân bổ vị trí / lô xuất kho!')
      }
      setLotForm(p => ({ ...p, productLotNo: '', qty: 1, remark: '' }))
      await loadDocument()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const handleDeleteLot = async (lotId) => {
    if (docType === 'inv-in') return flash(false, 'Chỉ sửa phân bổ trên bản nháp đầy đủ và xác nhận mới.')
    setBusy(true); setMsg(null)
    try {
      if (docType === 'inv-in') await api.invInLotDelete(numericId, lotId)
      else if (docType === 'inv-audit') await api.auditLotDelete(numericId, lotId)
      else if (docType === 'inv-move') await api.moveOrdLotDelete(numericId, lotId)
      flash(true, 'Đã xóa dòng phân bổ lô!')
      await loadDocument()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const handlePickAvailableMoveLot = async (avail) => {
    if (!numericId || !isPending) return
    setBusy(true); setMsg(null)
    try {
      const prodId = Number(avail.productId)
      const existingForProd = lots
        .filter(x => Number(x.productId) === prodId && x.productLotNo !== avail.productLotNo)
        .map(x => ({
          productId: prodId,
          invCodeOut: x.invCodeOut || doc?.fromWarehouseCode || '',
          invCodeIn: x.invCodeIn || doc?.toWarehouseCode || '',
          productLotNo: x.productLotNo,
          qty: Number(x.qty) || 1
        }))
      const lineMatch = (doc?.lines || []).find(l => Number(l.productId) === prodId)
      const qtyPick = Math.min(Number(avail.qtyTotalOk) || 1, Number(lineMatch?.qty) || 1)
      existingForProd.push({
        productId: prodId,
        invCodeOut: avail.invCode || doc?.fromWarehouseCode || '',
        invCodeIn: doc?.toWarehouseCode || '',
        productLotNo: avail.productLotNo,
        qty: Math.max(1, qtyPick)
      })
      await api.moveOrdLotsSave(numericId, { productId: prodId, lots: existingForProd })
      flash(true, `Đã gán lô ${avail.productLotNo} từ tồn kho sang lệnh điều chuyển!`)
      await loadDocument()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  // ── Real Backend Serial / QR Handlers (Tab 3) ──
  const handleAddSerial = async (e) => {
    e.preventDefault()
    if (docType === 'inv-in') return flash(false, 'Phiếu nhập dùng bản nháp phân bổ đầy đủ và xác nhận mới.')
    if (isNew || !numericId) return flash(false, 'Hãy lưu phiếu trước khi quét / gán Serial.')
    const prodId = Number(serialForm.productId || docProductOptions[0]?.productId || 0)
    if (!prodId) return flash(false, 'Vui lòng chọn Hàng hóa thuộc chứng từ.')
    const sn = serialForm.serialNo.trim()
    if (!sn) return flash(false, 'Vui lòng nhập hoặc quét số Serial.')

    setBusy(true); setMsg(null)
    try {
      if (docType === 'inv-in') {
        const existingForProd = serials
          .filter(x => Number(x.productId) === prodId)
          .map(x => ({
            productId: prodId,
            invCodeInActual: x.invCodeInActual || doc?.invCodeIn || '',
            serialNo: x.serialNo
          }))
        existingForProd.push({
          productId: prodId,
          invCodeInActual: serialForm.invCodeActual || doc?.invCodeIn || '',
          serialNo: sn
        })
        await api.invInSerialsSave(numericId, { productId: prodId, serials: existingForProd })
        flash(true, `Đã lưu Serial ${sn} vào InvInSerial!`)
      } else if (docType === 'inv-audit') {
        await api.auditSerialScan(numericId, {
          productId: prodId,
          serialNo: sn,
          invCodeActual: serialForm.invCodeActual || doc?.invCodeAudit || '',
          viewOnly: false
        })
        flash(true, `Đã quét Serial kiểm kê ${sn} vào InvAuditSerial!`)
      } else if (docType === 'inv-move') {
        const nextSerials = [
          ...serials.map(s => ({
            productId: s.productId,
            invCodeOutActual: s.invCodeOut || doc?.fromWarehouseCode || '',
            invCodeInActual: s.invCodeIn || doc?.toWarehouseCode || '',
            serialNo: s.serialNo,
            productLotNo: s.productLotNo || undefined
          })),
          {
            productId: prodId,
            invCodeOutActual: doc?.fromWarehouseCode || '',
            invCodeInActual: doc?.toWarehouseCode || '',
            serialNo: sn,
            productLotNo: serialForm.productLotNo || undefined
          }
        ]
        await api.moveOrdUpdate(numericId, {
          ifMoNo: doc.ifMoNo,
          moveOrdType: doc.moveOrdType,
          fromWarehouseId: doc.fromWarehouseId,
          toWarehouseId: doc.toWarehouseId,
          invCodeOut: doc.fromWarehouseCode,
          invCodeIn: doc.toWarehouseCode,
          remark: doc.remark,
          serials: nextSerials
        })
        flash(true, `Đã gán Serial ${sn} vào InvMoveOrdSerial!`)
      }
      setSerialForm(p => ({ ...p, serialNo: '' }))
      await loadDocument()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const handleDeleteSerial = async (serialId) => {
    if (docType === 'inv-in') return flash(false, 'Chỉ sửa phân bổ trên bản nháp đầy đủ và xác nhận mới.')
    setBusy(true); setMsg(null)
    try {
      if (docType === 'inv-in') await api.invInSerialDelete(numericId, serialId)
      else if (docType === 'inv-audit') await api.auditSerialDelete(numericId, serialId)
      else if (docType === 'inv-move') {
        const remaining = serials.filter(s => s.id !== serialId).map(s => ({
          productId: s.productId,
          invCodeOutActual: s.invCodeOut || doc?.fromWarehouseCode || '',
          invCodeInActual: s.invCodeIn || doc?.toWarehouseCode || '',
          serialNo: s.serialNo,
          productLotNo: s.productLotNo || undefined
        }))
        await api.moveOrdUpdate(numericId, {
          ifMoNo: doc.ifMoNo,
          moveOrdType: doc.moveOrdType,
          fromWarehouseId: doc.fromWarehouseId,
          toWarehouseId: doc.toWarehouseId,
          invCodeOut: doc.fromWarehouseCode,
          invCodeIn: doc.toWarehouseCode,
          remark: doc.remark,
          serials: remaining
        })
      }
      flash(true, 'Đã xóa Serial khỏi chứng từ!')
      await loadDocument()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const handleAddQr = async (e) => {
    e.preventDefault()
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    if (isNew || !numericId) return flash(false, 'Hãy lưu phiếu trước khi quét mã QR.')
    const qrVal = qrForm.qrCode.trim()
    if (!qrVal) return flash(false, 'Vui lòng nhập hoặc quét mã QR.')
    setBusy(true); setMsg(null)
    try {
      if (docType === 'inv-in') {
        const prodId = Number(qrForm.productId)
        if (!Number.isSafeInteger(prodId) || !doc?.lines?.some(l=>l.productId===prodId)) throw new Error('Vui lòng chọn hàng hóa thuộc phiếu nhập hiện tại.')
        await api.invInQrAdd(numericId, {
          productId: prodId,
          qrCode: qrVal,
          boxNo: qrForm.boxNo || undefined,
          canNo: qrForm.canNo || undefined,
          productLotNo: qrForm.productLotNo || undefined
        })
        if (!actionCurrent()) return
        flash(true, `Đã gắn mã QR ${qrVal} vào phiếu nhập!`)
      } else if (docType === 'inv-out') {
        const prodCode = qrForm.productCode || docProductOptions[0]?.productCode || ''
        if (!prodCode) throw new Error('Vui lòng chọn Hàng hóa.')
        await api.invOutQrAdd({
          iF_InvOutNo: doc?.ifInvOutNo,
          qRCode: qrVal,
          productCode: prodCode,
          boxNo: qrForm.boxNo || undefined,
          canNo: qrForm.canNo || undefined,
          qRType: qrForm.qrType || 'TEM'
        })
        if (!actionCurrent()) return
        flash(true, `Đã gắn mã QR ${qrVal} vào phiếu xuất!`)
      }
      setQrForm(p => ({ ...p, qrCode: '', boxNo: '', canNo: '' }))
      await loadDocument()
    } catch (ex) {
      if (!actionCurrent()) return
      flash(false, ex.message)
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  const handleDeleteQr = async (qrId) => {
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    setBusy(true); setMsg(null)
    try {
      if (docType === 'inv-in') await api.invInQrDelete(numericId, qrId)
      else if (docType === 'inv-out') await api.invOutQrDelete(qrId)
      if (!actionCurrent()) return
      flash(true, 'Đã xóa mã QR khỏi chứng từ!')
      await loadDocument()
    } catch (ex) {
      if (!actionCurrent()) return
      flash(false, ex.message)
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  // Chronological audit timeline for Tab 4
  const auditEvents = useMemo(() => {
    if (!doc) return []
    const ev = []
    if (doc.createdAt) {
      ev.push({
        time: doc.createdAt,
        actor: doc.createdBy || doc.userNameCreate || 'Hệ thống',
        title: `Khởi tạo ${meta.title}`,
        desc: `Số chứng từ: ${docCode}`,
        tone: 'info'
      })
    }
    if (doc.updatedAt) {
      ev.push({
        time: doc.updatedAt,
        actor: doc.updatedBy || 'Thủ kho',
        title: 'Cập nhật nội dung chứng từ',
        desc: 'Cập nhật thông tin chung / dòng hàng hóa / phân bổ lô & serial',
        tone: 'secondary'
      })
    }
    if (doc.approvedAt) {
      ev.push({
        time: doc.approvedAt,
        actor: doc.approvedBy || 'Quản lý kho',
        title: 'Phê duyệt & Ghi sổ kho',
        desc: doc.postedDocCode
          ? `Đã sinh chứng từ ghi sổ: ${doc.postedDocCode}`
          : (doc.postedInDocCode || doc.postedOutDocCode
            ? `Chứng từ điều chỉnh: ${[doc.postedInDocCode, doc.postedOutDocCode].filter(Boolean).join(' · ')}`
            : 'Đã ghi sổ tồn kho thành công'),
        tone: 'success'
      })
    }
    if (doc.finishedAt) {
      ev.push({
        time: doc.finishedAt,
        actor: doc.finishedBy || 'Quản lý kho',
        title: 'Hoàn tất & Khóa sổ điều chỉnh tồn',
        desc: 'Chốt kết quả kiểm kê và đồng bộ tồn kho thực tế',
        tone: 'primary'
      })
    }
    if (doc.cancelledAt) {
      ev.push({
        time: doc.cancelledAt,
        actor: doc.cancelledBy || 'Quản lý kho',
        title: 'Hủy chứng từ',
        desc: 'Chứng từ đã chuyển sang trạng thái Đã hủy',
        tone: 'danger'
      })
    }
    if (doc.logLuAt) {
      ev.push({
        time: doc.logLuAt,
        actor: doc.logLuBy || 'Hệ thống',
        title: 'Ghi nhận nhật ký đồng bộ gần nhất (LogLU)',
        desc: `GUID: ${doc.codeGuid || '—'}`,
        tone: 'secondary'
      })
    }
    return ev.sort((a, b) => new Date(b.time).getTime() - new Date(a.time).getTime())
  }, [doc, meta.title, docCode])

  const stepperIdx = docType === 'inv-audit'
    ? (isNew ? 0 : docStatus === 'FINISH' ? 3 : docStatus === 'APPROVE' ? 2 : docStatus === 'CANCEL' ? 0 : 1)
    : (docStatus === 'APPROVE' || docStatus === 'POSTED' ? 3 : docStatus === 'CANCEL' ? 0 : isNew ? 0 : 1)

  const handleSubmitApprovalMatrix = async () => {
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    if (!doc || isNew) return
    setBusy(true); setMsg(null)
    try {
      const amount = docType === 'inv-audit'
        ? Math.abs((doc.lines || []).reduce((s, l) => s + (Number(auditEdits[l.id] ?? l.qtyActual ?? 0) - Number(l.qtyInit ?? 0)) * Number(l.upAudit ?? 0), 0))
        : kpiStats.totalValue
      const res = await api.approvalMatrix.submit({
        docType,
        docId: String(numericId),
        docCode,
        amount,
        metadata: {
          warehouse: doc.invCodeIn || doc.invCodeOut || doc.invCodeAudit || doc.fromWarehouseCode || '',
          partner: doc.customerName || doc.toWarehouseCode || '',
          lineCount: kpiStats.lineCount,
          note: doc.remark || ''
        }
      })
      if (!actionCurrent()) return
      setApprovalInst(res?.instance || null)
      flash(true, res?.msg || `Đã trình duyệt ${docCode} lên Ma trận Phân quyền.`)
    } catch (e) {
      if (!actionCurrent()) return
      flash(false, e?.message || 'Trình duyệt Ma trận thất bại.')
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  const handleMatrixApprove = async () => {
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    if (!approvalInst) return
    setBusy(true); setMsg(null)
    try {
      const res = await api.approvalMatrix.decide(approvalInst.id, {
        action: 'Approve',
        comment: `Phê duyệt cấp ${approvalInst.currentLevel} tại trang chi tiết ${docCode}`
      })
      if (!actionCurrent()) return
      setApprovalInst(res?.instance || null)
      flash(true, res?.msg || 'Đã phê duyệt cấp hiện tại.')
    } catch (e) {
      if (!actionCurrent()) return
      flash(false, e?.message || 'Phê duyệt thất bại.')
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  const handleMatrixReasonConfirm = async (comment) => {
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    if (!approvalInst) return
    setBusy(true); setMsg(null)
    try {
      const res = await api.approvalMatrix.decide(approvalInst.id, {
        action: reasonModal.action,
        comment
      })
      if (!actionCurrent()) return
      setApprovalInst(res?.instance || null)
      setReasonModal({ open: false, action: 'Reject' })
      flash(true, res?.msg || 'Đã cập nhật quyết định.')
    } catch (e) {
      if (!actionCurrent()) return
      flash(false, e?.message || 'Thao tác thất bại.')
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  const handleMatrixDelegateConfirm = async (delegateTo, comment) => {
    if (!guardCurrentWrite()) return
    const actionCurrent = capturedActionScope()
    if (!approvalInst) return
    setBusy(true); setMsg(null)
    try {
      const res = await api.approvalMatrix.decide(approvalInst.id, {
        action: 'Delegate',
        delegateTo,
        comment
      })
      if (!actionCurrent()) return
      setApprovalInst(res?.instance || null)
      setDelegateModalOpen(false)
      flash(true, res?.msg || 'Đã ủy quyền phê duyệt.')
    } catch (e) {
      if (!actionCurrent()) return
      flash(false, e?.message || 'Ủy quyền thất bại.')
    } finally {
      if (actionCurrent()) setBusy(false)
    }
  }

  const auditDiffEntries = useMemo(() => {
    if (!doc) return []
    const baseWh = doc.invCodeIn || doc.invCodeOut || doc.invCodeAudit || doc.fromWarehouseCode || ''
    const currentSnap = {
      code: docCode,
      status: docStatus,
      warehouseCode: baseWh,
      toWarehouseCode: doc.toWarehouseCode || '',
      partnerCode: doc.customerCode || '',
      partnerName: doc.customerName || '',
      invoiceNo: doc.invoiceNo || '',
      refNo: doc.refNo || '',
      lineCount: (doc.lines || []).length,
      totalQty: (doc.lines || []).reduce((s, l) => s + Number(docType === 'inv-audit' ? (l.qtyActual ?? 0) : (l.qty ?? 0)), 0),
      totalValue: kpiStats.totalValue,
      approvalLevel: approvalInst ? `${approvalInst.currentLevel}/${approvalInst.totalLevels}` : '—',
      approvalRole: approvalInst?.currentStepRole || '—',
      delegatedTo: approvalInst?.delegatedTo || '',
      postedDocCode: doc.postedDocCode || doc.postedInDocCode || doc.postedOutDocCode || '',
      approvedBy: doc.approvedBy || '',
      remark: doc.remark || ''
    }

    const entries = []

    if (editing) {
      const editQty = lines.reduce((s, l) => s + (Number(l.qty) || 0), 0)
      const editVal = docType === 'inv-in'
        ? lines.reduce((s, l) => s + (Number(l.qty) || 0) * (Number(l.upIn) || 0) * (1 + (Number(l.vat) || 0) / 100), 0)
        : docType === 'inv-out'
          ? lines.reduce((s, l) => s + (Number(l.qty) || 0) * (Number(l.upOut) || 0) * (1 + (Number(l.vat) || 0) / 100), 0)
          : lines.reduce((s, l) => s + (Number(l.qty) || 0) * (Number(l.upMove) || 0), 0)
      entries.push({
        id: 'live-edit',
        actionLabel: 'Bản nháp đang chỉnh sửa',
        actor: 'Người dùng hiện tại',
        actorRole: 'Đang sửa',
        timestamp: new Date().toISOString(),
        note: 'So sánh thay đổi trên biểu mẫu so với bản lưu gần nhất trong DB',
        before: currentSnap,
        after: {
          ...currentSnap,
          partnerCode: form.customerCode || '',
          partnerName: form.customerName || '',
          invoiceNo: form.invoiceNo || '',
          refNo: form.refNo || '',
          lineCount: lines.filter(l => Number(l.productId) > 0).length,
          totalQty: editQty,
          totalValue: editVal,
          remark: form.remark || ''
        }
      })
    }

    if (approvalInst?.decisionLogs?.length) {
      const logsDesc = [...approvalInst.decisionLogs].sort((a, b) => new Date(b.decidedAtUtc).getTime() - new Date(a.decidedAtUtc).getTime())
      logsDesc.forEach((l) => {
        entries.push({
          id: `apr-${l.id}`,
          actionLabel: `Ma trận: ${l.decision} (Cấp ${l.level})`,
          actor: l.actorId,
          actorRole: approvalInst.currentStepRole || 'Người duyệt',
          timestamp: l.decidedAtUtc,
          note: l.comment,
          before: {
            ...currentSnap,
            status: l.decision === 'SUBMIT' ? 'DRAFT' : 'PENDING',
            approvalLevel: l.level > 1 ? `${l.level - 1}/${approvalInst.totalLevels}` : `1/${approvalInst.totalLevels}`,
            delegatedTo: ''
          },
          after: {
            ...currentSnap,
            status: l.decision === 'REJECT' ? 'REJECTED' : l.decision === 'RETURN' ? 'RETURNED' : l.decision === 'APPROVE' && l.level >= approvalInst.totalLevels ? 'APPROVED' : 'PENDING',
            approvalLevel: `${Math.min(approvalInst.totalLevels, Math.max(1, l.level))}/${approvalInst.totalLevels}`,
            delegatedTo: l.decision === 'DELEGATE' ? (approvalInst.delegatedTo || l.comment) : ''
          }
        })
      })
    }

    if (doc.approvedAt) {
      entries.push({
        id: 'doc-approved',
        actionLabel: 'Phê duyệt & Ghi sổ kho',
        actor: doc.approvedBy || 'Quản lý kho',
        actorRole: 'QL Kho vận',
        timestamp: doc.approvedAt,
        note: doc.postedDocCode ? `Sinh chứng từ ghi sổ ${doc.postedDocCode}` : 'Ghi sổ cập nhật tồn kho thực tế',
        before: { ...currentSnap, status: 'PENDING', approvedBy: '', postedDocCode: '' },
        after: { ...currentSnap, status: docStatus }
      })
    }

    if (doc.updatedAt) {
      entries.push({
        id: 'doc-updated',
        actionLabel: 'Cập nhật chứng từ',
        actor: doc.updatedBy || 'Thủ kho',
        actorRole: 'Thủ kho',
        timestamp: doc.updatedAt,
        note: 'Cập nhật thông tin chung & chi tiết hàng hóa',
        before: { ...currentSnap, lineCount: Math.max(0, currentSnap.lineCount - 1), totalQty: 0, totalValue: 0 },
        after: currentSnap
      })
    }

    entries.push({
      id: 'doc-created',
      actionLabel: `Khởi tạo ${meta.title}`,
      actor: doc.createdBy || doc.userNameCreate || 'Hệ thống',
      actorRole: 'Người lập phiếu',
      timestamp: doc.createdAt || new Date().toISOString(),
      note: `Tạo mới chứng từ ${docCode}`,
      before: null,
      after: {
        code: docCode,
        status: 'PENDING',
        warehouseCode: baseWh,
        partnerCode: doc.customerCode || '',
        partnerName: doc.customerName || '',
        lineCount: (doc.lines || []).length,
        totalQty: currentSnap.totalQty,
        totalValue: kpiStats.totalValue,
        remark: doc.remark || ''
      }
    })

    return entries
  }, [doc, docCode, docStatus, docType, editing, form, lines, kpiStats.totalValue, approvalInst, meta.title])

  const whParam = form.warehouseId ? { warehouseId: Number(form.warehouseId) } : null
  const useInvAllocation = savedImport && (doc?.ifInvInStatus === 'PENDING' || Boolean(pendingAllocation))
  const allocationWorkspace = kind => <InvInAllocationWorkspace key={routeKey + ':' + kind} docId={numericId} kind={kind} routeKey={routeKey}
    isCurrent={isCurrentRoute} onPhase={onAllocationPhase} onVerified={onAllocationVerified} readOnly={busy || editing}
    onKindRequest={requestTab} renderSerialCode={(row, code) => <><ZoomableCodeBadge code={row.serialNo} mode="barcode" subtitle={code}/><ZoomableCodeBadge code={row.serialNo} mode="qr" subtitle={code}/></>} />

  if (savedImport && !currentImportIdentity) return <div className="doc-workspace"><div className="card" aria-busy={loading}><h1>Phiếu nhập kho #{numericId}</h1>{loading ? <WmsPending compact label={'Đang đọc phiếu từ máy chủ…'} /> : <p role="status">{'Chưa xác minh được phiếu nhập. Dữ liệu phiếu trước không được hiển thị.'}</p>}{!loading && <button type="button" className="btn" onClick={loadDocument}>Đọc lại phiếu</button>}</div><Flash msg={importLoadError?.key===routeKey && importLoadError.epoch===routeEpoch.current ? {ok:false,text:importLoadError.text} : null} onClose={() => setImportLoadError(null)}/></div>

  if (!isNew && !currentDetailIdentity) return <WarehouseDocReadHold meta={meta} id={numericId} loading={loading} retry={loadDocument} />

  return (
    <div className="doc-workspace">
      {/* ── Breadcrumb + Header + Action Bar ── */}
      <div className="card doc-hero">
        <div className="doc-hero-top">
          <div className="doc-hero-left">
            <div className="doc-crumb">
              <Link to="/" className="doc-crumb-link" onClick={guardLeave}>Tổng quan</Link>
              <span>/</span>
              <Link to={meta.listPath} className="doc-crumb-link" onClick={guardLeave}>{meta.listLabel}</Link>
              <span>/</span>
              <span className="mono">{isNew ? 'Tạo mới' : docCode}</span>
            </div>
            <div className="doc-title-row">
              <button type="button" className="btn ghost sm" onClick={e => { if (guardLeave(e)) nav(meta.listPath) }}>
                <ArrowLeft size={15} /> Quay lại danh sách
              </button>
              <h1 className="doc-main-title">
                {isNew ? meta.newTitle : `${meta.title} — ${docCode}`}
              </h1>
              <StatusBadge value={docStatus} />
            </div>
            {!isNew && doc && (
              <div className="muted" style={{ marginTop: 4 }}>
                {docType === 'inv-in' && `Kho nhập: ${doc.invCodeIn || ''} · ${doc.invNameIn || ''} · NCC: ${doc.customerCode || ''} ${doc.customerName ? `(${doc.customerName})` : ''}`}
                {docType === 'inv-out' && `Kho xuất: ${doc.invCodeOut || ''} · ${doc.invNameOut || ''} · KH: ${doc.customerCode || ''} ${doc.customerName ? `(${doc.customerName})` : ''}`}
                {docType === 'inv-audit' && `Kho kiểm kê: ${doc.invCodeAudit || ''} · ${doc.invNameAudit || ''} · Ngày tạo: ${fmtDateTime(doc.createdAt)}`}
                {docType === 'inv-move' && `Từ kho: ${doc.fromWarehouseCode || ''} (${doc.fromWarehouseName || ''}) → Đến kho: ${doc.toWarehouseCode || ''} (${doc.toWarehouseName || ''})`}
              </div>
            )}
          </div>

          <div className="doc-actions">
            {!isNew && (
              <>
                <button type="button" className="btn ghost sm" onClick={() => setAuditDiffOpen(true)}>
                  <History size={15} /> Audit Diff
                </button>
                <button type="button" className="btn ghost sm" disabled={busy || !currentImportIdentity || allocationBlocked || (savedImport && editing)} onClick={() => handlePrintA4().catch(()=>{})}>
                  <Printer size={15} /> In phiếu A4
                </button>
                <button type="button" className="btn ghost sm" disabled={busy || !currentImportIdentity || allocationBlocked || (savedImport && editing)} onClick={() => handleExportExcel().catch(()=>{})}>
                  <FileSpreadsheet size={15} /> Xuất Excel
                </button>
              </>
            )}

            {isNew && (
              <button type="button" className="btn sm" disabled={busy || !currentImportIdentity || allocationBlocked} onClick={handleSave}>
                <Save size={15} /> {busy ? 'Đang lưu...' : `Lưu ${meta.title}`}
              </button>
            )}

            {!isNew && docType !== 'inv-audit' && isPending && !editing && (
              <>
                <button type="button" className="btn ghost sm" disabled={busy || !currentImportIdentity || allocationBlocked} onClick={() => { if (!guardCurrentWrite()) return; syncFormFromDoc(doc); setEditing(true); requestTab('info') }}>
                  <Pencil size={15} /> Sửa phiếu
                </button>
                <button
                  type="button"
                  className="btn success sm"
                  disabled={busy || !currentImportIdentity || allocationBlocked}
                  onClick={() => runDocAction(
                    docType === 'inv-in' ? api.invInApprove : docType === 'inv-out' ? api.invOutApprove : api.moveOrdApprove,
                    meta.approveLabel
                  )}
                >
                  <CheckCircle2 size={15} /> Duyệt phiếu
                </button>
                <button
                  type="button"
                  className="btn danger sm"
                  disabled={busy || !currentImportIdentity || allocationBlocked}
                  onClick={() => runDocAction(
                    docType === 'inv-in' ? api.invInCancel : docType === 'inv-out' ? api.invOutCancel : api.moveOrdCancel,
                    meta.cancelLabel
                  )}
                >
                  <XCircle size={15} /> Hủy phiếu
                </button>
              </>
            )}

            {!isNew && docType !== 'inv-audit' && isPending && editing && (
              <>
                <button type="button" className="btn gray sm" disabled={busy || allocationBlocked} onClick={() => { setEditing(false); syncFormFromDoc(doc) }}>
                  Hủy sửa
                </button>
                <button type="button" className="btn sm" disabled={busy || !currentImportIdentity || allocationBlocked} onClick={handleSave}>
                  <Save size={15} /> {busy ? 'Đang lưu...' : 'Lưu thay đổi'}
                </button>
              </>
            )}

            {!isNew && docType === 'inv-audit' && docStatus === 'PENDING' && (
              <>
                <button type="button" className="btn sm" disabled={busy} onClick={saveAuditCounts}>
                  <Save size={15} /> Lưu SL thực tế
                </button>
                <button type="button" className="btn success sm" disabled={busy} onClick={() => runDocAction(api.auditApprove, 'Duyệt kiểm kê')}>
                  <CheckCircle2 size={15} /> Duyệt phiếu
                </button>
                <button type="button" className="btn danger sm" disabled={busy} onClick={() => runDocAction(api.auditCancel, 'Hủy phiếu kiểm kê')}>
                  <XCircle size={15} /> Hủy phiếu
                </button>
              </>
            )}

            {!isNew && docType === 'inv-audit' && docStatus === 'APPROVE' && (
              <>
                <button type="button" className="btn sm" disabled={busy} onClick={saveAuditCounts}>
                  <Save size={15} /> Lưu SL thực tế
                </button>
                <button type="button" className="btn success sm" disabled={busy} onClick={() => runDocAction(api.auditFinish, 'Hoàn tất & Ghi sổ tồn')}>
                  <CheckCircle2 size={15} /> Hoàn tất &amp; Điều chỉnh tồn
                </button>
              </>
            )}
          </div>
        </div>

        {docStatus !== 'ERROR' && !(docType === 'inv-move' && docStatus === 'FINISH') && <WorkflowStepper
          steps={docType === 'inv-audit' ? ['Nháp', 'Chờ duyệt', 'Đã duyệt', 'Hoàn tất'] : ['Nháp', 'Chờ duyệt', 'Đã ghi sổ']}
          currentIdx={stepperIdx}
        />}

        {secondaryIssues.approval && <div className="inalloc-parent-guard" role="status">Chưa đối chiếu được ma trận của chứng từ. <button type="button" className="btn ghost sm" onClick={loadDocument}>Đọc lại</button></div>}
        {!isNew && !secondaryIssues.approval && (approvalInst || matchedRule) && (
          <ApprovalProgressStepper
            instance={approvalInst}
            matchedRule={matchedRule}
            docAmount={kpiStats.totalValue}
            compact
            busy={busy || !currentImportIdentity || allocationBlocked}
            canSubmit={!approvalInst && (isPending || canAuditEdit)}
            onSubmit={handleSubmitApprovalMatrix}
            onApprove={handleMatrixApprove}
            onOpenReasonModal={(act) => setReasonModal({ open: true, action: act })}
            onOpenDelegate={() => setDelegateModalOpen(true)}
            inboxLink={
              <Link to="/approval-matrix" className="btn ghost xs">
                Mở Hộp thư Phê duyệt →
              </Link>
            }
          />
        )}

        {savedImport && allocationBlocked && !['lots','serials'].includes(tab) && <div className="inalloc-parent-guard" role="status"><span>{pendingAllocation ? 'Có yêu cầu phân bổ chưa đối chiếu hoặc bộ nhớ phiên không xác minh được. Các thao tác ghi trên phiếu đang khóa.' : 'Đang lập / xác nhận bản nháp phân bổ. Hãy lưu hoặc bỏ bản nháp trước khi thao tác ghi khác.'}</span>{pendingAllocation?.attempt && <button type="button" className="btn ghost sm" onClick={() => requestTab(pendingAllocation.kind)}>Mở phân bổ cần đối chiếu</button>}</div>}
        <Flash msg={msg} onClose={() => setMsg(null)} />
      </div>

      {/* ── 4 KPI Cards ── */}
      <div className="kpi-grid">
        <div className="kpi" onClick={() => requestTab('info')}>
          <div className="kpi-top">
            <span className="kpi-label">Số dòng hàng &amp; Tổng SL</span>
            <span className="kpi-icon"><Boxes size={17} /></span>
          </div>
          <div className="kpi-val tnum">{fmtNum(kpiStats.totalQty)}</div>
          <div className="kpi-sub">
            <span>{kpiStats.lineCount} dòng SKU</span>
            {docType === 'inv-audit' && (
              <span className={kpiStats.diffQty === 0 ? 'badge secondary' : kpiStats.diffQty > 0 ? 'delta-up' : 'delta-down'}>
                Lệch: {kpiStats.diffQty > 0 ? `+${fmtNum(kpiStats.diffQty)}` : fmtNum(kpiStats.diffQty)}
              </span>
            )}
          </div>
        </div>

        <div className="kpi" onClick={() => requestTab('info')}>
          <div className="kpi-top">
            <span className="kpi-label">{docType === 'inv-audit' ? 'Giá trị kiểm kê' : 'Tổng giá trị chứng từ'}</span>
            <span className="kpi-icon"><ClipboardCheck size={17} /></span>
          </div>
          <div className="kpi-val tnum" style={{ color: 'var(--brand)', fontSize: 20 }}>{fmtMoney(kpiStats.totalValue)}</div>
          <div className="kpi-sub">
            <span>{docType === 'inv-move' ? 'Tính theo giá vốn điều chuyển' : 'Đã bao gồm VAT / chiết khấu'}</span>
          </div>
        </div>

        <div className="kpi" onClick={() => requestTab('lots')}>
          <div className="kpi-top">
            <span className="kpi-label">Phân bổ Lô SX (NSX/HSD)</span>
            <span className="kpi-icon"><Layers size={17} /></span>
          </div>
          <div className="kpi-val tnum">{secondaryIssues.lots ? '—' : fmtNum(kpiStats.lotCount)}</div>
          <div className="kpi-sub">
            <span>Lô hàng gắn chứng từ</span>
            {secondaryIssues.lots ? <span className="muted">Chưa đọc được phân bổ</span> : kpiStats.expiringLots > 0
              ? <span className="delta-down">{kpiStats.expiringLots} sắp/hết hạn</span>
              : <span className="delta-up">An toàn hạn dùng</span>}
          </div>
        </div>

        <div className="kpi" onClick={() => requestTab('serials')}>
          <div className="kpi-top">
            <span className="kpi-label">Serial / Mã QR xác thực</span>
            <span className="kpi-icon"><QrCode size={17} /></span>
          </div>
          <div className="kpi-val tnum">{secondaryIssues.serials ? '—' : fmtNum(kpiStats.serialQrCount)}</div>
          <div className="kpi-sub">
            {secondaryIssues.serials ? <span>Chưa đọc được Serial / QR</span> : <><span>{serials.length} Serial · {qrs.length} Mã QR</span><span className="badge primary">Bấm để phóng to</span></>}
          </div>
        </div>
      </div>

      {/* ── 4 Full-Width Structured Tabs ── */}
      <div className="card">
        <div className="doc-tabs-bar" role="tablist" aria-label="Các phân hệ chứng từ kho">
          <button type="button" role="tab" data-suite-action="section" aria-selected={tab === 'info'} disabled={savedImport && tab !== 'info' && ['draft','saving'].includes(allocationPhase)} className={`doc-tab-btn ${tab === 'info' ? 'active' : ''}`} onClick={() => requestTab('info')}>
            1. Thông tin &amp; Dòng hàng hóa <span className="doc-tab-cnt">{docLines.length}</span>
          </button>
          <button type="button" role="tab" data-suite-action="section" aria-selected={tab === 'lots'} disabled={savedImport && tab !== 'lots' && ['draft','saving'].includes(allocationPhase)} className={`doc-tab-btn ${tab === 'lots' ? 'active' : ''}`} onClick={() => requestTab('lots')}>
            2. Phân bổ Lô SX (NSX / HSD) <span className="doc-tab-cnt">{secondaryIssues.lots ? '—' : lots.length}</span>
          </button>
          <button type="button" role="tab" data-suite-action="section" aria-selected={tab === 'serials'} disabled={savedImport && tab !== 'serials' && ['draft','saving'].includes(allocationPhase)} className={`doc-tab-btn ${tab === 'serials' ? 'active' : ''}`} onClick={() => requestTab('serials')}>
            3. Danh sách Serial / QR <span className="doc-tab-cnt">{secondaryIssues.serials ? '—' : serials.length + qrs.length}</span>
          </button>
          <button type="button" role="tab" data-suite-action="section" aria-selected={tab === 'history'} disabled={savedImport && tab !== 'history' && ['draft','saving'].includes(allocationPhase)} className={`doc-tab-btn ${tab === 'history' ? 'active' : ''}`} onClick={() => requestTab('history')}>
            4. Nhật ký duyệt &amp; Lịch sử <span className="doc-tab-cnt">{auditEvents.length}</span>
          </button>
        </div>

        {loading && (
          <WmsPending label="Đang đọc chi tiết chứng từ…" />
        )}

        {/* ════════ TAB 1: THÔNG TIN & DÒNG HÀNG HÓA ════════ */}
        {!loading && tab === 'info' && (
          <div>
            {(isNew || editing) ? (
              <form id="wms-doc-form" onSubmit={handleSave}>
                <div className="form-grid">
                  <div>
                    <label>Số chứng từ (để trống tự sinh)</label>
                    <input
                      value={form.code}
                      onChange={e => setForm({ ...form, code: e.target.value })}
                      placeholder={meta.codePlaceholder}
                      disabled={!isNew}
                    />
                  </div>

                  {docType === 'inv-move' ? (
                    <>
                      <PickerField
                        label="Từ Kho (Kho xuất)"
                        type="warehouse"
                        required
                        value={form.fromWarehouseId}
                        displayText={form.fromWarehouseDisplay || form.fromWarehouseId}
                        onChange={v => setForm(f => ({ ...f, fromWarehouseId: v, fromWarehouseDisplay: v }))}
                        onPickRow={w => setForm(f => ({
                          ...f,
                          fromWarehouseId: String(w.id),
                          fromWarehouseDisplay: `${w.id} (${w.code} · ${w.name})`,
                          fromCode: w.code
                        }))}
                      />
                      <PickerField
                        label="Đến Kho (Kho nhận)"
                        type="warehouse"
                        required
                        value={form.toWarehouseId}
                        displayText={form.toWarehouseDisplay || form.toWarehouseId}
                        onChange={v => setForm(f => ({ ...f, toWarehouseId: v, toWarehouseDisplay: v }))}
                        onPickRow={w => setForm(f => ({
                          ...f,
                          toWarehouseId: String(w.id),
                          toWarehouseDisplay: `${w.id} (${w.code} · ${w.name})`,
                          toCode: w.code
                        }))}
                      />
                    </>
                  ) : (
                    <PickerField
                      label={docType === 'inv-out' ? 'Kho xuất' : docType === 'inv-audit' ? 'Kho kiểm kê' : 'Kho nhập'}
                      type="warehouse"
                      required
                      value={form.warehouseId}
                      displayText={form.warehouseDisplay || form.warehouseId}
                      onChange={v => setForm(f => ({ ...f, warehouseId: v, warehouseDisplay: v }))}
                      onPickRow={w => setForm(f => ({
                        ...f,
                        warehouseId: String(w.id),
                        warehouseDisplay: `${w.id} (${w.code} · ${w.name})`
                      }))}
                    />
                  )}

                  {docType === 'inv-in' && (
                    <>
                      <PickerField label="Loại nhập kho" type="invInType" required value={form.invType} onChange={v => setForm(f => ({ ...f, invType: v }))} />
                      <PickerField
                        label="Nhà cung cấp / Đối tác"
                        type="customer"
                        required
                        value={form.customerCode}
                        onChange={v => setForm(f => ({ ...f, customerCode: v }))}
                        onPickRow={c => setForm(f => ({
                          ...f,
                          customerCode: c.customerCode,
                          customerName: c.customerName || c.customerCode,
                          customerAddress: c.customerAddress || ''
                        }))}
                      />
                      <div>
                        <label>Tên nhà cung cấp</label>
                        <input value={form.customerName} onChange={e => setForm({ ...form, customerName: e.target.value })} />
                      </div>
                      <div>
                        <label>Số hóa đơn VAT</label>
                        <input value={form.invoiceNo} onChange={e => setForm({ ...form, invoiceNo: e.target.value })} placeholder="VD: 0008899" />
                      </div>
                      <div>
                        <label>Người giao hàng</label>
                        <input value={form.userDeliver} onChange={e => setForm({ ...form, userDeliver: e.target.value })} />
                      </div>
                    </>
                  )}

                  {docType === 'inv-out' && (
                    <>
                      <PickerField label="Loại xuất kho" type="invOutType" required value={form.invType} onChange={v => setForm(f => ({ ...f, invType: v }))} />
                      <PickerField
                        label="Khách hàng / Đơn vị nhận"
                        type="customer"
                        required
                        value={form.customerCode}
                        onChange={v => setForm(f => ({ ...f, customerCode: v }))}
                        onPickRow={c => setForm(f => ({
                          ...f,
                          customerCode: c.customerCode,
                          customerName: c.customerName || c.customerCode,
                          customerAddress: c.customerAddress || ''
                        }))}
                      />
                      <div>
                        <label>Tên khách hàng</label>
                        <input value={form.customerName} onChange={e => setForm({ ...form, customerName: e.target.value })} />
                      </div>
                      <div>
                        <label>Số Đơn hàng / RO tham chiếu</label>
                        <div className="picker-box">
                          <input value={form.refNo} onChange={e => setForm({ ...form, refNo: e.target.value })} placeholder="SO... / RO-..." />
                          {form.refNo && (
                            <button type="button" className="btn ghost xs" onClick={() => setRefPicker({ mode: form.refType === 'RO' ? 'RO' : 'SO', initialOrderNo: form.refNo })}>
                              Vật tư đơn
                            </button>
                          )}
                        </div>
                      </div>
                      <div>
                        <label>Người nhận hàng</label>
                        <input value={form.useReceive} onChange={e => setForm({ ...form, useReceive: e.target.value })} />
                      </div>
                    </>
                  )}

                  {docType === 'inv-audit' && isNew && (
                    <div>
                      <label>Nạp danh sách hàng đang tồn kho</label>
                      <select value={form.autoPopulate ? '1' : '0'} onChange={e => setForm({ ...form, autoPopulate: e.target.value === '1' })}>
                        <option value="1">Tự động nạp toàn bộ tồn kho hiện có</option>
                        <option value="0">Chỉ dùng danh sách tự chọn bên dưới</option>
                      </select>
                    </div>
                  )}

                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Ghi chú chứng từ</label>
                    <input value={form.remark} onChange={e => setForm({ ...form, remark: e.target.value })} placeholder="Nhập ghi chú, lý do hoặc số chứng từ liên quan..." />
                  </div>
                </div>

                <div className="section-h">
                  <span>Chi tiết Dòng hàng hóa ({lines.length} dòng)</span>
                  <div className="row">
                    {docType === 'inv-out' && (
                      <>
                        <button type="button" className="btn ghost sm" onClick={() => setRefPicker({ mode: 'SO' })}>+ Lấy từ Đơn hàng (SO)</button>
                        <button type="button" className="btn ghost sm" onClick={() => setRefPicker({ mode: 'RO' })}>+ Lấy từ Lệnh RO</button>
                      </>
                    )}
                    <button type="button" className="btn ghost sm" onClick={() => setMultiPicker(true)}>+ Chọn nhiều Hàng hóa</button>
                    <button type="button" className="btn sm" onClick={() => setLines([...lines, emptyLineFor(docType)])}>
                      <Plus size={14} /> Thêm dòng
                    </button>
                  </div>
                </div>

                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th style={{ width: 36 }}>#</th>
                        <th style={{ minWidth: 230 }}>Hàng hóa (SKU) *</th>
                        {docType === 'inv-out' && <th className="right" style={{ width: 85 }}>Tồn kho</th>}
                        <th style={{ width: 72 }}>ĐVT</th>
                        <th style={{ width: 92 }}>{docType === 'inv-audit' ? 'SL thực tế' : 'Số lượng *'}</th>
                        {docType !== 'inv-audit' && <th style={{ width: 120 }}>Đơn giá</th>}
                        {(docType === 'inv-in' || docType === 'inv-out') && <th style={{ width: 74 }}>VAT %</th>}
                        {(docType === 'inv-in' || docType === 'inv-out') && <th style={{ width: 115 }}>Kệ / Bin</th>}
                        {(docType === 'inv-in' || docType === 'inv-out') && <th style={{ width: 115 }}>Số lô</th>}
                        {docType !== 'inv-audit' && <th className="right" style={{ width: 130 }}>Thành tiền</th>}
                        <th style={{ width: 42 }}></th>
                      </tr>
                    </thead>
                    <tbody>
                      {lines.length === 0 && (
                        <tr><td colSpan={11} className="center muted" style={{ padding: 20 }}>Chưa có dòng hàng thủ công (nếu bật Tự động nạp tồn kho sẽ tự sinh khi lưu).</td></tr>
                      )}
                      {lines.map((l, idx) => {
                        const over = docType === 'inv-out' && l.productId && Number(l.qty) > Number(l.qtyInv)
                        const price = docType === 'inv-out' ? Number(l.upOut || 0) : docType === 'inv-move' ? Number(l.upMove || 0) : Number(l.upIn || 0)
                        const vatPct = (docType === 'inv-in' || docType === 'inv-out') ? Number(l.vat || 0) : 0
                        const lineTotal = (Number(l.qty) || 0) * price * (1 + vatPct / 100)
                        return (
                          <tr key={idx} style={over ? { background: '#fef2f2' } : undefined}>
                            <td className="center">{idx + 1}</td>
                            <td>
                              <div className="picker-box">
                                <input readOnly value={l.productCode ? `${l.productCode} — ${l.productName}` : ''} placeholder="Bấm Chọn hàng hóa..." />
                                <button type="button" className="btn ghost xs" onClick={() => setRowPickerIdx(idx)}>Chọn</button>
                              </div>
                            </td>
                            {docType === 'inv-out' && (
                              <td className="right mono">
                                {l.productId ? <b style={{ color: over ? 'var(--danger)' : 'var(--success)' }}>{fmtNum(l.qtyInv)}</b> : '—'}
                              </td>
                            )}
                            <td><input value={l.unitCode} onChange={e => setLine(idx, { unitCode: e.target.value })} /></td>
                            <td>
                              {docType === 'inv-audit' ? (
                                <input type="number" min="0" value={l.qtyActual} onChange={e => setLine(idx, { qtyActual: e.target.value })} />
                              ) : (
                                <>
                                  <input type="number" min="1" value={l.qty} onChange={e => setLine(idx, { qty: e.target.value })} />
                                  {over && <div style={{ color: 'var(--danger)', fontSize: 10.5 }}>Vượt tồn!</div>}
                                </>
                              )}
                            </td>
                            {docType !== 'inv-audit' && (
                              <td>
                                <input
                                  type="number"
                                  min="0"
                                  value={docType === 'inv-out' ? l.upOut : docType === 'inv-move' ? l.upMove : l.upIn}
                                  onChange={e => setLine(idx, docType === 'inv-out' ? { upOut: e.target.value } : docType === 'inv-move' ? { upMove: e.target.value } : { upIn: e.target.value })}
                                />
                              </td>
                            )}
                            {(docType === 'inv-in' || docType === 'inv-out') && (
                              <td><input type="number" min="0" value={l.vat} onChange={e => setLine(idx, { vat: e.target.value })} /></td>
                            )}
                            {(docType === 'inv-in' || docType === 'inv-out') && (
                              <td>
                                <input
                                  value={docType === 'inv-out' ? l.invCodeOutActual : l.invCodeInActual}
                                  onChange={e => setLine(idx, docType === 'inv-out' ? { invCodeOutActual: e.target.value } : { invCodeInActual: e.target.value })}
                                  placeholder="A1-01"
                                />
                              </td>
                            )}
                            {(docType === 'inv-in' || docType === 'inv-out') && (
                              <td><input value={l.lotNo} onChange={e => setLine(idx, { lotNo: e.target.value })} placeholder="LOT..." /></td>
                            )}
                            {docType !== 'inv-audit' && (
                              <td className="right mono"><b>{fmtMoney(lineTotal)}</b></td>
                            )}
                            <td className="center">
                              {(docType === 'inv-audit' || lines.length > 1) && (
                                <button type="button" className="btn danger xs" onClick={() => setLines(lines.filter((_, i) => i !== idx))}>×</button>
                              )}
                            </td>
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>
              </form>
            ) : doc && (
              <>
                <div className="dl">
                  <div className="dl-item"><span className="k">Số chứng từ</span><span className="v mono">{docCode}</span></div>
                  <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={docStatus} /></span></div>
                  {docType === 'inv-in' && (
                    <>
                      <div className="dl-item"><span className="k">Kho nhập</span><span className="v">{doc.invCodeIn} · {doc.invNameIn}</span></div>
                      <div className="dl-item"><span className="k">Loại nhập</span><span className="v">{doc.invInType || '—'}</span></div>
                      <div className="dl-item"><span className="k">Nhà cung cấp</span><span className="v">{doc.customerCode} · {doc.customerName}</span></div>
                      <div className="dl-item"><span className="k">Số hóa đơn VAT</span><span className="v mono">{doc.invoiceNo || '—'}</span></div>
                      <div className="dl-item"><span className="k">Người giao hàng</span><span className="v">{doc.userDeliver || '—'}</span></div>
                    </>
                  )}
                  {docType === 'inv-out' && (
                    <>
                      <div className="dl-item"><span className="k">Kho xuất</span><span className="v">{doc.invCodeOut} · {doc.invNameOut}</span></div>
                      <div className="dl-item"><span className="k">Loại xuất</span><span className="v">{doc.invOutType || '—'}</span></div>
                      <div className="dl-item"><span className="k">Khách hàng</span><span className="v">{doc.customerCode} · {doc.customerName}</span></div>
                      <div className="dl-item"><span className="k">Tham chiếu SO/RO</span><span className="v mono">{doc.refNo || '—'}</span></div>
                      <div className="dl-item"><span className="k">Người nhận hàng</span><span className="v">{doc.useReceive || '—'}</span></div>
                    </>
                  )}
                  {docType === 'inv-move' && (
                    <>
                      <div className="dl-item"><span className="k">Loại điều chuyển</span><span className="v">{doc.moveOrdType}</span></div>
                      <div className="dl-item"><span className="k">Từ kho</span><span className="v">{doc.fromWarehouseCode} · {doc.fromWarehouseName}</span></div>
                      <div className="dl-item"><span className="k">Đến kho</span><span className="v">{doc.toWarehouseCode} · {doc.toWarehouseName}</span></div>
                      {doc.postedDocCode && <div className="dl-item"><span className="k">Phiếu ghi sổ</span><span className="v mono">{doc.postedDocCode}</span></div>}
                    </>
                  )}
                  {docType === 'inv-audit' && (
                    <>
                      <div className="dl-item"><span className="k">Kho kiểm kê</span><span className="v">{doc.invCodeAudit} · {doc.invNameAudit}</span></div>
                      <div className="dl-item"><span className="k">Tồn sổ sách / Thực tế</span><span className="v mono">{fmtNum(kpiStats.totalInitQty)} / {fmtNum(kpiStats.totalQty)}</span></div>
                    </>
                  )}
                  <div className="dl-item"><span className="k">Ngày lập</span><span className="v">{fmtDateTime(doc.createdAt)}</span></div>
                  <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{doc.remark || '—'}</span></div>
                </div>

                {docType === 'inv-audit' && canAuditEdit && (
                  <form onSubmit={addAuditLine} className="filter-bar" style={{ marginTop: 10 }}>
                    <div className="f-item" style={{ minWidth: 230 }}>
                      <PickerField
                        label="Thêm / Quét hàng hóa kiểm kê"
                        type="product"
                        value={newAuditLine.productCode}
                        onChange={v => setNewAuditLine(p => ({ ...p, productCode: v, productId: 0 }))}
                        onPickRow={p => setNewAuditLine(prev => ({ ...prev, productId: p.id, productCode: p.productCode || '' }))}
                      />
                    </div>
                    <div className="f-item" style={{ maxWidth: 130 }}>
                      <label>SL thực tế</label>
                      <input type="number" min="0" value={newAuditLine.qtyActual} onChange={e => setNewAuditLine(p => ({ ...p, qtyActual: e.target.value }))} />
                    </div>
                    <div className="f-item">
                      <label>Ghi chú chênh lệch</label>
                      <input value={newAuditLine.remark} onChange={e => setNewAuditLine(p => ({ ...p, remark: e.target.value }))} placeholder="Lý do chênh lệch..." />
                    </div>
                    <button type="submit" className="btn sm" disabled={busy}>+ Thêm dòng kiểm kê</button>
                  </form>
                )}

                <div className="section-h">
                  <span>Danh sách dòng hàng hóa ({(doc.lines || []).length} dòng)</span>
                </div>
                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      {docType === 'inv-audit' ? (
                        <tr>
                          <th>Mã SP</th>
                          <th>Tên hàng hóa</th>
                          <th>ĐVT</th>
                          <th>Vị trí</th>
                          <th className="right">Tồn sổ sách</th>
                          <th className="right" style={{ width: 130 }}>SL thực tế</th>
                          <th className="right">Chênh lệch</th>
                          <th>TT Kiểm</th>
                        </tr>
                      ) : docType === 'inv-move' ? (
                        <tr>
                          <th>Mã SP</th>
                          <th>Tên hàng hóa</th>
                          <th>ĐVT</th>
                          <th>Từ kho / Vị trí</th>
                          <th>Đến kho / Vị trí</th>
                          <th className="right">SL chuyển</th>
                          <th className="right">Đơn giá vốn</th>
                          <th className="right">Thành tiền</th>
                        </tr>
                      ) : (
                        <tr>
                          <th>Mã SP</th>
                          <th>Tên hàng hóa</th>
                          <th>ĐVT</th>
                          <th>Lô / Vị trí kệ</th>
                          <th className="right">Số lượng</th>
                          <th className="right">Đơn giá</th>
                          <th className="right">VAT %</th>
                          <th className="right">Thành tiền sau VAT</th>
                        </tr>
                      )}
                    </thead>
                    <tbody>
                      {(doc.lines || []).length === 0 && (
                        <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có dòng hàng hóa.</td></tr>
                      )}
                      {(doc.lines || []).map(l => {
                        if (docType === 'inv-audit') {
                          const actQty = Number(auditEdits[l.id] ?? l.qtyActual)
                          const diff = actQty - Number(l.qtyInit || 0)
                          return (
                            <tr key={l.id}>
                              <td className="mono"><b>{l.productCode}</b></td>
                              <td>{l.productName}</td>
                              <td>{l.unitCode || 'cái'}</td>
                              <td className="mono">{l.invCodeActual || l.invCodeInit || doc.invCodeAudit || '—'}</td>
                              <td className="right tnum">{fmtNum(l.qtyInit)}</td>
                              <td className="right">
                                {canAuditEdit ? (
                                  <input
                                    type="number"
                                    value={auditEdits[l.id] ?? l.qtyActual}
                                    onChange={e => setAuditEdits(prev => ({ ...prev, [l.id]: e.target.value }))}
                                  />
                                ) : <b>{fmtNum(l.qtyActual)}</b>}
                              </td>
                              <td className="right mono" style={{ color: diff === 0 ? 'var(--text-muted)' : diff > 0 ? 'var(--ok)' : 'var(--err)' }}>
                                <b>{diff > 0 ? `+${fmtNum(diff)}` : fmtNum(diff)}</b>
                              </td>
                              <td><StatusBadge value={l.flagAudit ? '1' : '0'} /></td>
                            </tr>
                          )
                        }
                        if (docType === 'inv-move') {
                          return (
                            <tr key={l.id}>
                              <td className="mono"><b>{l.productCode}</b></td>
                              <td>{l.productName}</td>
                              <td>{l.unitCode || 'cái'}</td>
                              <td className="mono">{l.invCodeOut || doc.fromWarehouseCode || '—'}</td>
                              <td className="mono">{l.invCodeIn || doc.toWarehouseCode || '—'}</td>
                              <td className="right tnum"><b>{fmtNum(l.qty)}</b></td>
                              <td className="right tnum">{fmtMoney(l.upMove)}</td>
                              <td className="right tnum"><b>{fmtMoney(l.valMove)}</b></td>
                            </tr>
                          )
                        }
                        const locOrLot = [l.lotNo, docType === 'inv-out' ? l.invCodeOutActual : l.invCodeInActual].filter(Boolean).join(' · ')
                        return (
                          <tr key={l.id}>
                            <td className="mono"><b>{l.productCode}</b></td>
                            <td>{l.productName}</td>
                            <td>{l.unitCode || 'cái'}</td>
                            <td className="mono">{locOrLot || '—'}</td>
                            <td className="right tnum"><b>{fmtNum(l.qty)}</b></td>
                            <td className="right tnum">{fmtMoney(docType === 'inv-out' ? l.upOut : l.upIn)}</td>
                            <td className="right tnum">{l.vat}%</td>
                            <td className="right tnum"><b>{fmtMoney(docType === 'inv-out' ? l.valOutAfterVat : l.valInAfterDesc)}</b></td>
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </div>
        )}

        {!loading && (tab === 'lots' || tab === 'serials') && secondaryIssues[tab] && <div className="flash err" role="status">Chưa đối chiếu được dữ liệu phân hệ với chứng từ hiện tại. <button type="button" className="btn ghost sm" onClick={loadDocument}>Đọc lại</button></div>}
        {/* ════════ TAB 2: PHÂN BỔ LÔ SX (NSX / HSD) ════════ */}
        {!loading && tab === 'lots' && useInvAllocation && allocationWorkspace('lots')}
        {!loading && tab === 'lots' && !secondaryIssues.lots && !useInvAllocation && (
          <div>
            {isNew ? (
              <div className="flash ok">
                <span>Hãy bấm <b>Lưu {meta.title}</b> trước để mở bảng phân bổ chi tiết Lô SX (NSX / HSD) theo chuẩn FEFO từ máy chủ. Bạn vẫn có thể nhập nhanh số lô trên từng dòng ở Tab 1.</span>
              </div>
            ) : (
              <>
                {(isPending || canAuditEdit) && (
                  <form onSubmit={handleAddLot} className="filter-bar">
                    <div className="f-item" style={{ minWidth: 190 }}>
                      <label>Hàng hóa (thuộc phiếu) *</label>
                      <select
                        value={lotForm.productId}
                        onChange={e => setLotForm(p => ({ ...p, productId: e.target.value }))}
                      >
                        <option value="">— Chọn hàng hóa —</option>
                        {docProductOptions.map(opt => (
                          <option key={opt.productId} value={opt.productId}>
                            {opt.productCode} · {opt.productName}
                          </option>
                        ))}
                      </select>
                    </div>
                    <div className="f-item" style={{ minWidth: 140 }}>
                      <label>Số Lô (LOT) *</label>
                      <input
                        value={lotForm.productLotNo}
                        onChange={e => setLotForm(p => ({ ...p, productLotNo: e.target.value }))}
                        placeholder="LOT-2026-01"
                      />
                    </div>
                    <div className="f-item" style={{ maxWidth: 130 }}>
                      <label>{docType === 'inv-move' ? 'Vị trí xuất' : 'Vị trí / Kệ'}</label>
                      <input
                        value={docType === 'inv-move' ? lotForm.invCodeOut : lotForm.invCodeActual}
                        onChange={e => setLotForm(p => docType === 'inv-move' ? { ...p, invCodeOut: e.target.value } : { ...p, invCodeActual: e.target.value })}
                        placeholder="KHO-01"
                      />
                    </div>
                    <div className="f-item" style={{ maxWidth: 96 }}>
                      <label>{docType === 'inv-audit' ? 'SL thực tế' : 'Số lượng'}</label>
                      <input type="number" min="0" value={lotForm.qty} onChange={e => setLotForm(p => ({ ...p, qty: e.target.value }))} />
                    </div>
                    {(docType === 'inv-in' || docType === 'inv-audit') && (
                      <>
                        <div className="f-item" style={{ maxWidth: 145 }}>
                          <label>Ngày SX (NSX)</label>
                          <input type="date" value={lotForm.productionDate} onChange={e => setLotForm(p => ({ ...p, productionDate: e.target.value }))} />
                        </div>
                        <div className="f-item" style={{ maxWidth: 145 }}>
                          <label>Hạn dùng (HSD)</label>
                          <input type="date" value={lotForm.expiredDate} onChange={e => setLotForm(p => ({ ...p, expiredDate: e.target.value }))} />
                        </div>
                      </>
                    )}
                    <button type="submit" className="btn sm" disabled={busy}>
                      <Plus size={14} /> Thêm / Lưu lô
                    </button>
                  </form>
                )}

                <div className="section-h">
                  <span>Bảng Phân bổ Lô SX đã ghi nhận ({lots.length} lô)</span>
                  <span className="muted">
                    Nguồn DB: {docType === 'inv-in' ? 'InvInLot' : docType === 'inv-audit' ? 'InvAuditLot' : docType === 'inv-move' ? 'InvMoveOrdLot' : 'StockDocLine / TonKho FEFO'}
                  </span>
                </div>

                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th>Mã SP</th>
                        <th>Số Lô (LOT)</th>
                        <th>Vị trí / Kho</th>
                        {docType === 'inv-audit' && <th className="right">SL sổ sách</th>}
                        <th className="right">{docType === 'inv-audit' ? 'SL thực tế' : 'Số lượng'}</th>
                        {docType === 'inv-audit' && <th className="right">Chênh lệch</th>}
                        <th>NSX</th>
                        <th>HSD</th>
                        <th>Cảnh báo Hạn dùng</th>
                        <th>Trạng thái</th>
                        {(isPending || canAuditEdit) && docType !== 'inv-out' && <th style={{ width: 64 }}>Xóa</th>}
                      </tr>
                    </thead>
                    <tbody>
                      {lots.length === 0 && (
                        <tr><td colSpan={11} className="center muted" style={{ padding: 20 }}>Chưa có bản ghi phân bổ Lô SX cho chứng từ này.</td></tr>
                      )}
                      {lots.map(l => {
                        const qtyVal = docType === 'inv-audit' ? l.qtyActual : l.qty
                        const locStr = docType === 'inv-move'
                          ? `${l.invCodeOut || '—'} → ${l.invCodeIn || '—'}`
                          : (l.invCodeInActual || l.invCodeActual || l.invCodeOut || l.invCodeInit || '—')
                        return (
                          <tr key={l.id}>
                            <td className="mono"><b>{l.productCode || `SP-${l.productId}`}</b>{l.productName ? <div className="muted">{l.productName}</div> : null}</td>
                            <td className="mono"><b>{l.productLotNo}</b></td>
                            <td className="mono">{locStr}</td>
                            {docType === 'inv-audit' && <td className="right tnum">{fmtNum(l.qtyInit)}</td>}
                            <td className="right tnum"><b>{fmtNum(qtyVal)}</b></td>
                            {docType === 'inv-audit' && (
                              <td className="right mono" style={{ color: Number(l.diffQty) === 0 ? 'var(--text-muted)' : Number(l.diffQty) > 0 ? 'var(--ok)' : 'var(--err)' }}>
                                <b>{Number(l.diffQty) > 0 ? `+${fmtNum(l.diffQty)}` : fmtNum(l.diffQty)}</b>
                              </td>
                            )}
                            <td>{fmtDate(l.productionDate)}</td>
                            <td>{fmtDate(l.expiredDate)}</td>
                            <td><ExpiryBadge expiredDate={l.expiredDate} valDateExpired={l.valDateExpired} /></td>
                            <td><StatusBadge value={l.status || docStatus} /></td>
                            {(isPending || canAuditEdit) && docType !== 'inv-out' && (
                              <td className="center">
                                <button type="button" className="btn danger xs" disabled={busy} onClick={() => handleDeleteLot(l.id)} title="Xóa lô">
                                  <Trash2 size={13} />
                                </button>
                              </td>
                            )}
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>

                {/* Available Lots (InvMoveOrd / InvOut FEFO) */}
                {(docType === 'inv-move' || docType === 'inv-out') && availableLots.length > 0 && (
                  <>
                    <div className="section-h">
                      <span>{docType === 'inv-move' ? 'Lô khả dụng tại Kho xuất (InvBalanceLot)' : 'Gợi ý phân bổ Lô theo hạn dùng gần nhất (FEFO)'}</span>
                    </div>
                    <div className="table-wrap" data-no-row-detail="true">
                      <table>
                        <thead>
                          <tr>
                            <th>Mã SP</th>
                            <th>Số Lô</th>
                            <th>Vị trí kho</th>
                            <th className="right">Tồn khả dụng</th>
                            <th>NSX</th>
                            <th>HSD</th>
                            <th>Cảnh báo HSD</th>
                            {docType === 'inv-move' && isPending && <th style={{ width: 120 }}>Thao tác</th>}
                          </tr>
                        </thead>
                        <tbody>
                          {availableLots.map((al, idx) => (
                            <tr key={al.id || idx}>
                              <td className="mono"><b>{al.productCode || `SP-${al.productId}`}</b></td>
                              <td className="mono"><b>{al.productLotNo || al.lotNo || '—'}</b></td>
                              <td className="mono">{al.invCode || al.binCode || '—'}</td>
                              <td className="right tnum"><b>{fmtNum(al.qtyTotalOk ?? al.allocatedQty ?? al.qty ?? 0)}</b></td>
                              <td>{fmtDate(al.productionDate)}</td>
                              <td>{fmtDate(al.expiredDate)}</td>
                              <td><ExpiryBadge expiredDate={al.expiredDate} /></td>
                              {docType === 'inv-move' && isPending && (
                                <td>
                                  <button type="button" className="btn ghost xs" disabled={busy} onClick={() => handlePickAvailableMoveLot(al)}>
                                    + Chọn lô này
                                  </button>
                                </td>
                              )}
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </>
                )}

                {docType === 'inv-out' && outTonKho.length > 0 && (
                  <>
                    <div className="section-h"><span>Tồn kho theo vị trí kệ (InvOut TonKho)</span></div>
                    <div className="table-wrap" data-no-row-detail="true">
                      <table>
                        <thead>
                          <tr>
                            <th>Vị trí / Kho</th>
                            <th className="right">Tồn khả dụng</th>
                            <th className="right">SL đã phân bổ xuất</th>
                          </tr>
                        </thead>
                        <tbody>
                          {outTonKho.map((loc, idx) => (
                            <tr key={idx}>
                              <td className="mono"><b>{loc.invCode || loc.warehouseCode || '—'}</b></td>
                              <td className="right tnum">{fmtNum(loc.qtyTotalOk ?? loc.qtyAvailable ?? 0)}</td>
                              <td className="right tnum"><b>{fmtNum(loc.qtyOut ?? 0)}</b></td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </>
                )}
              </>
            )}
          </div>
        )}

        {/* ════════ TAB 3: DANH SÁCH SERIAL / QR ════════ */}
        {!loading && tab === 'serials' && !secondaryIssues.serials && (
          <div>
            {isNew ? (
              <div className="flash ok">
                <span>Hãy bấm <b>Lưu {meta.title}</b> trước để quét Serial / gắn mã QR xác thực và xem phóng to mã vạch.</span>
              </div>
            ) : (
              <>
                {useInvAllocation && allocationWorkspace('serials')}
                {!useInvAllocation && <>
                {/* Serial Quick-Scan / Add Bar (for inv-in, inv-audit, inv-move) */}
                {docType !== 'inv-out' && (isPending || canAuditEdit) && (
                  <form onSubmit={handleAddSerial} className="filter-bar wms-scan-entry">
                    <div className="f-item" style={{ minWidth: 190 }}>
                      <label>Hàng hóa (thuộc phiếu) *</label>
                      <select value={serialForm.productId} onChange={e => setSerialForm(p => ({ ...p, productId: e.target.value }))}>
                        <option value="">— Chọn hàng hóa —</option>
                        {docProductOptions.map(opt => (
                          <option key={opt.productId} value={opt.productId}>
                            {opt.productCode} · {opt.productName}
                          </option>
                        ))}
                      </select>
                    </div>
                    <div className="f-item" style={{ minWidth: 180 }}>
                      <label>Số Serial (nhập hoặc quét súng barcode) *</label>
                      <input
                        value={serialForm.serialNo}
                        onChange={e => setSerialForm(p => ({ ...p, serialNo: e.target.value }))}
                        placeholder="SN-2026-0001"
                      />
                    </div>
                    <div className="f-item" style={{ maxWidth: 140 }}>
                      <label>Vị trí / Kệ</label>
                      <input
                        value={serialForm.invCodeActual}
                        onChange={e => setSerialForm(p => ({ ...p, invCodeActual: e.target.value }))}
                        placeholder="KHO-01"
                      />
                    </div>
                    <button type="submit" className="btn sm" disabled={busy}>
                      <Barcode size={15} /> {docType === 'inv-audit' ? 'Quét Serial kiểm kê' : 'Thêm Serial'}
                    </button>
                  </form>
                )}

                <div className="section-h">
                  <span>Danh sách Serial ({serials.length} mã) — bấm vào hình QR/Barcode để phóng to quét</span>
                  <span className="muted">
                    Nguồn DB: {docType === 'inv-in' ? 'InvInSerial' : docType === 'inv-audit' ? 'InvAuditSerial' : docType === 'inv-move' ? 'InvMoveOrdSerial' : 'StockDocLine.SerialNo'}
                  </span>
                </div>

                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead>
                      <tr>
                        <th>Mã SP</th>
                        <th>Số Serial</th>
                        <th>Barcode (Phóng to)</th>
                        <th>QR (Phóng to)</th>
                        <th>Vị trí / Lô</th>
                        <th>Trạng thái</th>
                        {(isPending || canAuditEdit) && docType !== 'inv-out' && <th style={{ width: 64 }}>Xóa</th>}
                      </tr>
                    </thead>
                    <tbody>
                      {serials.length === 0 && (
                        <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có Serial gắn trên chứng từ này.</td></tr>
                      )}
                      {serials.map(s => (
                        <tr key={s.id}>
                          <td className="mono"><b>{s.productCode || `SP-${s.productId}`}</b>{s.productName ? <div className="muted">{s.productName}</div> : null}</td>
                          <td className="mono"><b>{s.serialNo}</b></td>
                          <td>
                            <ZoomableCodeBadge
                              code={s.serialNo}
                              mode="barcode"
                              subtitle={`${s.productCode || ''} · Chứng từ ${docCode}`}
                            />
                          </td>
                          <td>
                            <ZoomableCodeBadge
                              code={s.serialNo}
                              mode="qr"
                              subtitle={`${s.productCode || ''} · Chứng từ ${docCode}`}
                            />
                          </td>
                          <td className="mono">
                            {docType === 'inv-move'
                              ? `${s.invCodeOut || '—'} → ${s.invCodeIn || '—'}`
                              : ([s.invCodeInActual || s.invCodeActual || s.invCodeOut || s.invCodeInit, s.productLotNo].filter(Boolean).join(' · ') || '—')}
                          </td>
                          <td><StatusBadge value={s.isChecked ? 'FINISH' : (s.status || docStatus)} /></td>
                          {(isPending || canAuditEdit) && docType !== 'inv-out' && (
                            <td className="center">
                              <button type="button" className="btn danger xs" disabled={busy} onClick={() => handleDeleteSerial(s.id)} title="Xóa Serial">
                                <Trash2 size={13} />
                              </button>
                            </td>
                          )}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>

                </>}
                {/* QR Authentication Table for InvIn & InvOut */}
                {(docType === 'inv-in' || docType === 'inv-out') && (
                  <>
                    <div className="section-h" style={{ marginTop: 22 }}>
                      <span>Tem QR Xác thực / Thùng / Hộp ({qrs.length} mã QR)</span>
                      <span className="muted">Nguồn DB: {docType === 'inv-in' ? 'InvInQr' : 'InvFInventoryOutQR'}</span>
                    </div>
                    {isPending && (
                      <form onSubmit={handleAddQr} className="filter-bar">
                        <div className="f-item" style={{ minWidth: 180 }}>
                          <label>Hàng hóa *</label>
                          <select
                            value={docType === 'inv-out' ? qrForm.productCode : qrForm.productId}
                            onChange={e => {
                              const val = e.target.value
                              const found = docProductOptions.find(o => String(o.productId) === val || o.productCode === val)
                              setQrForm(p => ({ ...p, productId: found ? String(found.productId) : val, productCode: found ? found.productCode : val }))
                            }}
                          >
                            <option value="">— Chọn hàng hóa —</option>
                            {docProductOptions.map(opt => (
                              <option key={opt.productId} value={docType === 'inv-out' ? opt.productCode : opt.productId}>
                                {opt.productCode} · {opt.productName}
                              </option>
                            ))}
                          </select>
                        </div>
                        <div className="f-item" style={{ minWidth: 180 }}>
                          <label>Mã QR xác thực *</label>
                          <input value={qrForm.qrCode} onChange={e => setQrForm(p => ({ ...p, qrCode: e.target.value }))} placeholder="QR-WMS-2026-001" />
                        </div>
                        <div className="f-item" style={{ maxWidth: 120 }}>
                          <label>Mã Hộp (Box)</label>
                          <input value={qrForm.boxNo} onChange={e => setQrForm(p => ({ ...p, boxNo: e.target.value }))} placeholder="BOX-01" />
                        </div>
                        <div className="f-item" style={{ maxWidth: 120 }}>
                          <label>Mã Thùng (Can)</label>
                          <input value={qrForm.canNo} onChange={e => setQrForm(p => ({ ...p, canNo: e.target.value }))} placeholder="CAN-01" />
                        </div>
                        <button type="submit" className="btn sm" disabled={busy || !currentImportIdentity || allocationBlocked}>
                          <QrCode size={15} /> Gắn mã QR
                        </button>
                      </form>
                    )}
                    <div className="table-wrap" data-no-row-detail="true">
                      <table>
                        <thead>
                          <tr>
                            <th>QR (Phóng to)</th>
                            <th>Mã QR xác thực</th>
                            <th>Mã SP</th>
                            <th>Hộp / Thùng</th>
                            <th>Lô SX / Loại tem</th>
                            {isPending && <th style={{ width: 64 }}>Xóa</th>}
                          </tr>
                        </thead>
                        <tbody>
                          {qrs.length === 0 && (
                            <tr><td colSpan={6} className="center muted" style={{ padding: 18 }}>Chưa có mã QR xác thực gắn trên chứng từ.</td></tr>
                          )}
                          {qrs.map(q => {
                            const codeVal = q.qrCode || q.qRCode || ''
                            return (
                              <tr key={q.id}>
                                <td>
                                  <ZoomableCodeBadge
                                    code={codeVal}
                                    mode="qr"
                                    subtitle={`${q.productCode || ''} · ${docCode}`}
                                  />
                                </td>
                                <td className="mono"><b>{codeVal}</b></td>
                                <td className="mono">{q.productCode || `SP-${q.productId}`}</td>
                                <td className="mono">{[q.boxNo, q.canNo].filter(Boolean).join(' / ') || '—'}</td>
                                <td className="mono">{q.productLotNo || q.qrType || q.qRType || 'TEM'}</td>
                                {isPending && (
                                  <td className="center">
                                    <button type="button" className="btn danger xs" disabled={busy || !currentImportIdentity || allocationBlocked} onClick={() => handleDeleteQr(q.id)} title="Xóa QR">
                                      <Trash2 size={13} />
                                    </button>
                                  </td>
                                )}
                              </tr>
                            )
                          })}
                        </tbody>
                      </table>
                    </div>
                  </>
                )}
              </>
            )}
          </div>
        )}

        {/* ════════ TAB 4: NHẬT KÝ DUYỆT & LỊCH SỬ ════════ */}
        {!loading && tab === 'history' && (
          <div>
            {isNew ? (
              <div className="muted" style={{ padding: 12 }}>Nhật ký duyệt và dấu vết kiểm toán sẽ được ghi nhận ngay sau khi lưu chứng từ.</div>
            ) : (
              <>
                <div className="dl">
                  <div className="dl-item"><span className="k">Người tạo</span><span className="v">{doc?.createdBy || '—'} · {fmtDateTime(doc?.createdAt)}</span></div>
                  <div className="dl-item"><span className="k">Người duyệt</span><span className="v">{doc?.approvedBy || 'Chưa duyệt'} {doc?.approvedAt ? `· ${fmtDateTime(doc.approvedAt)}` : ''}</span></div>
                  <div className="dl-item"><span className="k">Cập nhật gần nhất</span><span className="v">{doc?.updatedBy || doc?.logLuBy || '—'} {doc?.updatedAt || doc?.logLuAt ? `· ${fmtDateTime(doc.updatedAt || doc.logLuAt)}` : ''}</span></div>
                  <div className="dl-item"><span className="k">Định danh hệ thống (GUID)</span><span className="v mono" style={{ fontSize: 12 }}>{doc?.codeGuid || `DOC-${doc?.id || ''}`}</span></div>
                </div>

                <div className="section-h">
                  <span><History size={15} style={{ verticalAlign: -2, marginRight: 6 }} />Dòng thời gian kiểm toán ({auditEvents.length} mốc)</span>
                  <button type="button" className="btn ghost xs" onClick={() => setAuditDiffOpen(true)}>
                    <History size={13} /> So sánh thay đổi cấp trường (Audit Diff)
                  </button>
                </div>

                <div className="audit-timeline">
                  {auditEvents.length === 0 && <div className="muted">Chưa có mốc nhật ký nào.</div>}
                  {auditEvents.map((ev, idx) => (
                    <div key={idx} className="audit-event">
                      <div className={`audit-dot ${ev.tone}`} />
                      <div className="audit-event-body">
                        <div className="audit-event-head">
                          <strong>{ev.title}</strong>
                          <span className="muted mono" style={{ fontSize: 12 }}>
                            <Clock size={12} style={{ verticalAlign: -2, marginRight: 4 }} />
                            {fmtDateTime(ev.time)} · {ev.actor}
                          </span>
                        </div>
                        <div className="muted">{ev.desc}</div>
                      </div>
                    </div>
                  ))}
                </div>
              </>
            )}
          </div>
        )}
      </div>

      {/* Product & SO/RO Pickers */}
      {rowPickerIdx !== null && (
        <PopupPickerModal
          type={docType === 'inv-out' ? 'outProduct' : 'product'}
          extraParams={docType === 'inv-out' ? whParam : null}
          onClose={() => setRowPickerIdx(null)}
          onSelect={(p) => pickProductIntoRow(rowPickerIdx, p)}
        />
      )}
      {multiPicker && (
        <PopupPickerModal
          type={docType === 'inv-out' ? 'outProduct' : 'product'}
          multi
          extraParams={docType === 'inv-out' ? whParam : null}
          onClose={() => setMultiPicker(false)}
          onSelect={pickMultiProducts}
        />
      )}
      {refPicker && (
        <RefOrderPickerModal
          mode={refPicker.mode}
          warehouseId={form.warehouseId ? Number(form.warehouseId) : null}
          initialOrderNo={refPicker.initialOrderNo || ''}
          onClose={() => setRefPicker(null)}
          onPickLines={applyOrderLines}
        />
      )}

      <VinaAuditDiffDrawer
        open={auditDiffOpen}
        onClose={() => setAuditDiffOpen(false)}
        title={`Audit Diff — ${docCode}`}
        subtitle={`${meta.title} · Trạng thái: ${docStatus}`}
        entries={auditDiffEntries}
        fieldLabels={DOC_DIFF_LABELS}
      />

      <DelegateApproverModal
        open={delegateModalOpen}
        instance={approvalInst}
        busy={busy}
        onClose={() => setDelegateModalOpen(false)}
        onConfirm={handleMatrixDelegateConfirm}
      />

      <DecisionReasonModal
        open={reasonModal.open}
        action={reasonModal.action}
        instance={approvalInst}
        busy={busy}
        onClose={() => setReasonModal({ open: false, action: 'Reject' })}
        onConfirm={handleMatrixReasonConfirm}
      />
    </div>
  )
}
