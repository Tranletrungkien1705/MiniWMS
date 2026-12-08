import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { DetailDrawer, Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'

const emptyLine = () => ({
  productId: '',
  productCode: '',
  productName: '',
  unitCode: 'cái',
  qty: 1,
  upMove: 0,
  vatRate: 0,
  remark: ''
})

/**
 * Trang quản lý Lệnh Điều chuyển kho.
 * @returns {JSX.Element}
 */
export default function InvMoveOrdPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ Q: '', Status: '', Page: 1, PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [openId, setOpenId] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.moveOrds(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const moveExportRows = rows.map(r => ({
    'Số lệnh chuyển': r.ifMoNo || '',
    'Loại': r.moveOrdType || '',
    'Từ kho': `${r.fromWarehouseCode || ''} · ${r.fromWarehouseName || ''}`,
    'Đến kho': `${r.toWarehouseCode || ''} · ${r.toWarehouseName || ''}`,
    'Tổng SL': r.totalQty ?? 0,
    'Giá trị': r.totalValMove ?? 0,
    'Trạng thái': r.status || ''
  }))

  const runExport = async (fn) => {
    try { await fn() } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Lệnh Điều chuyển kho</h1>
            <div className="muted">Chuyển kho đa dòng · Chọn Kho xuất, Kho nhận, Hàng hóa · Duyệt điều chuyển đồng bộ tồn kho</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => exportRowsToCsv('chuyen-kho.csv', rows)}>Xuất CSV</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTableXlsx({
              title: 'Danh sách Lệnh Điều chuyển kho',
              subtitle: `Tổng số lệnh: ${rows.length}`,
              fileName: 'dieu-chuyen-kho.xlsx',
              rows: moveExportRows
            }))}>Xuất Excel (.xlsx)</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTablePdf({
              title: 'Danh sách Lệnh Điều chuyển kho',
              subtitle: `Tổng số lệnh: ${rows.length}`,
              fileName: 'dieu-chuyen-kho.pdf',
              rows: moveExportRows
            }))}>Tải PDF</button>
            <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Lệnh Chuyển kho</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số lệnh chuyển)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="MO..." />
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
                <th>Số lệnh chuyển</th>
                <th>Loại</th>
                <th>Từ kho</th>
                <th>Đến kho</th>
                <th className="right">Tổng SL</th>
                <th className="right">Giá trị</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có lệnh điều chuyển.</td></tr>}
              {!loading && rows.map(r => (
                <tr key={r.id} className="clickable" onClick={() => setOpenId(r.id)}>
                  <td className="mono"><b>{r.ifMoNo}</b></td>
                  <td><span className="pill">{r.moveOrdType}</span></td>
                  <td><b>{r.fromWarehouseCode}</b> · {r.fromWarehouseName}</td>
                  <td><b>{r.toWarehouseCode}</b> · {r.toWarehouseName}</td>
                  <td className="right"><b>{fmtNum(r.totalQty)}</b></td>
                  <td className="right">{fmtMoney(r.totalValMove)}</td>
                  <td><StatusBadge value={r.status} /></td>
                  <td>
                    <button className="btn ghost xs" onClick={e => { e.stopPropagation(); setOpenId(r.id) }}>Chi tiết / Duyệt</button>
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
        <MoveOrdCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(res) => {
            setShowCreate(false)
            flash(true, `Đã tạo lệnh chuyển kho ${res?.code || ''} thành công!`)
            load({ ...filter, Page: 1 })
          }}
        />
      )}

      {openId && (
        <MoveOrdDetailModal
          id={openId}
          onClose={() => setOpenId(null)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

function MoveOrdCreateModal({ onClose, onSaved }) {
  const [form, setForm] = useState({
    ifMoNo: '',
    moveOrdType: 'CHUYEN_KHO',
    fromWarehouseId: '',
    fromWarehouseDisplay: '',
    fromCode: '',
    toWarehouseId: '',
    toWarehouseDisplay: '',
    toCode: '',
    remark: ''
  })
  const [lines, setLines] = useState([emptyLine()])
  const [rowPickerIdx, setRowPickerIdx] = useState(null)
  const [multiPicker, setMultiPicker] = useState(false)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    api.warehouses().then(r => {
      if (r.items.length >= 2) {
        const w1 = r.items[0], w2 = r.items[1]
        setForm(f => ({
          ...f,
          fromWarehouseId: String(w1.id), fromWarehouseDisplay: `${w1.id} (${w1.code} · ${w1.name})`, fromCode: w1.code,
          toWarehouseId: String(w2.id), toWarehouseDisplay: `${w2.id} (${w2.code} · ${w2.name})`, toCode: w2.code,
        }))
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
      upMove: Number(p.upBuy ?? p.costPrice ?? 0)
    })
  }

  const pickMultiProducts = (prods) => {
    const mapped = prods.map(p => ({
      productId: p.id,
      productCode: p.productCode || p.code || '',
      productName: p.productName || p.name || '',
      unitCode: p.unitCode || p.uom || 'cái',
      qty: 1,
      upMove: Number(p.upBuy ?? p.costPrice ?? 0),
      vatRate: 0,
      remark: ''
    }))
    setLines(prev => [...prev.filter(l => l.productId), ...mapped])
  }

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!form.fromWarehouseId || !form.toWarehouseId) return setErr('Vui lòng chọn cả Kho xuất và Kho nhận.')
    if (form.fromWarehouseId === form.toWarehouseId) return setErr('Kho xuất và Kho nhận phải khác nhau.')
    const validLines = lines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
    if (validLines.length === 0) return setErr('Vui lòng chọn ít nhất 1 dòng hàng hóa.')

    setSaving(true)
    try {
      const res = await api.moveOrdCreate({
        ifMoNo: form.ifMoNo || undefined,
        moveOrdType: form.moveOrdType,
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
          remark: l.remark || undefined
        }))
      })
      onSaved(res)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo Lệnh Điều chuyển kho"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="move-ord-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu Lệnh Chuyển kho'}
          </button>
        </>
      }
    >
      <form id="move-ord-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div>
            <label>Số lệnh chuyển (tự sinh nếu trống)</label>
            <input value={form.ifMoNo} onChange={e => setForm({ ...form, ifMoNo: e.target.value })} placeholder="Tự sinh MO..." />
          </div>
          <PickerField
            label="Từ Kho (Kho xuất)"
            type="warehouse"
            required
            value={form.fromWarehouseId}
            displayText={form.fromWarehouseDisplay || form.fromWarehouseId}
            onChange={v => setForm(f => ({ ...f, fromWarehouseId: v, fromWarehouseDisplay: v }))}
            onPickRow={w => setForm(f => ({ ...f, fromWarehouseId: String(w.id), fromWarehouseDisplay: `${w.id} (${w.code} · ${w.name})`, fromCode: w.code }))}
          />
          <PickerField
            label="Đến Kho (Kho nhận)"
            type="warehouse"
            required
            value={form.toWarehouseId}
            displayText={form.toWarehouseDisplay || form.toWarehouseId}
            onChange={v => setForm(f => ({ ...f, toWarehouseId: v, toWarehouseDisplay: v }))}
            onPickRow={w => setForm(f => ({ ...f, toWarehouseId: String(w.id), toWarehouseDisplay: `${w.id} (${w.code} · ${w.name})`, toCode: w.code }))}
          />
          <div>
            <label>Ghi chú</label>
            <input value={form.remark} onChange={e => setForm({ ...form, remark: e.target.value })} />
          </div>
        </div>

        <div className="section-h">
          <span>Chi tiết Hàng hóa điều chuyển ({lines.length} dòng)</span>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => setMultiPicker(true)}>+ Chọn nhiều Hàng (Popup)</button>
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
                <th style={{ width: 90 }}>SL chuyển *</th>
                <th style={{ width: 120 }}>Đơn giá vốn</th>
                <th className="right" style={{ width: 120 }}>Thành tiền</th>
                <th style={{ width: 42 }}></th>
              </tr>
            </thead>
            <tbody>
              {lines.map((l, idx) => (
                <tr key={idx}>
                  <td className="center">{idx + 1}</td>
                  <td>
                    <div className="picker-box">
                      <input readOnly value={l.productCode ? `${l.productCode} — ${l.productName}` : ''} placeholder="Chọn hàng hóa..." />
                      <button type="button" className="btn ghost xs" onClick={() => setRowPickerIdx(idx)}>Chọn</button>
                    </div>
                  </td>
                  <td><input value={l.unitCode} onChange={e => setLine(idx, { unitCode: e.target.value })} /></td>
                  <td><input type="number" min="1" value={l.qty} onChange={e => setLine(idx, { qty: e.target.value })} /></td>
                  <td><input type="number" min="0" value={l.upMove} onChange={e => setLine(idx, { upMove: e.target.value })} /></td>
                  <td className="right mono"><b>{fmtMoney((Number(l.qty) || 0) * (Number(l.upMove) || 0))}</b></td>
                  <td className="center">
                    {lines.length > 1 && <button type="button" className="btn danger xs" onClick={() => setLines(lines.filter((_, i) => i !== idx))}>×</button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </form>

      {rowPickerIdx !== null && (
        <PopupPickerModal type="product" onClose={() => setRowPickerIdx(null)} onSelect={(p) => pickProductIntoRow(rowPickerIdx, p)} />
      )}
      {multiPicker && (
        <PopupPickerModal type="product" multi onClose={() => setMultiPicker(false)} onSelect={pickMultiProducts} />
      )}
    </Modal>
  )
}

function MoveOrdDetailModal({ id, onClose, onChanged }) {
  const [doc, setDoc] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [editing, setEditing] = useState(false)
  const [editForm, setEditForm] = useState(null)
  const [editLines, setEditLines] = useState([])
  const [rowPickerIdx, setRowPickerIdx] = useState(null)

  const syncEditState = (d) => {
    setEditForm({
      ifMoNo: d.ifMoNo || '',
      moveOrdType: d.moveOrdType || 'CHUYEN_KHO',
      fromWarehouseId: String(d.fromWarehouseId || ''),
      fromCode: d.fromWarehouseCode || '',
      toWarehouseId: String(d.toWarehouseId || ''),
      toCode: d.toWarehouseCode || '',
      remark: d.remark || ''
    })
    setEditLines((d.lines || []).map(l => ({
      productId: l.productId,
      productCode: l.productCode || '',
      productName: l.productName || '',
      unitCode: l.unitCode || 'cái',
      qty: l.qty || 1,
      upMove: l.upMove ?? 0,
      vatRate: l.vatRate ?? 0,
      remark: l.remark || ''
    })))
  }

  const load = async () => {
    try {
      const d = await api.moveOrdGet(id)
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
    if (!editForm.fromWarehouseId || !editForm.toWarehouseId) return setMsg({ ok: false, text: 'Vui lòng chọn cả Kho xuất và Kho nhận.' })
    if (editForm.fromWarehouseId === editForm.toWarehouseId) return setMsg({ ok: false, text: 'Kho xuất và Kho nhận phải khác nhau.' })
    const validLines = editLines.filter(l => Number(l.productId) > 0 && Number(l.qty) > 0)
    if (validLines.length === 0) return setMsg({ ok: false, text: 'Cần ít nhất 1 dòng hàng hóa có số lượng > 0.' })
    setBusy(true); setMsg(null)
    try {
      const res = await api.moveOrdUpdate(id, {
        ifMoNo: editForm.ifMoNo,
        moveOrdType: editForm.moveOrdType,
        fromWarehouseId: Number(editForm.fromWarehouseId),
        toWarehouseId: Number(editForm.toWarehouseId),
        invCodeOut: editForm.fromCode || undefined,
        invCodeIn: editForm.toCode || undefined,
        remark: editForm.remark,
        lines: validLines.map(l => ({
          productId: Number(l.productId),
          qty: Number(l.qty),
          upMove: Number(l.upMove) || 0,
          vatRate: Number(l.vatRate) || 0,
          unitCode: l.unitCode || 'cái',
          remark: l.remark || undefined
        }))
      })
      setDoc(res.data || res)
      setEditing(false)
      setMsg({ ok: true, text: `Đã cập nhật lệnh chuyển kho ${editForm.ifMoNo} thành công!` })
      onChanged(`Đã cập nhật lệnh chuyển kho ${editForm.ifMoNo}!`)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const isPending = doc?.status === 'PENDING'

  return (
    <DetailDrawer
      title={`Chi tiết Lệnh Chuyển kho — ${doc?.ifMoNo || id}`}
      subtitle={doc ? `${doc.fromWarehouseCode || ''} → ${doc.toWarehouseCode || ''}` : ''}
      badge={doc ? <StatusBadge value={doc.status} /> : null}
      size="wide"
      onClose={onClose}
      footer={
        doc && (
          <>
            <button type="button" className="btn ghost" onClick={() => window.print()}>
              <Icon name="printer" size={14} /> In lệnh
            </button>
            {isPending && !editing && (
              <>
                <button type="button" className="btn ghost" disabled={busy} onClick={() => { syncEditState(doc); setEditing(true) }}>
                  Sửa lệnh
                </button>
                <button type="button" className="btn success" disabled={busy} onClick={() => act(api.moveOrdApprove, 'Duyệt điều chuyển')}>
                  Duyệt &amp; Ghi sổ
                </button>
                <button type="button" className="btn danger" disabled={busy} onClick={() => act(api.moveOrdCancel, 'Hủy lệnh')}>
                  Hủy lệnh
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
      {!doc && <p className="muted">Đang tải...</p>}
      {doc && !editing && (
        <>
          <WorkflowStepper
            steps={['Nháp', 'Chờ duyệt', 'Đã ghi sổ']}
            currentIdx={doc.status === 'APPROVE' || doc.status === 'POSTED' ? 3 : doc.status === 'CANCEL' ? 0 : 1}
          />
          <div className="dl">
            <div className="dl-item"><span className="k">Số lệnh</span><span className="v mono">{doc.ifMoNo}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={doc.status} /></span></div>
            <div className="dl-item"><span className="k">Từ kho</span><span className="v">{doc.fromWarehouseCode} · {doc.fromWarehouseName}</span></div>
            <div className="dl-item"><span className="k">Đến kho</span><span className="v">{doc.toWarehouseCode} · {doc.toWarehouseName}</span></div>
            <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(doc.createdAt)}</span></div>
            <div className="dl-item"><span className="k">Tổng giá trị</span><span className="v">{fmtMoney(doc.totalValMove)}</span></div>
            {doc.remark && <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{doc.remark}</span></div>}
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã SP</th><th>Tên SP</th><th>ĐVT</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">Thành tiền</th></tr></thead>
              <tbody>
                {(doc.lines || []).map(l => (
                  <tr key={l.id}>
                    <td className="mono"><b>{l.productCode}</b></td><td>{l.productName}</td><td>{l.unitCode}</td>
                    <td className="right"><b>{fmtNum(l.qty)}</b></td><td className="right">{fmtMoney(l.upMove)}</td><td className="right">{fmtMoney(l.valMove)}</td>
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
            <PickerField label="Từ Kho (Kho xuất)" type="warehouse" required value={editForm.fromWarehouseId}
              onChange={v => setEditForm(f => ({ ...f, fromWarehouseId: v }))}
              onPickRow={w => setEditForm(f => ({ ...f, fromWarehouseId: String(w.id), fromCode: w.code }))} />
            <PickerField label="Đến Kho (Kho nhận)" type="warehouse" required value={editForm.toWarehouseId}
              onChange={v => setEditForm(f => ({ ...f, toWarehouseId: v }))}
              onPickRow={w => setEditForm(f => ({ ...f, toWarehouseId: String(w.id), toCode: w.code }))} />
            <div style={{ gridColumn: '1 / -1' }}>
              <label>Ghi chú</label>
              <input value={editForm.remark} onChange={e => setEditForm({ ...editForm, remark: e.target.value })} />
            </div>
          </div>

          <div className="section-h">
            <span>Chỉnh sửa dòng hàng chuyển ({editLines.length} dòng)</span>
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
                    <td><input type="number" min="0" value={l.upMove} onChange={e => setEditLines(p => p.map((x, i) => i === idx ? { ...x, upMove: e.target.value } : x))} /></td>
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
                  upMove: Number(p.upBuy ?? 0)
                } : x))
              }}
            />
          )}
        </>
      )}
    </DetailDrawer>
  )
}
