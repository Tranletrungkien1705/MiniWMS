using MiniWMS.Services;

namespace MiniWMS.Tests;

/// <summary>Ký kết quả thanh toán giả lập bằng khóa của bộ test, như VNPay ký thật.</summary>
internal static class VnPayTestSigner
{
    public const string Secret = "khoa-ky-chi-dung-trong-bo-test", TmnCode = "TESTMINI";

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void UseTestMerchant()
    {
        Environment.SetEnvironmentVariable("VNP_HASHSECRET", Secret);
        Environment.SetEnvironmentVariable("VNP_TMNCODE", TmnCode);
    }

    public static Dictionary<string, string?> Query(string txnRef, decimal amountVnd, string code = "00", string tmnCode = TmnCode)
    {
        var fields = new Dictionary<string, string>
        {
            ["vnp_TxnRef"] = txnRef, ["vnp_Amount"] = ((long)(amountVnd * 100)).ToString(), ["vnp_ResponseCode"] = code,
            ["vnp_TransactionStatus"] = code, ["vnp_TmnCode"] = tmnCode, ["vnp_BankCode"] = "NCB",
            ["vnp_OrderInfo"] = "Thanh toan don", ["vnp_CardType"] = "ATM"
        };
        var query = fields.ToDictionary(kv => kv.Key, kv => (string?)kv.Value);
        query["vnp_SecureHash"] = VnPaySignature.Sign(fields, Secret);
        return query;
    }

    public static VnPayReturnReq Req(Dictionary<string, string?> q, string? orderCode = null, string? networkId = null) => new()
    {
        OrderCode = orderCode, NetworkId = networkId, vnp_TxnRef = q["vnp_TxnRef"], vnp_Amount = q["vnp_Amount"],
        vnp_ResponseCode = q["vnp_ResponseCode"], vnp_TransactionStatus = q["vnp_TransactionStatus"], vnp_TmnCode = q["vnp_TmnCode"],
        vnp_BankCode = q["vnp_BankCode"], vnp_SecureHash = q["vnp_SecureHash"]
    };
}
