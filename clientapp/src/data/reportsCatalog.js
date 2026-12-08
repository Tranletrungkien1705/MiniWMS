// Danh mục toàn bộ Báo cáo Quản trị Kho
export const REPORTS_CATALOG = [
  {
    id: 'inv-balance',
    category: 'Tồn kho',
    code: 'BC-TK-01',
    title: 'Báo cáo Tồn kho tổng hợp',
    path: '/reports/inv-balance',
    filters: [
      { name: 'ReportDateUTC', label: 'Ngày báo cáo', type: 'date' },
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
      { name: 'ProductGroupCode', label: 'Nhóm hàng', type: 'text' },
      { name: 'FlagViewInvCode', label: 'Xem theo (1=Kho, 0=Vị trí)', type: 'text' },
    ]
  },
  {
    id: 'inv-in-dtl',
    category: 'Nhập / Xuất',
    code: 'BC-NK-01',
    title: 'Bảng kê chi tiết Nhập kho',
    path: '/reports/inv-in-dtl',
    filters: [
      { name: 'ApprDTimeUTCFrom', label: 'Từ ngày duyệt', type: 'date' },
      { name: 'ApprDTimeUTCTo', label: 'Đến ngày duyệt', type: 'date' },
      { name: 'IF_InvInNo', label: 'Số phiếu nhập', type: 'text' },
      { name: 'ProductMix', label: 'Mã / Tên SP', type: 'text' },
    ]
  },
  {
    id: 'inv-out-dtl',
    category: 'Nhập / Xuất',
    code: 'BC-XK-01',
    title: 'Bảng kê chi tiết Xuất kho',
    path: '/reports/inv-out-dtl',
    filters: [
      { name: 'ApprDTimeUTCFrom', label: 'Từ ngày duyệt', type: 'date' },
      { name: 'ApprDTimeUTCTo', label: 'Đến ngày duyệt', type: 'date' },
      { name: 'IF_InvOutNo', label: 'Số phiếu xuất', type: 'text' },
      { name: 'ProductMix', label: 'Mã / Tên SP', type: 'text' },
    ]
  },
  {
    id: 'warehouse-card',
    category: 'Tồn kho',
    code: 'BC-TK-02',
    title: 'Thẻ kho (Lịch sử Xuất - Nhập - Tồn)',
    path: '/reports/warehouse-card',
    filters: [
      { name: 'ProductCodeUser', label: 'Mã hàng', type: 'text' },
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ApprDTimeUTCFrom', label: 'Từ ngày', type: 'date' },
      { name: 'ApprDTimeUTCTo', label: 'Đến ngày', type: 'date' },
    ]
  },
  {
    id: 'in-out-inv',
    category: 'Nhập / Xuất',
    code: 'BC-NXT-01',
    title: 'Báo cáo Nhập - Xuất - Tồn',
    path: '/reports/in-out-inv',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
      { name: 'ApprDTimeUTCFrom', label: 'Từ ngày', type: 'date' },
      { name: 'ApprDTimeUTCTo', label: 'Đến ngày', type: 'date' },
    ]
  },
  {
    id: 'inv-balance-minimum',
    category: 'Tồn kho',
    code: 'BC-TK-03',
    title: 'Cảnh báo Tồn kho dưới định mức tối thiểu',
    path: '/reports/inv-balance-minimum',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-storagetime',
    category: 'Tồn kho',
    code: 'BC-TK-04',
    title: 'Báo cáo Tuổi tồn kho',
    path: '/reports/inv-balance-storagetime',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-leaf',
    category: 'Tồn kho',
    code: 'BC-TK-05',
    title: 'Tồn kho theo Kho tác nghiệp chi tiết',
    path: '/reports/inv-balance-leaf',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-storage-month',
    category: 'Tồn kho',
    code: 'BC-TK-06',
    title: 'Tồn kho theo Tháng lưu kho',
    path: '/reports/inv-balance-storage-month',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-extend',
    category: 'Tồn kho',
    code: 'BC-TK-07',
    title: 'Báo cáo Tồn kho mở rộng',
    path: '/reports/inv-balance-extend',
    filters: [
      { name: 'ReportDateUTC', label: 'Ngày báo cáo', type: 'date' },
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
      { name: 'ProductGroupCode', label: 'Nhóm hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-bal-lot-expired',
    category: 'Lô & Serial',
    code: 'BC-LS-01',
    title: 'Báo cáo Tồn theo Lô & Hạn sử dụng',
    path: '/reports/inv-bal-lot-expired',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'balance-serial',
    category: 'Lô & Serial',
    code: 'BC-LS-02',
    title: 'Báo cáo Tồn kho theo Serial',
    path: '/reports/balance-serial',
    filters: [
      { name: 'invCode', label: 'Mã kho', type: 'text' },
      { name: 'productCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'balance-month',
    category: 'Tồn kho',
    code: 'BC-TK-08',
    title: 'Báo cáo Tồn kho theo Tháng',
    path: '/reports/balance-month',
    filters: [
      { name: 'invCode', label: 'Mã kho', type: 'text' },
      { name: 'productCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'summary-in-out',
    category: 'Nhập / Xuất',
    code: 'BC-NXT-02',
    title: 'Tổng hợp Nhập - Xuất trong năm',
    path: '/reports/summary-in-out',
    filters: [
      { name: 'ProductCodeUser', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'summary-in-pivot',
    category: 'Nhập / Xuất',
    code: 'BC-NK-02',
    title: 'Tổng hợp Nhập kho theo Loại nhập',
    path: '/reports/summary-in-pivot',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
    ]
  },
  {
    id: 'summary-out-pivot',
    category: 'Nhập / Xuất',
    code: 'BC-XK-02',
    title: 'Tổng hợp Xuất kho theo Loại xuất',
    path: '/reports/summary-out-pivot',
    filters: [
      { name: 'invCodes', label: 'Mã kho', type: 'text' },
    ]
  },
  {
    id: 'summary-in-out-sup-pivot',
    category: 'Nhập / Xuất',
    code: 'BC-NK-03',
    title: 'Tổng hợp Nhập / Trả Nhà cung cấp',
    path: '/reports/summary-in-out-sup-pivot',
    filters: []
  },
  {
    id: 'summary-in-and-return-sup',
    category: 'Nhập / Xuất',
    code: 'BC-NK-04',
    title: 'Báo cáo Nhập kho & Xuất trả NCC',
    path: '/reports/summary-in-and-return-sup',
    filters: []
  },
  {
    id: 'summary-qty-inv-period',
    category: 'Tồn kho',
    code: 'BC-TK-09',
    title: 'Tổng hợp Số lượng tồn theo Kỳ',
    path: '/reports/summary-qty-inv-period',
    filters: [
      { name: 'ProductCodeUser', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'map-delivery-order-tb',
    category: 'Thành phẩm & Đối chiếu',
    code: 'BC-GH-01',
    title: 'Đối chiếu Lệnh giao hàng & Phiếu xuất kho',
    path: '/reports/map-delivery-order-tb',
    filters: [
      { name: 'datefrom', label: 'Từ ngày', type: 'date' },
      { name: 'dateto', label: 'Đến ngày', type: 'date' },
    ]
  },
  {
    id: 'inv-in-fg-sum',
    category: 'Thành phẩm & Đối chiếu',
    code: 'BC-TP-01',
    title: 'Tổng hợp Nhập kho Thành phẩm',
    path: '/reports/inv-in-fg-sum',
    filters: []
  },
  {
    id: 'inv-out-fg-sum',
    category: 'Thành phẩm & Đối chiếu',
    code: 'BC-TP-02',
    title: 'Tổng hợp Xuất kho Thành phẩm',
    path: '/reports/inv-out-fg-sum',
    filters: []
  },
  {
    id: 'wg-inv-balance',
    category: 'Tổng hợp Điều hành',
    code: 'BC-DH-01',
    title: 'Tổng quan Tồn kho Điều hành',
    path: '/dashboard-rpt/inventory-balance',
    filters: [
      { name: 'q', label: 'Từ khóa', type: 'text' },
    ]
  },
  {
    id: 'wg-summary-in-pivot',
    category: 'Tổng hợp Điều hành',
    code: 'BC-DH-02',
    title: 'Tổng hợp Nhập kho Điều hành',
    path: '/dashboard-rpt/summary-in-pivot',
    filters: [
      { name: 'q', label: 'Từ khóa', type: 'text' },
    ]
  },
  {
    id: 'wg-summary-out-pivot',
    category: 'Tổng hợp Điều hành',
    code: 'BC-DH-03',
    title: 'Tổng hợp Xuất kho Điều hành',
    path: '/dashboard-rpt/summary-out-pivot',
    filters: [
      { name: 'q', label: 'Từ khóa', type: 'text' },
    ]
  },
  {
    id: 'invoice-summary-01',
    category: 'Hóa đơn & Chứng từ',
    code: 'BC-HD-01',
    title: 'Bảng tổng hợp Hóa đơn phát hành (RptSv_01)',
    path: '/reports/invoice-summary-01',
    filters: [
      { name: 'fromDate', label: 'Từ tháng/ngày', type: 'text' },
      { name: 'toDate', label: 'Đến tháng/ngày', type: 'text' },
      { name: 'mst', label: 'Mã số thuế', type: 'text' },
    ]
  },
  {
    id: 'bi-aging-turnover',
    category: 'Phân tích BI Kho',
    code: 'BC-BI-01',
    title: 'Phân tích Tuổi tồn kho, Hạn dùng FEFO & Vòng quay (ABC)',
    path: '/wms-pro/bi/aging-turnover',
    filters: [
      { name: 'warehouseId', label: 'Mã / ID Kho', type: 'text' },
      { name: 'q', label: 'Từ khóa SKU / Tên hàng', type: 'text' },
    ]
  },
]
