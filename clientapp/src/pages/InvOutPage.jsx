/**
 * InvOutPage.jsx — Quản lý Phiếu Xuất kho đa dòng & Bộ chọn từ Đơn hàng bán / Lệnh sửa chữa.
 */
import React, { useEffect, useState } from 'react'
import { api, downloadExportFile, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { DetailDrawer, Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import { Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'

const emptyLine = () => ({
  productId: '',
  productCode: '',
  productName: '',
  unitCode: 'cái',
  qtyInv: 0,
  qty: 1,
  upOut: 0,
  vat: 10,
  invCodeOutActual: '',
  lotNo: '',
  remark: ''
})

/**
 * Trang quản lý Phiếu Xuất kho.
 * @returns {JSX.Element}
 */
export default function InvOutPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ Q: '', Status: '', WarehouseId: '', Page: 1, PageSize: 15 })
  const [warehouses, setWarehouses] = useState([])
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [openId, setOpenId] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.invOutSearch(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { api.warehouses().then(r => setWarehouses(r.items)) }, [])
  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const invOutExportRows = rows.map(r => ({
    'Số phiếu xuất': r.ifInvOutNo || '',
    'Loại xuất': r.invOutType || '',
    'Kho xuất': `${r.invCodeOut || ''} · ${r.invNameOut || ''}`,
    'Khách hàng': `${r.customerCode || ''} ${r.customerName ? `· ${r.customerName}` : ''}`.trim(),
    'Tham chiếu SO/RO': r.refNo || '',
    'Tổng SL': r.totalQty ?? 0,
    'Tổng tiền sau VAT': r.totalValOutAfterVat ?? 0,
    'Trạng thái': r.ifInvOutStatus || ''
  }))

  const runExport = async (fn) => {
    try { await fn() } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Phiếu Xuất kho</h1>
            <div className="muted">Xuất kho đa dòng · Chọn vật tư từ Đơn hàng bán, Lệnh sửa chữa hoặc kiểm tồn tức thời</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => exportRowsToCsv('phieu-xuat-kho.csv', rows)}>Xuất CSV</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTableXlsx({
              title: 'Danh sách Phiếu Xuất kho',
              subtitle: `Tổng số phiếu: ${rows.length}`,
              fileName: 'phieu-xuat-kho.xlsx',
              rows: invOutExportRows
            }))}>Xuất Excel Xuất kho (.xlsx)</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTablePdf({
              title: 'Danh sách Phiếu Xuất kho',
              subtitle: `Tổng số phiếu: ${rows.length}`,
              fileName: 'phieu-xuat-kho.pdf',
              rows: invOutExportRows
            }))}>Tải PDF</button>
            <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Phiếu Xuất kho</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số phiếu / KH)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="PX..." />
          </div>
          <div className="f-item">
            <label>Kho xuất</label>
            <select value={filter.WarehouseId} onChange={e => setFilter({ ...filter, WarehouseId: e.target.value })}>
              <option value="">Tất cả kho</option>
              {warehouses.map(w => <option key={w.id} value={w.id}>{w.code} · {w.name}</option>)}
            </select>
          </div>
          <div className="f-item">
            <label>Trạng thái</label>
            <select value={filter.Status} onChange={e => setFilter({ ...filter, Status: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="0">Chờ duyệt</option>
              <option value="1">Đã duyệt</option>
              <option value="2">Đã hủy</option>
            </select>
          </div>
          <button className="btn sm" onClick={() => { const nf = { ...filter, Page: 1 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Số phiếu xuất</th>
                <th>Loại xuất</th>
                <th>Kho xuất</th>
                <th>Khách hàng</th>
                <th>Tham chiếu SO/RO</th>
                <th className="right">Tổng SL</th>
                <th className="right">Tổng tiền (sau VAT)</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={9} rows={5} />}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có phiếu xuất kho.</td></tr>}
              {!loading && rows.map(r => (
                <tr key={r.id} className="clickable" onClick={() => setOpenId(r.id)}>
                  <td className="mono"><b>{r.ifInvOutNo}</b></td>
                  <td><span className="pill">{r.invOutType || '—'}</span></td>
                  <td><b>{r.invCodeOut}</b> · {r.invNameOut}</td>
                  <td><b>{r.customerCode}</b> {r.customerName ? `· ${r.customerName}` : ''}</td>
                  <td className="mono">{r.refNo || '—'}</td>
                  <td className="right tnum"><b>{fmtNum(r.totalQty)}</b></td>
                  <td className="right tnum"><b>{fmtMoney(r.totalValOutAfterVat)}</b></td>
                  <td><StatusBadge value={r.ifInvOutStatus} /></td>
                  <td>
                    <div className="row">
                      <button className="btn ghost xs" onClick={e => { e.stopPropagation(); setOpenId(r.id) }}>Chi tiết / Duyệt</button>
                      <button className="btn ghost xs" onClick={e => {
                        e.stopPropagation()
                        runExport(() => downloadExportFile(`/api/v1/export/invout/${r.id}/slip.pdf`, `PhieuXuatKho-${r.ifInvOutNo || r.id}.pdf`))
                      }}>In Phiếu Xuất (.pdf)</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager
          page={filter.Page}
          pageSize={filter.PageSize}
          total={total}
          onPage={p => setFilter({ ...filter, Page: p })}
          onPageSize={ps => setFilter({ ...filter, PageSize: ps, Page: 1 })}
        />
      </div>

      {showCreate && (
        <InvOutCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(res) => {
            setShowCreate(false)
            flash(true, `Đã tạo phiếu xuất ${res?.code || ''} thành công!`)
            load({ ...filter, Page: 1 })
          }}
        />
      )}

      {openId && (
        <InvOutDetailModal
          id={openId}
          onClose={() => setOpenId(null)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

/**
 * Bộ chọn Đơn hàng bán ngoài & chi tiết vật tư trong đơn.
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
          ? (isRo ? 'Tìm kiếm Lệnh sửa chữa' : 'Tìm kiếm Đơn hàng bán ngoài')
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
            <div className="f-item">
              <label>Từ ngày</label>
              <input type="date" value={filter.From} onChange={e => setFilter({ ...filter, From: e.target.value })} />
            </div>
            <div className="f-item">
              <label>Đến ngày</label>
              <input type="date" value={filter.To} onChange={e => setFilter({ ...filter, To: e.target.value })} />
            </div>
            <button type="button" className="btn sm" onClick={searchOrders}>Tìm kiếm</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{isRo ? 'Số RO' : 'Số Đơn hàng'}</th>
                  <th>Khách hàng</th>
                  <th>{isRo ? 'Biển số / Model' : 'Số VIN / HĐ'}</th>
                  <th>Ngày</th>
                  <th>Trạng thái</th>
                  <th style={{ width: 110 }}>Thao tác</th>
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
        <div className="table-wrap">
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
                <th className="right">SL đã xuất</th>
                <th className="right">SL chưa xuất</th>
                <th className="right">Tồn kho</th>
                <th>Số {isRo ? 'RO' : 'Đơn hàng'}</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={10} rows={4} />}
              {!loading && lines.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Chứng từ này chưa có dòng vật tư.</td></tr>}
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
                  <td className="mono">{l.orderNo}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Modal>
  )
}

function InvOutCreateModal({ onClose, onSaved }) {
  const [form, setForm] = useState({
    ifInvOutNo: '',
    invOutType: 'XUAT_BAN',
    warehouseId: '',
    warehouseDisplay: '',
    customerCode: 'KH-XDV-HN',
    customerName: 'Xưởng DV Hà Nội',
    customerAddress: '',
    refNo: '',
    refType: '',
    useReceive: '',
    remark: ''
  })
  const [lines, setLines] = useState([emptyLine()])
  const [rowPickerIdx, setRowPickerIdx] = useState(null)
  const [multiPicker, setMultiPicker] = useState(false)
  const [refPicker, setRefPicker] = useState(null) // { mode: 'SO' | 'RO', initialOrderNo?: string }
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    api.warehouses().then(r => {
      if (r.items.length > 0) {
        const w = r.items[0]
        setForm(f => f.warehouseId ? f : ({ ...f, warehouseId: String(w.id), warehouseDisplay: `${w.id} (${w.code} · ${w.name})` }))
      }
    })
  }, [])

  const setLine = (idx, patch) => setLines(prev => prev.map((l, i) => i === idx ? { ...l, ...patch } : l))

  const pickProductIntoRow = (idx, p) => {
    setLine(idx, {
      productId: p.id,
      productCode: p.productCode || '',
      productName: p.productName || '',
      unitCode: p.unitCode || 'cái',
      qtyInv: Number(p.qtyTotalOk ?? 0),
      upOut: Number(p.upSell ?? 0),
      vat: Number(p.vatRate ?? 10)
    })
  }

  const pickMultiProducts = (prods) => {
    const mapped = prods.map(p => ({
      productId: p.id,
      productCode: p.productCode || '',
      productName: p.productName || '',
      unitCode: p.unitCode || 'cái',
      qtyInv: Number(p.qtyTotalOk ?? 0),
      qty: 1,
      upOut: Number(p.upSell ?? 0),
      vat: Number(p.vatRate ?? 10),
      invCodeOutActual: '',
      lotNo: '',
      remark: ''
    }))
    setLines(prev => {
      const nonEmpty = prev.filter(l => l.productId)
      return [...nonEmpty, ...mapped]
    })
  }

  const applyOrderLines = (picked, ord) => {
    const mapped = picked.map(l => ({
      productId: l.productId,
      productCode: l.productCode,
      productName: l.productName,
      unitCode: l.unitCode || 'cái',
      qtyInv: Number(l.qtyInv ?? 0),
      qty: Math.max(1, Number(l.qtyRemain > 0 ? l.qtyRemain : l.qtyRequest) || 1),
      upOut: Number(l.upSell ?? 0),
      vat: Number(l.vatRate ?? 10),
      invCodeOutActual: '',
      lotNo: '',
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

  const totalQty = lines.reduce((s, l) => s + (Number(l.qty) || 0), 0)
  const totalAmt = lines.reduce((s, l) => {
    const base = (Number(l.qty) || 0) * (Number(l.upOut) || 0)
    return s + base * (1 + (Number(l.vat) || 0) / 100)
  }, 0)

  const submit = async (e) => {
    e.preventDefault()
    setErr('')
    if (!form.warehouseId) return setErr('Vui lòng chọn Kho xuất.')
    if (!form.customerCode.trim()) return setErr('Vui lòng chọn Mã khách hàng.')
    const validLines = lines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
    if (validLines.length === 0) return setErr('Vui lòng chọn ít nhất 1 dòng hàng hóa có số lượng > 0.')

    setSaving(true)
    try {
      const res = await api.invOutCreate({
        ifInvOutNo: form.ifInvOutNo || undefined,
        invOutType: form.invOutType || 'XUAT_BAN',
        warehouseId: Number(form.warehouseId),
        customerCode: form.customerCode.trim(),
        customerName: form.customerName.trim() || form.customerCode.trim(),
        customerAddress: form.customerAddress,
        refNo: form.refNo || undefined,
        refType: form.refType || undefined,
        useReceive: form.useReceive,
        remark: form.remark,
        lines: validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upOut: Number(l.upOut) || 0,
          vat: Number(l.vat) || 0,
          invCodeOutActual: l.invCodeOutActual || undefined,
          unitCode: l.unitCode || 'cái',
          lotNo: l.lotNo || undefined,
          remark: l.remark || undefined
        }))
      })
      onSaved(res)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  const whParam = form.warehouseId ? { warehouseId: Number(form.warehouseId) } : null

  return (
    <Modal
      title="Tạo Phiếu Xuất kho mới"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <div className="muted" style={{ marginRight: 'auto' }}>
            Tổng SL: <b>{fmtNum(totalQty)}</b> · Tổng tiền (sau VAT): <b>{fmtMoney(totalAmt)}</b>
          </div>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="inv-out-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu Phiếu Xuất kho'}
          </button>
        </>
      }
    >
      <form id="inv-out-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

        <div className="form-grid">
          <div>
            <label>Số phiếu xuất (để trống tự sinh)</label>
            <input value={form.ifInvOutNo} onChange={e => setForm({ ...form, ifInvOutNo: e.target.value })} placeholder="Tự sinh PX..." />
          </div>
          <PickerField
            label="Kho xuất"
            type="warehouse"
            required
            value={form.warehouseId}
            displayText={form.warehouseDisplay || form.warehouseId}
            onChange={v => setForm(f => ({ ...f, warehouseId: v, warehouseDisplay: v }))}
            onPickRow={w => setForm(f => ({ ...f, warehouseId: String(w.id), warehouseDisplay: `${w.id} (${w.code} · ${w.name})` }))}
          />
          <PickerField
            label="Loại xuất kho"
            type="invOutType"
            required
            value={form.invOutType}
            onChange={v => setForm(f => ({ ...f, invOutType: v }))}
          />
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
          <div>
            <label>Ghi chú xuất kho</label>
            <input value={form.remark} onChange={e => setForm({ ...form, remark: e.target.value })} />
          </div>
        </div>

        <div className="section-h">
          <span>Chi tiết Hàng hóa xuất kho ({lines.length} dòng)</span>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => setRefPicker({ mode: 'SO' })}>+ Lấy từ Đơn hàng (SO)</button>
            <button type="button" className="btn ghost sm" onClick={() => setRefPicker({ mode: 'RO' })}>+ Lấy từ Lệnh RO</button>
            <button type="button" className="btn ghost sm" onClick={() => setMultiPicker(true)}>+ Chọn nhiều Hàng (Kiểm tồn)</button>
            <button type="button" className="btn sm" onClick={() => setLines([...lines, emptyLine()])}>+ Thêm dòng</button>
          </div>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th style={{ width: 32 }}>#</th>
                <th style={{ minWidth: 230 }}>Hàng hóa (Popup kiểm tồn) *</th>
                <th className="right" style={{ width: 85 }}>Tồn kho</th>
                <th style={{ width: 65 }}>ĐVT</th>
                <th style={{ width: 85 }}>SL xuất *</th>
                <th style={{ width: 120 }}>Đơn giá xuất</th>
                <th style={{ width: 70 }}>VAT %</th>
                <th className="right" style={{ width: 125 }}>Thành tiền</th>
                <th style={{ width: 42 }}></th>
              </tr>
            </thead>
            <tbody>
              {lines.map((l, idx) => {
                const over = l.productId && Number(l.qty) > Number(l.qtyInv)
                const lineTotal = (Number(l.qty) || 0) * (Number(l.upOut) || 0) * (1 + (Number(l.vat) || 0) / 100)
                return (
                  <tr key={idx} style={over ? { background: '#fef2f2' } : undefined}>
                    <td className="center">{idx + 1}</td>
                    <td>
                      <div className="picker-box">
                        <input
                          readOnly
                          value={l.productCode ? `${l.productCode} — ${l.productName}` : ''}
                          placeholder="Bấm Chọn hàng hóa..."
                        />
                        <button type="button" className="btn ghost xs" onClick={() => setRowPickerIdx(idx)}>Chọn</button>
                      </div>
                    </td>
                    <td className="right mono">
                      {l.productId ? <b style={{ color: over ? 'var(--danger)' : 'var(--success)' }}>{fmtNum(l.qtyInv)}</b> : '—'}
                    </td>
                    <td><input value={l.unitCode} onChange={e => setLine(idx, { unitCode: e.target.value })} /></td>
                    <td>
                      <input type="number" min="1" value={l.qty} onChange={e => setLine(idx, { qty: e.target.value })} />
                      {over && <div style={{ color: 'var(--danger)', fontSize: 10.5 }}>Vượt tồn!</div>}
                    </td>
                    <td><input type="number" min="0" value={l.upOut} onChange={e => setLine(idx, { upOut: e.target.value })} /></td>
                    <td><input type="number" min="0" value={l.vat} onChange={e => setLine(idx, { vat: e.target.value })} /></td>
                    <td className="right mono"><b>{fmtMoney(lineTotal)}</b></td>
                    <td className="center">
                      {lines.length > 1 && <button type="button" className="btn danger xs" onClick={() => setLines(lines.filter((_, i) => i !== idx))}>×</button>}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </form>

      {rowPickerIdx !== null && (
        <PopupPickerModal
          type="outProduct"
          extraParams={whParam}
          onClose={() => setRowPickerIdx(null)}
          onSelect={(p) => pickProductIntoRow(rowPickerIdx, p)}
        />
      )}
      {multiPicker && (
        <PopupPickerModal
          type="outProduct"
          multi
          extraParams={whParam}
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
    </Modal>
  )
}

function InvOutDetailModal({ id, onClose, onChanged }) {
  const [doc, setDoc] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [editing, setEditing] = useState(false)
  const [editForm, setEditForm] = useState(null)
  const [editLines, setEditLines] = useState([])
  const [rowPickerIdx, setRowPickerIdx] = useState(null)

  const syncEditState = (d) => {
    setEditForm({
      ifInvOutNo: d.ifInvOutNo || '',
      invOutType: d.invOutType || 'XUAT_BAN',
      warehouseId: String(d.warehouseId || ''),
      customerCode: d.customerCode || '',
      customerName: d.customerName || '',
      refNo: d.refNo || '',
      refType: d.refType || '',
      useReceive: d.useReceive || '',
      remark: d.remark || ''
    })
    setEditLines((d.lines || []).map(l => ({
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
      remark: l.remark || ''
    })))
  }

  const load = async () => {
    try {
      const d = await api.invOutGet(id)
      setDoc(d)
      syncEditState(d)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { setEditing(false); load() }, [id])

  const act = async (fn, label) => {
    setBusy(true); setMsg(null)
    try {
      const r = await fn(id)
      setMsg({ ok: true, text: r?.msg || `${label} thành công!` })
      await load()
      onChanged(r?.msg || `${label} thành công!`)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const saveEdit = async () => {
    const validLines = editLines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
    if (validLines.length === 0) return setMsg({ ok: false, text: 'Cần ít nhất 1 dòng hàng hóa có số lượng > 0.' })
    setBusy(true); setMsg(null)
    try {
      const res = await api.invOutUpdate(id, {
        ifInvOutNo: editForm.ifInvOutNo,
        invOutType: editForm.invOutType,
        warehouseId: Number(editForm.warehouseId),
        customerCode: editForm.customerCode.trim(),
        customerName: editForm.customerName.trim() || editForm.customerCode.trim(),
        refNo: editForm.refNo || undefined,
        refType: editForm.refType || undefined,
        useReceive: editForm.useReceive,
        remark: editForm.remark,
        lines: validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upOut: Number(l.upOut) || 0,
          vat: Number(l.vat) || 0,
          invCodeOutActual: l.invCodeOutActual || undefined,
          unitCode: l.unitCode || 'cái',
          lotNo: l.lotNo || undefined,
          remark: l.remark || undefined
        }))
      })
      setDoc(res.data || res)
      setEditing(false)
      setMsg({ ok: true, text: `Đã cập nhật phiếu xuất ${editForm.ifInvOutNo} thành công!` })
      onChanged(`Đã cập nhật phiếu xuất ${editForm.ifInvOutNo}!`)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const isPending = doc?.ifInvOutStatus === 'PENDING'

  return (
    <DetailDrawer
      title={`Chi tiết Phiếu Xuất kho — ${doc?.ifInvOutNo || id}`}
      subtitle={doc ? `${doc.invCodeOut || ''} · ${doc.customerName || doc.customerCode || ''}` : ''}
      badge={doc ? <StatusBadge value={doc.ifInvOutStatus} /> : null}
      size="wide"
      onClose={onClose}
      footer={
        doc && (
          <>
            <button type="button" className="btn ghost" onClick={() => {
              downloadExportFile(`/api/v1/export/invout/${id}/slip.pdf`, `PhieuXuatKho-${doc?.ifInvOutNo || id}.pdf`)
                .catch(e => setMsg({ ok: false, text: e.message }))
            }}>
              <Icon name="printer" size={14} /> In Phiếu Xuất (.pdf)
            </button>
            {isPending && !editing && (
              <>
                <button type="button" className="btn ghost" disabled={busy} onClick={() => { syncEditState(doc); setEditing(true) }}>
                  Sửa phiếu
                </button>
                <button type="button" className="btn success" disabled={busy} onClick={() => act(api.invOutApprove, 'Duyệt & Ghi sổ')}>
                  Duyệt &amp; Ghi sổ
                </button>
                <button type="button" className="btn danger" disabled={busy} onClick={() => act(api.invOutCancel, 'Hủy phiếu')}>
                  Hủy phiếu
                </button>
              </>
            )}
            {isPending && editing && (
              <>
                <button type="button" className="btn gray" disabled={busy} onClick={() => { setEditing(false); syncEditState(doc) }}>
                  Hủy sửa
                </button>
                <button type="button" className="btn" disabled={busy} onClick={saveEdit}>
                  {busy ? 'Đang lưu...' : 'Lưu thay đổi'}
                </button>
              </>
            )}
            <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          </>
        )
      }
    >
      <Flash msg={msg} onClose={() => setMsg(null)} />
      {!doc && <p className="muted">Đang tải chi tiết phiếu...</p>}
      {doc && !editing && (
        <>
          <WorkflowStepper
            steps={['Nháp', 'Chờ duyệt', 'Đã ghi sổ']}
            currentIdx={doc.ifInvOutStatus === 'APPROVE' || doc.ifInvOutStatus === 'POSTED' ? 3 : doc.ifInvOutStatus === 'CANCEL' ? 0 : 1}
          />
          <div className="dl">
            <div className="dl-item"><span className="k">Số phiếu xuất</span><span className="v mono">{doc.ifInvOutNo}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={doc.ifInvOutStatus} /></span></div>
            <div className="dl-item"><span className="k">Kho xuất</span><span className="v">{doc.invCodeOut} · {doc.invNameOut}</span></div>
            <div className="dl-item"><span className="k">Loại xuất</span><span className="v">{doc.invOutType}</span></div>
            <div className="dl-item"><span className="k">Khách hàng</span><span className="v">{doc.customerCode} · {doc.customerName}</span></div>
            <div className="dl-item"><span className="k">Tham chiếu SO/RO</span><span className="v mono">{doc.refNo || '—'}</span></div>
            <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(doc.createdAt)}</span></div>
            <div className="dl-item"><span className="k">Tổng tiền sau VAT</span><span className="v" style={{ color: 'var(--brand)' }}>{fmtMoney(doc.totalValOutAfterVat)}</span></div>
            {doc.remark && <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{doc.remark}</span></div>}
          </div>

          <div className="section-h">Danh sách hàng hóa xuất ({doc.lines?.length || 0} dòng)</div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã SP</th>
                  <th>Tên hàng hóa</th>
                  <th>ĐVT</th>
                  <th className="right">Tồn lúc lập</th>
                  <th className="right">SL xuất</th>
                  <th className="right">Đơn giá xuất</th>
                  <th className="right">VAT %</th>
                  <th className="right">Thành tiền sau VAT</th>
                </tr>
              </thead>
              <tbody>
                {(doc.lines || []).map(l => (
                  <tr key={l.id}>
                    <td className="mono"><b>{l.productCode}</b></td>
                    <td>{l.productName}</td>
                    <td>{l.unitCode}</td>
                    <td className="right muted">{fmtNum(l.qtyInv)}</td>
                    <td className="right"><b>{fmtNum(l.qty)}</b></td>
                    <td className="right">{fmtMoney(l.upOut)}</td>
                    <td className="right">{l.vat}%</td>
                    <td className="right"><b>{fmtMoney(l.valOutAfterVat)}</b></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {doc && editing && editForm && (
        <>
          <div className="form-grid">
            <PickerField label="Kho xuất" type="warehouse" required value={editForm.warehouseId}
              onChange={v => setEditForm(f => ({ ...f, warehouseId: v }))} />
            <PickerField label="Loại xuất kho" type="invOutType" required value={editForm.invOutType}
              onChange={v => setEditForm(f => ({ ...f, invOutType: v }))} />
            <PickerField label="Khách hàng" type="customer" required value={editForm.customerCode}
              onChange={v => setEditForm(f => ({ ...f, customerCode: v }))}
              onPickRow={c => setEditForm(f => ({ ...f, customerCode: c.customerCode, customerName: c.customerName || c.customerCode }))} />
            <div>
              <label>Tên khách hàng</label>
              <input value={editForm.customerName} onChange={e => setEditForm({ ...editForm, customerName: e.target.value })} />
            </div>
            <div>
              <label>Tham chiếu SO / RO</label>
              <input value={editForm.refNo} onChange={e => setEditForm({ ...editForm, refNo: e.target.value })} />
            </div>
            <div>
              <label>Người nhận hàng</label>
              <input value={editForm.useReceive} onChange={e => setEditForm({ ...editForm, useReceive: e.target.value })} />
            </div>
            <div style={{ gridColumn: '1 / -1' }}>
              <label>Ghi chú phiếu xuất</label>
              <input value={editForm.remark} onChange={e => setEditForm({ ...editForm, remark: e.target.value })} />
            </div>
          </div>

          <div className="section-h">
            <span>Chỉnh sửa dòng hàng xuất ({editLines.length} dòng)</span>
            <button type="button" className="btn sm" onClick={() => setEditLines([...editLines, emptyLine()])}>+ Thêm dòng</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th style={{ minWidth: 200 }}>Hàng hóa *</th>
                  <th style={{ width: 65 }}>ĐVT</th>
                  <th style={{ width: 85 }}>SL *</th>
                  <th style={{ width: 115 }}>Đơn giá</th>
                  <th style={{ width: 70 }}>VAT %</th>
                  <th style={{ width: 38 }}></th>
                </tr>
              </thead>
              <tbody>
                {editLines.map((l, idx) => (
                  <tr key={idx}>
                    <td>
                      <div className="picker-box">
                        <input readOnly value={l.productCode ? `${l.productCode} — ${l.productName}` : ''} placeholder="Chọn hàng hóa..." />
                        <button type="button" className="btn ghost xs" onClick={() => setRowPickerIdx(idx)}>Chọn</button>
                      </div>
                    </td>
                    <td><input value={l.unitCode} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, unitCode: e.target.value } : x))} /></td>
                    <td><input type="number" min="1" value={l.qty} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, qty: e.target.value } : x))} /></td>
                    <td><input type="number" min="0" value={l.upOut} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, upOut: e.target.value } : x))} /></td>
                    <td><input type="number" min="0" value={l.vat} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, vat: e.target.value } : x))} /></td>
                    <td>
                      {editLines.length > 1 && <button type="button" className="btn danger xs" onClick={() => setEditLines(editLines.filter((_, i) => i !== idx))}>×</button>}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {rowPickerIdx !== null && (
            <PopupPickerModal
              type="outProduct"
              extraParams={editForm.warehouseId ? { warehouseId: Number(editForm.warehouseId) } : null}
              onClose={() => setRowPickerIdx(null)}
              onSelect={(p) => {
                setEditLines(prev => prev.map((x, i) => i === rowPickerIdx ? {
                  ...x,
                  productId: p.id,
                  productCode: p.productCode || '',
                  productName: p.productName || '',
                  unitCode: p.unitCode || 'cái',
                  qtyInv: Number(p.qtyTotalOk ?? 0),
                  upOut: Number(p.upSell ?? 0),
                  vat: Number(p.vatRate ?? 10)
                } : x))
              }}
            />
          )}
        </>
      )}
    </DetailDrawer>
  )
}
