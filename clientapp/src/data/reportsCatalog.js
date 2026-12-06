// Danh mục toàn bộ Báo cáo WMS (Rpt_* & WG_Rpt_*) từ ApiTurboB*, Wave6Api, Wave9Api, Wave10Api
export const REPORTS_CATALOG = [
  {
    id: 'inv-balance',
    wave: 2,
    code: 'Rpt_Inv_InventoryBalance',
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
    wave: 2,
    code: 'Rpt_InventoryInDtl',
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
    wave: 1,
    code: 'Rpt_InvF_InventoryOutDtl',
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
    wave: 2,
    code: 'Rpt_InvF_WarehouseCard',
    title: 'Thẻ kho (Lịch sử Xuất - Nhập - Tồn)',
    path: '/reports/warehouse-card',
    filters: [
      { name: 'ProductCodeUser', label: 'Mã hàng (ProductCode)', type: 'text' },
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ApprDTimeUTCFrom', label: 'Từ ngày', type: 'date' },
      { name: 'ApprDTimeUTCTo', label: 'Đến ngày', type: 'date' },
    ]
  },
  {
    id: 'in-out-inv',
    wave: 2,
    code: 'Rpt_Inventory_In_Out_Inv',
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
    wave: 2,
    code: 'Rpt_Inv_InventoryBalance_Minimum',
    title: 'Cảnh báo Tồn kho dưới định mức tối thiểu',
    path: '/reports/inv-balance-minimum',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-storagetime',
    wave: 2,
    code: 'Rpt_Inv_InventoryBalance_StorageTime',
    title: 'Báo cáo Tuổi tồn kho (StorageTime)',
    path: '/reports/inv-balance-storagetime',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-leaf',
    wave: 3,
    code: 'Rpt_Inv_InventoryBalance_ByInvCodeLeaf',
    title: 'Tồn kho theo Kho tác nghiệp (Leaf)',
    path: '/reports/inv-balance-leaf',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-storage-month',
    wave: 3,
    code: 'Rpt_Inv_InventoryBalance_ByStorageMonth',
    title: 'Tồn kho theo Tháng lưu kho',
    path: '/reports/inv-balance-storage-month',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'inv-balance-extend',
    wave: 3,
    code: 'Rpt_Inv_InventoryBalance_Extend',
    title: 'Báo cáo Tồn kho mở rộng (Extend)',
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
    wave: 3,
    code: 'Rpt_InvBalLot_MaxExpiredDateByInv',
    title: 'Báo cáo Tồn theo Lô & Hạn sử dụng',
    path: '/reports/inv-bal-lot-expired',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
      { name: 'ProductCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'balance-serial',
    wave: 9,
    code: 'RptInv_BalanceSerial',
    title: 'Báo cáo Tồn kho theo Serial',
    path: '/reports/balance-serial',
    filters: [
      { name: 'invCode', label: 'Mã kho', type: 'text' },
      { name: 'productCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'balance-month',
    wave: 9,
    code: 'RptInv_InventoryBalanceMonth',
    title: 'Báo cáo Tồn kho theo Tháng',
    path: '/reports/balance-month',
    filters: [
      { name: 'invCode', label: 'Mã kho', type: 'text' },
      { name: 'productCode', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'summary-in-out',
    wave: 3,
    code: 'Rpt_Summary_In_Out',
    title: 'Tổng hợp Nhập - Xuất trong năm',
    path: '/reports/summary-in-out',
    filters: [
      { name: 'ProductCodeUser', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'summary-in-pivot',
    wave: 3,
    code: 'Rpt_Summary_In_Pivot',
    title: 'Tổng hợp Nhập kho Pivot theo Loại nhập',
    path: '/reports/summary-in-pivot',
    filters: [
      { name: 'InvCodes', label: 'Mã kho', type: 'text' },
    ]
  },
  {
    id: 'summary-out-pivot',
    wave: 10,
    code: 'Rpt_Summary_Out_Pivot',
    title: 'Tổng hợp Xuất kho Pivot theo Loại xuất',
    path: '/reports/summary-out-pivot',
    filters: [
      { name: 'invCodes', label: 'Mã kho', type: 'text' },
    ]
  },
  {
    id: 'summary-in-out-sup-pivot',
    wave: 3,
    code: 'Rpt_Summary_In_Out_Sup_Pivot',
    title: 'Tổng hợp Nhập / Trả NCC Pivot',
    path: '/reports/summary-in-out-sup-pivot',
    filters: []
  },
  {
    id: 'summary-in-and-return-sup',
    wave: 3,
    code: 'Rpt_Summary_InAndReturnSup',
    title: 'Báo cáo Nhập kho & Xuất trả NCC',
    path: '/reports/summary-in-and-return-sup',
    filters: []
  },
  {
    id: 'summary-qty-inv-period',
    wave: 3,
    code: 'Rpt_Summary_QtyInvByPeriod',
    title: 'Tổng hợp Số lượng tồn theo Kỳ',
    path: '/reports/summary-qty-inv-period',
    filters: [
      { name: 'ProductCodeUser', label: 'Mã hàng', type: 'text' },
    ]
  },
  {
    id: 'map-delivery-order-tb',
    wave: 3,
    code: 'Rpt_MapDeliveryOrder_ByInvFIOut',
    title: 'Đối chiếu Lệnh giao hàng & Phiếu xuất kho',
    path: '/reports/map-delivery-order-tb',
    filters: [
      { name: 'datefrom', label: 'Từ ngày', type: 'date' },
      { name: 'dateto', label: 'Đến ngày', type: 'date' },
    ]
  },
  {
    id: 'inv-in-fg-sum',
    wave: 9,
    code: 'RptInvF_InventoryInFGSum',
    title: 'Tổng hợp Nhập kho Thành phẩm (FG)',
    path: '/reports/inv-in-fg-sum',
    filters: []
  },
  {
    id: 'inv-out-fg-sum',
    wave: 10,
    code: 'RptInvF_InventoryOutFGSum',
    title: 'Tổng hợp Xuất kho Thành phẩm (FG)',
    path: '/reports/inv-out-fg-sum',
    filters: []
  },
  {
    id: 'wg-inv-balance',
    wave: 1,
    code: 'WG_Rpt_Inv_InventoryBalance',
    title: 'Widget Tồn kho Dashboard',
    path: '/dashboard-rpt/inventory-balance',
    filters: [
      { name: 'q', label: 'Từ khóa', type: 'text' },
    ]
  },
  {
    id: 'wg-summary-in-pivot',
    wave: 1,
    code: 'WG_Rpt_Summary_In_Pivot',
    title: 'Widget Nhập kho Pivot',
    path: '/dashboard-rpt/summary-in-pivot',
    filters: [
      { name: 'q', label: 'Từ khóa', type: 'text' },
    ]
  },
  {
    id: 'wg-summary-out-pivot',
    wave: 1,
    code: 'WG_Rpt_Summary_Out_Pivot',
    title: 'Widget Xuất kho Pivot',
    path: '/dashboard-rpt/summary-out-pivot',
    filters: [
      { name: 'q', label: 'Từ khóa', type: 'text' },
    ]
  },
]
