import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'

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
  useEffect(() => { load(filter) }, [filter.Page])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Phiếu Xuất kho (InvF_InventoryOut)</h2>
            <div className="muted">Xuất kho đa dòng · Popup chọn hàng hóa kèm kiểm tồn kho thực tế · Duyệt ghi sổ trừ tồn tức thời</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => exportRowsToCsv('phieu-xuat-kho.csv', rows)}>Xuất CSV</button>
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
              <option value="0">Chờ duyệt (PENDING)</option>
              <option value="1">Đã duyệt (APPROVE)</option>
              <option value="2">Đã hủy (CANCEL)</option>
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
                <th className="right">Tổng SL</th>
                <th className="right">Tổng tiền (sau VAT)</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có phiếu xuất kho.</td></tr>}
              {!loading && rows.map(r => (
                <tr key={r.id} className="clickable" onClick={() => setOpenId(r.id)}>
                  <td className="mono"><b>{r.ifInvOutNo}</b></td>
                  <td><span className="pill">{r.invOutType || '—'}</span></td>
                  <td><b>{r.invCodeOut}</b> · {r.invNameOut}</td>
                  <td><b>{r.customerCode}</b> {r.customerName ? `· ${r.customerName}` : ''}</td>
                  <td className="right"><b>{fmtNum(r.totalQty)}</b></td>
                  <td className="right"><b>{fmtMoney(r.totalValOutAfterVat)}</b></td>
                  <td><StatusBadge value={r.ifInvOutStatus} /></td>
                  <td>
                    <button className="btn ghost xs" onClick={e => { e.stopPropagation(); setOpenId(r.id) }}>Chi tiết / Duyệt</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={filter.Page} pageSize={filter.PageSize} total={total} onPage={p => setFilter({ ...filter, Page: p })} />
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

function InvOutCreateModal({ onClose, onSaved }) {
  const [form, setForm] = useState({
    ifInvOutNo: '',
    invOutType: 'XUAT_BAN',
    warehouseId: '',
    warehouseDisplay: '',
    customerCode: 'KH-XDV-HN',
    customerName: 'Xưởng DV Hà Nội',
    customerAddress: '',
    useReceive: '',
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
      title="Tạo Phiếu Xuất kho mới (InvF_InventoryOut)"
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
            <label>Người nhận hàng</label>
            <input value={form.useReceive} onChange={e => setForm({ ...form, useReceive: e.target.value })} />
          </div>
          <div style={{ gridColumn: 'span 2' }}>
            <label>Ghi chú xuất kho</label>
            <input value={form.remark} onChange={e => setForm({ ...form, remark: e.target.value })} />
          </div>
        </div>

        <div className="section-h">
          <span>Chi tiết Hàng hóa xuất kho ({lines.length} dòng)</span>
          <div className="row">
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
    </Modal>
  )
}

function InvOutDetailModal({ id, onClose, onChanged }) {
  const [doc, setDoc] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const load = async () => {
    try { setDoc(await api.invOutGet(id)) }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { load() }, [id])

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

  return (
    <Modal
      title={`Chi tiết Phiếu Xuất kho — ${doc?.ifInvOutNo || id}`}
      size="xl"
      onClose={onClose}
      footer={
        doc && (
          <>
            {doc.ifInvOutStatus === 'PENDING' && (
              <>
                <button className="btn success" disabled={busy} onClick={() => act(api.invOutApprove, 'Duyệt & Ghi sổ')}>
                  Duyệt &amp; Ghi sổ (Trừ tồn kho)
                </button>
                <button className="btn danger" disabled={busy} onClick={() => act(api.invOutCancel, 'Hủy phiếu')}>
                  Hủy phiếu
                </button>
              </>
            )}
            <button className="btn gray" onClick={onClose}>Đóng</button>
          </>
        )
      }
    >
      <Flash msg={msg} onClose={() => setMsg(null)} />
      {!doc && <p className="muted">Đang tải chi tiết phiếu...</p>}
      {doc && (
        <>
          <div className="dl">
            <div className="dl-item"><span className="k">Số phiếu xuất</span><span className="v mono">{doc.ifInvOutNo}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={doc.ifInvOutStatus} /></span></div>
            <div className="dl-item"><span className="k">Kho xuất</span><span className="v">{doc.invCodeOut} · {doc.invNameOut}</span></div>
            <div className="dl-item"><span className="k">Loại xuất</span><span className="v">{doc.invOutType}</span></div>
            <div className="dl-item"><span className="k">Khách hàng</span><span className="v">{doc.customerCode} · {doc.customerName}</span></div>
            <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(doc.createdAt)}</span></div>
            <div className="dl-item"><span className="k">Tổng tiền sau VAT</span><span className="v" style={{ color: 'var(--primary)' }}>{fmtMoney(doc.totalValOutAfterVat)}</span></div>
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
    </Modal>
  )
}
