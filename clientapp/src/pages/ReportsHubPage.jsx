/**
 * ReportsHubPage.jsx — Trung tâm 25 Báo cáo Quản trị Kho.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, extractList, fmtNum } from '../api'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { DetailDrawer, Flash, Pager, PickerField, formatFieldLabel } from '../components/UiKit'
import { Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const VI_STATUS = {
  DRAFT: 'Nháp', POSTED: 'Đã ghi sổ', APPROVED: 'Đã duyệt', CANCELLED: 'Đã hủy', CANCELED: 'Đã hủy', PENDING: 'Chờ xử lý'
}

const VI_LABELS = {
  id: 'Mã định danh', code: 'Mã', name: 'Tên', status: 'Trạng thái', remark: 'Ghi chú', note: 'Ghi chú',
  productId: 'Mã hàng hóa (ID)', productCode: 'Mã hàng', productName: 'Tên hàng', productLotNo: 'Số lô', lotNo: 'Số lô',
  warehouseId: 'Mã kho (ID)', warehouseCode: 'Mã kho', warehouseName: 'Tên kho',
  invCode: 'Mã kho vật tư', invCodes: 'Mã kho vật tư', invName: 'Tên kho vật tư',
  binCode: 'Mã kệ', binName: 'Tên kệ', unitName: 'Đơn vị tính', unit: 'Đơn vị tính', uom: 'Đơn vị tính',
  qty: 'Số lượng', quantity: 'Số lượng', qtyIn: 'Số lượng nhập', qtyOut: 'Số lượng xuất', qtyReserved: 'Số lượng giữ chỗ',
  qtyOnHand: 'Tồn thực tế', qtyAvailable: 'Tồn khả dụng', openingQty: 'Tồn đầu kỳ', closingQty: 'Tồn cuối kỳ',
  beginQty: 'Tồn đầu kỳ', endQty: 'Tồn cuối kỳ', stockQty: 'Số lượng tồn', minStock: 'Tồn tối thiểu', maxStock: 'Tồn tối đa',
  price: 'Đơn giá', unitPrice: 'Đơn giá', amount: 'Thành tiền', totalAmount: 'Tổng tiền', totalQty: 'Tổng số lượng',
  totalOrders: 'Tổng số đơn', value: 'Giá trị', stockValue: 'Giá trị tồn', cost: 'Giá vốn',
  expiredDate: 'Hạn sử dụng', expiryDate: 'Hạn sử dụng', daysToExpiry: 'Số ngày còn hạn', mfgDate: 'Ngày sản xuất',
  createdDate: 'Ngày tạo', createdAt: 'Ngày tạo', createdBy: 'Người tạo', updatedDate: 'Ngày cập nhật', updatedBy: 'Người cập nhật',
  docNo: 'Số chứng từ', docDate: 'Ngày chứng từ', docType: 'Loại chứng từ', orderNo: 'Số đơn hàng', refNo: 'Số tham chiếu', refType: 'Loại tham chiếu',
  customerCode: 'Mã khách hàng', customerName: 'Tên khách hàng', supplierCode: 'Mã nhà cung cấp', supplierName: 'Tên nhà cung cấp',
  fromDate: 'Từ ngày', toDate: 'Đến ngày', categoryName: 'Nhóm hàng', groupName: 'Nhóm hàng',
  carrierName: 'Đơn vị vận chuyển', trackingNo: 'Mã vận đơn', waveNo: 'Số phiếu lấy hàng gộp', pickedQty: 'Số lượng đã lấy',
  podSignedBy: 'Người xác nhận đã giao hàng', agingDays: 'Số ngày tồn', ageDays: 'Số ngày tồn', turnover: 'Vòng quay tồn kho',
  abcClass: 'Phân loại ABC', xyzClass: 'Phân loại XYZ', variance: 'Chênh lệch', varianceQty: 'Số lượng chênh lệch',
  systemQty: 'Tồn sổ sách', countedQty: 'Tồn kiểm đếm', actualQty: 'Tồn thực tế'
}

function viLabel(key = '') {
  if (VI_LABELS[key]) return VI_LABELS[key]
  const lower = Object.keys(VI_LABELS).find(k => k.toLowerCase() === String(key).toLowerCase())
  if (lower) return VI_LABELS[lower]
  return formatFieldLabel(key)
}

function viValue(v) {
  if (typeof v === 'string' && VI_STATUS[v.toUpperCase()]) return VI_STATUS[v.toUpperCase()]
  return v
}

function detectRptPicker(name = '') {
  const n = name.toLowerCase()
  if (n === 'invcodes' || n === 'invcode') return 'mstInventory'
  if (n === 'productcode' || n === 'productcodeuser') return 'product'
  return null
}

/**
 * Trang Trung tâm Báo cáo Quản trị Kho.
 * @returns {JSX.Element}
 */
export default function ReportsHubPage() {
  const [search, setSearch] = useState('')
  const [selectedId, setSelectedId] = useState(REPORTS_CATALOG[0]?.id || '')
  const [filters, setFilters] = useState({})
  const [result, setResult] = useState(null)
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')
  const [selectedRow, setSelectedRow] = useState(null)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)

  const filteredList = useMemo(() => {
    const q = search.trim().toLowerCase()
    return REPORTS_CATALOG.filter(r => {
      if (!q) return true
      return r.code.toLowerCase().includes(q) || r.title.toLowerCase().includes(q) || r.path.toLowerCase().includes(q)
    })
  }, [search])

  const active = useMemo(() => REPORTS_CATALOG.find(r => r.id === selectedId) || filteredList[0], [selectedId, filteredList])

  const runReport = async (rpt = active, flt = filters) => {
    if (!rpt) return
    setLoading(true); setErr('')
    try {
      const data = await api.report(rpt.path, flt)
      setResult(data)
    } catch (e) { setErr(e.message); setResult(null) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    setFilters({}); setResult(null); setErr(''); setPage(1)
    if (active) runReport(active, {})
  }, [active?.id])

  const rows = useMemo(() => {
    if (!result) return []
    const ext = extractList(result)
    if (ext.items.length > 0) return ext.items
    if (Array.isArray(result?.paged?.items)) return result.paged.items
    if (typeof result === 'object') {
      for (const k of Object.keys(result)) {
        if (Array.isArray(result[k])) return result[k]
      }
    }
    return []
  }, [result])

  const cols = useMemo(() => {
    if (rows.length === 0) return []
    return Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
  }, [rows])

  const pagedRows = useMemo(
    () => rows.slice((page - 1) * pageSize, page * pageSize),
    [rows, page, pageSize]
  )

  // Cột & dòng đã Việt hóa tiêu đề dùng cho xuất Excel/PDF/CSV
  const viCols = useMemo(() => cols.map(viLabel), [cols])
  const viRows = useMemo(
    () => rows.map(r => Object.fromEntries(cols.map(c => [viLabel(c), viValue(r[c])]))),
    [rows, cols]
  )

  useVinaPageExport(
    active
      ? {
          title: active.title,
          onExportExcel: () => exportTableXlsx({
            title: active.title,
            subtitle: `Mã báo cáo: ${active.code} · Tổng dòng: ${rows.length}`,
            fileName: `${active.id}.xlsx`,
            columns: viCols,
            rows: viRows
          }),
          onExportPdf: () => exportTablePdf({
            title: active.title,
            subtitle: `Mã báo cáo: ${active.code} · Tổng dòng: ${rows.length}`,
            fileName: `${active.id}.pdf`,
            columns: viCols,
            rows: viRows
          })
        }
      : null,
    [active?.id, viCols, viRows]
  )

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '305px 1fr', gap: 16, alignItems: 'start' }}>
      <div className="card" style={{ padding: 12, position: 'sticky', top: 72, maxHeight: 'calc(100vh - 94px)', display: 'flex', flexDirection: 'column' }}>
        <h2 className="card-title" style={{ marginBottom: 8 }}>Báo cáo Quản trị ({filteredList.length})</h2>
        <input
          placeholder="Tìm tên hoặc mã báo cáo..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          style={{ marginBottom: 8 }}
        />
        <div style={{ overflowY: 'auto', flex: 1, display: 'flex', flexDirection: 'column', gap: 3 }}>
          {filteredList.map(r => (
            <button
              key={r.id}
              type="button"
              onClick={() => setSelectedId(r.id)}
              style={{
                textAlign: 'left', padding: '7px 9px', borderRadius: 7, border: '1px solid',
                borderColor: active?.id === r.id ? 'var(--brand-border)' : 'transparent',
                background: active?.id === r.id ? 'var(--brand-soft)' : 'transparent',
                cursor: 'pointer'
              }}
            >
              <div className="mono" style={{ fontWeight: 700, fontSize: 12, color: active?.id === r.id ? 'var(--brand)' : 'var(--text)' }}>{r.code}</div>
              <div className="muted" style={{ fontSize: 11.5, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{r.title}</div>
            </button>
          ))}
        </div>
      </div>

      <div>
        {active && (
          <div className="card">
            <div className="card-header">
              <div>
                <h1 className="card-title">{active.title} <span className="pill">{active.category || active.code}</span></h1>
                <div className="muted" style={{ marginTop: 4 }}>
                  Mã báo cáo: <span className="mono">{active.code}</span> · Dữ liệu thời gian thực · Tổng số dòng kết quả: <b>{fmtNum(rows.length)}</b>
                </div>
              </div>
              <div className="row no-print">
                <button className="btn sm" onClick={() => runReport(active, filters)}>Chạy báo cáo</button>
                <button className="btn ghost sm" onClick={() => window.print()}><Icon name="printer" size={14} /> In báo cáo</button>
                {rows.length > 0 && (
                  <button className="btn ghost sm" onClick={() => exportRowsToCsv(`${active.id}.csv`, rows, cols)}>Xuất CSV</button>
                )}
              </div>
            </div>

            {active.filters.length > 0 && (
              <div className="filter-bar no-print">
                {active.filters.map(f => {
                  const pk = detectRptPicker(f.name)
                  if (pk) {
                    return (
                      <div className="f-item" key={f.name} style={{ minWidth: 195 }}>
                        <PickerField label={f.label} type={pk} value={filters[f.name] || ''}
                          onChange={v => setFilters(p => ({ ...p, [f.name]: v }))} />
                      </div>
                    )
                  }
                  return (
                    <div className="f-item" key={f.name}>
                      <label>{f.label}</label>
                      <input
                        type={f.type === 'date' ? 'date' : f.type === 'number' ? 'number' : 'text'}
                        value={filters[f.name] || ''}
                        onChange={e => setFilters(p => ({ ...p, [f.name]: e.target.value }))}
                      />
                    </div>
                  )
                })}
              </div>
            )}

            <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    {cols.length > 0 ? cols.map(c => <th key={c}>{formatFieldLabel(c)}</th>) : <th>Kết quả</th>}
                  </tr>
                </thead>
                <tbody>
                  {loading && <SkeletonRows cols={Math.max(1, cols.length || 5)} rows={5} />}
                  {!loading && rows.length === 0 && (
                    <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 24 }}>Không có dữ liệu phù hợp bộ lọc.</td></tr>
                  )}
                  {!loading && pagedRows.map((row, i) => (
                    <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onClick={() => setSelectedRow(row)} onDoubleClick={() => setSelectedRow(row)}>
                      {cols.map(c => {
                        const v = row[c]
                        return <td key={c}>{v === null || v === undefined ? '—' : String(v)}</td>
                      })}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={rows.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
          </div>
        )}
      </div>

      {selectedRow && (
        <DetailDrawer
          title={`Chi tiết dòng báo cáo — ${active?.title || ''}`}
          subtitle={active ? `Mã báo cáo: ${active.code}` : ''}
          size="narrow"
          onClose={() => setSelectedRow(null)}
          footer={
            <>
              <button type="button" className="btn ghost" onClick={() => window.print()}>
                <Icon name="printer" size={14} /> In báo cáo
              </button>
              <button type="button" className="btn gray" onClick={() => setSelectedRow(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            {Object.entries(selectedRow).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{formatFieldLabel(k)}</span>
                <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
              </div>
            ))}
          </div>
        </DetailDrawer>
      )}
    </div>
  )
}
