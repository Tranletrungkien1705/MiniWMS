import React, { useEffect, useState } from 'react'
import { api, downloadExportFile, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { DetailDrawer, Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'

const emptyLine = () => ({
  productId: '',
  productCode: '',
  productName: '',
  unitCode: 'cái',
  qty: 1,
  upIn: 0,
  vat: 10,
  invCodeInActual: '',
  lotNo: '',
  remark: ''
})

/**
 * Trang quản lý Phiếu Nhập kho đa dòng.
 * @returns {JSX.Element}
 */
export default function InvInPage() {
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
      const r = await api.invInSearch(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { api.warehouses().then(r => setWarehouses(r.items)) }, [])
  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const invInExportRows = rows.map(r => ({
    'Số phiếu nhập': r.ifInvInNo || '',
    'Loại nhập': r.invInType || '',
    'Kho nhập': `${r.invCodeIn || ''} · ${r.invNameIn || ''}`,
    'Nhà cung cấp': `${r.customerCode || ''} ${r.customerName ? `· ${r.customerName}` : ''}`.trim(),
    'Số HĐ': r.invoiceNo || '',
    'Tổng SL': r.totalQty ?? 0,
    'Tổng tiền sau VAT': r.totalValInAfterDesc ?? 0,
    'Trạng thái': r.ifInvInStatus || ''
  }))

  const runExport = async (fn) => {
    try { await fn() } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Phiếu Nhập kho</h1>
            <div className="muted">Lập phiếu nhập đa dòng · Chọn Kho, Loại nhập, Nhà cung cấp, Hàng hóa · Duyệt ghi sổ tăng tồn kho tức thời</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => exportRowsToCsv('phieu-nhap-kho.csv', rows)}>Xuất CSV</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTableXlsx({
              title: 'Danh sách Phiếu Nhập kho',
              subtitle: `Tổng số phiếu: ${rows.length}`,
              fileName: 'phieu-nhap-kho.xlsx',
              rows: invInExportRows
            }))}>Xuất Excel Nhập kho (.xlsx)</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTablePdf({
              title: 'Danh sách Phiếu Nhập kho',
              subtitle: `Tổng số phiếu: ${rows.length}`,
              fileName: 'phieu-nhap-kho.pdf',
              rows: invInExportRows
            }))}>Tải PDF</button>
            <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Phiếu Nhập kho</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số phiếu / NCC)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="PN..." />
          </div>
          <div className="f-item">
            <label>Kho nhập</label>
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
                <th>Số phiếu nhập</th>
                <th>Loại nhập</th>
                <th>Kho nhập</th>
                <th>Nhà cung cấp</th>
                <th>Số HĐ</th>
                <th className="right">Tổng SL</th>
                <th className="right">Tổng tiền (sau VAT)</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có phiếu nhập kho.</td></tr>}
              {!loading && rows.map(r => (
                <tr key={r.id} className="clickable" onClick={() => setOpenId(r.id)}>
                  <td className="mono"><b>{r.ifInvInNo}</b></td>
                  <td><span className="pill">{r.invInType || '—'}</span></td>
                  <td><b>{r.invCodeIn}</b> · {r.invNameIn}</td>
                  <td><b>{r.customerCode}</b> {r.customerName ? `· ${r.customerName}` : ''}</td>
                  <td className="mono">{r.invoiceNo || '—'}</td>
                  <td className="right"><b>{fmtNum(r.totalQty)}</b></td>
                  <td className="right"><b>{fmtMoney(r.totalValInAfterDesc)}</b></td>
                  <td><StatusBadge value={r.ifInvInStatus} /></td>
                  <td>
                    <div className="row">
                      <button className="btn ghost xs" onClick={e => { e.stopPropagation(); setOpenId(r.id) }}>Chi tiết / Duyệt</button>
                      <button className="btn ghost xs" onClick={e => {
                        e.stopPropagation()
                        runExport(() => downloadExportFile(`/api/v1/export/invin/${r.id}/slip.pdf`, `PhieuNhapKho-${r.ifInvInNo || r.id}.pdf`))
                      }}>In Phiếu Nhập (.pdf)</button>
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
        <InvInCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(res) => {
            setShowCreate(false)
            flash(true, `Đã tạo phiếu nhập ${res?.code || ''} thành công!`)
            load({ ...filter, Page: 1 })
          }}
        />
      )}

      {openId && (
        <InvInDetailModal
          id={openId}
          onClose={() => setOpenId(null)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

function InvInCreateModal({ onClose, onSaved }) {
  const [form, setForm] = useState({
    ifInvInNo: '',
    invInType: 'NHAP_MUA',
    warehouseId: '',
    warehouseDisplay: '',
    customerCode: 'NCC-HTC',
    customerName: 'Hyundai Thành Công',
    customerAddress: '',
    invoiceNo: '',
    invoiceSign: '',
    userDeliver: '',
    remark: ''
  })
  const [lines, setLines] = useState([emptyLine()])
  const [rowPickerIdx, setRowPickerIdx] = useState(null)
  const [multiPicker, setMultiPicker] = useState(false)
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
      productCode: p.productCode || p.code || '',
      productName: p.productName || p.name || '',
      unitCode: p.unitCode || p.uom || 'cái',
      upIn: Number(p.upBuy ?? p.costPrice ?? 0),
      vat: Number(p.vatRate ?? 10)
    })
  }

  const pickMultiProducts = (prods) => {
    const mapped = prods.map(p => ({
      productId: p.id,
      productCode: p.productCode || p.code || '',
      productName: p.productName || p.name || '',
      unitCode: p.unitCode || p.uom || 'cái',
      qty: 1,
      upIn: Number(p.upBuy ?? p.costPrice ?? 0),
      vat: Number(p.vatRate ?? 10),
      invCodeInActual: '',
      lotNo: '',
      remark: ''
    }))
    setLines(prev => {
      const nonEmpty = prev.filter(l => l.productId)
      return [...nonEmpty, ...mapped]
    })
  }

  const totalQty = lines.reduce((s, l) => s + (Number(l.qty) || 0), 0)
  const totalAmt = lines.reduce((s, l) => {
    const base = (Number(l.qty) || 0) * (Number(l.upIn) || 0)
    return s + base * (1 + (Number(l.vat) || 0) / 100)
  }, 0)

  const submit = async (e) => {
    e.preventDefault()
    setErr('')
    if (!form.warehouseId) return setErr('Vui lòng chọn Kho nhập.')
    if (!form.customerCode.trim()) return setErr('Vui lòng chọn Mã nhà cung cấp.')
    const validLines = lines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
    if (validLines.length === 0) return setErr('Vui lòng chọn ít nhất 1 dòng hàng hóa có số lượng > 0.')

    setSaving(true)
    try {
      const res = await api.invInCreate({
        ifInvInNo: form.ifInvInNo || undefined,
        invInType: form.invInType || 'NHAP_MUA',
        warehouseId: Number(form.warehouseId),
        customerCode: form.customerCode.trim(),
        customerName: form.customerName.trim() || form.customerCode.trim(),
        customerAddress: form.customerAddress,
        invoiceNo: form.invoiceNo,
        invoiceSign: form.invoiceSign,
        userDeliver: form.userDeliver,
        remark: form.remark,
        lines: validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upIn: Number(l.upIn) || 0,
          vat: Number(l.vat) || 0,
          invCodeInActual: l.invCodeInActual || undefined,
          unitCode: l.unitCode || 'cái',
          lotNo: l.lotNo || undefined,
          remark: l.remark || undefined
        }))
      })
      onSaved(res)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo Phiếu Nhập kho mới"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <div className="muted" style={{ marginRight: 'auto' }}>
            Tổng SL: <b>{fmtNum(totalQty)}</b> · Tổng tiền (sau VAT): <b>{fmtMoney(totalAmt)}</b>
          </div>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="inv-in-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu Phiếu Nhập kho'}
          </button>
        </>
      }
    >
      <form id="inv-in-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

        <div className="form-grid">
          <div>
            <label>Số phiếu nhập (để trống tự sinh)</label>
            <input value={form.ifInvInNo} onChange={e => setForm({ ...form, ifInvInNo: e.target.value })} placeholder="Tự sinh PN..." />
          </div>
          <PickerField
            label="Kho nhập"
            type="warehouse"
            required
            value={form.warehouseId}
            displayText={form.warehouseDisplay || form.warehouseId}
            onChange={v => setForm(f => ({ ...f, warehouseId: v, warehouseDisplay: v }))}
            onPickRow={w => setForm(f => ({ ...f, warehouseId: String(w.id), warehouseDisplay: `${w.id} (${w.code} · ${w.name})` }))}
          />
          <PickerField
            label="Loại nhập kho"
            type="invInType"
            required
            value={form.invInType}
            onChange={v => setForm(f => ({ ...f, invInType: v }))}
          />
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
          <div>
            <label>Ghi chú nhập kho</label>
            <input value={form.remark} onChange={e => setForm({ ...form, remark: e.target.value })} />
          </div>
        </div>

        <div className="section-h">
          <span>Chi tiết Hàng hóa nhập kho ({lines.length} dòng)</span>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => setMultiPicker(true)}>+ Chọn nhiều Hàng hóa (Popup)</button>
            <button type="button" className="btn sm" onClick={() => setLines([...lines, emptyLine()])}>+ Thêm dòng</button>
          </div>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th style={{ width: 32 }}>#</th>
                <th style={{ minWidth: 240 }}>Hàng hóa (Popup chọn mã) *</th>
                <th style={{ width: 70 }}>ĐVT</th>
                <th style={{ width: 90 }}>Số lượng *</th>
                <th style={{ width: 125 }}>Đơn giá nhập</th>
                <th style={{ width: 75 }}>VAT %</th>
                <th style={{ width: 110 }}>Vị trí / Số lô</th>
                <th className="right" style={{ width: 125 }}>Thành tiền</th>
                <th style={{ width: 42 }}></th>
              </tr>
            </thead>
            <tbody>
              {lines.map((l, idx) => {
                const lineTotal = (Number(l.qty) || 0) * (Number(l.upIn) || 0) * (1 + (Number(l.vat) || 0) / 100)
                return (
                  <tr key={idx}>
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
                    <td><input value={l.unitCode} onChange={e => setLine(idx, { unitCode: e.target.value })} /></td>
                    <td><input type="number" min="1" value={l.qty} onChange={e => setLine(idx, { qty: e.target.value })} /></td>
                    <td><input type="number" min="0" value={l.upIn} onChange={e => setLine(idx, { upIn: e.target.value })} /></td>
                    <td><input type="number" min="0" value={l.vat} onChange={e => setLine(idx, { vat: e.target.value })} /></td>
                    <td><input value={l.lotNo} onChange={e => setLine(idx, { lotNo: e.target.value })} placeholder="Số lô / Kệ" /></td>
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
          type="product"
          onClose={() => setRowPickerIdx(null)}
          onSelect={(p) => pickProductIntoRow(rowPickerIdx, p)}
        />
      )}
      {multiPicker && (
        <PopupPickerModal
          type="product"
          multi
          onClose={() => setMultiPicker(false)}
          onSelect={pickMultiProducts}
        />
      )}
    </Modal>
  )
}

function InvInDetailModal({ id, onClose, onChanged }) {
  const [doc, setDoc] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [editing, setEditing] = useState(false)
  const [editForm, setEditForm] = useState(null)
  const [editLines, setEditLines] = useState([])
  const [rowPickerIdx, setRowPickerIdx] = useState(null)

  const syncEditState = (d) => {
    setEditForm({
      ifInvInNo: d.ifInvInNo || '',
      invInType: d.invInType || 'NHAP_MUA',
      warehouseId: String(d.warehouseId || ''),
      customerCode: d.customerCode || '',
      customerName: d.customerName || '',
      invoiceNo: d.invoiceNo || '',
      userDeliver: d.userDeliver || '',
      remark: d.remark || ''
    })
    setEditLines((d.lines || []).map(l => ({
      productId: l.productId,
      productCode: l.productCode || '',
      productName: l.productName || '',
      unitCode: l.unitCode || 'cái',
      qty: l.qty || 1,
      upIn: l.upIn ?? 0,
      vat: l.vat ?? 10,
      invCodeInActual: l.invCodeInActual || '',
      lotNo: l.lotNo || '',
      remark: l.remark || ''
    })))
  }

  const load = async () => {
    try {
      const d = await api.invInGet(id)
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
      const res = await api.invInUpdate(id, {
        ifInvInNo: editForm.ifInvInNo,
        invInType: editForm.invInType,
        warehouseId: Number(editForm.warehouseId),
        customerCode: editForm.customerCode.trim(),
        customerName: editForm.customerName.trim() || editForm.customerCode.trim(),
        invoiceNo: editForm.invoiceNo,
        userDeliver: editForm.userDeliver,
        remark: editForm.remark,
        lines: validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upIn: Number(l.upIn) || 0,
          vat: Number(l.vat) || 0,
          invCodeInActual: l.invCodeInActual || undefined,
          unitCode: l.unitCode || 'cái',
          lotNo: l.lotNo || undefined,
          remark: l.remark || undefined
        }))
      })
      setDoc(res.data || res)
      setEditing(false)
      setMsg({ ok: true, text: `Đã cập nhật phiếu nhập ${editForm.ifInvInNo} thành công!` })
      onChanged(`Đã cập nhật phiếu nhập ${editForm.ifInvInNo}!`)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const isPending = doc?.ifInvInStatus === 'PENDING'

  return (
    <DetailDrawer
      title={`Chi tiết Phiếu Nhập kho — ${doc?.ifInvInNo || id}`}
      subtitle={doc ? `${doc.invCodeIn || ''} · ${doc.customerName || doc.customerCode || ''}` : ''}
      badge={doc ? <StatusBadge value={doc.ifInvInStatus} /> : null}
      size="wide"
      onClose={onClose}
      footer={
        doc && (
          <>
            <button type="button" className="btn ghost" onClick={() => {
              downloadExportFile(`/api/v1/export/invin/${id}/slip.pdf`, `PhieuNhapKho-${doc?.ifInvInNo || id}.pdf`)
                .catch(e => setMsg({ ok: false, text: e.message }))
            }}>
              <Icon name="printer" size={14} /> In Phiếu Nhập (.pdf)
            </button>
            {isPending && !editing && (
              <>
                <button type="button" className="btn ghost" disabled={busy} onClick={() => { syncEditState(doc); setEditing(true) }}>
                  Sửa phiếu
                </button>
                <button type="button" className="btn success" disabled={busy} onClick={() => act(api.invInApprove, 'Duyệt & Ghi sổ')}>
                  Duyệt &amp; Ghi sổ
                </button>
                <button type="button" className="btn danger" disabled={busy} onClick={() => act(api.invInCancel, 'Hủy phiếu')}>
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
            currentIdx={doc.ifInvInStatus === 'APPROVE' || doc.ifInvInStatus === 'POSTED' ? 3 : doc.ifInvInStatus === 'CANCEL' ? 0 : 1}
          />
          <div className="dl">
            <div className="dl-item"><span className="k">Số phiếu nhập</span><span className="v mono">{doc.ifInvInNo}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={doc.ifInvInStatus} /></span></div>
            <div className="dl-item"><span className="k">Kho nhập</span><span className="v">{doc.invCodeIn} · {doc.invNameIn}</span></div>
            <div className="dl-item"><span className="k">Loại nhập</span><span className="v">{doc.invInType}</span></div>
            <div className="dl-item"><span className="k">Nhà cung cấp</span><span className="v">{doc.customerCode} · {doc.customerName}</span></div>
            <div className="dl-item"><span className="k">Số hóa đơn</span><span className="v mono">{doc.invoiceNo || '—'}</span></div>
            <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(doc.createdAt)}</span></div>
            <div className="dl-item"><span className="k">Tổng tiền sau VAT</span><span className="v" style={{ color: 'var(--primary)' }}>{fmtMoney(doc.totalValInAfterDesc)}</span></div>
            {doc.remark && <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{doc.remark}</span></div>}
          </div>

          <div className="section-h">Danh sách hàng hóa nhập ({doc.lines?.length || 0} dòng)</div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã SP</th>
                  <th>Tên hàng hóa</th>
                  <th>ĐVT</th>
                  <th>Lô / Vị trí</th>
                  <th className="right">SL</th>
                  <th className="right">Đơn giá</th>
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
                    <td className="mono">{l.lotNo || l.invCodeInActual || '—'}</td>
                    <td className="right"><b>{fmtNum(l.qty)}</b></td>
                    <td className="right">{fmtMoney(l.upIn)}</td>
                    <td className="right">{l.vat}%</td>
                    <td className="right"><b>{fmtMoney(l.valInAfterDesc)}</b></td>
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
            <PickerField label="Kho nhập" type="warehouse" required value={editForm.warehouseId}
              onChange={v => setEditForm(f => ({ ...f, warehouseId: v }))} />
            <PickerField label="Loại nhập kho" type="invInType" required value={editForm.invInType}
              onChange={v => setEditForm(f => ({ ...f, invInType: v }))} />
            <PickerField label="Nhà cung cấp" type="customer" required value={editForm.customerCode}
              onChange={v => setEditForm(f => ({ ...f, customerCode: v }))}
              onPickRow={c => setEditForm(f => ({ ...f, customerCode: c.customerCode, customerName: c.customerName || c.customerCode }))} />
            <div>
              <label>Tên nhà cung cấp</label>
              <input value={editForm.customerName} onChange={e => setEditForm({ ...editForm, customerName: e.target.value })} />
            </div>
            <div>
              <label>Số hóa đơn VAT</label>
              <input value={editForm.invoiceNo} onChange={e => setEditForm({ ...editForm, invoiceNo: e.target.value })} />
            </div>
            <div>
              <label>Người giao hàng</label>
              <input value={editForm.userDeliver} onChange={e => setEditForm({ ...editForm, userDeliver: e.target.value })} />
            </div>
            <div style={{ gridColumn: '1 / -1' }}>
              <label>Ghi chú phiếu nhập</label>
              <input value={editForm.remark} onChange={e => setEditForm({ ...editForm, remark: e.target.value })} />
            </div>
          </div>

          <div className="section-h">
            <span>Chỉnh sửa dòng hàng nhập ({editLines.length} dòng)</span>
            <button type="button" className="btn sm" onClick={() => setEditLines([...editLines, emptyLine()])}>+ Thêm dòng</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th style={{ minWidth: 200 }}>Hàng hóa *</th>
                  <th style={{ width: 70 }}>ĐVT</th>
                  <th style={{ width: 85 }}>SL *</th>
                  <th style={{ width: 115 }}>Đơn giá</th>
                  <th style={{ width: 70 }}>VAT %</th>
                  <th style={{ width: 105 }}>Số lô</th>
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
                    <td><input type="number" min="0" value={l.upIn} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, upIn: e.target.value } : x))} /></td>
                    <td><input type="number" min="0" value={l.vat} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, vat: e.target.value } : x))} /></td>
                    <td><input value={l.lotNo} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, lotNo: e.target.value } : x))} /></td>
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
              type="product"
              onClose={() => setRowPickerIdx(null)}
              onSelect={(p) => {
                setEditLines(prev => prev.map((x, i) => i === rowPickerIdx ? {
                  ...x,
                  productId: p.id,
                  productCode: p.productCode || '',
                  productName: p.productName || '',
                  unitCode: p.unitCode || 'cái',
                  upIn: Number(p.upBuy ?? 0),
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
