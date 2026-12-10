import React, { useEffect, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const EMPTY_FORM = {
  iF_TempPrintNo: '',
  tempPrintType: 'PHIEU_NHAP',
  iF_TempPrintName: '',
  paperSize: 'A4',
  orientation: 'PORTRAIT',
  nntName: 'CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC',
  nntAddress: 'KCN Bắc Thăng Long, Đông Anh, Hà Nội',
  nntPhone: '024-3880-6688',
  nntBankName: 'Vietcombank Chi nhánh Thăng Long',
  nntAccNo: '0451000288999',
  watermarkText: 'BAN CHINH',
  isDefault: false,
  flagActive: true,
  remark: '',
  tempPrintBody:
    'ĐƠN VỊ: {{NNTName}} — ĐC: {{NNTAddress}}\n' +
    'CHỨNG TỪ: {{DocCode}} | Ngày lập: {{DocDate}}\n' +
    'Kho: {{WarehouseName}} | Đối tác: {{PartnerName}}\n' +
    '{{LinesTable}}\n' +
    'Tổng số lượng: {{TotalQty}} | Tổng thành tiền: {{TotalAmount}}\n' +
    'Ghi chú: {{Note}}'
}

export default function InvFTempPrintPage() {
  const [tab, setTab] = useState('designer') // 'designer' | 'server'
  const [types, setTypes] = useState([])
  const [placeholders, setPlaceholders] = useState([])
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [q, setQ] = useState('')
  const [typeFilter, setTypeFilter] = useState('')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [selectedId, setSelectedId] = useState(null)
  const [form, setForm] = useState(EMPTY_FORM)
  const [isNewModal, setIsNewModal] = useState(false)
  const [docs, setDocs] = useState([])
  const [previewDocId, setPreviewDocId] = useState('')
  const [previewData, setPreviewData] = useState(null)

  // Tab 2: MasterServer, ReportServer & InvoiceTempGroup sync
  const [msHealth, setMsHealth] = useState(null)
  const [seqResult, setSeqResult] = useState(null)
  const [rsAudit, setRsAudit] = useState([])
  const [rsInvoices, setRsInvoices] = useState([])
  const [syncResult, setSyncResult] = useState(null)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadTemplates = async (p = page, ps = pageSize, kw = q, tp = typeFilter) => {
    setLoading(true)
    try {
      const [metaRes, listRes, docsRes] = await Promise.all([
        api.tempPrint.types(),
        api.tempPrint.list({ q: kw, tempPrintType: tp, page: p, pageSize: ps }),
        api.docs({ Page: 1, PageSize: 20 })
      ])
      setTypes(metaRes.types || [])
      setPlaceholders(metaRes.placeholders || [])
      const items = listRes.items || []
      setRows(items)
      setTotal(listRes.total || items.length)
      const dList = docsRes.items || []
      setDocs(dList)
      if (!previewDocId && dList.length > 0) setPreviewDocId(String(dList[0].id))

      if (items.length > 0 && !selectedId) {
        selectTemplate(items[0], dList[0]?.id)
      }
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  const selectTemplate = async (tpl, docIdOverride) => {
    setSelectedId(tpl.id)
    setForm({
      iF_TempPrintNo: tpl.iF_TempPrintNo || tpl.IF_TempPrintNo || '',
      tempPrintType: tpl.tempPrintType || 'PHIEU_NHAP',
      iF_TempPrintName: tpl.iF_TempPrintName || tpl.IF_TempPrintName || '',
      paperSize: tpl.paperSize || 'A4',
      orientation: tpl.orientation || 'PORTRAIT',
      nntName: tpl.nntName || '',
      nntAddress: tpl.nntAddress || '',
      nntPhone: tpl.nntPhone || '',
      nntBankName: tpl.nntBankName || '',
      nntAccNo: tpl.nntAccNo || '',
      watermarkText: tpl.watermarkText || '',
      isDefault: !!tpl.isDefault,
      flagActive: tpl.flagActive !== false,
      remark: tpl.remark || '',
      tempPrintBody: tpl.tempPrintBody || ''
    })
    try {
      const docId = docIdOverride || (previewDocId ? Number(previewDocId) : null)
      const pv = await api.tempPrint.preview(tpl.id, { docId, overrideBody: tpl.tempPrintBody })
      setPreviewData(pv)
    } catch { /* ignore */ }
  }

  const refreshPreview = async (overrideBody = form.tempPrintBody, docIdStr = previewDocId) => {
    if (!selectedId) return
    try {
      const pv = await api.tempPrint.preview(selectedId, {
        docId: docIdStr ? Number(docIdStr) : null,
        overrideBody
      })
      setPreviewData(pv)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const loadServerTab = async () => {
    setBusy(true)
    try {
      const [h, ra, ri] = await Promise.all([
        api.masterServer.health(),
        api.reportServer.invAudit({}),
        api.reportServer.invoices({})
      ])
      setMsHealth(h)
      setRsAudit(ra.items || [])
      setRsInvoices(ri.items || [])
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  useEffect(() => {
    loadTemplates(1, pageSize, q, typeFilter)
  }, [])

  useEffect(() => {
    if (tab === 'server') loadServerTab()
  }, [tab])

  const insertPlaceholder = (key) => {
    const nextBody = (form.tempPrintBody || '') + (form.tempPrintBody && !form.tempPrintBody.endsWith('\n') ? ' ' : '') + key
    setForm(prev => ({ ...prev, tempPrintBody: nextBody }))
    refreshPreview(nextBody, previewDocId)
  }

  const saveCurrentTemplate = async (e) => {
    e.preventDefault()
    if (!selectedId) return
    setBusy(true)
    try {
      const res = await api.tempPrint.update(selectedId, {
        ...form,
        IF_TempPrintName: form.iF_TempPrintName
      })
      flash(true, `Đã lưu cập nhật mẫu in '${form.iF_TempPrintNo}'.`)
      await loadTemplates(page, pageSize, q, typeFilter)
      if (res?.data) await selectTemplate(res.data)
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const createNewTemplate = async (e) => {
    e.preventDefault()
    setBusy(true)
    try {
      const res = await api.tempPrint.create({
        IF_TempPrintNo: form.iF_TempPrintNo,
        TempPrintType: form.tempPrintType,
        IF_TempPrintName: form.iF_TempPrintName,
        PaperSize: form.paperSize,
        Orientation: form.orientation,
        TempPrintBody: form.tempPrintBody,
        NNTName: form.nntName,
        NNTAddress: form.nntAddress,
        NNTPhone: form.nntPhone,
        NNTBankName: form.nntBankName,
        NNTAccNo: form.nntAccNo,
        WatermarkText: form.watermarkText,
        IsDefault: form.isDefault,
        FlagActive: form.flagActive,
        Remark: form.remark
      })
      setIsNewModal(false)
      flash(true, `Đã tạo mới mẫu in '${res.data?.iF_TempPrintNo || form.iF_TempPrintNo}'.`)
      await loadTemplates(1, pageSize, q, typeFilter)
      if (res?.data) await selectTemplate(res.data)
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const deleteTemplate = async (row) => {
    setBusy(true)
    try {
      await api.tempPrint.remove(row.id)
      flash(true, `Đã xóa mẫu in '${row.iF_TempPrintNo}'.`)
      if (selectedId === row.id) {
        setSelectedId(null)
        setPreviewData(null)
      }
      await loadTemplates(page, pageSize, q, typeFilter)
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const exportTemplates = async (kind) => {
    const expRows = rows.map(r => ({
      'Mã mẫu in': r.iF_TempPrintNo,
      'Tên mẫu in': r.iF_TempPrintName,
      'Loại chứng từ': r.tempPrintType,
      'Khổ giấy': r.paperSize,
      'Hướng in': r.orientation,
      'Mặc định': r.isDefault ? 'Mặc định' : 'Phụ',
      'Đơn vị phát hành': r.nntName || '',
      'Trạng thái': r.flagActive ? 'Hoạt động' : 'Ngưng'
    }))
    try {
      const fn = kind === 'xlsx' ? exportTableXlsx : exportTablePdf
      await fn({
        title: 'Danh mục Mẫu in Chứng từ Kho (InvF_TempPrint)',
        subtitle: `Tổng số mẫu: ${expRows.length}`,
        fileName: `MiniWMS-InvFTempPrint.${kind}`,
        rows: expRows
      })
    } catch (e) {
      flash(false, e.message)
    }
  }

  useVinaPageExport({
    title: 'Danh mục Mẫu in Chứng từ Kho (InvF_TempPrint)',
    onExportExcel: () => exportTemplates('xlsx'),
    onExportPdf: () => exportTemplates('pdf')
  }, [rows])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản lý &amp; Thiết kế Mẫu in Kho (InvF_TempPrint)</h1>
          <div className="muted">
            Thiết kế biểu mẫu phiếu nhập/xuất/chuyển/tem thùng, chèn biến dữ liệu, xem trước trực tiếp &amp; in PDF chuẩn Tiếng Việt (PdfSharpCore)
          </div>
        </div>
        <div className="row">
          <button
            type="button"
            className="btn sm"
            onClick={() => {
              setForm({ ...EMPTY_FORM, iF_TempPrintNo: `TP.${Date.now().toString().slice(-6)}` })
              setIsNewModal(true)
            }}
          >
            + Tạo Mẫu in mới
          </button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs" style={{ marginBottom: 14 }}>
        <button type="button" className={`tab-btn ${tab === 'designer' ? 'active' : ''}`} onClick={() => setTab('designer')}>
          1. Trình Thiết kế Mẫu in &amp; Live Preview ({total})
        </button>
        <button type="button" className={`tab-btn ${tab === 'server' ? 'active' : ''}`} onClick={() => setTab('server')}>
          2. MasterServer · ReportServer · Đồng bộ InvoiceTempGroup
        </button>
      </div>

      {tab === 'designer' && (
        <>
          <div className="filter-bar">
            <div className="f-item" style={{ flex: 1 }}>
              <label>Tìm mẫu in</label>
              <input
                value={q}
                onChange={e => setQ(e.target.value)}
                placeholder="Nhập mã mẫu, tên mẫu, đơn vị..."
                onKeyDown={e => e.key === 'Enter' && loadTemplates(1, pageSize, q, typeFilter)}
              />
            </div>
            <div className="f-item" style={{ minWidth: 220 }}>
              <label>Loại mẫu in</label>
              <select value={typeFilter} onChange={e => { setTypeFilter(e.target.value); loadTemplates(1, pageSize, q, e.target.value) }}>
                <option value="">-- Tất cả loại mẫu --</option>
                {types.map(t => <option key={t.tempPrintType} value={t.tempPrintType}>{t.tempPrintType} · {t.tempPrintName}</option>)}
              </select>
            </div>
            <button type="button" className="btn sm" onClick={() => loadTemplates(1, pageSize, q, typeFilter)}>Tìm kiếm</button>
            <button type="button" className="btn gray sm" onClick={() => { setQ(''); setTypeFilter(''); loadTemplates(1, pageSize, '', '') }}>Làm mới</button>
          </div>

          <div className="table-wrap" style={{ marginBottom: 14 }}>
            <table>
              <thead>
                <tr>
                  <th>Mã mẫu (IF_TempPrintNo)</th>
                  <th>Tên mẫu in</th>
                  <th>Loại chứng từ</th>
                  <th>Khổ giấy / Hướng</th>
                  <th>Mặc định</th>
                  <th>Trạng thái</th>
                  <th className="right">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {loading && <SkeletonRows cols={7} rows={4} />}
                {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Không tìm thấy mẫu in.</td></tr>}
                {!loading && rows.map(r => (
                  <tr
                    key={r.id}
                    className={`clickable ${selectedId === r.id ? 'active-row' : ''}`}
                    style={selectedId === r.id ? { background: '#f0fdfa' } : undefined}
                    onClick={() => selectTemplate(r)}
                    title="Nhấp đúp để xem chi tiết"
                    onDoubleClick={() => selectTemplate(r)}
                  >
                    <td className="mono"><b>{r.iF_TempPrintNo}</b></td>
                    <td>{r.iF_TempPrintName}</td>
                    <td><span className="pill">{r.tempPrintType}</span></td>
                    <td className="mono">{r.paperSize} · {r.orientation}</td>
                    <td>{r.isDefault ? <span className="badge success">Mặc định</span> : <span className="muted">Phụ</span>}</td>
                    <td><StatusBadge value={r.flagActive ? '1' : '0'} /></td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <div className="row" style={{ justifyContent: 'flex-end', gap: 6 }}>
                        <button type="button" className="btn xs ghost" onClick={() => api.tempPrint.downloadPdf(r.id, previewDocId ? Number(previewDocId) : null).catch(ex => flash(false, ex.message))}>
                          <Icon name="printer" size={12} /> In PDF
                        </button>
                        <button type="button" className="btn xs danger" onClick={() => deleteTemplate(r)} disabled={busy}>Xóa</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager
            page={page}
            pageSize={pageSize}
            total={total}
            onPage={p => { setPage(p); loadTemplates(p, pageSize, q, typeFilter) }}
            onPageSize={ps => { setPageSize(ps); setPage(1); loadTemplates(1, ps, q, typeFilter) }}
          />

          {selectedId && (
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, marginTop: 18 }}>
              <form onSubmit={saveCurrentTemplate} className="card" style={{ margin: 0, border: '1px solid #cbd5e1' }}>
                <div className="card-header" style={{ paddingBottom: 10 }}>
                  <div>
                    <h2 style={{ margin: 0, fontSize: 15 }}>Thiết kế Mẫu: <span className="mono">{form.iF_TempPrintNo}</span></h2>
                    <div className="muted" style={{ fontSize: 12 }}>Nhấn chip biến dữ liệu để chèn vào nội dung mẫu in</div>
                  </div>
                  <button type="submit" className="btn sm" disabled={busy}>Lưu thay đổi</button>
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10, marginBottom: 10 }}>
                  <div>
                    <label>Tên mẫu in *</label>
                    <input value={form.iF_TempPrintName} onChange={e => setForm({ ...form, iF_TempPrintName: e.target.value })} required />
                  </div>
                  <div>
                    <label>Loại chứng từ</label>
                    <select value={form.tempPrintType} onChange={e => setForm({ ...form, tempPrintType: e.target.value })}>
                      {types.map(t => <option key={t.tempPrintType} value={t.tempPrintType}>{t.tempPrintType} — {t.tempPrintName}</option>)}
                    </select>
                  </div>
                  <div>
                    <label>Khổ giấy</label>
                    <select value={form.paperSize} onChange={e => setForm({ ...form, paperSize: e.target.value })}>
                      <option value="A4">A4 (210x297mm)</option>
                      <option value="A5">A5 (148x210mm)</option>
                      <option value="A6">A6 / Tem thùng (100x70mm)</option>
                    </select>
                  </div>
                  <div>
                    <label>Hướng in</label>
                    <select value={form.orientation} onChange={e => setForm({ ...form, orientation: e.target.value })}>
                      <option value="PORTRAIT">Dọc (Portrait)</option>
                      <option value="LANDSCAPE">Ngang (Landscape)</option>
                    </select>
                  </div>
                  <div>
                    <label>Tên Đơn vị (NNTName)</label>
                    <input value={form.nntName} onChange={e => setForm({ ...form, nntName: e.target.value })} />
                  </div>
                  <div>
                    <label>Watermark (Chữ chìm)</label>
                    <input value={form.watermarkText} onChange={e => setForm({ ...form, watermarkText: e.target.value })} placeholder="VD: BAN CHINH / WMS QR" />
                  </div>
                  <div>
                    <label>Địa chỉ Đơn vị</label>
                    <input value={form.nntAddress} onChange={e => setForm({ ...form, nntAddress: e.target.value })} />
                  </div>
                  <div>
                    <label>Điện thoại</label>
                    <input value={form.nntPhone} onChange={e => setForm({ ...form, nntPhone: e.target.value })} />
                  </div>
                </div>

                <div style={{ marginBottom: 8 }}>
                  <label>Biến dữ liệu động (Click để chèn)</label>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, marginTop: 4 }}>
                    {placeholders.map(ph => (
                      <button
                        key={ph.key}
                        type="button"
                        className="pill"
                        style={{ cursor: 'pointer', border: '1px solid #0f766e', background: '#f0fdfa', color: '#0f766e' }}
                        onClick={() => insertPlaceholder(ph.key)}
                        title={ph.label}
                      >
                        {ph.key}
                      </button>
                    ))}
                  </div>
                </div>

                <div style={{ marginBottom: 10 }}>
                  <label>Nội dung biểu mẫu (TempPrintBody)</label>
                  <textarea
                    rows={8}
                    className="mono"
                    style={{ width: '100%', fontSize: 12 }}
                    value={form.tempPrintBody}
                    onChange={e => setForm({ ...form, tempPrintBody: e.target.value })}
                  />
                </div>

                <div className="row" style={{ justifyContent: 'space-between' }}>
                  <label className="row" style={{ gap: 6, margin: 0 }}>
                    <input type="checkbox" checked={form.isDefault} onChange={e => setForm({ ...form, isDefault: e.target.checked })} style={{ width: 'auto' }} />
                    <span>Đặt làm mẫu mặc định cho loại {form.tempPrintType}</span>
                  </label>
                  <button type="button" className="btn ghost sm" onClick={() => refreshPreview()}>
                    Cập nhật Xem trước
                  </button>
                </div>
              </form>

              <div className="card" style={{ margin: 0, border: '1px solid #0f766e', background: '#fafafa' }}>
                <div className="card-header" style={{ paddingBottom: 10 }}>
                  <div>
                    <h2 style={{ margin: 0, fontSize: 15 }}>Xem trước Trực tiếp (Live Preview)</h2>
                    <div className="muted" style={{ fontSize: 12 }}>Trộn dữ liệu thật từ chứng từ kho và xuất PDF PdfSharpCore</div>
                  </div>
                  <button
                    type="button"
                    className="btn sm"
                    onClick={() => api.tempPrint.downloadPdf(selectedId, previewDocId ? Number(previewDocId) : null).catch(ex => flash(false, ex.message))}
                  >
                    <Icon name="printer" size={14} /> In / Tải PDF mẫu này
                  </button>
                </div>

                <div className="row" style={{ marginBottom: 10, gap: 8 }}>
                  <div style={{ flex: 1 }}>
                    <label>Chọn chứng từ mẫu đổ dữ liệu</label>
                    <select
                      value={previewDocId}
                      onChange={e => { setPreviewDocId(e.target.value); refreshPreview(form.tempPrintBody, e.target.value) }}
                    >
                      <option value="">-- Tự chọn phiếu mới nhất --</option>
                      {docs.map(d => <option key={d.id} value={d.id}>{d.code} · {d.partnerName || d.invType || 'Chứng từ'}</option>)}
                    </select>
                  </div>
                </div>

                {previewData && (
                  <div style={{ background: '#fff', border: '1px solid #cbd5e1', borderRadius: 8, padding: 14, position: 'relative' }}>
                    {previewData.watermarkText && (
                      <div style={{ position: 'absolute', top: 10, right: 14, color: '#0f766e', opacity: 0.2, fontWeight: 800, fontSize: 18 }}>
                        {previewData.watermarkText}
                      </div>
                    )}
                    <div style={{ fontSize: 11, fontWeight: 700, color: '#0f766e' }}>{previewData.nntName}</div>
                    <div style={{ fontSize: 16, fontWeight: 700, marginTop: 2 }}>{previewData.tempPrintName}</div>
                    <div className="muted" style={{ fontSize: 12, marginBottom: 10 }}>
                      Phiếu: <b className="mono">{previewData.docCode}</b> · Ngày: {previewData.docDate} · Kho: {previewData.warehouseName} · Khổ: {previewData.paperSize}
                    </div>
                    <pre className="mono" style={{ whiteSpace: 'pre-wrap', fontSize: 12, background: '#f8fafc', padding: 10, borderRadius: 6, border: '1px solid #e2e8f0', marginBottom: 10 }}>
                      {previewData.renderedText}
                    </pre>
                    <div className="table-wrap">
                      <table>
                        <thead>
                          <tr>
                            <th>STT</th><th>Mã hàng</th><th>Tên hàng</th><th>ĐVT</th><th className="right">SL</th><th className="right">Đơn giá</th><th className="right">Thành tiền</th>
                          </tr>
                        </thead>
                        <tbody>
                          {(previewData.lines || []).map(l => (
                            <tr key={l.stt}>
                              <td>{l.stt}</td>
                              <td className="mono"><b>{l.code}</b></td>
                              <td>{l.name}</td>
                              <td>{l.uom}</td>
                              <td className="right tnum">{fmtNum(l.qty)}</td>
                              <td className="right tnum">{fmtMoney(l.unitPrice)}</td>
                              <td className="right tnum"><b>{fmtMoney(l.lineTotal)}</b></td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </div>
                )}
              </div>
            </div>
          )}
        </>
      )}

      {tab === 'server' && (
        <div style={{ display: 'grid', gap: 16 }}>
          <div className="grid-4" style={{ display: 'grid', gridTemplateColumns: 'repeat(4, minmax(0, 1fr))', gap: 12 }}>
            <div className="card" style={{ margin: 0 }}>
              <div className="muted">MasterServer Health</div>
              <div style={{ fontSize: 20, fontWeight: 700, color: '#0f766e' }}>{msHealth?.ok ? 'ONLINE' : '...'}</div>
              <div className="muted" style={{ fontSize: 12 }}>Kho: {msHealth?.warehouses ?? 0} · SP: {msHealth?.products ?? 0}</div>
            </div>
            <div className="card" style={{ margin: 0 }}>
              <div className="muted">Đại lý &amp; Modules</div>
              <div style={{ fontSize: 20, fontWeight: 700 }}>{msHealth?.dealers ?? 0} ĐL / {msHealth?.sysModules ?? 0} Mod</div>
              <div className="muted" style={{ fontSize: 12 }}>Mẫu in: {msHealth?.tempPrints ?? 0}</div>
            </div>
            <div className="card" style={{ margin: 0 }}>
              <div className="muted">Sinh số Chứng từ (MasterServer)</div>
              <div className="row" style={{ gap: 6, marginTop: 6 }}>
                <button type="button" className="btn xs" onClick={() => api.masterServer.nextSeq('IN').then(setSeqResult)}>Sinh số PN</button>
                <button type="button" className="btn xs ghost" onClick={() => api.masterServer.nextSeq('OUT').then(setSeqResult)}>Sinh số PX</button>
              </div>
              {seqResult && <div className="mono" style={{ fontSize: 12, marginTop: 4 }}><b>{seqResult.nextSeq}</b></div>}
            </div>
            <div className="card" style={{ margin: 0 }}>
              <div className="muted">InvoiceTempGroup Inventory Sync</div>
              <button
                type="button"
                className="btn sm"
                style={{ marginTop: 6 }}
                disabled={busy}
                onClick={async () => {
                  setBusy(true)
                  try {
                    const r = await api.syncInvoiceTempGroups()
                    setSyncResult(r)
                    flash(true, `Đã đồng bộ ${r.syncedGroups} nhóm mẫu hóa đơn với ${r.totalLinkedDocs} chứng từ xuất/chuyển kho!`)
                  } catch (e) { flash(false, e.message) }
                  finally { setBusy(false) }
                }}
              >
                Đồng bộ Xuất kho &amp; Hóa đơn
              </button>
              {syncResult && <div className="muted" style={{ fontSize: 12, marginTop: 4 }}>Đã liên kết {syncResult.totalLinkedDocs} chứng từ</div>}
            </div>
          </div>

          <div className="card" style={{ margin: 0 }}>
            <div className="card-header">
              <div>
                <h2 style={{ margin: 0, fontSize: 15 }}>ReportServer · Kiểm kê (InvAudit) &amp; Hóa đơn Xuất kho</h2>
                <div className="muted" style={{ fontSize: 12 }}>Dữ liệu tổng hợp trực tiếp từ ReportServerController</div>
              </div>
              <div className="row">
                <button type="button" className="btn ghost sm" onClick={() => api.reportServer.downloadPdf('INV_AUDIT').catch(e => flash(false, e.message))}>
                  In PDF Kiểm kê (ReportServer)
                </button>
                <button type="button" className="btn ghost sm" onClick={() => api.reportServer.downloadPdf('INV_OUT').catch(e => flash(false, e.message))}>
                  In PDF Tồn &amp; Xuất (ReportServer)
                </button>
              </div>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Số phiếu KK</th><th>Kho</th><th>Trạng thái</th><th className="right">Số dòng</th><th className="right">SL Chênh lệch</th><th>Người lập</th>
                  </tr>
                </thead>
                <tbody>
                  {rsAudit.slice(0, 10).map(a => (
                    <tr key={a.id}>
                      <td className="mono"><b>{a.code}</b></td>
                      <td>{a.warehouse}</td>
                      <td><StatusBadge value={a.cycleStatus || a.status} /></td>
                      <td className="right tnum">{fmtNum(a.lineCount)}</td>
                      <td className="right tnum">{fmtNum(a.totalVarianceQty)}</td>
                      <td>{a.createdBy}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="table-wrap" style={{ marginTop: 12 }}>
              <table>
                <thead>
                  <tr>
                    <th>Chứng từ kho</th><th>Số Hóa đơn</th><th>Ký hiệu</th><th>Đối tác</th><th className="right">Tổng tiền</th><th>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {rsInvoices.slice(0, 10).map((inv, idx) => (
                    <tr key={`${inv.docCode}-${idx}`}>
                      <td className="mono"><b>{inv.docCode}</b></td>
                      <td className="mono">{inv.invoiceNo}</td>
                      <td className="mono">{inv.invoiceSign}</td>
                      <td>{inv.partnerName}</td>
                      <td className="right tnum">{fmtMoney(inv.totalAfterVat)}</td>
                      <td><StatusBadge value={inv.status} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {isNewModal && (
        <Modal
          title="Tạo Mẫu in Kho mới (InvF_TempPrint)"
          onClose={() => setIsNewModal(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setIsNewModal(false)}>Hủy</button>
              <button type="submit" form="create-tp-form" className="btn" disabled={busy}>Lưu Mẫu in</button>
            </>
          }
        >
          <form id="create-tp-form" onSubmit={createNewTemplate}>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
              <div>
                <label>Mã mẫu in (IF_TempPrintNo) *</label>
                <input value={form.iF_TempPrintNo} onChange={e => setForm({ ...form, iF_TempPrintNo: e.target.value })} required />
              </div>
              <div>
                <label>Loại chứng từ *</label>
                <select value={form.tempPrintType} onChange={e => setForm({ ...form, tempPrintType: e.target.value })}>
                  {types.map(t => <option key={t.tempPrintType} value={t.tempPrintType}>{t.tempPrintType} — {t.tempPrintName}</option>)}
                </select>
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Tên mẫu in *</label>
                <input value={form.iF_TempPrintName} onChange={e => setForm({ ...form, iF_TempPrintName: e.target.value })} required placeholder="VD: Phiếu Xuất Kho Chi Nhánh A5" />
              </div>
              <div>
                <label>Khổ giấy</label>
                <select value={form.paperSize} onChange={e => setForm({ ...form, paperSize: e.target.value })}>
                  <option value="A4">A4</option>
                  <option value="A5">A5</option>
                  <option value="A6">A6 / Tem thùng</option>
                </select>
              </div>
              <div>
                <label>Hướng in</label>
                <select value={form.orientation} onChange={e => setForm({ ...form, orientation: e.target.value })}>
                  <option value="PORTRAIT">Dọc (Portrait)</option>
                  <option value="LANDSCAPE">Ngang (Landscape)</option>
                </select>
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Nội dung mẫu</label>
                <textarea rows={5} className="mono" value={form.tempPrintBody} onChange={e => setForm({ ...form, tempPrintBody: e.target.value })} style={{ width: '100%', fontSize: 12 }} />
              </div>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
