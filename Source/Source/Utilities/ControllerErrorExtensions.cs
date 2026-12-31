using Microsoft.AspNetCore.Mvc;

namespace Source.Utilities;

/// <summary>
/// Xử lý chung cho khối catch ngoài cùng của các hàm trong controller.
/// Lỗi nghiệp vụ (thiếu dữ liệu, sai trạng thái...) đã được bắt riêng trong từng action và báo cho người dùng;
/// tới đây chỉ còn lỗi ngoài dự kiến: mất kết nối DB, lỗi lập trình...
/// </summary>
public static class ControllerErrorExtensions
{
    private const string StepsKey = "ControllerSteps";
    private const string GenericError = "Đã có lỗi xảy ra. Vui lòng thử lại sau.";

    // Dùng trong catch của ACTION. Cách chạy:
    // 1. Trình duyệt đã đóng kết nối thì không còn ai nhận kết quả -> trả rỗng, không coi là lỗi.
    // 2. Ghi log đầy đủ: đường dẫn, các hàm phụ đã đi qua (AddStep) và exception.
    // 3. Người dùng mở trang -> trả mã 500, middleware trong Program.cs hiện trang /loi/500.
    //    JavaScript gọi (fetch) -> trả JSON kèm mã 500 để script tự báo lỗi.
    // Không đưa ex.Message ra ngoài vì có thể lộ tên bảng, câu SQL...
    public static IActionResult UnexpectedError(this ControllerBase controller, Exception ex)
    {
        HttpContext context = controller.HttpContext;
        if (ex is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }

        context.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(controller.GetType())
            .LogError(ex, "Lỗi ngoài dự kiến tại {Method} {Path}. Hàm phụ bị lỗi: {Steps}",
                context.Request.Method, context.Request.Path, ex.Data[StepsKey] ?? "không có");

        bool wantsPage = context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);
        return wantsPage
            ? new StatusCodeResult(StatusCodes.Status500InternalServerError)
            : new ObjectResult(new { ok = false, message = GenericError }) { StatusCode = StatusCodes.Status500InternalServerError };
    }

    // Dùng trong catch của HÀM PHỤ: ghi tên hàm vào exception rồi nơi gọi "throw;" để action quyết định cách trả lời.
    // Nhờ vậy log cho biết lỗi xảy ra trong hàm phụ nào mà không phải ghi log nhiều lần.
    public static void AddStep(this Exception ex, string methodName)
    {
        ex.Data[StepsKey] = ex.Data[StepsKey] is string steps ? $"{methodName} > {steps}" : methodName;
    }
}
