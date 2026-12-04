using MiniWMS.Models;

namespace MiniWMS.Services;

public static class Ui
{
    public static (string text, string css) DocTypeBadge(DocType t) => t switch
    {
        DocType.In => ("Nhập kho", "success"),
        DocType.Out => ("Xuất kho", "danger"),
        DocType.Transfer => ("Chuyển kho", "info"),
        _ => (t.ToString(), "secondary")
    };
    public static (string text, string css) StatusBadge(DocStatus s) => s switch
    {
        DocStatus.Draft => ("Nháp (PENDING)", "secondary"),
        DocStatus.Posted => ("Đã duyệt (APPROVE)", "success"),
        DocStatus.Cancelled => ("Đã hủy (CANCEL)", "dark"),
        _ => (s.ToString(), "secondary")
    };
    public static (string text, string css) InvFormStatusBadge(InvFormStatus s) => s switch
    {
        InvFormStatus.Pending => ("PENDING — Chờ duyệt", "warning text-dark"),
        InvFormStatus.Approve => ("APPROVE — Đã duyệt", "success"),
        InvFormStatus.Finish => ("FINISH — Đã chốt", "primary"),
        InvFormStatus.Cancel => ("CANCEL — Đã hủy", "dark"),
        InvFormStatus.Error => ("ERROR — Lỗi", "danger"),
        _ => (s.ToString(), "secondary")
    };
}
