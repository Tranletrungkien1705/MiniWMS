import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDateTime, fmtNum } from '../api'
import { DetailDrawer, Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'

/**
 * Trang quản lý Phiếu Kiểm kê kho.
 * @returns {JSX.Element}
 */
export default function InvAuditPage() {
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
      const r = await api.audits(f)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.Page, filter.PageSize])

  const auditExportRows = rows.map(r => ({
    'Số phiếu kiểm kê': r.ifInvAudNo || '',
    'Kho kiểm kê': `${r.invCodeAudit || ''} · ${r.invNameAudit || ''}`,
    'Số dòng hàng': r.lineCount ?? 0,
    'Ghi chú': r.remark || '',
    'Ngày tạo': fmtDateTime(r.createdAt),
    'Trạng thái': r.ifInvAuditStatus || ''
  }))

  const runExport = async (fn) => {
    try { await fn() } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Kiểm kê kho</h1>
            <div className="muted">Tạo phiếu kiểm kê tự nạp tồn kho hoặc chọn hàng · Nhập số lượng thực tế · Duyệt &amp; Kết thúc điều chỉnh tồn</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => exportRowsToCsv('kiem-ke-kho.csv', rows)}>Xuất CSV</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTableXlsx({
              title: 'Danh sách Phiếu Kiểm kê kho',
              subtitle: `Tổng số phiếu: ${rows.length}`,
              fileName: 'kiem-ke-kho.xlsx',
              rows: auditExportRows
            }))}>Xuất Excel (.xlsx)</button>
            <button className="btn ghost sm" onClick={() => runExport(() => exportTablePdf({
              title: 'Danh sách Phiếu Kiểm kê kho',
              subtitle: `Tổng số phiếu: ${rows.length}`,
              fileName: 'kiem-ke-kho.pdf',
              rows: auditExportRows
            }))}>Tải PDF</button>
            <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Phiếu Kiểm kê</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Từ khóa (Số phiếu KK)</label>
            <input value={filter.Q} onChange={e => setFilter({ ...filter, Q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && load({ ...filter, Page: 1 })} placeholder="KK..." />
          </div>
          <div className="f-item">
            <label>Trạng thái</label>
            <select value={filter.Status} onChange={e => setFilter({ ...filter, Status: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="0">Chờ duyệt</option>
              <option value="1">Đã duyệt</option>
              <option value="3">Hoàn tất</option>
              <option value="2">Đã hủy</option>
            </select>
          </div>
          <button className="btn sm" onClick={() => { const nf = { ...filter, Page: 1 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Số phiếu kiểm kê</th>
                <th>Kho kiểm kê</th>
                <th className="right">Số dòng hàng</th>
                <th>Ghi chú</th>
                <th>Ngày tạo</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Chưa có phiếu kiểm kê.</td></tr>}
              {!loading && rows.map(r => (
                <tr key={r.id} className="clickable" onClick={() => setOpenId(r.id)}>
                  <td className="mono"><b>{r.ifInvAudNo}</b></td>
                  <td><b>{r.invCodeAudit}</b> · {r.invNameAudit}</td>
                  <td className="right">{fmtNum(r.lineCount)}</td>
                  <td>{r.remark || '—'}</td>
                  <td>{fmtDateTime(r.createdAt)}</td>
                  <td><StatusBadge value={r.ifInvAuditStatus} /></td>
                  <td>
                    <button className="btn ghost xs" onClick={e => { e.stopPropagation(); setOpenId(r.id) }}>Kiểm đếm / Duyệt</button>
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
        <AuditCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(res) => {
            setShowCreate(false)
            flash(true, `Đã tạo phiếu kiểm kê ${res?.code || ''} thành công!`)
            load({ ...filter, Page: 1 })
          }}
        />
      )}

      {openId && (
        <AuditDetailModal
          id={openId}
          onClose={() => setOpenId(null)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

function AuditCreateModal({ onClose, onSaved }) {
  const [form, setForm] = useState({ code: '', warehouseId: '', warehouseDisplay: '', autoPopulate: true, remark: '' })
  const [lines, setLines] = useState([])
  const [multiPicker, setMultiPicker] = useState(false)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    api.warehouses().then(r => {
      if (r.items.length > 0) {
        const w = r.items[0]
        setForm(f => ({ ...f, warehouseId: String(w.id), warehouseDisplay: `${w.id} (${w.code} · ${w.name})` }))
      }
    })
  }, [])

  const pickProducts = (prods) => {
    const mapped = prods.map(p => ({
      productId: p.id,
      productCode: p.productCode || p.code || '',
      productName: p.productName || p.name || '',
      qtyInit: 0,
      qtyActual: 0,
      upAudit: Number(p.upBuy ?? p.costPrice ?? 0)
    }))
    setLines(prev => [...prev, ...mapped])
  }

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (!form.warehouseId) return setErr('Vui lòng chọn Kho kiểm kê.')
    setSaving(true)
    try {
      const res = await api.auditCreate({
        code: form.code || undefined,
        warehouseId: Number(form.warehouseId),
        remark: form.remark,
        autoPopulateFromStock: form.autoPopulate,
        lines: lines.length > 0 ? lines.map(l => ({
          productId: l.productId,
          qtyInit: Number(l.qtyInit) || 0,
          qtyActual: Number(l.qtyActual) || 0,
          upAudit: Number(l.upAudit) || 0,
          flagExist: true
        })) : undefined
      })
      onSaved(res)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo Phiếu Kiểm kê kho"
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="audit-create-form" className="btn" disabled={saving}>
            {saving ? 'Đang tạo...' : 'Tạo Phiếu Kiểm kê'}
          </button>
        </>
      }
    >
      <form id="audit-create-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div>
            <label>Số phiếu kiểm kê (tự sinh nếu trống)</label>
            <input value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} placeholder="Tự sinh KK..." />
          </div>
          <PickerField
            label="Kho kiểm kê"
            type="warehouse"
            required
            value={form.warehouseId}
            displayText={form.warehouseDisplay || form.warehouseId}
            onChange={v => setForm(f => ({ ...f, warehouseId: v, warehouseDisplay: v }))}
            onPickRow={w => setForm(f => ({ ...f, warehouseId: String(w.id), warehouseDisplay: `${w.id} (${w.code} · ${w.name})` }))}
          />
          <div>
            <label>Nạp danh sách hàng đang tồn kho</label>
            <select value={form.autoPopulate ? '1' : '0'} onChange={e => setForm({ ...form, autoPopulate: e.target.value === '1' })}>
              <option value="1">Tự động nạp toàn bộ tồn kho hiện có</option>
              <option value="0">Chỉ dùng danh sách tự chọn bên dưới</option>
            </select>
          </div>
          <div>
            <label>Ghi chú</label>
            <input value={form.remark} onChange={e => setForm({ ...form, remark: e.target.value })} />
          </div>
        </div>

        <div className="section-h">
          <span>Chọn thêm hàng hóa kiểm kê ({lines.length} dòng)</span>
          <button type="button" className="btn ghost sm" onClick={() => setMultiPicker(true)}>+ Chọn Hàng hóa (Popup)</button>
        </div>
        {lines.length > 0 && (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã SP</th><th>Tên SP</th><th style={{ width: 100 }}>SL thực tế</th><th style={{ width: 42 }}></th></tr></thead>
              <tbody>
                {lines.map((l, idx) => (
                  <tr key={idx}>
                    <td className="mono">{l.productCode}</td>
                    <td>{l.productName}</td>
                    <td><input type="number" value={l.qtyActual} onChange={e => setLines(prev => prev.map((x, i) => i === idx ? { ...x, qtyActual: e.target.value } : x))} /></td>
                    <td><button type="button" className="btn danger xs" onClick={() => setLines(lines.filter((_, i) => i !== idx))}>×</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </form>
      {multiPicker && <PopupPickerModal type="product" multi onClose={() => setMultiPicker(false)} onSelect={pickProducts} />}
    </Modal>
  )
}

function AuditDetailModal({ id, onClose, onChanged }) {
  const [doc, setDoc] = useState(null)
  const [edits, setEdits] = useState({})
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [newLine, setNewLine] = useState({ productId: 0, productCode: '', qtyActual: 1, remark: '' })

  const load = async () => {
    try {
      const d = await api.auditGet(id)
      setDoc(d)
      const map = {}
      ;(d.lines || []).forEach(l => { map[l.id] = l.qtyActual })
      setEdits(map)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  useEffect(() => { load() }, [id])

  const saveCounts = async () => {
    setBusy(true); setMsg(null)
    try {
      const payload = (doc.lines || []).map(l => ({
        lineId: l.id,
        productId: l.productId,
        productCode: l.productCode,
        invCodeActual: l.invCodeActual || doc.invCodeAudit,
        qtyActual: Number(edits[l.id] ?? l.qtyActual),
        flagAudit: true
      }))
      const r = await api.auditAction(id, { lines: payload })
      setMsg({ ok: true, text: r?.msg || 'Đã lưu kết quả kiểm đếm!' })
      await load()
      onChanged('Đã lưu kết quả kiểm đếm!')
    } catch (e) { setMsg({ ok: false, text: e.message }) }
    finally { setBusy(false) }
  }

  const addAuditLine = async (e) => {
    e.preventDefault()
    if (!newLine.productId && !newLine.productCode.trim()) {
      return setMsg({ ok: false, text: 'Vui lòng chọn hoặc nhập mã hàng hóa cần thêm.' })
    }
    setBusy(true); setMsg(null)
    try {
      await api.auditAddLine(id, {
        productId: Number(newLine.productId) || 0,
        productCode: newLine.productCode.trim(),
        invCodeActual: doc?.invCodeAudit || '',
        qtyActual: Number(newLine.qtyActual) || 0,
        flagAudit: true,
        isScanAdd: false,
        remark: newLine.remark || undefined
      })
      setNewLine({ productId: 0, productCode: '', qtyActual: 1, remark: '' })
      setMsg({ ok: true, text: `Đã thêm/cập nhật hàng hóa ${newLine.productCode} vào phiếu kiểm kê!` })
      await load()
      onChanged(`Đã bổ sung hàng hóa vào phiếu kiểm kê ${doc?.ifInvAudNo || id}!`)
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
    finally { setBusy(false) }
  }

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

  const canEditLines = doc && (doc.ifInvAuditStatus === 'PENDING' || doc.ifInvAuditStatus === 'APPROVE')

  return (
    <DetailDrawer
      title={`Chi tiết Kiểm kê — ${doc?.ifInvAudNo || id}`}
      subtitle={doc ? `Kho: ${doc.invCodeAudit || ''} · ${doc.invNameAudit || ''}` : ''}
      badge={doc ? <StatusBadge value={doc.ifInvAuditStatus} /> : null}
      size="wide"
      onClose={onClose}
      footer={
        doc && (
          <>
            <button type="button" className="btn ghost" onClick={() => window.print()}>
              <Icon name="printer" size={14} /> In biên bản
            </button>
            {doc.ifInvAuditStatus === 'PENDING' && (
              <>
                <button type="button" className="btn" disabled={busy} onClick={saveCounts}>Lưu SL thực tế</button>
                <button type="button" className="btn success" disabled={busy} onClick={() => act(api.auditApprove, 'Duyệt kiểm kê')}>Duyệt kiểm kê</button>
                <button type="button" className="btn danger" disabled={busy} onClick={() => act(api.auditCancel, 'Hủy phiếu')}>Hủy phiếu</button>
              </>
            )}
            {doc.ifInvAuditStatus === 'APPROVE' && (
              <>
                <button type="button" className="btn" disabled={busy} onClick={saveCounts}>Lưu SL thực tế</button>
                <button type="button" className="btn success" disabled={busy} onClick={() => act(api.auditFinish, 'Hoàn tất & Điều chỉnh tồn')}>
                  Hoàn tất &amp; Ghi sổ điều chỉnh tồn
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
      {doc && (
        <>
          <WorkflowStepper
            steps={['Nháp', 'Chờ duyệt', 'Đã ghi sổ']}
            currentIdx={doc.ifInvAuditStatus === 'FINISH' ? 3 : doc.ifInvAuditStatus === 'APPROVE' ? 2 : doc.ifInvAuditStatus === 'CANCEL' ? 0 : 1}
          />
          <div className="dl">
            <div className="dl-item"><span className="k">Số phiếu kiểm kê</span><span className="v mono">{doc.ifInvAudNo}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={doc.ifInvAuditStatus} /></span></div>
            <div className="dl-item"><span className="k">Kho</span><span className="v">{doc.invCodeAudit} · {doc.invNameAudit}</span></div>
            <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDateTime(doc.createdAt)}</span></div>
          </div>

          {canEditLines && (
            <form onSubmit={addAuditLine} className="filter-bar" style={{ marginTop: 10 }}>
              <div className="f-item" style={{ minWidth: 210 }}>
                <PickerField
                  label="Thêm / Quét hàng hóa kiểm kê"
                  type="product"
                  value={newLine.productCode}
                  onChange={v => setNewLine(p => ({ ...p, productCode: v, productId: 0 }))}
                  onPickRow={p => setNewLine(prev => ({ ...prev, productId: p.id, productCode: p.productCode || '' }))}
                />
              </div>
              <div className="f-item" style={{ maxWidth: 120 }}>
                <label>SL thực tế</label>
                <input type="number" min="0" value={newLine.qtyActual} onChange={e => setNewLine(p => ({ ...p, qtyActual: e.target.value }))} />
              </div>
              <div className="f-item">
                <label>Ghi chú</label>
                <input value={newLine.remark} onChange={e => setNewLine(p => ({ ...p, remark: e.target.value }))} placeholder="Lý do chênh lệch..." />
              </div>
              <button type="submit" className="btn sm" disabled={busy}>+ Thêm dòng kiểm kê</button>
            </form>
          )}

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã SP</th><th>Tên hàng hóa</th><th>ĐVT</th>
                  <th className="right">Tồn sổ sách</th>
                  <th className="right" style={{ width: 120 }}>SL thực tế</th>
                  <th className="right">Chênh lệch</th>
                  <th>TT Kiểm</th>
                </tr>
              </thead>
              <tbody>
                {(doc.lines || []).map(l => {
                  const actQty = Number(edits[l.id] ?? l.qtyActual)
                  const diff = actQty - Number(l.qtyInit || 0)
                  return (
                    <tr key={l.id}>
                      <td className="mono"><b>{l.productCode}</b></td>
                      <td>{l.productName}</td>
                      <td>{l.unitCode}</td>
                      <td className="right">{fmtNum(l.qtyInit)}</td>
                      <td className="right">
                        {canEditLines ? (
                          <input type="number" value={edits[l.id] ?? l.qtyActual}
                            onChange={e => setEdits(prev => ({ ...prev, [l.id]: e.target.value }))} />
                        ) : <b>{fmtNum(l.qtyActual)}</b>}
                      </td>
                      <td className="right mono" style={{ color: diff === 0 ? 'var(--muted)' : diff > 0 ? 'var(--success)' : 'var(--danger)' }}>
                        <b>{diff > 0 ? `+${fmtNum(diff)}` : fmtNum(diff)}</b>
                      </td>
                      <td><StatusBadge value={l.flagAudit ? '1' : '0'} /></td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        </>
      )}
    </DetailDrawer>
  )
}
