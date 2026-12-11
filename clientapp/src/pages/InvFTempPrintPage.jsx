import React, { useEffect, useMemo, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const DEFAULT_DOC_TYPES = [
  { code: 'PNK', tempPrintType: 'PHIEU_NHAP', label: 'Phiếu nhập kho (PNK)', defaultPaperSize: 'A4' },
  { code: 'PXK', tempPrintType: 'PHIEU_XUAT', label: 'Phiếu xuất kho (PXK)', defaultPaperSize: 'A4' },
  { code: 'PKK', tempPrintType: 'PHIEU_KIEM_KE', label: 'Phiếu kiểm kê kho (PKK)', defaultPaperSize: 'A4' },
  { code: 'TEM_BIN', tempPrintType: 'TEM_BIN', label: 'Tem vị trí bin / kệ hàng (TEM_BIN)', defaultPaperSize: 'Label100x50' },
  { code: 'DCK', tempPrintType: 'PHIEU_CHUYEN', label: 'Lệnh điều chuyển nội bộ (DCK)', defaultPaperSize: 'A4' },
  { code: 'TEM_THUNG', tempPrintType: 'TEM_THUNG', label: 'Tem thùng / Pallet QR', defaultPaperSize: 'A6' }
]

const DEFAULT_PAPER_SIZES = [
  { code: 'A4', label: 'A4 (210 × 297 mm)' },
  { code: 'A5', label: 'A5 (148 × 210 mm)' },
  { code: 'Thermal80', label: 'In nhiệt 80mm (Thermal80)' },
  { code: 'Label100x50', label: 'Tem nhãn 100 × 50 mm (Label100x50)' },
  { code: 'A6', label: 'A6 / Tem thùng (105 × 148 mm)' }
]

const FALLBACK_COLUMNS_BY_TYPE = {
  PNK: [
    { key: 'stt', label: 'STT' },
    { key: 'code', label: 'Mã hàng' },
    { key: 'name', label: 'Tên hàng hóa' },
    { key: 'uom', label: 'ĐVT' },
    { key: 'lotNo', label: 'Số lô / HSD' },
    { key: 'binCode', label: 'Vị trí Bin' },
    { key: 'qty', label: 'Số lượng' },
    { key: 'unitPrice', label: 'Đơn giá' },
    { key: 'lineTotal', label: 'Thành tiền' },
    { key: 'note', label: 'Ghi chú' }
  ],
  PXK: [
    { key: 'stt', label: 'STT' },
    { key: 'code', label: 'Mã hàng' },
    { key: 'name', label: 'Tên hàng hóa' },
    { key: 'uom', label: 'ĐVT' },
    { key: 'lotNo', label: 'Số lô FEFO' },
    { key: 'binCode', label: 'Vị trí Bin lấy' },
    { key: 'qty', label: 'SL Xuất' },
    { key: 'unitPrice', label: 'Đơn giá' },
    { key: 'lineTotal', label: 'Thành tiền' },
    { key: 'note', label: 'Ghi chú' }
  ],
  PKK: [
    { key: 'stt', label: 'STT' },
    { key: 'code', label: 'Mã hàng' },
    { key: 'name', label: 'Tên hàng hóa' },
    { key: 'uom', label: 'ĐVT' },
    { key: 'binCode', label: 'Vị trí Bin' },
    { key: 'bookQty', label: 'Tồn sổ sách' },
    { key: 'actualQty', label: 'Thực kiểm' },
    { key: 'varianceQty', label: 'Chênh lệch' },
    { key: 'note', label: 'Nguyên nhân / Ghi chú' }
  ],
  TEM_BIN: [
    { key: 'binCode', label: 'Mã vị trí Bin' },
    { key: 'zone', label: 'Khu vực (Zone)' },
    { key: 'aisleRack', label: 'Dãy / Kệ / Tầng' },
    { key: 'capacity', label: 'Tải trọng / Sức chứa' },
    { key: 'skuAssigned', label: 'SKU đang lưu trữ' },
    { key: 'qrCode', label: 'Mã QR / Barcode' }
  ]
}

const SAMPLE_PREVIEW_ROWS = {
  TEM_BIN: [
    { binCode: 'A01-R01-L01', zone: 'Zone A - Hàng nhanh', aisleRack: 'Dãy 01 / Kệ 01 / Tầng 01', capacity: '500 kg / 40 kiện', skuAssigned: 'PT-LOC-DAU · Lọc dầu động cơ', qrCode: 'QR:BIN:A01-R01-L01' },
    { binCode: 'A01-R02-L03', zone: 'Zone A - Phanh & Gầm', aisleRack: 'Dãy 01 / Kệ 02 / Tầng 03', capacity: '600 kg / 30 bộ', skuAssigned: 'PT-MA-PHANH-TR · Má phanh trước', qrCode: 'QR:BIN:A01-R02-L03' },
    { binCode: 'B02-R01-L02', zone: 'Zone B - Điện & Đèn', aisleRack: 'Dãy 02 / Kệ 01 / Tầng 02', capacity: '350 kg / 50 hộp', skuAssigned: 'PT-BUGI-IR · Bugi Iridium', qrCode: 'QR:BIN:B02-R01-L02' }
  ],
  PKK: [
    { stt: '1', code: 'PT-LOC-DAU', name: 'Lọc dầu động cơ', uom: 'cái', binCode: 'A01-R01-L01', bookQty: '120', actualQty: '120', varianceQty: '0', note: 'Khớp tồn' },
    { stt: '2', code: 'PT-MA-PHANH-TR', name: 'Má phanh trước', uom: 'bộ', binCode: 'A01-R02-L03', bookQty: '45', actualQty: '44', varianceQty: '-1', note: 'Thiếu 1 bộ' }
  ],
  DEFAULT: [
    { stt: '1', code: 'PT-LOC-DAU', name: 'Lọc dầu động cơ', uom: 'cái', lotNo: 'LOT-202608-01', binCode: 'A01-R01-L01', qty: '15', unitPrice: '150.000', lineTotal: '2.250.000', note: 'Đạt KCS' },
    { stt: '2', code: 'PT-MA-PHANH-TR', name: 'Má phanh trước', uom: 'bộ', lotNo: 'LOT-202608-02', binCode: 'A01-R02-L03', qty: '10', unitPrice: '420.000', lineTotal: '4.200.000', note: 'Đạt KCS' }
  ]
}

function defaultColumnsFor(docType) {
  if (docType === 'PKK') return ['stt', 'code', 'name', 'uom', 'binCode', 'bookQty', 'actualQty', 'varianceQty', 'note']
  if (docType === 'TEM_BIN') return ['binCode', 'zone', 'aisleRack', 'capacity', 'skuAssigned', 'qrCode']
  return ['stt', 'code', 'name', 'uom', 'lotNo', 'binCode', 'qty', 'unitPrice', 'lineTotal']
}

function defaultTitleFor(docType) {
  switch (docType) {
    case 'PNK': return 'PHIẾU NHẬP KHO (MẪU 01-VT)'
    case 'PXK': return 'PHIẾU XUẤT KHO (MẪU 02-VT)'
    case 'PKK': return 'PHIẾU KIỂM KÊ HÀNG TỒN KHO'
    case 'TEM_BIN': return 'TEM VỊ TRÍ BIN / KỆ HÀNG KHO'
    case 'DCK': return 'LỆNH ĐIỀU CHUYỂN KHO NỘI BỘ'
    case 'TEM_THUNG': return 'TEM THÙNG CARTON & PALLET QR'
    default: return 'BIỂU MẪU CHỨNG TỪ KHO'
  }
}

function parseColsSafe(columnsJson, columnsArr, docType) {
  if (Array.isArray(columnsArr) && columnsArr.length > 0) return columnsArr
  if (typeof columnsJson === 'string' && columnsJson.trim()) {
    try {
      const parsed = JSON.parse(columnsJson)
      if (Array.isArray(parsed) && parsed.length > 0) {
        return parsed.map(x => (typeof x === 'string' ? x : x?.key)).filter(Boolean)
      }
    } catch { /* ignore */ }
  }
  return defaultColumnsFor(docType)
}

const EMPTY_FORM = {
  templateCode: '',
  templateName: '',
  docType: 'PNK',
  paperSize: 'A4',
  orientation: 'PORTRAIT',
  companyHeader: 'CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC',
  headerTitle: 'PHIẾU NHẬP KHO (MẪU 01-VT)',
  nntAddress: 'KCN Bắc Thăng Long, Đông Anh, Hà Nội',
  nntPhone: '024-3880-6688',
  watermarkText: 'BAN CHINH',
  showLogo: true,
  showQrBarcode: true,
  showSignatures: true,
  footerNote: 'Phiếu kho chuẩn Thông tư 133/200 • SkyCIC WMS Pro',
  columns: defaultColumnsFor('PNK'),
  customBodyJson: '{}',
  tempPrintBody:
    'ĐƠN VỊ: {{NNTName}} — ĐC: {{NNTAddress}}\n' +
    'CHỨNG TỪ: {{DocCode}} | Ngày lập: {{DocDate}}\n' +
    'Kho: {{WarehouseName}} | Đối tác: {{PartnerName}}\n' +
    '{{LinesTable}}\n' +
    'Tổng số lượng: {{TotalQty}} | Tổng thành tiền: {{TotalAmount}}\n' +
    'Ghi chú: {{Note}}',
  isDefault: false,
  flagActive: true,
  remark: ''
}

export default function InvFTempPrintPage() {
  const [tab, setTab] = useState('designer') // 'designer' | 'server'
  const [docTypes, setDocTypes] = useState(DEFAULT_DOC_TYPES)
  const [paperSizes, setPaperSizes] = useState(DEFAULT_PAPER_SIZES)
  const [columnsCatalog, setColumnsCatalog] = useState(FALLBACK_COLUMNS_BY_TYPE)
  const [placeholders, setPlaceholders] = useState([])
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [q, setQ] = useState('')
  const [typeFilter, setTypeFilter] = useState('')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [pdfBusy, setPdfBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const [selectedId, setSelectedId] = useState(null)
  const [form, setForm] = useState(EMPTY_FORM)
  const [isNewModal, setIsNewModal] = useState(false)
  const [newForm, setNewForm] = useState(EMPTY_FORM)
  const [docs, setDocs] = useState([])
  const [previewDocId, setPreviewDocId] = useState('')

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

  const mapRowToForm = (tpl) => {
    const dt = tpl.docType || 'PNK'
    return {
      templateCode: tpl.templateCode || tpl.iF_TempPrintNo || '',
      templateName: tpl.templateName || tpl.iF_TempPrintName || '',
      docType: dt,
      paperSize: tpl.paperSize || 'A4',
      orientation: tpl.orientation || 'PORTRAIT',
      companyHeader: tpl.companyHeader || tpl.nntName || 'CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC',
      headerTitle: tpl.headerTitle || defaultTitleFor(dt),
      nntAddress: tpl.nntAddress || '',
      nntPhone: tpl.nntPhone || '',
      watermarkText: tpl.watermarkText || '',
      showLogo: tpl.showLogo !== false,
      showQrBarcode: tpl.showQrBarcode !== false,
      showSignatures: tpl.showSignatures !== false,
      footerNote: tpl.footerNote || '',
      columns: parseColsSafe(tpl.columnsJson, tpl.columns, dt),
      customBodyJson: tpl.customBodyJson || '{}',
      tempPrintBody: tpl.tempPrintBody || '',
      isDefault: !!tpl.isDefault,
      flagActive: tpl.flagActive !== false,
      remark: tpl.remark || ''
    }
  }

  const loadTemplates = async (p = page, ps = pageSize, kw = q, tp = typeFilter, keepSelectedId = selectedId) => {
    setLoading(true)
    try {
      const [listRes, docsRes] = await Promise.all([
        api.tempPrint.listConfigs({ q: kw, docType: tp, page: p, pageSize: ps }),
        api.docs({ Page: 1, PageSize: 20 })
      ])
      if (Array.isArray(listRes.availableDocTypes) && listRes.availableDocTypes.length > 0) {
        setDocTypes(listRes.availableDocTypes)
      }
      if (Array.isArray(listRes.availablePaperSizes) && listRes.availablePaperSizes.length > 0) {
        setPaperSizes(listRes.availablePaperSizes)
      }
      if (listRes.availableColumnsByDocType && Object.keys(listRes.availableColumnsByDocType).length > 0) {
        setColumnsCatalog(listRes.availableColumnsByDocType)
      }
      if (Array.isArray(listRes.placeholders)) {
        setPlaceholders(listRes.placeholders)
      }

      const items = listRes.items || []
      setRows(items)
      setTotal(listRes.totalCount ?? items.length)

      const dList = docsRes.items || []
      setDocs(dList)
      if (!previewDocId && dList.length > 0) setPreviewDocId(String(dList[0].id))

      if (items.length > 0) {
        const hit = items.find(x => x.id === keepSelectedId) || items[0]
        setSelectedId(hit.id)
        setForm(mapRowToForm(hit))
      } else {
        setSelectedId(null)
      }
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  const selectTemplate = (tpl) => {
    setSelectedId(tpl.id)
    setForm(mapRowToForm(tpl))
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
    loadTemplates(1, pageSize, q, typeFilter, null)
  }, [])

  useEffect(() => {
    if (tab === 'server') loadServerTab()
  }, [tab])

  const availableColumnsForForm = useMemo(() => {
    return columnsCatalog[form.docType] || FALLBACK_COLUMNS_BY_TYPE[form.docType] || FALLBACK_COLUMNS_BY_TYPE.PNK
  }, [columnsCatalog, form.docType])

  const toggleColumn = (colKey) => {
    setForm(prev => {
      const exists = prev.columns.includes(colKey)
      const next = exists ? prev.columns.filter(k => k !== colKey) : [...prev.columns, colKey]
      if (next.length === 0) return prev
      return { ...prev, columns: next }
    })
  }

  const insertPlaceholder = (key) => {
    setForm(prev => ({
      ...prev,
      tempPrintBody: (prev.tempPrintBody || '') + (prev.tempPrintBody && !prev.tempPrintBody.endsWith('\n') ? ' ' : '') + key
    }))
  }

  const handleDocTypeChange = (nextDocType, isNew = false) => {
    const dtMeta = docTypes.find(d => d.code === nextDocType)
    const setter = isNew ? setNewForm : setForm
    setter(prev => ({
      ...prev,
      docType: nextDocType,
      paperSize: dtMeta?.defaultPaperSize || prev.paperSize,
      orientation: nextDocType === 'TEM_BIN' || nextDocType === 'PKK' ? 'LANDSCAPE' : 'PORTRAIT',
      headerTitle: defaultTitleFor(nextDocType),
      showSignatures: nextDocType !== 'TEM_BIN' && nextDocType !== 'TEM_THUNG',
      columns: defaultColumnsFor(nextDocType)
    }))
  }

  const buildPayload = (f) => ({
    templateCode: f.templateCode,
    templateName: f.templateName,
    docType: f.docType,
    paperSize: f.paperSize,
    orientation: f.orientation,
    companyHeader: f.companyHeader,
    headerTitle: f.headerTitle,
    showLogo: f.showLogo,
    showQrBarcode: f.showQrBarcode,
    showSignatures: f.showSignatures,
    footerNote: f.footerNote,
    columnsJson: JSON.stringify(f.columns),
    customBodyJson: f.customBodyJson || '{}',
    tempPrintBody: f.tempPrintBody,
    nntAddress: f.nntAddress,
    nntPhone: f.nntPhone,
    watermarkText: f.watermarkText,
    isDefault: f.isDefault,
    flagActive: f.flagActive,
    remark: f.remark
  })

  const saveCurrentTemplate = async (e) => {
    e?.preventDefault()
    if (!selectedId) return
    setBusy(true)
    try {
      const res = await api.tempPrint.updateConfig(selectedId, buildPayload(form))
      flash(true, `Đã lưu cấu hình mẫu in '${res?.data?.templateCode || form.templateCode}'.`)
      await loadTemplates(page, pageSize, q, typeFilter, selectedId)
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
      const res = await api.tempPrint.createConfig(buildPayload(newForm))
      setIsNewModal(false)
      const created = res?.data
      flash(true, `Đã tạo mới mẫu in '${created?.templateCode || newForm.templateCode}'.`)
      await loadTemplates(1, pageSize, q, typeFilter, created?.id || null)
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const setAsDefault = async (row) => {
    setBusy(true)
    try {
      await api.tempPrint.updateConfig(row.id, { isDefault: true })
      flash(true, `Đã đặt '${row.templateCode}' làm mẫu mặc định cho loại ${row.docType}.`)
      await loadTemplates(page, pageSize, q, typeFilter, row.id)
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const deleteTemplate = async (row) => {
    setBusy(true)
    try {
      await api.tempPrint.removeConfig(row.id)
      flash(true, `Đã xóa mẫu in '${row.templateCode}'.`)
      const nextKeep = selectedId === row.id ? null : selectedId
      await loadTemplates(page, pageSize, q, typeFilter, nextKeep)
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const handleOpenPdfPreview = async (tplId = selectedId, tplName = form.templateName, tplCode = form.templateCode) => {
    if (!tplId) return
    setPdfBusy(true)
    try {
      const docIdNum = previewDocId ? Number(previewDocId) : null
      await api.tempPrint.openPreviewPdf(
        tplId,
        `Xem trước PDF · ${tplName || tplCode}`,
        `MiniWMS-${tplCode || tplId}-preview.pdf`,
        docIdNum
      )
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setPdfBusy(false)
    }
  }

  const handleDirectDownloadPdf = async (tplId = selectedId, tplCode = form.templateCode) => {
    if (!tplId) return
    setPdfBusy(true)
    try {
      const docIdNum = previewDocId ? Number(previewDocId) : null
      await api.tempPrint.downloadPreviewPdfDirect(
        tplId,
        `MiniWMS-${tplCode || tplId}.pdf`,
        docIdNum
      )
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setPdfBusy(false)
    }
  }

  const exportTemplates = async (kind) => {
    const expRows = rows.map(r => ({
      'Mã mẫu': r.templateCode,
      'Tên mẫu in': r.templateName,
      'Loại chứng từ': r.docType,
      'Khổ giấy': r.paperSize,
      'Hướng in': r.orientation,
      'Tiêu đề': r.headerTitle || '',
      'Logo/QR/Chữ ký': `${r.showLogo ? 'Logo' : '-'}/${r.showQrBarcode ? 'QR' : '-'}/${r.showSignatures ? 'Ký' : '-'}`,
      'Mặc định': r.isDefault ? 'Mặc định' : 'Phụ',
      'Trạng thái': r.flagActive ? 'Hoạt động' : 'Ngưng'
    }))
    try {
      const fn = kind === 'xlsx' ? exportTableXlsx : exportTablePdf
      await fn({
        title: 'Danh mục Thiết kế Mẫu in Kho (InvF_TempPrint)',
        subtitle: `Tổng số mẫu: ${expRows.length}`,
        fileName: `MiniWMS-InvFTempPrint.${kind}`,
        rows: expRows
      })
    } catch (e) {
      flash(false, e.message)
    }
  }

  useVinaPageExport({
    title: 'Thiết kế Mẫu in Kho (InvF_TempPrint)',
    onExportExcel: () => exportTemplates('xlsx'),
    onExportPdf: () => exportTemplates('pdf')
  }, [rows])

  const previewSampleRows = useMemo(() => {
    if (form.docType === 'TEM_BIN') return SAMPLE_PREVIEW_ROWS.TEM_BIN
    if (form.docType === 'PKK') return SAMPLE_PREVIEW_ROWS.PKK
    return SAMPLE_PREVIEW_ROWS.DEFAULT
  }, [form.docType])

  const selectedColDefs = useMemo(() => {
    const map = new Map(availableColumnsForForm.map(c => [c.key, c]))
    const list = form.columns.map(k => map.get(k)).filter(Boolean)
    return list.length > 0 ? list : availableColumnsForForm.slice(0, 5)
  }, [availableColumnsForForm, form.columns])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Thiết kế Mẫu in Kho (InvF_TempPrint)</h1>
          <div className="muted">
            Cấu hình mẫu Phiếu nhập kho (PNK), Phiếu xuất kho (PXK), Phiếu kiểm kê (PKK) &amp; Tem vị trí Bin / Kệ hàng (TEM_BIN) — Xem trước PDF trực tiếp qua VinaPdfWriter
          </div>
        </div>
        <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
          <button
            type="button"
            className="btn sm"
            onClick={() => {
              setNewForm({
                ...EMPTY_FORM,
                templateCode: `TP.${Date.now().toString().slice(-6)}`,
                templateName: ''
              })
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
          1. Thiết kế Mẫu in Kho (InvF_TempPrint) ({total})
        </button>
        <button type="button" className={`tab-btn ${tab === 'server' ? 'active' : ''}`} onClick={() => setTab('server')}>
          2. MasterServer · ReportServer · Đồng bộ InvoiceTempGroup
        </button>
      </div>

      {tab === 'designer' && (
        <>
          <div className="filter-bar">
            <div className="f-item" style={{ flex: 1, minWidth: 200 }}>
              <label>Tìm mẫu in</label>
              <input
                value={q}
                onChange={e => setQ(e.target.value)}
                placeholder="Nhập mã mẫu, tên mẫu, tiêu đề, công ty..."
                onKeyDown={e => e.key === 'Enter' && loadTemplates(1, pageSize, q, typeFilter)}
              />
            </div>
            <div className="f-item" style={{ minWidth: 230 }}>
              <label>Loại chứng từ</label>
              <select value={typeFilter} onChange={e => { setTypeFilter(e.target.value); loadTemplates(1, pageSize, q, e.target.value) }}>
                <option value="">-- Tất cả loại chứng từ --</option>
                {docTypes.map(t => (
                  <option key={t.code} value={t.code}>{t.label}</option>
                ))}
              </select>
            </div>
            <button type="button" className="btn sm" onClick={() => loadTemplates(1, pageSize, q, typeFilter)}>Tìm kiếm</button>
            <button type="button" className="btn gray sm" onClick={() => { setQ(''); setTypeFilter(''); loadTemplates(1, pageSize, '', '') }}>Làm mới</button>
          </div>

          <div className="table-wrap" style={{ marginBottom: 14 }}>
            <table>
              <thead>
                <tr>
                  <th>Mã mẫu</th>
                  <th>Tên mẫu in</th>
                  <th>Loại chứng từ</th>
                  <th>Khổ giấy / Hướng</th>
                  <th>Tùy chọn in</th>
                  <th>Mặc định</th>
                  <th>Trạng thái</th>
                  <th className="right">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {loading && <SkeletonRows cols={8} rows={4} />}
                {!loading && rows.length === 0 && (
                  <tr><td colSpan={8} className="center muted" style={{ padding: 18 }}>Không tìm thấy mẫu in phù hợp.</td></tr>
                )}
                {!loading && rows.map(r => (
                  <tr
                    key={r.id}
                    className={`clickable ${selectedId === r.id ? 'active-row' : ''}`}
                    style={selectedId === r.id ? { background: '#f0fdfa' } : undefined}
                    onClick={() => selectTemplate(r)}
                  >
                    <td className="mono"><b>{r.templateCode}</b></td>
                    <td>{r.templateName}</td>
                    <td><span className="pill">{r.docType}</span></td>
                    <td className="mono">{r.paperSize} · {r.orientation}</td>
                    <td style={{ fontSize: 12 }}>
                      {r.showLogo && <span className="badge" style={{ marginRight: 4 }}>Logo</span>}
                      {r.showQrBarcode && <span className="badge" style={{ marginRight: 4 }}>QR</span>}
                      {r.showSignatures && <span className="badge">Chữ ký</span>}
                    </td>
                    <td>
                      {r.isDefault
                        ? <span className="badge success">Mặc định</span>
                        : (
                          <button
                            type="button"
                            className="btn xs ghost"
                            disabled={busy}
                            onClick={e => { e.stopPropagation(); setAsDefault(r) }}
                          >
                            Đặt mặc định
                          </button>
                        )}
                    </td>
                    <td><StatusBadge value={r.flagActive ? '1' : '0'} /></td>
                    <td className="right" onClick={e => e.stopPropagation()}>
                      <div className="row" style={{ justifyContent: 'flex-end', gap: 6, flexWrap: 'nowrap' }}>
                        <button
                          type="button"
                          className="btn xs"
                          disabled={pdfBusy}
                          onClick={() => handleOpenPdfPreview(r.id, r.templateName, r.templateCode)}
                        >
                          <Icon name="printer" size={12} /> Xem trước PDF
                        </button>
                        <button
                          type="button"
                          className="btn xs ghost"
                          disabled={pdfBusy}
                          onClick={() => handleDirectDownloadPdf(r.id, r.templateCode)}
                        >
                          Tải PDF
                        </button>
                        <button
                          type="button"
                          className="btn xs danger"
                          disabled={busy || (r.isDefault && r.isSystemSeed)}
                          title={r.isDefault && r.isSystemSeed ? 'Mẫu mặc định hệ thống — bỏ mặc định trước khi xóa' : 'Xóa mẫu in'}
                          onClick={() => deleteTemplate(r)}
                        >
                          Xóa
                        </button>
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
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(340px, 1fr))', gap: 16, marginTop: 18 }}>
              <form onSubmit={saveCurrentTemplate} className="card" style={{ margin: 0, border: '1px solid #cbd5e1' }}>
                <div className="card-header" style={{ paddingBottom: 10 }}>
                  <div>
                    <h2 style={{ margin: 0, fontSize: 15 }}>Cấu hình Mẫu: <span className="mono">{form.templateCode}</span></h2>
                    <div className="muted" style={{ fontSize: 12 }}>Tùy chỉnh đầy đủ bố cục, cột hiển thị &amp; khối ký duyệt</div>
                  </div>
                  <button type="submit" className="btn sm" disabled={busy}>
                    {busy ? 'Đang lưu...' : 'Lưu cấu hình'}
                  </button>
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: 10, marginBottom: 10 }}>
                  <div>
                    <label>Tên mẫu *</label>
                    <input value={form.templateName} onChange={e => setForm({ ...form, templateName: e.target.value })} required />
                  </div>
                  <div>
                    <label>Mã mẫu *</label>
                    <input className="mono" value={form.templateCode} onChange={e => setForm({ ...form, templateCode: e.target.value })} required />
                  </div>
                  <div>
                    <label>Loại chứng từ</label>
                    <select value={form.docType} onChange={e => handleDocTypeChange(e.target.value, false)}>
                      {docTypes.map(t => (
                        <option key={t.code} value={t.code}>{t.label}</option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label>Khổ giấy</label>
                    <select value={form.paperSize} onChange={e => setForm({ ...form, paperSize: e.target.value })}>
                      {paperSizes.map(p => (
                        <option key={p.code} value={p.code}>{p.label}</option>
                      ))}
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
                    <label>Watermark (Chữ chìm)</label>
                    <input value={form.watermarkText} onChange={e => setForm({ ...form, watermarkText: e.target.value })} placeholder="VD: BAN CHINH / BIN QR" />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Tiêu đề phiếu (HeaderTitle) *</label>
                    <input value={form.headerTitle} onChange={e => setForm({ ...form, headerTitle: e.target.value })} required />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Header công ty (CompanyHeader)</label>
                    <input value={form.companyHeader} onChange={e => setForm({ ...form, companyHeader: e.target.value })} />
                  </div>
                  <div>
                    <label>Địa chỉ đơn vị</label>
                    <input value={form.nntAddress} onChange={e => setForm({ ...form, nntAddress: e.target.value })} />
                  </div>
                  <div>
                    <label>Điện thoại</label>
                    <input value={form.nntPhone} onChange={e => setForm({ ...form, nntPhone: e.target.value })} />
                  </div>
                </div>

                <div style={{ marginBottom: 12, padding: 10, background: '#f8fafc', borderRadius: 8, border: '1px solid #e2e8f0' }}>
                  <div style={{ fontWeight: 600, fontSize: 12.5, marginBottom: 8 }}>Thành phần hiển thị trên bản in</div>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 14 }}>
                    <label className="row" style={{ gap: 6, margin: 0, cursor: 'pointer' }}>
                      <input type="checkbox" checked={form.showLogo} onChange={e => setForm({ ...form, showLogo: e.target.checked })} style={{ width: 'auto' }} />
                      <span>Hiển thị Logo</span>
                    </label>
                    <label className="row" style={{ gap: 6, margin: 0, cursor: 'pointer' }}>
                      <input type="checkbox" checked={form.showQrBarcode} onChange={e => setForm({ ...form, showQrBarcode: e.target.checked })} style={{ width: 'auto' }} />
                      <span>Hiển thị QR / Barcode</span>
                    </label>
                    <label className="row" style={{ gap: 6, margin: 0, cursor: 'pointer' }}>
                      <input type="checkbox" checked={form.showSignatures} onChange={e => setForm({ ...form, showSignatures: e.target.checked })} style={{ width: 'auto' }} />
                      <span>Hiển thị Chữ ký</span>
                    </label>
                    <label className="row" style={{ gap: 6, margin: 0, cursor: 'pointer' }}>
                      <input type="checkbox" checked={form.isDefault} onChange={e => setForm({ ...form, isDefault: e.target.checked })} style={{ width: 'auto' }} />
                      <span>Mẫu mặc định ({form.docType})</span>
                    </label>
                    <label className="row" style={{ gap: 6, margin: 0, cursor: 'pointer' }}>
                      <input type="checkbox" checked={form.flagActive} onChange={e => setForm({ ...form, flagActive: e.target.checked })} style={{ width: 'auto' }} />
                      <span>Đang kích hoạt</span>
                    </label>
                  </div>
                </div>

                <div style={{ marginBottom: 12 }}>
                  <div className="row" style={{ justifyContent: 'space-between', marginBottom: 6 }}>
                    <label style={{ margin: 0 }}>Chọn các cột hiển thị ({form.columns.length}/{availableColumnsForForm.length})</label>
                    <div className="row" style={{ gap: 6 }}>
                      <button
                        type="button"
                        className="btn xs ghost"
                        onClick={() => setForm(prev => ({ ...prev, columns: availableColumnsForForm.map(c => c.key) }))}
                      >
                        Chọn tất cả
                      </button>
                      <button
                        type="button"
                        className="btn xs ghost"
                        onClick={() => setForm(prev => ({ ...prev, columns: defaultColumnsFor(prev.docType) }))}
                      >
                        Mặc định
                      </button>
                    </div>
                  </div>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                    {availableColumnsForForm.map(col => {
                      const active = form.columns.includes(col.key)
                      return (
                        <label
                          key={col.key}
                          style={{
                            display: 'inline-flex',
                            alignItems: 'center',
                            gap: 5,
                            padding: '4px 10px',
                            borderRadius: 999,
                            fontSize: 12,
                            cursor: 'pointer',
                            border: active ? '1px solid #0f766e' : '1px solid #cbd5e1',
                            background: active ? '#f0fdfa' : '#ffffff',
                            color: active ? '#0f766e' : '#475569',
                            fontWeight: active ? 600 : 400
                          }}
                        >
                          <input
                            type="checkbox"
                            checked={active}
                            onChange={() => toggleColumn(col.key)}
                            style={{ width: 'auto', margin: 0 }}
                          />
                          <span>{col.label}</span>
                        </label>
                      )
                    })}
                  </div>
                </div>

                <div style={{ marginBottom: 10 }}>
                  <label>Ghi chú chân trang (FooterNote)</label>
                  <input
                    value={form.footerNote}
                    onChange={e => setForm({ ...form, footerNote: e.target.value })}
                    placeholder="VD: Chứng từ lưu tại Bộ phận Kho & Kế toán..."
                  />
                </div>

                {placeholders.length > 0 && (
                  <div style={{ marginBottom: 8 }}>
                    <label>Biến dữ liệu động (Click để chèn vào nội dung phụ)</label>
                    <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5, marginTop: 4 }}>
                      {placeholders.map(ph => (
                        <button
                          key={ph.key}
                          type="button"
                          className="pill"
                          style={{ cursor: 'pointer', border: '1px solid #0f766e', background: '#f0fdfa', color: '#0f766e', fontSize: 11 }}
                          onClick={() => insertPlaceholder(ph.key)}
                          title={ph.label}
                        >
                          {ph.key}
                        </button>
                      ))}
                    </div>
                  </div>
                )}

                <div style={{ marginBottom: 10 }}>
                  <label>Nội dung tùy biến (TempPrintBody)</label>
                  <textarea
                    rows={4}
                    className="mono"
                    style={{ width: '100%', fontSize: 12 }}
                    value={form.tempPrintBody}
                    onChange={e => setForm({ ...form, tempPrintBody: e.target.value })}
                  />
                </div>
              </form>

              <div className="card" style={{ margin: 0, border: '1px solid #0f766e', background: '#fafafa' }}>
                <div className="card-header" style={{ paddingBottom: 10 }}>
                  <div>
                    <h2 style={{ margin: 0, fontSize: 15 }}>Xem trước Trực tiếp &amp; Xuất PDF</h2>
                    <div className="muted" style={{ fontSize: 12 }}>
                      Sinh bản in PDF Unicode tiếng Việt thật từ <span className="mono">/api/v1/temp-print/{selectedId}/preview-pdf</span>
                    </div>
                  </div>
                  <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
                    <button
                      type="button"
                      className="btn sm"
                      disabled={pdfBusy}
                      onClick={() => handleOpenPdfPreview(selectedId, form.templateName, form.templateCode)}
                    >
                      <Icon name="printer" size={14} /> {pdfBusy ? 'Đang tạo PDF...' : 'Xem trước PDF'}
                    </button>
                    <a
                      href={api.tempPrint.previewPdfUrl(selectedId, previewDocId ? Number(previewDocId) : null)}
                      download={`MiniWMS-${form.templateCode || selectedId}.pdf`}
                      className="btn ghost sm"
                      style={{ textDecoration: 'none' }}
                      onClick={e => {
                        e.preventDefault()
                        handleDirectDownloadPdf(selectedId, form.templateCode)
                      }}
                    >
                      Tải trực tiếp (.pdf)
                    </a>
                  </div>
                </div>

                {form.docType !== 'TEM_BIN' && form.docType !== 'PKK' && (
                  <div style={{ marginBottom: 10 }}>
                    <label>Chọn chứng từ mẫu đổ dữ liệu vào PDF</label>
                    <select value={previewDocId} onChange={e => setPreviewDocId(e.target.value)}>
                      <option value="">-- Tự động lấy chứng từ mới nhất --</option>
                      {docs.map(d => (
                        <option key={d.id} value={d.id}>{d.code} · {d.partnerName || d.invType || 'Chứng từ kho'}</option>
                      ))}
                    </select>
                  </div>
                )}

                <div style={{ background: '#ffffff', border: '1px solid #cbd5e1', borderRadius: 8, padding: 14, position: 'relative' }}>
                  {form.watermarkText && (
                    <div style={{ position: 'absolute', top: 10, right: 14, color: '#0f766e', opacity: 0.18, fontWeight: 800, fontSize: 18, pointerEvents: 'none' }}>
                      {form.watermarkText}
                    </div>
                  )}

                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 10, borderBottom: '2px solid #0f766e', paddingBottom: 8, marginBottom: 10 }}>
                    <div>
                      <div style={{ fontSize: 11, fontWeight: 700, color: '#0f766e' }}>
                        {form.showLogo ? '[LOGO] ' : ''}{form.companyHeader || 'CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC'}
                      </div>
                      <div style={{ fontSize: 16, fontWeight: 800, color: '#0f172a', marginTop: 2 }}>
                        {form.headerTitle || form.templateName}
                      </div>
                      <div className="muted" style={{ fontSize: 11.5 }}>
                        ĐC: {form.nntAddress || 'KCN Bắc Thăng Long, Hà Nội'} · ĐT: {form.nntPhone || '024-3880-6688'}
                      </div>
                    </div>
                    <div style={{ textAlign: 'right', fontSize: 11 }} className="mono muted">
                      <div><b>{form.templateCode}</b></div>
                      <div>{form.paperSize} · {form.orientation}</div>
                      <div>Loại: {form.docType}</div>
                    </div>
                  </div>

                  {form.showQrBarcode && (
                    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10, padding: '6px 10px', marginBottom: 10, borderRadius: 6, background: '#f8fafc', border: '1px dashed #94a3b8', fontSize: 11.5 }} className="mono">
                      <span><b>QR / BARCODE:</b> ||||| || |||| |||||</span>
                      <span>SKYCIC-WMS|{form.templateCode}|{form.docType}</span>
                    </div>
                  )}

                  <div className="table-wrap" style={{ marginBottom: 12 }}>
                    <table>
                      <thead>
                        <tr>
                          {selectedColDefs.map(col => (
                            <th key={col.key}>{col.label}</th>
                          ))}
                        </tr>
                      </thead>
                      <tbody>
                        {previewSampleRows.map((row, idx) => (
                          <tr key={idx}>
                            {selectedColDefs.map(col => (
                              <td key={col.key} style={{ fontSize: 12 }}>{row[col.key] ?? '—'}</td>
                            ))}
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>

                  {form.showSignatures && (
                    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12, textAlign: 'center', marginTop: 14, paddingTop: 10, borderTop: '1px solid #e2e8f0', fontSize: 12 }}>
                      <div>
                        <div style={{ fontWeight: 700 }}>
                          {form.docType === 'PKK' ? 'Trưởng ban kiểm kê' : (form.docType === 'PNK' ? 'Thủ kho nhập' : 'Thủ kho xuất')}
                        </div>
                        <div className="muted" style={{ fontSize: 11, marginBottom: 24 }}>(Ký, ghi rõ họ tên)</div>
                        <div className="muted">................................</div>
                      </div>
                      <div>
                        <div style={{ fontWeight: 700 }}>
                          {form.docType === 'PKK' ? 'Thủ kho / Kế toán trưởng' : (form.docType === 'PNK' ? 'Người giao hàng' : 'Người nhận hàng')}
                        </div>
                        <div className="muted" style={{ fontSize: 11, marginBottom: 24 }}>(Ký, ghi rõ họ tên)</div>
                        <div className="muted">................................</div>
                      </div>
                    </div>
                  )}

                  {form.footerNote && (
                    <div style={{ marginTop: 12, paddingTop: 8, borderTop: '1px solid #e2e8f0', fontSize: 11.5, color: '#64748b' }}>
                      {form.footerNote}
                    </div>
                  )}
                </div>
              </div>
            </div>
          )}
        </>
      )}

      {tab === 'server' && (
        <div style={{ display: 'grid', gap: 16 }}>
          <div className="grid-4" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))', gap: 12 }}>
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
              <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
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
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: 10 }}>
              <div>
                <label>Mã mẫu in *</label>
                <input className="mono" value={newForm.templateCode} onChange={e => setNewForm({ ...newForm, templateCode: e.target.value })} required />
              </div>
              <div>
                <label>Loại chứng từ *</label>
                <select value={newForm.docType} onChange={e => handleDocTypeChange(e.target.value, true)}>
                  {docTypes.map(t => (
                    <option key={t.code} value={t.code}>{t.label}</option>
                  ))}
                </select>
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Tên mẫu in *</label>
                <input value={newForm.templateName} onChange={e => setNewForm({ ...newForm, templateName: e.target.value })} required placeholder="VD: Phiếu Xuất Kho Nhiệt 80mm" />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Tiêu đề trên bản in *</label>
                <input value={newForm.headerTitle} onChange={e => setNewForm({ ...newForm, headerTitle: e.target.value })} required />
              </div>
              <div>
                <label>Khổ giấy</label>
                <select value={newForm.paperSize} onChange={e => setNewForm({ ...newForm, paperSize: e.target.value })}>
                  {paperSizes.map(p => (
                    <option key={p.code} value={p.code}>{p.label}</option>
                  ))}
                </select>
              </div>
              <div>
                <label>Hướng in</label>
                <select value={newForm.orientation} onChange={e => setNewForm({ ...newForm, orientation: e.target.value })}>
                  <option value="PORTRAIT">Dọc (Portrait)</option>
                  <option value="LANDSCAPE">Ngang (Landscape)</option>
                </select>
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Header công ty</label>
                <input value={newForm.companyHeader} onChange={e => setNewForm({ ...newForm, companyHeader: e.target.value })} />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Ghi chú chân trang</label>
                <input value={newForm.footerNote} onChange={e => setNewForm({ ...newForm, footerNote: e.target.value })} />
              </div>
              <div style={{ gridColumn: '1 / -1', display: 'flex', flexWrap: 'wrap', gap: 14 }}>
                <label className="row" style={{ gap: 6, margin: 0 }}>
                  <input type="checkbox" checked={newForm.showLogo} onChange={e => setNewForm({ ...newForm, showLogo: e.target.checked })} style={{ width: 'auto' }} />
                  <span>Hiển thị Logo</span>
                </label>
                <label className="row" style={{ gap: 6, margin: 0 }}>
                  <input type="checkbox" checked={newForm.showQrBarcode} onChange={e => setNewForm({ ...newForm, showQrBarcode: e.target.checked })} style={{ width: 'auto' }} />
                  <span>Hiển thị QR / Barcode</span>
                </label>
                <label className="row" style={{ gap: 6, margin: 0 }}>
                  <input type="checkbox" checked={newForm.showSignatures} onChange={e => setNewForm({ ...newForm, showSignatures: e.target.checked })} style={{ width: 'auto' }} />
                  <span>Hiển thị Chữ ký</span>
                </label>
              </div>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
