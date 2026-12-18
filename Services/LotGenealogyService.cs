using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

public sealed record GenealogyNodeDto(
    string NodeKey,
    string NodeType,
    string NodeId,
    string Label,
    int Hop,
    string PathDirection,
    string? LotNo,
    string? SerialNo,
    string? ProductCode,
    string? ProductName,
    string? WarehouseCode,
    string? BinCode,
    string? PalletCode,
    string? DocCode,
    string? DealerName,
    decimal Qty,
    string Status);

public sealed record GenealogyEdgeDto(
    string EdgeCode,
    string SourceKey,
    string TargetKey,
    string SourceNodeType,
    string SourceNodeId,
    string TargetNodeType,
    string TargetNodeId,
    string EdgeRelation,
    string LotNo,
    string? SerialNo,
    string? BinCode,
    string? PalletCode,
    string? DocCode,
    string? DealerName,
    decimal Qty,
    DateTime EventAtUtc);

public sealed record LotBinStockDto(
    int BalanceLotId,
    int WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    string InvCode,
    string ProductCode,
    string ProductName,
    string ProductLotNo,
    decimal QtyTotalOk,
    decimal QtyAvailOk,
    decimal QtyBlockOk,
    decimal QtyTotalNg,
    DateTime? ExpiredDate);

public sealed record BlastRadiusSummaryDto(
    string TargetLotOrSerial,
    string ProductCode,
    string ProductName,
    int TotalNodes,
    int TotalEdges,
    int ImpactedLotsCount,
    int ImpactedBinsCount,
    int ImpactedPalletsCount,
    int ImpactedDocsCount,
    int ImpactedDealersCount,
    decimal TotalAffectedQty,
    decimal InStockTotalQty,
    decimal InStockAvailableQty,
    decimal QuarantinedBlockQty,
    decimal ShippedQty,
    decimal EstimatedExposureValue,
    List<string> ImpactedLots,
    List<string> ImpactedBins,
    List<string> ImpactedPallets,
    List<string> ImpactedDocs,
    List<string> ImpactedDealers);

public sealed record GenealogyTraceResultDto(
    string Query,
    string Direction,
    int MaxDepth,
    bool Found,
    BlastRadiusSummaryDto BlastRadius,
    List<GenealogyNodeDto> Nodes,
    List<GenealogyEdgeDto> Edges,
    List<LotBinStockDto> BinStocks);

public sealed class SimulateRecallRequest
{
    public string TargetLotOrSerial { get; set; } = "";
    public string? Title { get; set; }
    public string Severity { get; set; } = "HIGH";
    public string Reason { get; set; } = "";
    public string Direction { get; set; } = "BOTH";
    public int MaxDepth { get; set; } = 8;
}

public sealed class QuarantineRecallRequest
{
    public List<string>? BinCodes { get; set; }
    public decimal? MaxQtyPerBin { get; set; }
    public string? Reason { get; set; }
}

public sealed record RecallCampaignDto(
    int Id,
    string CampaignCode,
    string Title,
    string TargetLotOrSerial,
    string ProductCode,
    string ProductName,
    string Severity,
    string Reason,
    string Status,
    string Direction,
    int ImpactedLotsCount,
    int ImpactedBinsCount,
    int ImpactedDealersCount,
    decimal TotalAffectedQty,
    decimal InStockQty,
    decimal ShippedQty,
    decimal QuarantinedQty,
    decimal EstimatedExposureValue,
    string CreatedBy,
    DateTime CreatedAtUtc,
    string? QuarantinedBy,
    DateTime? QuarantinedAtUtc,
    string? Notes,
    BlastRadiusSummaryDto? BlastRadius);

public interface ILotGenealogyService
{
    Task<object> ListCatalogAsync(CancellationToken ct = default);
    Task<GenealogyTraceResultDto> TraceGenealogyAsync(string lotOrSerial, string? direction = "BOTH", int maxDepth = 8, CancellationToken ct = default);
    Task<List<RecallCampaignDto>> ListCampaignsAsync(CancellationToken ct = default);
    Task<(bool ok, string msg, RecallCampaignDto? campaign, GenealogyTraceResultDto? trace)> SimulateRecallAsync(SimulateRecallRequest req, string actor, CancellationToken ct = default);
    Task<(bool ok, string msg, RecallCampaignDto? campaign, List<LotBinStockDto> updatedStocks)> QuarantineRecallAsync(int campaignId, QuarantineRecallRequest req, string actor, CancellationToken ct = default);
}

public class LotGenealogyService(AppDbContext db, IAuditTrailService auditTrail) : ILotGenealogyService
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public static async Task EnsureSchemaAndSeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        var isPg = db.Database.IsNpgsql();
        var defOrg = TenantContext.DefaultOrgId;

        if (isPg)
        {
            const string S = "miniwms";
            var ddl = new[]
            {
                $"CREATE TABLE IF NOT EXISTS {S}.\"LotGenealogyEdges\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{defOrg}', \"EdgeCode\" text NOT NULL DEFAULT '', \"SourceNodeType\" text NOT NULL DEFAULT 'RECEIVING_PNK', \"SourceNodeId\" text NOT NULL DEFAULT '', \"SourceLabel\" text NOT NULL DEFAULT '', \"TargetNodeType\" text NOT NULL DEFAULT 'PUTAWAY_BIN', \"TargetNodeId\" text NOT NULL DEFAULT '', \"TargetLabel\" text NOT NULL DEFAULT '', \"LotNo\" text NOT NULL DEFAULT '', \"SerialNo\" text NULL, \"ProductId\" integer NULL, \"ProductCode\" text NOT NULL DEFAULT '', \"ProductName\" text NOT NULL DEFAULT '', \"WarehouseId\" integer NULL, \"WarehouseCode\" text NOT NULL DEFAULT '', \"BinCode\" text NOT NULL DEFAULT '', \"PalletCode\" text NULL, \"DocCode\" text NULL, \"DealerCode\" text NULL, \"DealerName\" text NULL, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"EdgeRelation\" text NOT NULL DEFAULT 'PUTAWAY_TO_BIN', \"EventAtUtc\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT 'system', \"MetadataJson\" text NULL)",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_LotGenealogyEdges_Org_EdgeCode\" ON {S}.\"LotGenealogyEdges\" (\"OrgId\", \"EdgeCode\")",
                $"CREATE INDEX IF NOT EXISTS \"IX_LotGenealogyEdges_Org_Lot\" ON {S}.\"LotGenealogyEdges\" (\"OrgId\", \"LotNo\", \"SerialNo\")",
                $"CREATE TABLE IF NOT EXISTS {S}.\"RecallCampaigns\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{defOrg}', \"CampaignCode\" text NOT NULL DEFAULT '', \"Title\" text NOT NULL DEFAULT '', \"TargetLotOrSerial\" text NOT NULL DEFAULT '', \"ProductCode\" text NOT NULL DEFAULT '', \"ProductName\" text NOT NULL DEFAULT '', \"Severity\" text NOT NULL DEFAULT 'HIGH', \"Reason\" text NOT NULL DEFAULT '', \"Status\" text NOT NULL DEFAULT 'SIMULATED', \"Direction\" text NOT NULL DEFAULT 'BOTH', \"BlastRadiusSummaryJson\" text NOT NULL DEFAULT '{{}}', \"ImpactedLotsCount\" integer NOT NULL DEFAULT 0, \"ImpactedBinsCount\" integer NOT NULL DEFAULT 0, \"ImpactedDealersCount\" integer NOT NULL DEFAULT 0, \"TotalAffectedQty\" numeric(18,2) NOT NULL DEFAULT 0, \"InStockQty\" numeric(18,2) NOT NULL DEFAULT 0, \"ShippedQty\" numeric(18,2) NOT NULL DEFAULT 0, \"QuarantinedQty\" numeric(18,2) NOT NULL DEFAULT 0, \"EstimatedExposureValue\" numeric(18,2) NOT NULL DEFAULT 0, \"CreatedBy\" text NOT NULL DEFAULT 'system', \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now(), \"QuarantinedBy\" text NULL, \"QuarantinedAtUtc\" timestamp NULL, \"Notes\" text NULL)",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_RecallCampaigns_Org_Code\" ON {S}.\"RecallCampaigns\" (\"OrgId\", \"CampaignCode\")"
            };
            await AuditTrailService.ExecuteDdlAsync(db, ddl, ct);
        }
        else if (db.Database.IsSqlite())
        {
            var ddl = new[]
            {
                """
                CREATE TABLE IF NOT EXISTS "LotGenealogyEdges" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_LotGenealogyEdges" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "EdgeCode" TEXT NOT NULL,
                    "SourceNodeType" TEXT NOT NULL,
                    "SourceNodeId" TEXT NOT NULL,
                    "SourceLabel" TEXT NOT NULL,
                    "TargetNodeType" TEXT NOT NULL,
                    "TargetNodeId" TEXT NOT NULL,
                    "TargetLabel" TEXT NOT NULL,
                    "LotNo" TEXT NOT NULL,
                    "SerialNo" TEXT NULL,
                    "ProductId" INTEGER NULL,
                    "ProductCode" TEXT NOT NULL,
                    "ProductName" TEXT NOT NULL,
                    "WarehouseId" INTEGER NULL,
                    "WarehouseCode" TEXT NOT NULL,
                    "BinCode" TEXT NOT NULL,
                    "PalletCode" TEXT NULL,
                    "DocCode" TEXT NULL,
                    "DealerCode" TEXT NULL,
                    "DealerName" TEXT NULL,
                    "Qty" TEXT NOT NULL DEFAULT '0',
                    "EdgeRelation" TEXT NOT NULL,
                    "EventAtUtc" TEXT NOT NULL,
                    "CreatedBy" TEXT NOT NULL,
                    "MetadataJson" TEXT NULL
                );
                """,
                """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_LotGenealogyEdges_OrgId_EdgeCode"
                ON "LotGenealogyEdges" ("OrgId", "EdgeCode");
                """,
                """
                CREATE INDEX IF NOT EXISTS "IX_LotGenealogyEdges_OrgId_LotNo_SerialNo"
                ON "LotGenealogyEdges" ("OrgId", "LotNo", "SerialNo");
                """,
                """
                CREATE TABLE IF NOT EXISTS "RecallCampaigns" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_RecallCampaigns" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "CampaignCode" TEXT NOT NULL,
                    "Title" TEXT NOT NULL,
                    "TargetLotOrSerial" TEXT NOT NULL,
                    "ProductCode" TEXT NOT NULL,
                    "ProductName" TEXT NOT NULL,
                    "Severity" TEXT NOT NULL,
                    "Reason" TEXT NOT NULL,
                    "Status" TEXT NOT NULL,
                    "Direction" TEXT NOT NULL,
                    "BlastRadiusSummaryJson" TEXT NOT NULL DEFAULT '{}',
                    "ImpactedLotsCount" INTEGER NOT NULL DEFAULT 0,
                    "ImpactedBinsCount" INTEGER NOT NULL DEFAULT 0,
                    "ImpactedDealersCount" INTEGER NOT NULL DEFAULT 0,
                    "TotalAffectedQty" TEXT NOT NULL DEFAULT '0',
                    "InStockQty" TEXT NOT NULL DEFAULT '0',
                    "ShippedQty" TEXT NOT NULL DEFAULT '0',
                    "QuarantinedQty" TEXT NOT NULL DEFAULT '0',
                    "EstimatedExposureValue" TEXT NOT NULL DEFAULT '0',
                    "CreatedBy" TEXT NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL,
                    "QuarantinedBy" TEXT NULL,
                    "QuarantinedAtUtc" TEXT NULL,
                    "Notes" TEXT NULL
                );
                """,
                """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_RecallCampaigns_OrgId_CampaignCode"
                ON "RecallCampaigns" ("OrgId", "CampaignCode");
                """
            };
            await AuditTrailService.ExecuteDdlAsync(db, ddl, ct);
        }

        await SeedDefaultsAsync(db, ct);
    }

    public static async Task SeedDefaultsAsync(AppDbContext db, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        if (!await db.LotGenealogyEdges.AsNoTracking().AnyAsync(ct))
        {
            var edges = new List<LotGenealogyEdge>
            {
                // Chuỗi 1: LOT-2607-A1 (PT-LOC-DAU) — PNK -> Putaway Bin -> Pallet -> PickWave -> PXK -> 2 Đại lý
                NewEdge("EDGE-001", "SUPPLIER_PO", "NCC-HTC", "NCC Hyundai Thành Công", "RECEIVING_PNK", "PN260801-001", "PNK PN260801-001",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", null, "PN260801-001", null, null,
                    120m, "RECEIVED_INTO_LOT", now.AddDays(-20)),
                NewEdge("EDGE-002", "RECEIVING_PNK", "PN260801-001", "PNK PN260801-001", "PUTAWAY_BIN", "KHO-HN-A1", "Bin KHO-HN-A1 (Kệ A1)",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", null, "PUT-2608-001", null, null,
                    120m, "PUTAWAY_TO_BIN", now.AddDays(-19)),
                NewEdge("EDGE-003", "PUTAWAY_BIN", "KHO-HN-A1", "Bin KHO-HN-A1 (Kệ A1)", "PALLET_SSCC", "PLT-HN-001", "Pallet PLT-HN-001 (SSCC-01)",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", "PLT-HN-001", "PUT-2608-001", null, null,
                    20m, "PALLETIZED_IN", now.AddDays(-15)),
                NewEdge("EDGE-004", "PALLET_SSCC", "PLT-HN-001", "Pallet PLT-HN-001 (SSCC-01)", "PICK_WAVE", "WAVE-2608-001", "Pick Wave WAVE-2608-001",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", "PLT-HN-001", "WAVE-2608-001", null, null,
                    10m, "PICKED_FOR_WAVE", now.AddDays(-10)),
                NewEdge("EDGE-005", "PICK_WAVE", "WAVE-2608-001", "Pick Wave WAVE-2608-001", "OUTBOUND_PXK", "PX260810-001", "PXK PX260810-001",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", "PLT-HN-001", "PX260810-001", null, null,
                    10m, "DISPATCHED_TO_PXK", now.AddDays(-9)),
                NewEdge("EDGE-006", "OUTBOUND_PXK", "PX260810-001", "PXK PX260810-001", "DEALER", "DL-HN-MD", "Xưởng Dịch vụ Mỹ Đình",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", "PLT-HN-001", "PX260810-001", "DL-HN-MD", "Xưởng Dịch vụ Mỹ Đình",
                    10m, "SHIPPED_TO_DEALER", now.AddDays(-8)),
                NewEdge("EDGE-007", "PALLET_SSCC", "PLT-HN-001", "Pallet PLT-HN-001 (SSCC-01)", "OUTBOUND_PXK", "PXTP260825-001", "PXK PXTP260825-001",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", "PLT-HN-001", "PXTP260825-001", null, null,
                    10m, "DISPATCHED_TO_PXK", now.AddDays(-5)),
                NewEdge("EDGE-008", "OUTBOUND_PXK", "PXTP260825-001", "PXK PXTP260825-001", "DEALER", "DL-HN-01", "Đại lý Hyundai Giải Phóng",
                    "LOT-2607-A1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A1", "PLT-HN-001", "PXTP260825-001", "DL-HN-01", "Đại lý Hyundai Giải Phóng",
                    10m, "SHIPPED_TO_DEALER", now.AddDays(-4)),

                // Chuỗi 2: LOT-2608-B1 (PT-LOC-DAU) — KHO-HN-A2 -> PLT-HN-002 -> PXTP260825-001 -> Đại lý Giải Phóng
                NewEdge("EDGE-009", "SUPPLIER_PO", "NCC-HTC", "NCC Hyundai Thành Công", "RECEIVING_PNK", "PN260801-001", "PNK PN260801-001",
                    "LOT-2608-B1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A2", null, "PN260801-001", null, null,
                    80m, "RECEIVED_INTO_LOT", now.AddDays(-18)),
                NewEdge("EDGE-010", "RECEIVING_PNK", "PN260801-001", "PNK PN260801-001", "PUTAWAY_BIN", "KHO-HN-A2", "Bin KHO-HN-A2 (Kệ A2)",
                    "LOT-2608-B1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A2", null, "PUT-2608-002", null, null,
                    80m, "PUTAWAY_TO_BIN", now.AddDays(-17)),
                NewEdge("EDGE-011", "PUTAWAY_BIN", "KHO-HN-A2", "Bin KHO-HN-A2 (Kệ A2)", "PALLET_SSCC", "PLT-HN-002", "Pallet PLT-HN-002 (SSCC-02)",
                    "LOT-2608-B1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A2", "PLT-HN-002", "PUT-2608-002", null, null,
                    5m, "PALLETIZED_IN", now.AddDays(-6)),
                NewEdge("EDGE-012", "PALLET_SSCC", "PLT-HN-002", "Pallet PLT-HN-002 (SSCC-02)", "OUTBOUND_PXK", "PXTP260825-001", "PXK PXTP260825-001",
                    "LOT-2608-B1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A2", "PLT-HN-002", "PXTP260825-001", null, null,
                    5m, "DISPATCHED_TO_PXK", now.AddDays(-5)),
                NewEdge("EDGE-013", "OUTBOUND_PXK", "PXTP260825-001", "PXK PXTP260825-001", "DEALER", "DL-HN-01", "Đại lý Hyundai Giải Phóng",
                    "LOT-2608-B1", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HN", "KHO-HN-A2", "PLT-HN-002", "PXTP260825-001", "DL-HN-01", "Đại lý Hyundai Giải Phóng",
                    5m, "SHIPPED_TO_DEALER", now.AddDays(-4)),

                // Chuỗi 3: LOT-NHOT-01 (PT-DAU-NHOT) — KHO-HN-B1 -> WAVE-2608-002 -> Đại lý Sài Gòn
                NewEdge("EDGE-014", "SUPPLIER_PO", "NCC-SHELL-VN", "Shell Lubricants VN", "RECEIVING_PNK", "PN260801-001", "PNK PN260801-001",
                    "LOT-NHOT-01", null, "PT-DAU-NHOT", "Dầu nhớt động cơ 5W-30", "KHO-HN", "KHO-HN-B1", null, "PN260801-001", null, null,
                    200m, "RECEIVED_INTO_LOT", now.AddDays(-16)),
                NewEdge("EDGE-015", "RECEIVING_PNK", "PN260801-001", "PNK PN260801-001", "PUTAWAY_BIN", "KHO-HN-B1", "Bin KHO-HN-B1 (Kệ Dầu mỡ)",
                    "LOT-NHOT-01", null, "PT-DAU-NHOT", "Dầu nhớt động cơ 5W-30", "KHO-HN", "KHO-HN-B1", null, "PUT-2608-001", null, null,
                    200m, "PUTAWAY_TO_BIN", now.AddDays(-15)),
                NewEdge("EDGE-016", "PUTAWAY_BIN", "KHO-HN-B1", "Bin KHO-HN-B1 (Kệ Dầu mỡ)", "PALLET_SSCC", "PLT-HN-004", "Pallet PLT-HN-004 (SSCC-04)",
                    "LOT-NHOT-01", null, "PT-DAU-NHOT", "Dầu nhớt động cơ 5W-30", "KHO-HN", "KHO-HN-B1", "PLT-HN-004", "WAVE-2608-002", null, null,
                    60m, "PALLETIZED_IN", now.AddDays(-7)),
                NewEdge("EDGE-017", "PALLET_SSCC", "PLT-HN-004", "Pallet PLT-HN-004 (SSCC-04)", "PICK_WAVE", "WAVE-2608-002", "Pick Wave WAVE-2608-002",
                    "LOT-NHOT-01", null, "PT-DAU-NHOT", "Dầu nhớt động cơ 5W-30", "KHO-HN", "KHO-HN-B1", "PLT-HN-004", "WAVE-2608-002", null, null,
                    60m, "PICKED_FOR_WAVE", now.AddDays(-6)),
                NewEdge("EDGE-018", "PICK_WAVE", "WAVE-2608-002", "Pick Wave WAVE-2608-002", "DEALER", "DL-HCM-01", "Đại lý Hyundai Sài Gòn",
                    "LOT-NHOT-01", null, "PT-DAU-NHOT", "Dầu nhớt động cơ 5W-30", "KHO-HN", "KHO-HN-B1", "PLT-HN-004", "WAVE-2608-002", "DL-HCM-01", "Đại lý Hyundai Sài Gòn",
                    60m, "SHIPPED_TO_DEALER", now.AddDays(-5)),

                // Chuỗi 4: LOT-HCM-01 (PT-LOC-DAU tại HCM)
                NewEdge("EDGE-019", "RECEIVING_PNK", "PN260801-002", "PNK PN260801-002 (HCM)", "PUTAWAY_BIN", "KHO-HCM-B1", "Bin KHO-HCM-B1",
                    "LOT-HCM-01", null, "PT-LOC-DAU", "Lọc dầu động cơ", "KHO-HCM", "KHO-HCM-B1", null, "PN260801-002", null, null,
                    80m, "PUTAWAY_TO_BIN", now.AddDays(-14)),

                // Chuỗi 5: Serial Ắc quy SN-ACQUY-2608-901
                NewEdge("EDGE-020", "RECEIVING_PNK", "PN260820-001", "PNK PN260820-001", "PUTAWAY_BIN", "KHO-HN-A1", "Bin KHO-HN-A1 (Kệ A1)",
                    "LOT-AQ-08", "SN-ACQUY-2608-901", "PT-ACQUY", "Ắc quy 12V-60Ah", "KHO-HN", "KHO-HN-A1", "PLT-HN-005", "PN260820-001", null, null,
                    1m, "PUTAWAY_TO_BIN", now.AddDays(-3)),
                NewEdge("EDGE-021", "RECEIVING_PNK", "PN260820-001", "PNK PN260820-001", "PUTAWAY_BIN", "KHO-HN-A1", "Bin KHO-HN-A1 (Kệ A1)",
                    "LOT-AQ-08", "SN-ACQUY-2608-902", "PT-ACQUY", "Ắc quy 12V-60Ah", "KHO-HN", "KHO-HN-A1", "PLT-HN-005", "PN260820-001", null, null,
                    1m, "PUTAWAY_TO_BIN", now.AddDays(-3))
            };

            db.LotGenealogyEdges.AddRange(edges);
            await db.SaveChangesAsync(ct);
        }

        if (!await db.RecallCampaigns.AsNoTracking().AnyAsync(ct))
        {
            var initialBlast = new BlastRadiusSummaryDto(
                TargetLotOrSerial: "LOT-2608-B1",
                ProductCode: "PT-LOC-DAU",
                ProductName: "Lọc dầu động cơ",
                TotalNodes: 6,
                TotalEdges: 5,
                ImpactedLotsCount: 1,
                ImpactedBinsCount: 1,
                ImpactedPalletsCount: 1,
                ImpactedDocsCount: 3,
                ImpactedDealersCount: 1,
                TotalAffectedQty: 80m,
                InStockTotalQty: 75m,
                InStockAvailableQty: 75m,
                QuarantinedBlockQty: 0m,
                ShippedQty: 5m,
                EstimatedExposureValue: 6_800_000m,
                ImpactedLots: ["LOT-2608-B1"],
                ImpactedBins: ["KHO-HN-A2"],
                ImpactedPallets: ["PLT-HN-002"],
                ImpactedDocs: ["PN260801-001", "PUT-2608-002", "PXTP260825-001"],
                ImpactedDealers: ["Đại lý Hyundai Giải Phóng"]);

            db.RecallCampaigns.Add(new RecallCampaign
            {
                CampaignCode = "RCL-202608-001",
                Title = "Mô phỏng thu hồi Lô LOT-2608-B1 (Kiểm tra van hồi dầu)",
                TargetLotOrSerial = "LOT-2608-B1",
                ProductCode = "PT-LOC-DAU",
                ProductName = "Lọc dầu động cơ",
                Severity = "HIGH",
                Reason = "Cảnh báo KCS từ nhà cung cấp về sai lệch áp suất van an toàn trên lô LOT-2608-B1",
                Status = "SIMULATED",
                Direction = "BOTH",
                BlastRadiusSummaryJson = JsonSerializer.Serialize(initialBlast, JsonOpts),
                ImpactedLotsCount = 1,
                ImpactedBinsCount = 1,
                ImpactedDealersCount = 1,
                TotalAffectedQty = 80m,
                InStockQty = 75m,
                ShippedQty = 5m,
                QuarantinedQty = 0m,
                EstimatedExposureValue = 6_800_000m,
                CreatedBy = "quanly.kho@vinawms.vn",
                CreatedAtUtc = now.AddHours(-12),
                Notes = "Chiến dịch mô phỏng sẵn sàng kích hoạt cách ly kho."
            });
            await db.SaveChangesAsync(ct);
        }
    }

    private static LotGenealogyEdge NewEdge(
        string code,
        string srcType, string srcId, string srcLabel,
        string tgtType, string tgtId, string tgtLabel,
        string lotNo, string? serialNo,
        string productCode, string productName,
        string whCode, string binCode,
        string? palletCode, string? docCode,
        string? dealerCode, string? dealerName,
        decimal qty, string relation, DateTime eventAtUtc) => new()
        {
            EdgeCode = code,
            SourceNodeType = srcType,
            SourceNodeId = srcId,
            SourceLabel = srcLabel,
            TargetNodeType = tgtType,
            TargetNodeId = tgtId,
            TargetLabel = tgtLabel,
            LotNo = lotNo,
            SerialNo = serialNo,
            ProductCode = productCode,
            ProductName = productName,
            WarehouseCode = whCode,
            BinCode = binCode,
            PalletCode = palletCode,
            DocCode = docCode,
            DealerCode = dealerCode,
            DealerName = dealerName,
            Qty = qty,
            EdgeRelation = relation,
            EventAtUtc = eventAtUtc,
            CreatedBy = "seed"
        };

    public async Task<object> ListCatalogAsync(CancellationToken ct = default)
    {
        var edgeLots = await db.LotGenealogyEdges.AsNoTracking()
            .Select(e => new { e.LotNo, e.SerialNo, e.ProductCode, e.ProductName, e.WarehouseCode })
            .ToListAsync(ct);

        var balanceLots = await db.InvBalanceLots.AsNoTracking()
            .Include(l => l.Product)
            .Include(l => l.Warehouse)
            .Select(l => new
            {
                lotNo = l.ProductLotNo,
                productCode = l.Product != null ? l.Product.Code : "",
                productName = l.Product != null ? l.Product.Name : "",
                warehouseCode = l.Warehouse != null ? l.Warehouse.Code : "",
                invCode = l.InvCode,
                qtyTotalOk = l.QtyTotalOk,
                qtyAvailOk = l.QtyAvailOk,
                qtyBlockOk = l.QtyBlockOk,
                expiredDate = l.ExpiredDate
            })
            .ToListAsync(ct);

        var balanceSerials = await db.InvBalanceSerials.AsNoTracking()
            .Include(s => s.Product)
            .Select(s => new
            {
                serialNo = s.SerialNo,
                lotNo = s.ProductLotNo ?? "",
                productCode = s.Product != null ? s.Product.Code : "",
                status = s.Status,
                blockStatus = s.BlockStatus
            })
            .Take(50)
            .ToListAsync(ct);

        var quickTargets = edgeLots
            .Select(x => x.LotNo)
            .Concat(edgeLots.Where(x => !string.IsNullOrWhiteSpace(x.SerialNo)).Select(x => x.SerialNo!))
            .Concat(balanceLots.Select(x => x.lotNo))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        var campaigns = await ListCampaignsAsync(ct);

        return new
        {
            quickTargets,
            lots = balanceLots,
            serials = balanceSerials,
            campaigns
        };
    }

    public async Task<GenealogyTraceResultDto> TraceGenealogyAsync(
        string lotOrSerial,
        string? direction = "BOTH",
        int maxDepth = 8,
        CancellationToken ct = default)
    {
        var query = (lotOrSerial ?? "").Trim();
        var dir = NormalizeDirection(direction);
        maxDepth = Math.Clamp(maxDepth <= 0 ? 8 : maxDepth, 1, 20);

        if (string.IsNullOrWhiteSpace(query))
        {
            return new GenealogyTraceResultDto(
                Query: "",
                Direction: dir,
                MaxDepth: maxDepth,
                Found: false,
                BlastRadius: EmptyBlastRadius(""),
                Nodes: [],
                Edges: [],
                BinStocks: []);
        }

        // 1. Nạp đồ thị từ bảng LotGenealogyEdges + chiếu thêm dữ liệu sống từ Putaway / PickWave / InvInLots
        var allEdges = await BuildCombinedGraphAsync(ct);

        // 2. Xác định các cạnh gốc khớp LotNo / SerialNo / NodeId / DocCode / PalletCode
        var matchedEdges = allEdges.Where(e =>
            EqualsIgnoreCase(e.LotNo, query) ||
            EqualsIgnoreCase(e.SerialNo, query) ||
            EqualsIgnoreCase(e.SourceNodeId, query) ||
            EqualsIgnoreCase(e.TargetNodeId, query) ||
            EqualsIgnoreCase(e.DocCode, query) ||
            EqualsIgnoreCase(e.PalletCode, query)).ToList();

        // Nếu chưa khớp tuyệt đối, thử Contains
        if (matchedEdges.Count == 0)
        {
            matchedEdges = allEdges.Where(e =>
                ContainsIgnoreCase(e.LotNo, query) ||
                ContainsIgnoreCase(e.SerialNo, query) ||
                ContainsIgnoreCase(e.SourceNodeId, query) ||
                ContainsIgnoreCase(e.TargetNodeId, query)).ToList();
        }

        var matchedLots = matchedEdges.Select(e => e.LotNo).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (matchedLots.Count == 0)
        {
            // Kiểm tra xem query có nằm trong InvBalanceSerials hoặc InvBalanceLots không
            var serMatch = await db.InvBalanceSerials.AsNoTracking()
                .FirstOrDefaultAsync(s => s.SerialNo == query, ct);
            if (serMatch != null && !string.IsNullOrWhiteSpace(serMatch.ProductLotNo))
                matchedLots.Add(serMatch.ProductLotNo);

            var lotExists = await db.InvBalanceLots.AsNoTracking()
                .AnyAsync(l => l.ProductLotNo == query, ct);
            if (lotExists && !matchedLots.Contains(query, StringComparer.OrdinalIgnoreCase))
                matchedLots.Add(query);
        }

        // 3. Multi-hop BFS Forward & Backward
        var visitedNodes = new Dictionary<string, GenealogyNodeDto>(StringComparer.OrdinalIgnoreCase);
        var visitedEdges = new Dictionary<string, GenealogyEdgeDto>(StringComparer.OrdinalIgnoreCase);

        var outgoing = allEdges.GroupBy(e => NodeKey(e.SourceNodeType, e.SourceNodeId), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);
        var incoming = allEdges.GroupBy(e => NodeKey(e.TargetNodeType, e.TargetNodeId), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var seedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in matchedEdges)
        {
            var srcKey = NodeKey(e.SourceNodeType, e.SourceNodeId);
            var tgtKey = NodeKey(e.TargetNodeType, e.TargetNodeId);
            seedKeys.Add(srcKey);
            seedKeys.Add(tgtKey);

            visitedNodes.TryAdd(srcKey, new GenealogyNodeDto(
                srcKey, e.SourceNodeType, e.SourceNodeId, e.SourceLabel, 0, "ROOT",
                e.LotNo, e.SerialNo, e.ProductCode, e.ProductName, e.WarehouseCode,
                e.BinCode, e.PalletCode, e.DocCode, e.DealerName, e.Qty, "ACTIVE"));
            visitedNodes.TryAdd(tgtKey, new GenealogyNodeDto(
                tgtKey, e.TargetNodeType, e.TargetNodeId, e.TargetLabel, 0, "ROOT",
                e.LotNo, e.SerialNo, e.ProductCode, e.ProductName, e.WarehouseCode,
                e.BinCode, e.PalletCode, e.DocCode, e.DealerName, e.Qty,
                e.TargetNodeType == "QUARANTINE_HOLD" ? "QUARANTINED" : "ACTIVE"));

            visitedEdges.TryAdd(e.EdgeCode, ToEdgeDto(e));
        }

        // Forward BFS
        if (dir is "BOTH" or "FORWARD")
        {
            var qFwd = new Queue<(string Key, int Depth)>();
            var seenFwd = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var k in seedKeys)
            {
                qFwd.Enqueue((k, 0));
                seenFwd.Add(k);
            }

            while (qFwd.Count > 0)
            {
                var (curKey, depth) = qFwd.Dequeue();
                if (depth >= maxDepth) continue;
                if (!outgoing.TryGetValue(curKey, out var outs)) continue;

                foreach (var e in outs)
                {
                    // Giữ đúng chuỗi lô nếu đang truy theo một lô cụ thể, trừ trường hợp cùng chứng từ/pallet
                    if (matchedLots.Count > 0 && !matchedLots.Contains(e.LotNo, StringComparer.OrdinalIgnoreCase) &&
                        !EqualsIgnoreCase(e.SerialNo, query))
                    {
                        continue;
                    }

                    visitedEdges.TryAdd(e.EdgeCode, ToEdgeDto(e));
                    var nextKey = NodeKey(e.TargetNodeType, e.TargetNodeId);
                    if (!visitedNodes.ContainsKey(nextKey))
                    {
                        visitedNodes[nextKey] = new GenealogyNodeDto(
                            nextKey, e.TargetNodeType, e.TargetNodeId, e.TargetLabel, depth + 1, "FORWARD",
                            e.LotNo, e.SerialNo, e.ProductCode, e.ProductName, e.WarehouseCode,
                            e.BinCode, e.PalletCode, e.DocCode, e.DealerName, e.Qty,
                            e.TargetNodeType == "QUARANTINE_HOLD" ? "QUARANTINED" : "ACTIVE");
                    }

                    if (seenFwd.Add(nextKey))
                        qFwd.Enqueue((nextKey, depth + 1));
                }
            }
        }

        // Backward BFS
        if (dir is "BOTH" or "BACKWARD")
        {
            var qBack = new Queue<(string Key, int Depth)>();
            var seenBack = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var k in seedKeys)
            {
                qBack.Enqueue((k, 0));
                seenBack.Add(k);
            }

            while (qBack.Count > 0)
            {
                var (curKey, depth) = qBack.Dequeue();
                if (depth >= maxDepth) continue;
                if (!incoming.TryGetValue(curKey, out var ins)) continue;

                foreach (var e in ins)
                {
                    if (matchedLots.Count > 0 && !matchedLots.Contains(e.LotNo, StringComparer.OrdinalIgnoreCase) &&
                        !EqualsIgnoreCase(e.SerialNo, query))
                    {
                        continue;
                    }

                    visitedEdges.TryAdd(e.EdgeCode, ToEdgeDto(e));
                    var prevKey = NodeKey(e.SourceNodeType, e.SourceNodeId);
                    if (!visitedNodes.ContainsKey(prevKey))
                    {
                        visitedNodes[prevKey] = new GenealogyNodeDto(
                            prevKey, e.SourceNodeType, e.SourceNodeId, e.SourceLabel, -(depth + 1), "BACKWARD",
                            e.LotNo, e.SerialNo, e.ProductCode, e.ProductName, e.WarehouseCode,
                            e.BinCode, e.PalletCode, e.DocCode, e.DealerName, e.Qty, "ACTIVE");
                    }

                    if (seenBack.Add(prevKey))
                        qBack.Enqueue((prevKey, depth + 1));
                }
            }
        }

        // 4. Nạp tồn kho Bin thực tế theo lô từ InvBalanceLots (AsNoTracking)
        var targetLots = matchedLots.Count > 0
            ? matchedLots
            : visitedNodes.Values.Select(n => n.LotNo).Where(x => !string.IsNullOrWhiteSpace(x)).Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var binStocks = await db.InvBalanceLots.AsNoTracking()
            .Include(l => l.Warehouse)
            .Include(l => l.Product)
            .Where(l => targetLots.Contains(l.ProductLotNo))
            .OrderBy(l => l.ExpiredDate ?? DateTime.MaxValue)
            .Select(l => new LotBinStockDto(
                l.Id,
                l.WarehouseId,
                l.Warehouse != null ? l.Warehouse.Code : "",
                l.Warehouse != null ? l.Warehouse.Name : "",
                l.InvCode,
                l.Product != null ? l.Product.Code : "",
                l.Product != null ? l.Product.Name : "",
                l.ProductLotNo,
                l.QtyTotalOk,
                l.QtyAvailOk,
                l.QtyBlockOk,
                l.QtyTotalNg,
                l.ExpiredDate))
            .ToListAsync(ct);

        var nodesList = visitedNodes.Values
            .OrderBy(n => StageOrder(n.NodeType))
            .ThenBy(n => n.Hop)
            .ThenBy(n => n.NodeId)
            .ToList();
        var edgesList = visitedEdges.Values
            .OrderBy(e => e.EventAtUtc)
            .ThenBy(e => e.EdgeCode)
            .ToList();

        var primaryProdCode = binStocks.FirstOrDefault()?.ProductCode
            ?? nodesList.FirstOrDefault(n => !string.IsNullOrWhiteSpace(n.ProductCode))?.ProductCode
            ?? "";
        var primaryProdName = binStocks.FirstOrDefault()?.ProductName
            ?? nodesList.FirstOrDefault(n => !string.IsNullOrWhiteSpace(n.ProductName))?.ProductName
            ?? "";

        decimal unitCost = 0m;
        if (!string.IsNullOrWhiteSpace(primaryProdCode))
        {
            unitCost = await db.Products.AsNoTracking()
                .Where(p => p.Code == primaryProdCode)
                .Select(p => p.CostPrice)
                .FirstOrDefaultAsync(ct);
        }

        var impactedLots = targetLots.Concat(edgesList.Select(e => e.LotNo))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var impactedBins = binStocks.Select(b => b.InvCode)
            .Concat(edgesList.Select(e => e.BinCode))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var impactedPallets = edgesList.Select(e => e.PalletCode)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var impactedDocs = edgesList.Select(e => e.DocCode)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var impactedDealers = edgesList.Select(e => e.DealerName)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var inStockTotal = binStocks.Sum(b => b.QtyTotalOk);
        var inStockAvail = binStocks.Sum(b => b.QtyAvailOk);
        var blockQty = binStocks.Sum(b => b.QtyBlockOk);
        var shippedQty = edgesList
            .Where(e => string.Equals(e.EdgeRelation, "SHIPPED_TO_DEALER", StringComparison.OrdinalIgnoreCase))
            .Sum(e => e.Qty);
        var totalAffected = Math.Max(inStockTotal + shippedQty, edgesList.Where(e => e.EdgeRelation == "RECEIVED_INTO_LOT").Sum(e => e.Qty));
        if (totalAffected == 0m && edgesList.Count > 0)
            totalAffected = edgesList.Max(e => e.Qty);

        var blast = new BlastRadiusSummaryDto(
            TargetLotOrSerial: query,
            ProductCode: primaryProdCode,
            ProductName: primaryProdName,
            TotalNodes: nodesList.Count,
            TotalEdges: edgesList.Count,
            ImpactedLotsCount: impactedLots.Count,
            ImpactedBinsCount: impactedBins.Count,
            ImpactedPalletsCount: impactedPallets.Count,
            ImpactedDocsCount: impactedDocs.Count,
            ImpactedDealersCount: impactedDealers.Count,
            TotalAffectedQty: totalAffected,
            InStockTotalQty: inStockTotal,
            InStockAvailableQty: inStockAvail,
            QuarantinedBlockQty: blockQty,
            ShippedQty: shippedQty,
            EstimatedExposureValue: totalAffected * unitCost,
            ImpactedLots: impactedLots,
            ImpactedBins: impactedBins,
            ImpactedPallets: impactedPallets,
            ImpactedDocs: impactedDocs,
            ImpactedDealers: impactedDealers);

        return new GenealogyTraceResultDto(
            Query: query,
            Direction: dir,
            MaxDepth: maxDepth,
            Found: nodesList.Count > 0 || binStocks.Count > 0,
            BlastRadius: blast,
            Nodes: nodesList,
            Edges: edgesList,
            BinStocks: binStocks);
    }

    public async Task<List<RecallCampaignDto>> ListCampaignsAsync(CancellationToken ct = default)
    {
        var list = await db.RecallCampaigns.AsNoTracking()
            .OrderByDescending(c => c.CreatedAtUtc)
            .ThenByDescending(c => c.Id)
            .ToListAsync(ct);
        return list.Select(ToCampaignDto).ToList();
    }

    public async Task<(bool ok, string msg, RecallCampaignDto? campaign, GenealogyTraceResultDto? trace)> SimulateRecallAsync(
        SimulateRecallRequest req,
        string actor,
        CancellationToken ct = default)
    {
        var target = (req.TargetLotOrSerial ?? "").Trim();
        if (string.IsNullOrWhiteSpace(target))
            return (false, "Vui lòng nhập Số Lô (Lot) hoặc Serial cần mô phỏng thu hồi.", null, null);

        var trace = await TraceGenealogyAsync(target, req.Direction, req.MaxDepth, ct);
        if (!trace.Found)
            return (false, $"Không tìm thấy dữ liệu phả hệ hoặc tồn kho khớp '{target}'.", null, trace);

        var severity = string.IsNullOrWhiteSpace(req.Severity) ? "HIGH" : req.Severity.Trim().ToUpperInvariant();
        if (severity is not ("CRITICAL" or "HIGH" or "MEDIUM" or "LOW"))
            severity = "HIGH";

        var code = $"RCL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var reason = string.IsNullOrWhiteSpace(req.Reason)
            ? $"Mô phỏng thu hồi & đánh giá phạm vi ảnh hưởng cho lô/serial {target}"
            : req.Reason.Trim();

        var campaign = new RecallCampaign
        {
            CampaignCode = code,
            Title = string.IsNullOrWhiteSpace(req.Title) ? $"Mô phỏng thu hồi {target}" : req.Title.Trim(),
            TargetLotOrSerial = target,
            ProductCode = trace.BlastRadius.ProductCode,
            ProductName = trace.BlastRadius.ProductName,
            Severity = severity,
            Reason = reason,
            Status = "SIMULATED",
            Direction = trace.Direction,
            BlastRadiusSummaryJson = JsonSerializer.Serialize(trace.BlastRadius, JsonOpts),
            ImpactedLotsCount = trace.BlastRadius.ImpactedLotsCount,
            ImpactedBinsCount = trace.BlastRadius.ImpactedBinsCount,
            ImpactedDealersCount = trace.BlastRadius.ImpactedDealersCount,
            TotalAffectedQty = trace.BlastRadius.TotalAffectedQty,
            InStockQty = trace.BlastRadius.InStockTotalQty,
            ShippedQty = trace.BlastRadius.ShippedQty,
            QuarantinedQty = trace.BlastRadius.QuarantinedBlockQty,
            EstimatedExposureValue = trace.BlastRadius.EstimatedExposureValue,
            CreatedBy = actor,
            CreatedAtUtc = DateTime.UtcNow,
            Notes = $"Blast radius: {trace.BlastRadius.ImpactedBinsCount} Bin, {trace.BlastRadius.ImpactedDealersCount} Đại lý."
        };

        db.RecallCampaigns.Add(campaign);
        await db.SaveChangesAsync(ct);

        await auditTrail.RecordAsync(
            entityType: "RecallCampaign",
            entityId: campaign.CampaignCode,
            entityCode: campaign.CampaignCode,
            action: "CREATE",
            actor: actor,
            actorRole: "QL Chất lượng / Kho",
            reason: reason,
            beforeObj: new { status = "NONE", targetLotOrSerial = target },
            afterObj: new
            {
                code = campaign.CampaignCode,
                status = campaign.Status,
                severity = campaign.Severity,
                impactedBins = campaign.ImpactedBinsCount,
                impactedDealers = campaign.ImpactedDealersCount,
                inStockQty = campaign.InStockQty,
                shippedQty = campaign.ShippedQty
            },
            isRestorable: false,
            saveChanges: true,
            ct: ct);

        return (true, $"Đã tạo kịch bản mô phỏng thu hồi {campaign.CampaignCode} ({trace.BlastRadius.ImpactedBinsCount} Bin, {trace.BlastRadius.ImpactedDealersCount} Đại lý).", ToCampaignDto(campaign), trace);
    }

    public async Task<(bool ok, string msg, RecallCampaignDto? campaign, List<LotBinStockDto> updatedStocks)> QuarantineRecallAsync(
        int campaignId,
        QuarantineRecallRequest req,
        string actor,
        CancellationToken ct = default)
    {
        var campaign = await db.RecallCampaigns.FirstOrDefaultAsync(c => c.Id == campaignId, ct);
        if (campaign == null)
            return (false, "Không tìm thấy chiến dịch thu hồi.", null, []);

        var trace = await TraceGenealogyAsync(campaign.TargetLotOrSerial, campaign.Direction, 8, ct);
        var lotTargets = trace.BlastRadius.ImpactedLots.Count > 0
            ? trace.BlastRadius.ImpactedLots
            : [campaign.TargetLotOrSerial];

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var matchingLots = await db.InvBalanceLots
                .Include(l => l.Warehouse)
                .Include(l => l.Product)
                .Where(l => lotTargets.Contains(l.ProductLotNo))
                .ToListAsync(ct);

            if (req.BinCodes is { Count: > 0 })
            {
                var binFilter = req.BinCodes.Select(b => b.Trim()).Where(b => !string.IsNullOrEmpty(b)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                matchingLots = matchingLots.Where(l => binFilter.Contains(l.InvCode)).ToList();
            }

            decimal totalQuarantinedNow = 0m;
            var reasonText = string.IsNullOrWhiteSpace(req.Reason)
                ? $"Cách ly khẩn cấp theo chiến dịch thu hồi {campaign.CampaignCode}"
                : req.Reason.Trim();

            var campBefore = new
            {
                code = campaign.CampaignCode,
                status = campaign.Status,
                quarantinedQty = campaign.QuarantinedQty,
                quarantinedBy = campaign.QuarantinedBy ?? "",
                reason = campaign.Reason
            };

            foreach (var lot in matchingLots)
            {
                var holdQty = lot.QtyAvailOk;
                if (req.MaxQtyPerBin.HasValue && req.MaxQtyPerBin.Value > 0)
                    holdQty = Math.Min(holdQty, req.MaxQtyPerBin.Value);

                if (holdQty <= 0m) continue;

                var beforeLot = new
                {
                    productCode = lot.Product?.Code ?? "",
                    productLotNo = lot.ProductLotNo,
                    invCode = lot.InvCode,
                    qtyTotalOk = lot.QtyTotalOk,
                    qtyAvailOk = lot.QtyAvailOk,
                    qtyBlockOk = lot.QtyBlockOk
                };

                lot.QtyAvailOk -= holdQty;
                lot.QtyBlockOk += holdQty;
                lot.UpdatedAt = DateTime.UtcNow;
                lot.LogLuBy = actor;
                totalQuarantinedNow += holdQty;

                var afterLot = new
                {
                    productCode = lot.Product?.Code ?? "",
                    productLotNo = lot.ProductLotNo,
                    invCode = lot.InvCode,
                    qtyTotalOk = lot.QtyTotalOk,
                    qtyAvailOk = lot.QtyAvailOk,
                    qtyBlockOk = lot.QtyBlockOk
                };

                await auditTrail.RecordAsync(
                    entityType: "InvBalanceLot",
                    entityId: lot.ProductLotNo,
                    entityCode: lot.ProductLotNo,
                    action: "QUARANTINE",
                    actor: actor,
                    actorRole: "QL Kho vận",
                    reason: reasonText,
                    beforeObj: beforeLot,
                    afterObj: afterLot,
                    isRestorable: true,
                    saveChanges: false,
                    ct: ct);

                var edgeCode = $"QRT-{campaign.CampaignCode}-{lot.InvCode}-{lot.Id}";
                if (!await db.LotGenealogyEdges.AnyAsync(e => e.EdgeCode == edgeCode, ct))
                {
                    db.LotGenealogyEdges.Add(new LotGenealogyEdge
                    {
                        EdgeCode = edgeCode,
                        SourceNodeType = "PUTAWAY_BIN",
                        SourceNodeId = lot.InvCode,
                        SourceLabel = $"Bin {lot.InvCode}",
                        TargetNodeType = "QUARANTINE_HOLD",
                        TargetNodeId = $"HOLD-{lot.InvCode}",
                        TargetLabel = $"Cách ly HOLD-{lot.InvCode} ({holdQty:0.##})",
                        LotNo = lot.ProductLotNo,
                        ProductId = lot.ProductId,
                        ProductCode = lot.Product?.Code ?? campaign.ProductCode,
                        ProductName = lot.Product?.Name ?? campaign.ProductName,
                        WarehouseId = lot.WarehouseId,
                        WarehouseCode = lot.Warehouse?.Code ?? "",
                        BinCode = lot.InvCode,
                        DocCode = campaign.CampaignCode,
                        Qty = holdQty,
                        EdgeRelation = "QUARANTINED_IN_HOLD",
                        EventAtUtc = DateTime.UtcNow,
                        CreatedBy = actor
                    });
                }
            }

            // Cách ly luôn Serial khớp nếu có
            var matchingSerials = await db.InvBalanceSerials
                .Where(s => s.SerialNo == campaign.TargetLotOrSerial || (s.ProductLotNo != null && lotTargets.Contains(s.ProductLotNo)))
                .ToListAsync(ct);

            foreach (var ser in matchingSerials)
            {
                if (!string.Equals(ser.BlockStatus, "QUARANTINED", StringComparison.OrdinalIgnoreCase))
                {
                    ser.BlockStatus = "QUARANTINED";
                    ser.Status = "QUARANTINE";
                    ser.UpdatedAt = DateTime.UtcNow;
                    ser.LogLuBy = actor;
                }
            }

            campaign.Status = "QUARANTINED";
            campaign.QuarantinedQty += totalQuarantinedNow;
            campaign.QuarantinedBy = actor;
            campaign.QuarantinedAtUtc = DateTime.UtcNow;
            campaign.Notes = $"{reasonText} (Đã phong tỏa {totalQuarantinedNow:0.##} ĐVT tại {matchingLots.Count} Bin)";

            var campAfter = new
            {
                code = campaign.CampaignCode,
                status = campaign.Status,
                quarantinedQty = campaign.QuarantinedQty,
                quarantinedBy = campaign.QuarantinedBy,
                reason = reasonText
            };

            await auditTrail.RecordAsync(
                entityType: "RecallCampaign",
                entityId: campaign.CampaignCode,
                entityCode: campaign.CampaignCode,
                action: "QUARANTINE",
                actor: actor,
                actorRole: "QL Kho vận",
                reason: reasonText,
                beforeObj: campBefore,
                afterObj: campAfter,
                isRestorable: false,
                saveChanges: false,
                ct: ct);

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var updatedStocks = matchingLots.Select(l => new LotBinStockDto(
                l.Id,
                l.WarehouseId,
                l.Warehouse?.Code ?? "",
                l.Warehouse?.Name ?? "",
                l.InvCode,
                l.Product?.Code ?? "",
                l.Product?.Name ?? "",
                l.ProductLotNo,
                l.QtyTotalOk,
                l.QtyAvailOk,
                l.QtyBlockOk,
                l.QtyTotalNg,
                l.ExpiredDate)).ToList();

            var msg = totalQuarantinedNow > 0
                ? $"Đã kích hoạt cách ly (Quarantine Hold) {totalQuarantinedNow:0.##} ĐVT trên {updatedStocks.Count} vị trí Bin cho chiến dịch {campaign.CampaignCode}."
                : $"Chiến dịch {campaign.CampaignCode} đã chuyển trạng thái QUARANTINED (không còn tồn khả dụng cần khóa thêm).";

            return (true, msg, ToCampaignDto(campaign), updatedStocks);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(ct);
            System.Diagnostics.Trace.TraceError("QuarantineRecallAsync failed for campaign {0}: {1}", campaignId, ex.Message);
            return (false, $"Lỗi khi thực thi cách ly kho: {ex.Message}", null, []);
        }
    }

    private async Task<List<LotGenealogyEdge>> BuildCombinedGraphAsync(CancellationToken ct)
    {
        var edges = await db.LotGenealogyEdges.AsNoTracking().ToListAsync(ct);
        var seen = edges.Select(e => e.EdgeCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Chiếu thêm dữ liệu sống từ InvInLots -> Putaway -> PickWaveTasks để hỗ trợ cả lô mới tạo trong phiên
        var inLots = await db.InvInLots.AsNoTracking()
            .Include(l => l.Doc).ThenInclude(d => d.ToWarehouse)
            .Include(l => l.Product)
            .Where(l => !string.IsNullOrEmpty(l.ProductLotNo))
            .ToListAsync(ct);

        foreach (var l in inLots)
        {
            var bin = string.IsNullOrWhiteSpace(l.InvCodeInActual) ? "KHO-HN-A1" : l.InvCodeInActual!;
            var code = $"LIVE-IN-{l.DocId}-{l.ProductLotNo}-{bin}";
            if (!seen.Add(code)) continue;
            edges.Add(new LotGenealogyEdge
            {
                EdgeCode = code,
                SourceNodeType = "RECEIVING_PNK",
                SourceNodeId = l.Doc?.Code ?? $"PN-{l.DocId}",
                SourceLabel = $"PNK {l.Doc?.Code ?? $"#{l.DocId}"}",
                TargetNodeType = "PUTAWAY_BIN",
                TargetNodeId = bin,
                TargetLabel = $"Bin {bin}",
                LotNo = l.ProductLotNo,
                ProductId = l.ProductId,
                ProductCode = l.Product?.Code ?? "",
                ProductName = l.Product?.Name ?? "",
                WarehouseId = l.Doc?.ToWarehouseId,
                WarehouseCode = l.Doc?.ToWarehouse?.Code ?? "",
                BinCode = bin,
                DocCode = l.Doc?.Code,
                Qty = l.Qty,
                EdgeRelation = "PUTAWAY_TO_BIN",
                EventAtUtc = l.LogLuAt ?? DateTime.UtcNow,
                CreatedBy = l.LogLuBy ?? "system"
            });
        }

        var putaways = await db.WmsPutawayTasks.AsNoTracking()
            .Include(t => t.Warehouse)
            .Include(t => t.Product)
            .Where(t => !string.IsNullOrEmpty(t.ProductLotNo))
            .ToListAsync(ct);

        foreach (var t in putaways)
        {
            var bin = string.IsNullOrWhiteSpace(t.ActualBinCode) ? t.SuggestedBinCode : t.ActualBinCode!;
            var code = $"LIVE-PUT-{t.TaskNo}";
            if (!seen.Add(code)) continue;
            edges.Add(new LotGenealogyEdge
            {
                EdgeCode = code,
                SourceNodeType = "RECEIVING_PNK",
                SourceNodeId = t.DocCode,
                SourceLabel = $"PNK {t.DocCode}",
                TargetNodeType = "PUTAWAY_BIN",
                TargetNodeId = bin,
                TargetLabel = $"Bin {bin}",
                LotNo = t.ProductLotNo!,
                SerialNo = t.SerialNo,
                ProductId = t.ProductId,
                ProductCode = t.Product?.Code ?? "",
                ProductName = t.Product?.Name ?? "",
                WarehouseId = t.WarehouseId,
                WarehouseCode = t.Warehouse?.Code ?? "",
                BinCode = bin,
                DocCode = t.TaskNo,
                Qty = t.Qty,
                EdgeRelation = "PUTAWAY_TO_BIN",
                EventAtUtc = t.CompletedAt ?? t.CreatedAt,
                CreatedBy = t.CompletedBy ?? "system"
            });
        }

        var waveTasks = await db.WmsPickWaveTasks.AsNoTracking()
            .Include(t => t.Wave).ThenInclude(w => w.Warehouse)
            .Include(t => t.Product)
            .Where(t => !string.IsNullOrEmpty(t.ProductLotNo))
            .ToListAsync(ct);

        foreach (var wt in waveTasks)
        {
            var code = $"LIVE-WAVE-{wt.WaveId}-{wt.Id}";
            if (!seen.Add(code)) continue;
            edges.Add(new LotGenealogyEdge
            {
                EdgeCode = code,
                SourceNodeType = "PUTAWAY_BIN",
                SourceNodeId = wt.BinCode,
                SourceLabel = $"Bin {wt.BinCode}",
                TargetNodeType = "PICK_WAVE",
                TargetNodeId = wt.Wave?.WaveNo ?? $"WAVE-{wt.WaveId}",
                TargetLabel = $"Pick Wave {wt.Wave?.WaveNo ?? $"#{wt.WaveId}"}",
                LotNo = wt.ProductLotNo!,
                ProductId = wt.ProductId,
                ProductCode = wt.Product?.Code ?? "",
                ProductName = wt.Product?.Name ?? "",
                WarehouseId = wt.Wave?.WarehouseId,
                WarehouseCode = wt.Wave?.Warehouse?.Code ?? "",
                BinCode = wt.BinCode,
                PalletCode = wt.CartonNo ?? wt.SsccCode,
                DocCode = wt.Wave?.WaveNo ?? wt.OrderNo,
                Qty = wt.QtyPicked > 0 ? wt.QtyPicked : wt.QtyRequested,
                EdgeRelation = "PICKED_FOR_WAVE",
                EventAtUtc = wt.PickedAt ?? wt.Wave?.CreatedAt ?? DateTime.UtcNow,
                CreatedBy = wt.PickedBy ?? "system"
            });
        }

        return edges;
    }

    private static RecallCampaignDto ToCampaignDto(RecallCampaign c)
    {
        BlastRadiusSummaryDto? blast = null;
        if (!string.IsNullOrWhiteSpace(c.BlastRadiusSummaryJson))
        {
            try
            {
                blast = JsonSerializer.Deserialize<BlastRadiusSummaryDto>(c.BlastRadiusSummaryJson, JsonOpts);
            }
            catch (JsonException ex)
            {
                System.Diagnostics.Trace.TraceWarning("BlastRadiusSummaryJson parse fallback for {0}: {1}", c.CampaignCode, ex.Message);
            }
        }

        return new RecallCampaignDto(
            c.Id,
            c.CampaignCode,
            c.Title,
            c.TargetLotOrSerial,
            c.ProductCode,
            c.ProductName,
            c.Severity,
            c.Reason,
            c.Status,
            c.Direction,
            c.ImpactedLotsCount,
            c.ImpactedBinsCount,
            c.ImpactedDealersCount,
            c.TotalAffectedQty,
            c.InStockQty,
            c.ShippedQty,
            c.QuarantinedQty,
            c.EstimatedExposureValue,
            c.CreatedBy,
            c.CreatedAtUtc,
            c.QuarantinedBy,
            c.QuarantinedAtUtc,
            c.Notes,
            blast);
    }

    private static GenealogyEdgeDto ToEdgeDto(LotGenealogyEdge e) => new(
        e.EdgeCode,
        NodeKey(e.SourceNodeType, e.SourceNodeId),
        NodeKey(e.TargetNodeType, e.TargetNodeId),
        e.SourceNodeType,
        e.SourceNodeId,
        e.TargetNodeType,
        e.TargetNodeId,
        e.EdgeRelation,
        e.LotNo,
        e.SerialNo,
        e.BinCode,
        e.PalletCode,
        e.DocCode,
        e.DealerName,
        e.Qty,
        e.EventAtUtc);

    private static string NodeKey(string type, string id) => $"{type}:{id}";

    private static string NormalizeDirection(string? raw)
    {
        var key = (raw ?? "").Trim().ToUpperInvariant();
        return key switch
        {
            "FORWARD" or "FWD" or "DOWNSTREAM" => "FORWARD",
            "BACKWARD" or "BACK" or "UPSTREAM" => "BACKWARD",
            _ => "BOTH"
        };
    }

    private static int StageOrder(string nodeType) => nodeType switch
    {
        "SUPPLIER_PO" => 1,
        "RECEIVING_PNK" => 2,
        "PUTAWAY_BIN" => 3,
        "PALLET_SSCC" => 4,
        "PICK_WAVE" => 5,
        "OUTBOUND_PXK" => 6,
        "DEALER" => 7,
        "QUARANTINE_HOLD" => 8,
        _ => 9
    };

    private static BlastRadiusSummaryDto EmptyBlastRadius(string target) => new(
        target, "", "", 0, 0, 0, 0, 0, 0, 0, 0m, 0m, 0m, 0m, 0m, 0m, [], [], [], [], []);

    private static bool EqualsIgnoreCase(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool ContainsIgnoreCase(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b) && a.Contains(b.Trim(), StringComparison.OrdinalIgnoreCase);
}
