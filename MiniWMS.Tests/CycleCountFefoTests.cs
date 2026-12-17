using Microsoft.Data.Sqlite;
using MiniWMS.Endpoints;
using Xunit;

namespace MiniWMS.Tests;

public sealed class CycleCountFefoTests
{
    private static async Task<(CycleCountFefoStore store, string dbPath)> CreateStoreAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"miniwms_fefo_{Guid.NewGuid():N}.db");
        var store = new CycleCountFefoStore($"Data Source={dbPath}");
        await store.EnsureInitializedAsync();
        return (store, dbPath);
    }

    private static async Task CleanupAsync(CycleCountFefoStore store, string dbPath)
    {
        await store.DisposeAsync();
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
    }

    [Fact]
    public async Task Seed_PopulatesAtLeastTenFefoBins_SortedByExpiryAscending()
    {
        var (store, dbPath) = await CreateStoreAsync();
        try
        {
            var bins = await store.ListBinsAsync(null, null, null, false, null);
            Assert.True(bins.Count >= 10, $"Expected >= 10 FEFO bins, got {bins.Count}");

            for (var i = 1; i < bins.Count; i++)
            {
                Assert.True(
                    string.CompareOrdinal(bins[i - 1].ExpiryDate, bins[i].ExpiryDate) <= 0,
                    $"FEFO sort violated between {bins[i - 1].BinCode} ({bins[i - 1].ExpiryDate}) and {bins[i].BinCode} ({bins[i].ExpiryDate})");
            }

            Assert.Contains(bins, b => b.AbcClass == "A");
            Assert.Contains(bins, b => b.AbcClass == "B");
            Assert.Contains(bins, b => b.AbcClass == "C");
            Assert.Contains(bins, b => b.IsExpiringSoon);
        }
        finally
        {
            await CleanupAsync(store, dbPath);
        }
    }

    [Fact]
    public async Task SubmitBlindCount_ComputesVarianceAndLogsBeforeAfterAudit()
    {
        var (store, dbPath) = await CreateStoreAsync();
        try
        {
            var pending = await store.ListBinsAsync(null, null, "PENDING_COUNT", false, null);
            Assert.NotEmpty(pending);
            var target = pending[0];
            var counted = Math.Max(0, target.BookQty - 5);

            var (updated, audit, err) = await store.SubmitBlindCountAsync(
                target.Id,
                new SubmitBlindCountRequest(counted, "Kiểm kê mù phát hiện thiếu 5 cái", "thukho.test"),
                "thukho.test");

            Assert.Null(err);
            Assert.NotNull(updated);
            Assert.Equal(counted, updated!.BlindCountedQty);
            Assert.Equal(counted - target.BookQty, updated.VarianceQty);
            Assert.Equal((counted - target.BookQty) * target.UnitCost, updated.VarianceValue);
            Assert.Equal("COUNTED_VARIANCE", updated.Status);

            Assert.NotNull(audit);
            Assert.Equal("BLIND_COUNT", audit!.ActionType);
            Assert.Equal(target.BookQty, audit.Before.GetProperty("bookQty").GetInt32());
            Assert.Equal(counted, audit.After.GetProperty("blindCountedQty").GetInt32());
        }
        finally
        {
            await CleanupAsync(store, dbPath);
        }
    }

    [Fact]
    public async Task BatchApprove_AdjustsBookQtyAndRecordsAuditTrail()
    {
        var (store, dbPath) = await CreateStoreAsync();
        try
        {
            var variances = await store.ListBinsAsync(null, null, "COUNTED_VARIANCE", false, null);
            Assert.True(variances.Count >= 2);
            var ids = variances.Take(2).Select(v => v.Id).ToList();
            var expectedBookMap = variances.Take(2).ToDictionary(v => v.Id, v => v.BlindCountedQty!.Value);

            var (approved, audits) = await store.BatchApproveAsync(ids, "Phê duyệt điều chỉnh định kỳ", "manager@vinawms.vn");

            Assert.Equal(2, approved.Count);
            Assert.Equal(2, audits.Count);
            foreach (var b in approved)
            {
                Assert.Equal("APPROVED", b.Status);
                Assert.Equal(expectedBookMap[b.Id], b.BookQty);
                Assert.Equal(0, b.VarianceQty);
                Assert.Equal(0m, b.VarianceValue);
            }
            Assert.All(audits, a => Assert.Equal("APPROVE_ADJUSTMENT", a.ActionType));
        }
        finally
        {
            await CleanupAsync(store, dbPath);
        }
    }
}
