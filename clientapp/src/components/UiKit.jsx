import React, { useEffect, useRef, useState } from 'react'
import { lookups } from '../api'

export function Flash({ msg, onClose }) {
  if (!msg) return null
  return (
    <div className={`flash ${msg.ok ? 'ok' : 'err'}`} role="alert">
      <span>{msg.text}</span>
      {onClose && <button type="button" className="btn xs gray" onClick={onClose}>×</button>}
    </div>
  )
}

export function StatusBadge({ value }) {
  const v = String(value ?? '').toUpperCase()
  const map = {
    PENDING: ['warning', 'Chờ duyệt'],
    APPROVE: ['success', 'Đã duyệt'],
    APPROVED: ['success', 'Đã phê duyệt'],
    FINISH: ['primary', 'Hoàn tất'],
    COMPLETED: ['success', 'Hoàn tất'],
    CANCEL: ['dark', 'Đã hủy'],
    ERROR: ['danger', 'Lỗi'],
    DRAFT: ['warning', 'Nháp'],
    POSTED: ['success', 'Đã ghi sổ'],
    CANCELLED: ['dark', 'Đã hủy'],
    COUNTED: ['info', 'Đã kiểm đếm'],
    ADJUSTED: ['primary', 'Đã điều chỉnh'],
    RESERVED: ['info', 'Đang giữ chỗ'],
    PICKED: ['primary', 'Đã soạn hàng'],
    FULFILLED: ['success', 'Đã xuất kho'],
    RELEASED: ['info', 'Đã phát hành'],
    PICKING: ['warning', 'Đang lấy hàng'],
    PACKED: ['primary', 'Đã đóng gói'],
    SHIPPED: ['info', 'Đang giao vận'],
    DELIVERED: ['success', 'Đã giao POD'],
    '1': ['success', 'Hoạt động'],
    '0': ['danger', 'Ngưng'],
    TRUE: ['success', 'Hoạt động'],
    FALSE: ['danger', 'Ngưng'],
  }
  const [css, text] = map[v] || ['secondary', value || '—']
  return <span className={`badge ${css}`}>{text}</span>
}

export function Modal({ title, onClose, size = '', top = false, footer, children }) {
  const downOnBackdrop = useRef(false)
  useEffect(() => {
    const onKey = (e) => { if (e.key === 'Escape') onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div
      className={`modal-bg ${top ? 'top' : ''}`}
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnBackdrop.current && e.target === e.currentTarget) onClose()
        downOnBackdrop.current = false
      }}
    >
      <div className={`modal ${size}`} role="dialog" aria-modal="true" aria-label={title} onClick={e => e.stopPropagation()}>
        <div className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="btn gray sm" aria-label="Đóng hộp thoại" onClick={onClose}>Đóng</button>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  )
}

export function DetailDrawer({ open = true, title, subtitle, badge, size = '', onClose, footer, children }) {
  const downOnBackdrop = useRef(false)
  useEffect(() => {
    if (!open) return
    const onKey = (e) => { if (e.key === 'Escape') onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [open, onClose])

  if (!open) return null
  return (
    <div
      className="drawer-bg"
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnBackdrop.current && e.target === e.currentTarget) onClose()
        downOnBackdrop.current = false
      }}
    >
      <aside className={`drawer ${size}`} role="dialog" aria-modal="true" aria-label={title} onClick={e => e.stopPropagation()}>
        <div className="drawer-head">
          <div>
            <h2>{title}</h2>
            {(subtitle || badge) && (
              <div className="drawer-sub">
                {badge}
                {subtitle && <span>{subtitle}</span>}
              </div>
            )}
          </div>
          <button type="button" className="btn gray sm" aria-label="Đóng ngăn chi tiết" onClick={onClose}>Đóng</button>
        </div>
        <div className="drawer-body">{children}</div>
        {footer && <div className="drawer-foot">{footer}</div>}
      </aside>
    </div>
  )
}

const FIELD_LABEL_MAP = {
  id: 'ID',
  code: 'Mã',
  name: 'Tên',
  ifInvReturnSupNo: 'Số phiếu trả NCC',
  ifInvCusReturnNo: 'Số phiếu KH trả',
  ifInvInFgNo: 'Số phiếu nhập TP',
  ifInvOutFgNo: 'Số phiếu xuất TP',
  ifInvOutNo: 'Số phiếu xuất',
  ifInvOutNoRoot: 'Phiếu xuất gốc',
  ifInvInNo: 'Số phiếu nhập gốc',
  warehouseId: 'Kho ID',
  invCode: 'Mã kho',
  invCodeIn: 'Kho nhận',
  invNameIn: 'Tên kho nhận',
  invCodeOut: 'Kho xuất',
  invNameOut: 'Tên kho xuất',
  invCodeReceive: 'Kho nhận',
  fromWarehouseId: 'Kho xuất ID',
  fromWarehouseName: 'Tên kho xuất',
  toWarehouseId: 'Kho nhận ID',
  toWarehouseName: 'Tên kho nhận',
  customerCode: 'Mã đối tác',
  customerName: 'Tên đối tác',
  agentCode: 'Mã đại lý',
  dlCode: 'Mã đại lý',
  mst: 'Mã số thuế',
  invInType: 'Loại nhập',
  invOutType: 'Loại xuất',
  formInType: 'Hình thức nhập',
  formOutType: 'Hình thức xuất',
  pmType: 'Phương thức',
  plateNo: 'Biển số xe',
  moocNo: 'Số mooc',
  driverName: 'Tài xế',
  driverPhoneNo: 'SĐT tài xế',
  productId: 'SP ID',
  productCode: 'Mã hàng hóa',
  productCodeUser: 'Mã hàng hiển thị',
  productName: 'Tên hàng hóa',
  partCode: 'Mã phụ tùng / SP',
  partName: 'Tên phụ tùng / SP',
  unitCode: 'ĐVT',
  qty: 'Số lượng',
  totalQty: 'Tổng SL',
  upInv: 'Đơn giá vốn',
  upIn: 'Đơn giá nhập',
  upOut: 'Đơn giá xuất',
  upReturnSup: 'Đơn giá trả NCC',
  upCusReturn: 'Đơn giá KH trả',
  totalValReturnSup: 'Tổng tiền trả NCC',
  totalValReturnSupDesc: 'Chiết khấu',
  totalValReturnSupAfterDesc: 'Thành tiền sau CK',
  totalValCusReturn: 'Tổng tiền hàng trả',
  totalValCusReturnDesc: 'Chiết khấu',
  totalValCusReturnAfterDesc: 'Thành tiền sau VAT',
  totalValBeforeVat: 'Tổng trước VAT',
  totalValAfterVat: 'Tổng sau VAT',
  totalValVat: 'Thuế VAT',
  effectDTimeUTC: 'Ngày hiệu lực',
  flagIsCurrent: 'Giá hiện hành',
  status: 'Trạng thái',
  ifReturnSupStatus: 'Trạng thái',
  ifInvCusReturnStatus: 'Trạng thái',
  flagActive: 'Hoạt động',
  orderNo: 'Số đơn hàng',
  refNo: 'Số tham chiếu',
  invoiceNo: 'Số hóa đơn',
  postedDocCode: 'Chứng từ ghi sổ',
  remark: 'Ghi chú',
  lineCount: 'Số dòng',
  createdAt: 'Ngày tạo',
  createdBy: 'Người tạo',
  approvedAt: 'Ngày duyệt',
  approvedBy: 'Người duyệt',
  updatedAt: 'Ngày cập nhật',
  updatedBy: 'Người cập nhật',
  address: 'Địa chỉ',
  keeper: 'Thủ kho',
  brandCode: 'Mã nhãn hiệu',
  brandName: 'Tên nhãn hiệu',
  networkBrandCode: 'Mã toàn mạng',
  unitCodeUser: 'Mã ĐVT hiển thị',
  unitName: 'Tên đơn vị tính',
  productGrpCode: 'Mã nhóm hàng',
  productGrpName: 'Tên nhóm hàng',
  productGrpDesc: 'Mô tả nhóm',
  productGrpCodeParent: 'Nhóm cha',
  productType: 'Loại hàng',
  productBarCode: 'Mã vạch',
  upBuy: 'Giá nhập',
  upSell: 'Giá bán',
  vatRate: 'VAT (%)',
  qtyMinSt: 'Tồn tối thiểu',
  qtyMaxSt: 'Tồn tối đa',
  flagLot: 'Quản lý Lô',
  flagSerial: 'Quản lý Serial',
  flagBuy: 'Được mua',
  flagSell: 'Được bán',
  customerGrpCode: 'Mã nhóm KH',
  customerGrpName: 'Tên nhóm KH',
  customerGrpDesc: 'Mô tả',
  customerSourceCode: 'Mã nguồn KH',
  customerSourceName: 'Tên nguồn KH',
  customerSourceDesc: 'Mô tả',
  customerPhoneNo: 'Điện thoại',
  customerEmail: 'Email',
  customerAddress: 'Địa chỉ',
  taxCode: 'Mã số thuế',
  flagSupplier: 'Là NCC',
  flagDealer: 'Là Đại lý',
  flagEndUser: 'Là Khách lẻ',
  invName: 'Tên kho',
  invCodeParent: 'Kho cha',
  invLevelType: 'Cấp kho',
  invLevelTypeName: 'Tên cấp kho',
  invType: 'Loại kho',
  invTypeName: 'Tên loại kho',
  invInTypeName: 'Tên loại nhập',
  invOutTypeName: 'Tên loại xuất',
  invAddress: 'Địa chỉ kho',
  invContactName: 'Người liên hệ',
  invContactPhone: 'SĐT liên hệ',
  flagInOut: 'Kho nhập/xuất',
  flagStatistic: 'Thống kê BC',
  columnConfigGrpCode: 'Mã cấu hình số',
  columnGrpName: 'Tên nhóm cấu hình',
  columnGrpFormat: 'Số lẻ thập phân',
  columnGrpDesc: 'Mô tả',
  areaCode: 'Mã khu vực',
  areaName: 'Tên khu vực',
  areaCodeParent: 'Khu vực cha',
  areaLevel: 'Cấp KV',
  areaBUCode: 'Mã phân cấp BU',
  areaDesc: 'Mô tả khu vực',
  provinceCode: 'Mã tỉnh/TP',
  provinceName: 'Tên tỉnh/TP',
  districtCode: 'Mã quận/huyện',
  districtName: 'Tên quận/huyện',
  wardCode: 'Mã phường/xã',
  wardName: 'Tên phường/xã',
  govIdType: 'Mã loại giấy tờ',
  govIdTypeName: 'Tên loại giấy tờ',
  govTaxId: 'Mã cơ quan thuế',
  govTaxName: 'Tên cơ quan thuế',
  govTaxIdParent: 'CQT cấp trên',
  govTaxIdLevel: 'Cấp CQT',
  nntFullName: 'Tên đơn vị / Tổ chức',
  nntAddress: 'Địa chỉ trụ sở',
  presentBy: 'Người đại diện',
  contactName: 'Người liên hệ',
  contactPhone: 'SĐT liên hệ',
  contactEmail: 'Email liên hệ',
  userCode: 'Mã người dùng',
  userName: 'Họ tên',
  eMail: 'Email',
  phoneNo: 'Số ĐT',
  departmentCode: 'Bộ phận',
  position: 'Chức vụ',
  flagSysAdmin: 'Quản trị HT',
  groupCode: 'Mã nhóm quyền',
  groupName: 'Tên nhóm quyền',
  objectCode: 'Mã chức năng',
  objectName: 'Tên chức năng',
  objectType: 'Loại đối tượng',
  orgIdRef: 'Mã Org tham chiếu',
  notifyType: 'Loại thông báo',
  flagNotify: 'Nhận thông báo',
  serialNo: 'Số Serial tem',
  secretNo: 'Mã bí mật',
  genTimesNo: 'Đợt sinh mã',
  qrSerialNo: 'Chuỗi QR xác thực',
  flagMap: 'Đã gán SP',
  flagUsed: 'Đã sử dụng',
  logLuAt: 'Cập nhật lúc',
  logLuBy: 'Người cập nhật',
}

export function formatFieldLabel(key = '') {
  if (FIELD_LABEL_MAP[key]) return FIELD_LABEL_MAP[key]
  const low = key.toLowerCase()
  for (const [k, v] of Object.entries(FIELD_LABEL_MAP)) {
    if (k.toLowerCase() === low) return v
  }
  return key
}

export function Pager({ page, pageSize = 15, total, onPage, onPageSize }) {
  const ps = pageSize || 15
  const pages = Math.max(1, Math.ceil((total || 0) / ps))
  return (
    <div className="pager">
      <span>Tổng <b>{total || 0}</b> bản ghi · Trang <b>{page}/{pages}</b></span>
      <div className="row" style={{ gap: 8 }}>
        {onPageSize && (
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, margin: 0, fontSize: 12, color: 'var(--text-muted)' }}>
            <span>Dòng/trang</span>
            <select
              aria-label="Số dòng mỗi trang"
              value={ps}
              onChange={e => onPageSize(Number(e.target.value))}
              style={{ width: 'auto', padding: '4px 8px', fontSize: 12 }}
            >
              <option value={15}>15</option>
              <option value={25}>25</option>
              <option value={50}>50</option>
            </select>
          </label>
        )}
        <button type="button" className="btn sm gray" disabled={page <= 1} onClick={() => onPage(page - 1)}>← Trước</button>
        <button type="button" className="btn sm gray" disabled={page >= pages} onClick={() => onPage(page + 1)}>Sau →</button>
      </div>
    </div>
  )
}

export const PICKER_CONFIGS = {
  warehouse: {
    title: 'Chọn Kho hàng',
    fetch: lookups.warehouses,
    keyField: 'id',
    codeField: 'code',
    labelField: 'name',
    cols: [
      { k: 'id', l: 'ID' },
      { k: 'code', l: 'Mã kho' },
      { k: 'name', l: 'Tên kho' },
      { k: 'keeper', l: 'Thủ kho' },
      { k: 'address', l: 'Địa chỉ' },
    ]
  },
  mstInventory: {
    title: 'Chọn Kho chi tiết',
    fetch: lookups.mstInventories,
    keyField: 'invCode',
    labelField: 'invName',
    cols: [
      { k: 'invCode', l: 'Mã kho' },
      { k: 'invName', l: 'Tên kho' },
      { k: 'invLevelType', l: 'Cấp kho' },
      { k: 'invType', l: 'Loại kho' },
      { k: 'flagInOut', l: 'Nhập/Xuất' },
    ]
  },
  product: {
    title: 'Chọn Hàng hóa / Phụ tùng',
    fetch: lookups.products,
    keyField: 'productCode',
    labelField: 'productName',
    cols: [
      { k: 'productCode', l: 'Mã SP' },
      { k: 'productName', l: 'Tên hàng hóa' },
      { k: 'unitCode', l: 'ĐVT' },
      { k: 'productGrpCode', l: 'Nhóm' },
      { k: 'upBuy', l: 'Giá nhập' },
      { k: 'upSell', l: 'Giá bán' },
    ]
  },
  outProduct: {
    title: 'Chọn Hàng hóa xuất kho (Kiểm tồn thực tế)',
    fetch: (q, extra) => lookups.outProducts(q, extra?.warehouseId),
    keyField: 'productCode',
    labelField: 'productName',
    cols: [
      { k: 'productCode', l: 'Mã SP' },
      { k: 'productName', l: 'Tên hàng hóa' },
      { k: 'unitCode', l: 'ĐVT' },
      { k: 'qtyTotalOk', l: 'Tồn thực tế' },
      { k: 'upBuy', l: 'Giá vốn' },
      { k: 'upSell', l: 'Giá bán' },
    ]
  },
  customer: {
    title: 'Chọn Đối tác / Khách hàng / NCC',
    fetch: lookups.customers,
    keyField: 'customerCode',
    labelField: 'customerName',
    cols: [
      { k: 'customerCode', l: 'Mã đối tác' },
      { k: 'customerName', l: 'Tên đối tác' },
      { k: 'customerPhoneNo', l: 'SĐT' },
      { k: 'customerAddress', l: 'Địa chỉ' },
      { k: 'flagSupplier', l: 'NCC' },
      { k: 'flagDealer', l: 'Đại lý' },
    ]
  },
  invInType: {
    title: 'Chọn Loại nhập kho',
    fetch: lookups.invInTypes,
    keyField: 'invInType',
    labelField: 'invInTypeName',
    cols: [
      { k: 'invInType', l: 'Mã loại nhập' },
      { k: 'invInTypeName', l: 'Tên loại nhập' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  invOutType: {
    title: 'Chọn Loại xuất kho',
    fetch: lookups.invOutTypes,
    keyField: 'invOutType',
    labelField: 'invOutTypeName',
    cols: [
      { k: 'invOutType', l: 'Mã loại xuất' },
      { k: 'invOutTypeName', l: 'Tên loại xuất' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  invType: {
    title: 'Chọn Loại kho',
    fetch: lookups.invTypes,
    keyField: 'invType',
    labelField: 'invTypeName',
    cols: [
      { k: 'invType', l: 'Mã loại kho' },
      { k: 'invTypeName', l: 'Tên loại kho' },
    ]
  },
  invLevelType: {
    title: 'Chọn Cấp kho',
    fetch: lookups.invLevelTypes,
    keyField: 'invLevelType',
    labelField: 'invLevelTypeName',
    cols: [
      { k: 'invLevelType', l: 'Mã cấp kho' },
      { k: 'invLevelTypeName', l: 'Tên cấp kho' },
    ]
  },
  unit: {
    title: 'Chọn Đơn vị tính',
    fetch: lookups.units,
    keyField: 'unitCode',
    labelField: 'unitName',
    cols: [
      { k: 'unitCode', l: 'Mã ĐVT' },
      { k: 'unitName', l: 'Tên ĐVT' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  brand: {
    title: 'Chọn Nhãn hiệu',
    fetch: lookups.brands,
    keyField: 'brandCode',
    labelField: 'brandName',
    cols: [
      { k: 'brandCode', l: 'Mã nhãn hiệu' },
      { k: 'brandName', l: 'Tên nhãn hiệu' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  productGroup: {
    title: 'Chọn Nhóm hàng hóa',
    fetch: lookups.productGroups,
    keyField: 'productGrpCode',
    labelField: 'productGrpName',
    cols: [
      { k: 'productGrpCode', l: 'Mã nhóm hàng' },
      { k: 'productGrpName', l: 'Tên nhóm' },
      { k: 'productGrpDesc', l: 'Mô tả' },
    ]
  },
  customerGroup: {
    title: 'Chọn Nhóm khách hàng',
    fetch: lookups.customerGroups,
    keyField: 'customerGrpCode',
    labelField: 'customerGrpName',
    cols: [
      { k: 'customerGrpCode', l: 'Mã nhóm KH' },
      { k: 'customerGrpName', l: 'Tên nhóm KH' },
    ]
  },
  customerSource: {
    title: 'Chọn Nguồn khách hàng',
    fetch: lookups.customerSources,
    keyField: 'customerSourceCode',
    labelField: 'customerSourceName',
    cols: [
      { k: 'customerSourceCode', l: 'Mã nguồn KH' },
      { k: 'customerSourceName', l: 'Tên nguồn KH' },
    ]
  },
  province: {
    title: 'Chọn Tỉnh / Thành phố',
    fetch: lookups.provinces,
    keyField: 'provinceCode',
    labelField: 'provinceName',
    cols: [
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'provinceName', l: 'Tên tỉnh/TP' },
    ]
  },
  district: {
    title: 'Chọn Quận / Huyện',
    fetch: lookups.districts,
    keyField: 'districtCode',
    labelField: 'districtName',
    cols: [
      { k: 'districtCode', l: 'Mã huyện' },
      { k: 'districtName', l: 'Tên quận/huyện' },
      { k: 'provinceCode', l: 'Mã tỉnh' },
    ]
  },
  sysUser: {
    title: 'Chọn Người dùng',
    fetch: lookups.sysUsers,
    keyField: 'userCode',
    labelField: 'userName',
    cols: [
      { k: 'userCode', l: 'Mã người dùng' },
      { k: 'userName', l: 'Họ tên' },
      { k: 'eMail', l: 'Email' },
      { k: 'position', l: 'Chức vụ' },
    ]
  },
  sysGroup: {
    title: 'Chọn Nhóm người dùng',
    fetch: lookups.sysGroups,
    keyField: 'groupCode',
    labelField: 'groupName',
    cols: [
      { k: 'groupCode', l: 'Mã nhóm' },
      { k: 'groupName', l: 'Tên nhóm' },
    ]
  },
  sysObject: {
    title: 'Chọn Chức năng / Menu hệ thống',
    fetch: lookups.sysObjects,
    keyField: 'objectCode',
    labelField: 'objectName',
    cols: [
      { k: 'objectCode', l: 'Mã chức năng' },
      { k: 'objectName', l: 'Tên chức năng' },
      { k: 'objectType', l: 'Loại' },
    ]
  },
  area: {
    title: 'Chọn Khu vực thị trường',
    fetch: lookups.areas,
    keyField: 'areaCode',
    labelField: 'areaName',
    cols: [
      { k: 'areaCode', l: 'Mã khu vực' },
      { k: 'areaName', l: 'Tên khu vực' },
      { k: 'areaCodeParent', l: 'Khu vực cha' },
    ]
  },
}

export function getPropCI(obj, key) {
  if (!obj || !key) return undefined
  if (obj[key] !== undefined) return obj[key]
  const low = key.toLowerCase()
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === low) return obj[k]
  }
  return undefined
}

export function PopupPickerModal({ type, multi = false, extraParams = null, onSelect, onClose, title }) {
  const cfg = PICKER_CONFIGS[type]
  const [q, setQ] = useState('')
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [picked, setPicked] = useState({})

  const load = async (kw = q) => {
    if (!cfg) return
    setLoading(true); setErr('')
    try {
      const r = await cfg.fetch(kw, extraParams)
      setRows(r.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load('') }, [type, JSON.stringify(extraParams || {})])

  const toggle = (row) => {
    const k = String(getPropCI(row, cfg.keyField) ?? '')
    setPicked(prev => {
      const next = { ...prev }
      if (next[k]) delete next[k]
      else next[k] = row
      return next
    })
  }

  const confirmMulti = () => {
    const arr = Object.values(picked)
    if (arr.length > 0) onSelect(arr)
    onClose()
  }

  if (!cfg) return null

  return (
    <Modal
      title={title || cfg.title}
      size="wide"
      top
      onClose={onClose}
      footer={multi ? (
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>Đã chọn: <b>{Object.keys(picked).length}</b> dòng</span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn" disabled={Object.keys(picked).length === 0} onClick={confirmMulti}>
            Áp dụng ({Object.keys(picked).length})
          </button>
        </>
      ) : null}
    >
      <div className="toolbar">
        <input
          style={{ flex: 1 }}
          placeholder="Nhập mã / tên để lọc nhanh..."
          value={q}
          onChange={e => setQ(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && (e.preventDefault(), load(q))}
          autoFocus
        />
        <button type="button" className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="table-wrap" style={{ maxHeight: 420, overflowY: 'auto' }}>
        <table>
          <thead>
            <tr>
              {multi && <th style={{ width: 34 }}>Chọn</th>}
              {cfg.cols.map(c => <th key={c.k}>{c.l}</th>)}
              {!multi && <th style={{ width: 76 }}>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Đang tải dữ liệu thực từ API...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Không có dữ liệu phù hợp.</td></tr>}
            {!loading && rows.map((row, idx) => {
              const kv = String(getPropCI(row, cfg.keyField) ?? idx)
              const isSel = Boolean(picked[kv])
              return (
                <tr key={kv + '_' + idx} className="clickable" onClick={() => multi ? toggle(row) : (onSelect(row), onClose())}>
                  {multi && <td className="center"><input type="checkbox" checked={isSel} onChange={() => toggle(row)} onClick={e => e.stopPropagation()} /></td>}
                  {cfg.cols.map(c => {
                    const raw = getPropCI(row, c.k)
                    const disp = typeof raw === 'boolean' ? (raw ? 'Có' : 'Không') : (raw ?? '—')
                    return <td key={c.k} className={c.k === cfg.keyField ? 'mono' : ''}>{String(disp)}</td>
                  })}
                  {!multi && (
                    <td>
                      <button type="button" className="btn xs" onClick={e => { e.stopPropagation(); onSelect(row); onClose() }}>Chọn</button>
                    </td>
                  )}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

export function PickerField({ label, type, value, displayText, onChange, onPickRow, placeholder, required, readOnly, extraParams }) {
  const [open, setOpen] = useState(false)
  const cfg = PICKER_CONFIGS[type]
  return (
    <div>
      {label && <label>{label}{required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>}
      <div className="picker-box">
        <input
          value={displayText !== undefined ? displayText : (value ?? '')}
          onChange={e => onChange && onChange(e.target.value)}
          placeholder={placeholder || `Nhập hoặc chọn ${label || type}...`}
          readOnly={readOnly}
          required={required}
        />
        <button type="button" className="btn ghost sm" title={`Mở popup chọn ${cfg?.title || type}`} onClick={() => setOpen(true)}>
          Chọn
        </button>
      </div>
      {open && (
        <PopupPickerModal
          type={type}
          extraParams={extraParams}
          onClose={() => setOpen(false)}
          onSelect={(row) => {
            const val = getPropCI(row, cfg.keyField) ?? ''
            if (onChange) onChange(String(val))
            if (onPickRow) onPickRow(row)
          }}
        />
      )}
    </div>
  )
}
