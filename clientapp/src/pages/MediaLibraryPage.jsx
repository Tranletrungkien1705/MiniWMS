/**
 * MediaLibraryPage.jsx — Thư viện Tệp, Hình ảnh & Chứng từ Kho.
 */
import React, { useEffect, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx, fmtDateTime } from '../api'
import { DetailDrawer, Flash, Modal, Pager } from '../components/UiKit'
import { Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Định dạng kích thước tệp tin dễ đọc (B / KB / MB).
 * @param {number} bytes Số byte của tệp
 * @returns {string}
 */
function fmtSize(bytes) {
  const n = Number(bytes) || 0
  if (n < 1024) return `${n} B`
  if (n < 1024 * 1024) return `${(n / 1024).toFixed(1)} KB`
  return `${(n / (1024 * 1024)).toFixed(2)} MB`
}

/**
 * Modal chọn 1 hoặc nhiều tệp chứng từ từ Thư viện Tài liệu.
 * @param {{ open: boolean, multi?: boolean, defaultFolder?: string, onClose: ()=>void, onSelect: (files: any[])=>void }} props
 * @returns {JSX.Element|null}
 */
export function MediaPickerModal({ open, multi = false, defaultFolder = 'ALL', onClose, onSelect }) {
  const [folders, setFolders] = useState([])
  const [folder, setFolder] = useState(defaultFolder)
  const [q, setQ] = useState('')
  const [rows, setRows] = useState([])
  const [picked, setPicked] = useState({})
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')

  const load = async (f = folder, kw = q) => {
    setLoading(true); setErr('')
    try {
      const [fd, list] = await Promise.all([
        api.mediaFolders(),
        api.mediaList({ Folder: f === 'ALL' ? '' : f, Q: kw, Page: 1, PageSize: 50 })
      ])
      setFolders(fd.items || [])
      setRows(list.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    if (open) { setPicked({}); load(folder, q) }
  }, [open, folder])

  if (!open) return null

  const toggle = (row) => setPicked(p => ({ ...p, [row.id]: p[row.id] ? null : row }))
  const confirmMulti = () => {
    const sel = Object.values(picked).filter(Boolean)
    if (sel.length === 0) return setErr('Vui lòng chọn ít nhất 1 tệp chứng từ.')
    onSelect(sel)
    onClose()
  }

  return (
    <Modal
      title={`Chọn Tài liệu / Ảnh Kho (${multi ? 'Chọn nhiều' : 'Chọn 1'})`}
      size="wide"
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          {multi && (
            <button type="button" className="btn" onClick={confirmMulti}>
              Chọn {Object.values(picked).filter(Boolean).length} tệp
            </button>
          )}
        </>
      }
    >
      <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />
      <div className="filter-bar">
        <div className="f-item">
          <label>Thư mục</label>
          <select value={folder} onChange={e => setFolder(e.target.value)}>
            <option value="ALL">Tất cả thư mục</option>
            {folders.map(f => <option key={f.folder} value={f.folder}>{f.folder} ({f.count})</option>)}
          </select>
        </div>
        <div className="f-item">
          <label>Từ khóa</label>
          <input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(folder, q)} placeholder="Tên tệp hoặc mã chứng từ..." />
        </div>
        <button type="button" className="btn sm" onClick={() => load(folder, q)}>Tìm kiếm</button>
      </div>
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              {multi && <th style={{ width: 36 }}></th>}
              <th>Thư mục</th>
              <th>Tên tệp</th>
              <th>Tham chiếu</th>
              <th className="right">Dung lượng</th>
              <th style={{ width: 90 }}>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={multi ? 6 : 5} rows={4} />}
            {!loading && rows.length === 0 && <tr><td colSpan={multi ? 6 : 5} className="center muted" style={{ padding: 20 }}>Không có tệp phù hợp.</td></tr>}
            {!loading && rows.map(r => (
              <tr key={r.id}>
                {multi && (
                  <td className="center">
                    <input type="checkbox" checked={Boolean(picked[r.id])} onChange={() => toggle(r)} />
                  </td>
                )}
                <td><span className="pill">{r.folder}</span></td>
                <td><b>{r.fileName}</b><div className="muted" style={{ fontSize: 11.5 }}>{r.remark || '—'}</div></td>
                <td className="mono">{r.refCode || '—'}</td>
                <td className="right tnum">{fmtSize(r.sizeBytes)}</td>
                <td>
                  {!multi ? (
                    <button type="button" className="btn xs" onClick={() => { onSelect([r]); onClose() }}>Chọn</button>
                  ) : (
                    <a className="btn ghost xs" href={r.urlPath} target="_blank" rel="noreferrer">Xem</a>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

/**
 * Trang quản lý Thư viện Tệp, Hình ảnh & Chứng từ Kho.
 * @returns {JSX.Element}
 */
export default function MediaLibraryPage() {
  const [folders, setFolders] = useState([])
  const [activeFolder, setActiveFolder] = useState('ALL')
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [preview, setPreview] = useState(null)
  const [showUpload, setShowUpload] = useState(false)
  const [showPickerDemo, setShowPickerDemo] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = activeFolder, kw = q, pg = page, ps = pageSize) => {
    setLoading(true)
    try {
      const [fd, list] = await Promise.all([
        api.mediaFolders(),
        api.mediaList({ Folder: f === 'ALL' ? '' : f, Q: kw, Page: pg, PageSize: ps })
      ])
      setFolders(fd.items || [])
      setRows(list.items || [])
      setTotal(list.total || 0)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(activeFolder, q, page, pageSize) }, [activeFolder, page, pageSize])

  const mediaExportRows = rows.map(r => ({
    'Tên tệp tài liệu': r.fileName || '',
    'Thư mục': r.folder || '',
    'Loại đối tượng': r.refEntity || '—',
    'Tham chiếu': r.refCode || '—',
    'Định dạng': r.contentType || '',
    'Dung lượng': fmtSize(r.sizeBytes),
    'Người tải': r.createdBy || '—',
    'Ngày tải': fmtDateTime(r.createdAt),
    'Ghi chú': r.remark || ''
  }))

  useVinaPageExport({
    title: 'Thư viện Chứng từ & Tài liệu Kho',
    onExportExcel: () => exportTableXlsx({
      title: 'Thư viện Chứng từ & Tài liệu Kho',
      subtitle: `Thư mục: ${activeFolder} · Số tệp: ${rows.length}`,
      fileName: 'thu-vien-chung-tu-kho.xlsx',
      columns: ['Tên tệp tài liệu', 'Thư mục', 'Loại đối tượng', 'Tham chiếu', 'Định dạng', 'Dung lượng', 'Người tải', 'Ngày tải', 'Ghi chú'],
      rows: mediaExportRows
    }),
    onExportPdf: () => exportTablePdf({
      title: 'Thư viện Chứng từ & Tài liệu Kho',
      subtitle: `Thư mục: ${activeFolder} · Số tệp: ${rows.length}`,
      fileName: 'thu-vien-chung-tu-kho.pdf',
      columns: ['Tên tệp tài liệu', 'Thư mục', 'Loại đối tượng', 'Tham chiếu', 'Định dạng', 'Dung lượng', 'Người tải', 'Ngày tải', 'Ghi chú'],
      rows: mediaExportRows
    })
  }, [rows, activeFolder])

  const remove = async (row) => {
    if (!window.confirm(`Xóa tệp '${row.fileName}' khỏi thư viện?`)) return
    try {
      const r = await api.mediaDelete(row.id)
      flash(true, r?.msg || 'Đã xóa tệp.')
      load(activeFolder, q, page)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Thư viện Chứng từ &amp; Tài liệu Kho</h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Lưu trữ biên bản giao nhận, chứng nhận chất lượng phụ tùng, ảnh kiểm hàng &amp; hợp đồng NCC tập trung
            </div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => setShowPickerDemo(true)}>
              <Icon name="search" size={14} /> Mở Popup chọn nhiều tệp
            </button>
            <button className="btn sm" onClick={() => setShowUpload(true)}>
              + Tải lên / Đăng ký tệp
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div style={{ display: 'grid', gridTemplateColumns: '230px 1fr', gap: 16, alignItems: 'start' }}>
          <div style={{ border: '1px solid var(--border)', borderRadius: 10, padding: 10, background: 'var(--surface-subtle)' }}>
            <div style={{ fontSize: 11, fontWeight: 700, textTransform: 'uppercase', color: 'var(--text-muted)', marginBottom: 8 }}>
              Cây thư mục chứng từ
            </div>
            <button
              type="button"
              onClick={() => { setActiveFolder('ALL'); setPage(1) }}
              className={`btn xs ${activeFolder === 'ALL' ? '' : 'ghost'}`}
              style={{ width: '100%', justifyContent: 'space-between', marginBottom: 4 }}
            >
              <span><Icon name="folder" size={13} /> Tất cả thư mục</span>
              <span>{folders.reduce((s, f) => s + f.count, 0)}</span>
            </button>
            {folders.map(f => (
              <button
                key={f.folder}
                type="button"
                onClick={() => { setActiveFolder(f.folder); setPage(1) }}
                className={`btn xs ${activeFolder === f.folder ? '' : 'ghost'}`}
                style={{ width: '100%', justifyContent: 'space-between', marginBottom: 4 }}
              >
                <span><Icon name="folder" size={13} /> {f.folder}</span>
                <span>{f.count}</span>
              </button>
            ))}
          </div>

          <div>
            <div className="filter-bar">
              <div className="f-item">
                <label>Tìm kiếm tên tệp / mã chứng từ</label>
                <input value={q} onChange={e => setQ(e.target.value)}
                  onKeyDown={e => e.key === 'Enter' && load(activeFolder, q, 1)}
                  placeholder="Biên bản, PN260801, PT-LOC-DAU..." />
              </div>
              <button className="btn sm" onClick={() => { setPage(1); load(activeFolder, q, 1) }}>Tìm kiếm</button>
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Tên tệp tài liệu</th>
                    <th>Thư mục</th>
                    <th>Tham chiếu</th>
                    <th className="right">Dung lượng</th>
                    <th>Ngày tải</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {loading && <SkeletonRows cols={6} rows={5} />}
                  {!loading && rows.length === 0 && (
                    <tr><td colSpan={6} className="center muted" style={{ padding: 24 }}>Chưa có tài liệu nào trong thư mục này.</td></tr>
                  )}
                  {!loading && rows.map(r => (
                    <tr key={r.id} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => setPreview(r)} onDoubleClick={() => setPreview(r)}>
                      <td>
                        <b>{r.fileName}</b>
                        <div className="muted" style={{ fontSize: 11.5 }}>{r.remark || r.contentType}</div>
                      </td>
                      <td><span className="pill">{r.folder}</span></td>
                      <td className="mono">{r.refEntity ? `${r.refEntity}: ` : ''}{r.refCode || '—'}</td>
                      <td className="right tnum">{fmtSize(r.sizeBytes)}</td>
                      <td>{fmtDateTime(r.createdAt)}</td>
                      <td onClick={e => e.stopPropagation()}>
                        <div className="row" style={{ gap: 4 }}>
                          <button type="button" className="btn ghost xs" onClick={() => setPreview(r)}>Xem</button>
                          <a className="btn ghost xs" href={r.urlPath} target="_blank" rel="noreferrer">Tải</a>
                          <button type="button" className="btn danger xs" onClick={() => remove(r)}>Xóa</button>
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
              onPage={setPage}
              onPageSize={ps => { setPageSize(ps); setPage(1) }}
            />
          </div>
        </div>
      </div>

      {showUpload && (
        <MediaUploadModal
          defaultFolder={activeFolder === 'ALL' ? '/ChungTuKho' : activeFolder}
          onClose={() => setShowUpload(false)}
          onUploaded={(res) => {
            setShowUpload(false)
            flash(true, `Đã lưu tài liệu '${res?.data?.fileName || ''}' thành công!`)
            load(activeFolder, q, 1)
          }}
        />
      )}

      {preview && (
        <DetailDrawer
          title={`Xem trước tài liệu — ${preview.fileName}`}
          subtitle={preview.folder}
          size="narrow"
          onClose={() => setPreview(null)}
          footer={
            <>
              <a className="btn sm" href={preview.urlPath} target="_blank" rel="noreferrer">Mở tệp trong tab mới</a>
              <button type="button" className="btn danger sm" onClick={() => { const p = preview; setPreview(null); remove(p) }}>Xóa tệp</button>
              <button type="button" className="btn gray sm" onClick={() => setPreview(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Thư mục</span><span className="v">{preview.folder}</span></div>
            <div className="dl-item"><span className="k">Định dạng</span><span className="v mono">{preview.contentType}</span></div>
            <div className="dl-item"><span className="k">Tham chiếu</span><span className="v mono">{preview.refCode || '—'}</span></div>
            <div className="dl-item"><span className="k">Người tải</span><span className="v">{preview.createdBy || '—'}</span></div>
          </div>
          <div style={{ border: '1px solid var(--border)', borderRadius: 10, padding: 10, background: '#f8fafc', textAlign: 'center' }}>
            {String(preview.contentType || '').startsWith('image/') || preview.urlPath.endsWith('/download') ? (
              <img src={preview.urlPath} alt={preview.fileName} style={{ maxWidth: '100%', maxHeight: 380, borderRadius: 8 }} />
            ) : (
              <a href={preview.urlPath} target="_blank" rel="noreferrer" className="btn">Tải xuống tài liệu</a>
            )}
          </div>
        </DetailDrawer>
      )}

      <MediaPickerModal
        open={showPickerDemo}
        multi
        onClose={() => setShowPickerDemo(false)}
        onSelect={(files) => flash(true, `Đã chọn ${files.length} tệp: ${files.map(f => f.fileName).join(', ')}`)}
      />
    </div>
  )
}

function MediaUploadModal({ defaultFolder, onClose, onUploaded }) {
  const [folder, setFolder] = useState(defaultFolder || '/ChungTuKho')
  const [fileObj, setFileObj] = useState(null)
  const [fileName, setFileName] = useState('')
  const [refEntity, setRefEntity] = useState('StockDoc')
  const [refCode, setRefCode] = useState('')
  const [remark, setRemark] = useState('')
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    setSaving(true)
    try {
      let res
      if (fileObj) {
        const fd = new FormData()
        fd.append('file', fileObj)
        fd.append('folder', folder)
        fd.append('refEntity', refEntity)
        fd.append('refCode', refCode)
        fd.append('remark', remark)
        res = await api.mediaUpload(fd)
      } else {
        if (!fileName.trim()) { setSaving(false); return setErr('Vui lòng chọn tệp từ máy hoặc nhập tên tệp.') }
        res = await api.mediaCreate({
          folder,
          fileName: fileName.trim(),
          contentType: 'application/pdf',
          sizeBytes: 120_000,
          refEntity,
          refCode,
          remark
        })
      }
      onUploaded(res)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tải lên Tài liệu / Chứng từ Kho"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="media-upload-form" className="btn" disabled={saving}>
            {saving ? 'Đang tải...' : 'Lưu tài liệu'}
          </button>
        </>
      }
    >
      <form id="media-upload-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div style={{ marginBottom: 12 }}>
          <label>Chọn tệp từ máy tính (tối đa 5MB)</label>
          <input type="file" onChange={e => { const f = e.target.files?.[0]; setFileObj(f || null); if (f && !fileName) setFileName(f.name) }} />
        </div>
        <div className="form-grid">
          <div>
            <label>Hoặc nhập tên tệp đăng ký *</label>
            <input value={fileName} onChange={e => setFileName(e.target.value)} placeholder="Bien_Ban_Kiem_Kho.pdf" />
          </div>
          <div>
            <label>Thư mục lưu trữ</label>
            <select value={folder} onChange={e => setFolder(e.target.value)}>
              <option value="/ChungTuKho">/ChungTuKho</option>
              <option value="/AnhPhuTung">/AnhPhuTung</option>
              <option value="/BienBanKiemKe">/BienBanKiemKe</option>
              <option value="/HopDongNCC">/HopDongNCC</option>
            </select>
          </div>
          <div>
            <label>Loại tham chiếu</label>
            <select value={refEntity} onChange={e => setRefEntity(e.target.value)}>
              <option value="StockDoc">Phiếu Nhập / Xuất (StockDoc)</option>
              <option value="MstProduct">Hàng hóa (MstProduct)</option>
              <option value="InvAudit">Kiểm kê (InvAudit)</option>
              <option value="MstCustomer">Đối tác (MstCustomer)</option>
            </select>
          </div>
          <div>
            <label>Mã tham chiếu</label>
            <input value={refCode} onChange={e => setRefCode(e.target.value)} placeholder="PN260801-001" />
          </div>
        </div>
        <div style={{ marginTop: 10 }}>
          <label>Ghi chú tài liệu</label>
          <input value={remark} onChange={e => setRemark(e.target.value)} placeholder="Mô tả nội dung chứng từ..." />
        </div>
      </form>
    </Modal>
  )
}
