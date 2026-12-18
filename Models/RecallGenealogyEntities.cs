namespace MiniWMS.Models;

/// <summary>
/// Cạnh đồ thị phả hệ lô hàng / serial đa chặng (Receiving PNK -> Putaway Bin -> Pallet -> PickWave -> PXK -> Đại lý -> Cách ly).
/// </summary>
public class LotGenealogyEdge : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string EdgeCode { get; set; } = "";
    public string SourceNodeType { get; set; } = "RECEIVING_PNK";
    public string SourceNodeId { get; set; } = "";
    public string SourceLabel { get; set; } = "";
    public string TargetNodeType { get; set; } = "PUTAWAY_BIN";
    public string TargetNodeId { get; set; } = "";
    public string TargetLabel { get; set; } = "";
    public string LotNo { get; set; } = "";
    public string? SerialNo { get; set; }
    public int? ProductId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int? WarehouseId { get; set; }
    public string WarehouseCode { get; set; } = "";
    public string BinCode { get; set; } = "";
    public string? PalletCode { get; set; }
    public string? DocCode { get; set; }
    public string? DealerCode { get; set; }
    public string? DealerName { get; set; }
    public decimal Qty { get; set; }
    public string EdgeRelation { get; set; } = "PUTAWAY_TO_BIN";
    public DateTime EventAtUtc { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "system";
    public string? MetadataJson { get; set; }
}

/// <summary>
/// Chiến dịch mô phỏng &amp; thực thi thu hồi lô hàng / serial (Mock Recall &amp; Quarantine Hold).
/// </summary>
public class RecallCampaign : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CampaignCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string TargetLotOrSerial { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string Severity { get; set; } = "HIGH"; // CRITICAL | HIGH | MEDIUM | LOW
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "SIMULATED"; // SIMULATED | QUARANTINED | CLOSED
    public string Direction { get; set; } = "BOTH"; // BOTH | FORWARD | BACKWARD
    public string BlastRadiusSummaryJson { get; set; } = "{}";
    public int ImpactedLotsCount { get; set; }
    public int ImpactedBinsCount { get; set; }
    public int ImpactedDealersCount { get; set; }
    public decimal TotalAffectedQty { get; set; }
    public decimal InStockQty { get; set; }
    public decimal ShippedQty { get; set; }
    public decimal QuarantinedQty { get; set; }
    public decimal EstimatedExposureValue { get; set; }
    public string CreatedBy { get; set; } = "system";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? QuarantinedBy { get; set; }
    public DateTime? QuarantinedAtUtc { get; set; }
    public string? Notes { get; set; }
}
