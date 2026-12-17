namespace MiniWMS.Models;

/// <summary>
/// Giữ chỗ tồn kho theo Lô / Hạn sử dụng FEFO (Stock Reservation).
/// </summary>
public class WmsStockReservation : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ReservationNo { get; set; } = "";
    public string RefType { get; set; } = "SO";                  // SO / RO / WAVE / OUT
    public string RefNo { get; set; } = "";
    public int WarehouseId { get; set; }
    public string InvCode { get; set; } = "";                    // Bin / vị trí kho giữ chỗ
    public int ProductId { get; set; }
    public string ProductLotNo { get; set; } = "";
    public DateTime? ExpiredDate { get; set; }
    public decimal QtyReserved { get; set; }
    public decimal QtyPicked { get; set; }
    public string Status { get; set; } = "RESERVED";             // RESERVED / PICKED / RELEASED
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "";
    public DateTime? ReleasedAt { get; set; }
    public string? ReleasedBy { get; set; }

    public Warehouse? Warehouse { get; set; }
    public Product? Product { get; set; }
}

/// <summary>
/// Tác vụ cất hàng lên kệ Bin (Bin Putaway Task) sau khi nhập kho.
/// </summary>
public class WmsPutawayTask : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TaskNo { get; set; } = "";
    public int StockDocId { get; set; }
    public string DocCode { get; set; } = "";
    public int WarehouseId { get; set; }
    public int ProductId { get; set; }
    public string? ProductLotNo { get; set; }
    public string? SerialNo { get; set; }
    public decimal Qty { get; set; }
    public string SuggestedBinCode { get; set; } = "";
    public string? ActualBinCode { get; set; }
    public string ZoneType { get; set; } = "AMBIENT";            // AMBIENT / COLD / QUARANTINE / STAGING
    public string Status { get; set; } = "PENDING";              // PENDING / COMPLETED
    public string? AssignedTo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public string? CompletedBy { get; set; }
    public string? Remark { get; set; }

    public Warehouse? Warehouse { get; set; }
    public Product? Product { get; set; }
}

/// <summary>
/// Lô soạn hàng - đóng gói - giao vận (Pick-Pack-Ship Wave).
/// </summary>
public class WmsPickWave : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string WaveNo { get; set; } = "";
    public int WarehouseId { get; set; }
    public string Status { get; set; } = "DRAFT";                // DRAFT -> RELEASED -> PICKING -> PACKED -> SHIPPED -> DELIVERED
    public int TotalOrders { get; set; }
    public decimal TotalQty { get; set; }
    public decimal PickedQty { get; set; }
    public int PackedCartons { get; set; }
    public string? CarrierName { get; set; }
    public string? VehiclePlate { get; set; }
    public string? TrackingNo { get; set; }
    public string? PodSignedBy { get; set; }
    public DateTime? PodAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public DateTime? PackedAt { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "";
    public string? Remark { get; set; }

    public Warehouse? Warehouse { get; set; }
    public List<WmsPickWaveTask> Tasks { get; set; } = [];
}

/// <summary>
/// Dòng lấy hàng theo tuyến Bin &amp; Lô FEFO trong Wave Pick-Pack-Ship.
/// </summary>
public class WmsPickWaveTask : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int WaveId { get; set; }
    public string OrderNo { get; set; } = "";
    public int? StockDocId { get; set; }
    public int ProductId { get; set; }
    public string BinCode { get; set; } = "";
    public string? ProductLotNo { get; set; }
    public DateTime? ExpiredDate { get; set; }
    public decimal QtyRequested { get; set; }
    public decimal QtyPicked { get; set; }
    public string? CartonNo { get; set; }
    public string? SsccCode { get; set; }
    public string Status { get; set; } = "PENDING";              // PENDING -> PICKED -> PACKED
    public DateTime? PickedAt { get; set; }
    public string? PickedBy { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public WmsPickWave Wave { get; set; } = null!;
    public Product? Product { get; set; }
}
