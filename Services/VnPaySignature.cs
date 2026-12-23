using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace MiniWMS.Services;

/// <summary>Kiểm kết quả thanh toán VNPay 2.1.0, cùng cách ký với MiniPay/Services/VnPayService.cs.</summary>
public static class VnPaySignature
{
    // Khóa thử nghiệm công khai (có trong mã nguồn MiniPay): ai cũng ký được nên coi như chưa cấu hình.
    private const string PublicTestSecret = "RAOEXHYVSDDIIENYWSLDIIZTANRPADBB";

    /// <summary>Trả lý do từ chối; null là chữ ký và mã website đều đúng.</summary>
    public static string? Reject(IEnumerable<KeyValuePair<string, string?>> query, Func<string, string?>? env = null)
    {
        env ??= Environment.GetEnvironmentVariable;
        var secret = env("VNP_HASHSECRET");
        var tmnCode = env("VNP_TMNCODE");
        if (string.IsNullOrWhiteSpace(secret) || secret == PublicTestSecret || string.IsNullOrWhiteSpace(tmnCode))
            return "Máy chủ chưa cấu hình VNP_HASHSECRET và VNP_TMNCODE nên không nhận kết quả VNPay.";

        var p = query.Where(kv => kv.Key.StartsWith("vnp_", StringComparison.Ordinal)).ToDictionary(kv => kv.Key, kv => kv.Value ?? "");
        p.Remove("vnp_SecureHashType");
        if (!p.Remove("vnp_SecureHash", out var given) || given.Length == 0) return "Kết quả VNPay thiếu chữ ký.";
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(Sign(p, secret)), Encoding.ASCII.GetBytes(given.ToLowerInvariant())))
            return "Giao dịch không thành công do sai chữ ký";
        return p.GetValueOrDefault("vnp_TmnCode") == tmnCode ? null : "Kết quả VNPay không thuộc website này.";
    }

    /// <summary>VNPay gửi số tiền nhân 100.</summary>
    public static bool AmountMatches(string? vnpAmount, decimal amountVnd) =>
        long.TryParse(vnpAmount, out var sent) && sent == amountVnd * 100m;

    public static bool IsPaid(string? responseCode, string? transactionStatus) =>
        responseCode == "00" && (string.IsNullOrEmpty(transactionStatus) || transactionStatus == "00");

    public static string Sign(IReadOnlyDictionary<string, string> fields, string secret)
    {
        var data = string.Join('&', fields.Where(kv => kv.Value.Length > 0).OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => kv.Key + "=" + WebUtility.UrlEncode(kv.Value)));
        return Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
    }
}
