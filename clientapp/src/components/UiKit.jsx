import React, { useEffect, useState } from 'react'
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
    PENDING: ['warning', 'Chờ duyệt (PENDING)'],
    APPROVE: ['success', 'Đã duyệt (APPROVE)'],
    FINISH: ['primary', 'Hoàn tất (FINISH)'],
    CANCEL: ['dark', 'Đã hủy (CANCEL)'],
    ERROR: ['danger', 'Lỗi (ERROR)'],
    DRAFT: ['warning', 'Nháp (PENDING)'],
    POSTED: ['success', 'Đã ghi sổ'],
    CANCELLED: ['dark', 'Đã hủy'],
    '1': ['success', 'Hoạt động (1)'],
    '0': ['danger', 'Ngưng (0)'],
    TRUE: ['success', 'Hoạt động'],
    FALSE: ['danger', 'Ngưng'],
  }
  const [css, text] = map[v] || ['secondary', value || '—']
  return <span className={`badge ${css}`}>{text}</span>
}

export function Modal({ title, onClose, size = '', top = false, footer, children }) {
  return (
    <div className={`modal-bg ${top ? 'top' : ''}`} onClick={onClose}>
      <div className={`modal ${size}`} onClick={e => e.stopPropagation()}>
        <div className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  )
}

export function Pager({ page, pageSize, total, onPage }) {
  const pages = Math.max(1, Math.ceil((total || 0) / (pageSize || 20)))
  return (
    <div className="pager">
      <span>Tổng <b>{total}</b> bản ghi · Trang <b>{page}/{pages}</b></span>
      <div className="row">
        <button type="button" className="btn sm gray" disabled={page <= 1} onClick={() => onPage(page - 1)}>← Trước</button>
        <button type="button" className="btn sm gray" disabled={page >= pages} onClick={() => onPage(page + 1)}>Sau →</button>
      </div>
    </div>
  )
}

export const PICKER_CONFIGS = {
  warehouse: {
    title: 'Chọn Kho (Warehouses)',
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
    title: 'Chọn Kho chi tiết (Mst_Inventory)',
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
    title: 'Chọn Hàng hóa / Phụ tùng (Mst_Product)',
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
    title: 'Chọn Đối tác / Khách hàng / NCC (Mst_Customer)',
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
    title: 'Chọn Loại nhập kho (Mst_InvInType)',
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
    title: 'Chọn Loại xuất kho (Mst_InvOutType)',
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
    title: 'Chọn Loại kho (Mst_InventoryType)',
    fetch: lookups.invTypes,
    keyField: 'invType',
    labelField: 'invTypeName',
    cols: [
      { k: 'invType', l: 'Mã loại kho' },
      { k: 'invTypeName', l: 'Tên loại kho' },
    ]
  },
  invLevelType: {
    title: 'Chọn Cấp kho (Mst_InventoryLevelType)',
    fetch: lookups.invLevelTypes,
    keyField: 'invLevelType',
    labelField: 'invLevelTypeName',
    cols: [
      { k: 'invLevelType', l: 'Mã cấp kho' },
      { k: 'invLevelTypeName', l: 'Tên cấp kho' },
    ]
  },
  unit: {
    title: 'Chọn Đơn vị tính (Mst_Unit)',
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
    title: 'Chọn Nhãn hiệu (Mst_Brand)',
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
    title: 'Chọn Nhóm hàng hóa (Mst_ProductGroup)',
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
    title: 'Chọn Nhóm khách hàng (Mst_CustomerGroup)',
    fetch: lookups.customerGroups,
    keyField: 'customerGrpCode',
    labelField: 'customerGrpName',
    cols: [
      { k: 'customerGrpCode', l: 'Mã nhóm KH' },
      { k: 'customerGrpName', l: 'Tên nhóm KH' },
    ]
  },
  customerSource: {
    title: 'Chọn Nguồn khách hàng (Mst_CustomerSource)',
    fetch: lookups.customerSources,
    keyField: 'customerSourceCode',
    labelField: 'customerSourceName',
    cols: [
      { k: 'customerSourceCode', l: 'Mã nguồn KH' },
      { k: 'customerSourceName', l: 'Tên nguồn KH' },
    ]
  },
  province: {
    title: 'Chọn Tỉnh / Thành phố (Mst_Province)',
    fetch: lookups.provinces,
    keyField: 'provinceCode',
    labelField: 'provinceName',
    cols: [
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'provinceName', l: 'Tên tỉnh/TP' },
    ]
  },
  district: {
    title: 'Chọn Quận / Huyện (Mst_District)',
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
    title: 'Chọn Người dùng (Sys_User)',
    fetch: lookups.sysUsers,
    keyField: 'userCode',
    labelField: 'userName',
    cols: [
      { k: 'userCode', l: 'UserCode' },
      { k: 'userName', l: 'Họ tên' },
      { k: 'eMail', l: 'Email' },
      { k: 'position', l: 'Chức vụ' },
    ]
  },
  sysGroup: {
    title: 'Chọn Nhóm người dùng (Sys_Group)',
    fetch: lookups.sysGroups,
    keyField: 'groupCode',
    labelField: 'groupName',
    cols: [
      { k: 'groupCode', l: 'Mã nhóm' },
      { k: 'groupName', l: 'Tên nhóm' },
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
