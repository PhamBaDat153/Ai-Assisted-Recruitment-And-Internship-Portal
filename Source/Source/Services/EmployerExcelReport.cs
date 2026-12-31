using ClosedXML.Excel;
using Source.Models.ViewModels;
using Source.Utilities;

namespace Source.Services;

/// <summary>
/// Tạo tệp Excel cho nhà tuyển dụng. Chỉ trình bày dữ liệu được truyền vào, không truy vấn.
/// </summary>
public static class EmployerExcelReport
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private const string NotShared = "Không chia sẻ";
    private static readonly XLColor Primary = XLColor.FromHtml("#1F6AA2");
    private static readonly XLColor Muted = XLColor.FromHtml("#6B7280");
    private static readonly XLColor Border = XLColor.FromHtml("#DBE4EF");

    /// <summary>
    /// Danh sách ứng viên của một tin (theo bộ lọc đang xem) và thống kê của cả tin.
    /// </summary>
    // Cách chạy: trang 1 là danh sách ứng viên, trang 2 là thống kê của tin; trả về nội dung tệp.
    public static byte[] CreateForPosting(
        string jobTitle, string? statusFilter, IReadOnlyList<ExportApplicant> applicants, EmployerApplicationsViewModel list)
    {
        using var workbook = new XLWorkbook();
        AddApplicants(workbook, $"Ứng viên: {jobTitle}",
            $"Trạng thái: {statusFilter ?? "Tất cả"} · {applicants.Count} hồ sơ", applicants, forOnePosting: true);

        IXLWorksheet sheet = AddSheet(workbook, "Thống kê", $"Thống kê: {jobTitle}", "Tính trên toàn bộ hồ sơ của tin, không theo bộ lọc", [34, 16, 16]);
        int row = AddTable(sheet, 4, ["Chỉ số", "Giá trị"],
        [
            ["Tổng hồ sơ", list.TotalCount],
            ["Hồ sơ đã có điểm phù hợp", list.ScoredCount],
            ["Điểm trung bình", list.AverageScore is decimal average ? average : "Chưa có"],
            ["Điểm cao nhất", list.TopScore is decimal top ? EmployerApplicantDisplay.RoundScore(top) : "Chưa có"]
        ]);
        AddTable(sheet, row + 1, ["Trạng thái hiện tại", "Số hồ sơ", "Tỷ lệ"],
            list.Statuses.Select(status => new XLCellValue[]
            {
                status.NameVi, list.CountFor(status.Id), Ratio(list.CountFor(status.Id), list.TotalCount)
            }), percentColumn: 3);

        return Save(workbook);
    }

    /// <summary>
    /// Số liệu dashboard và toàn bộ ứng viên nộp đơn trong kỳ, của mọi tin trong công ty.
    /// </summary>
    // Cách chạy: trang Tổng quan, trang Theo tin, trang Ứng viên; trả về nội dung tệp.
    public static byte[] CreateForCompany(EmployerDashboardViewModel model, IReadOnlyList<ExportApplicant> applicants)
    {
        string period = $"{model.Period.Label} ({model.Trend[0].From:dd/MM/yyyy} – {model.Trend[^1].To:dd/MM/yyyy})";
        using var workbook = new XLWorkbook();

        IXLWorksheet overview = AddSheet(workbook, "Tổng quan", $"Tổng quan tuyển dụng: {model.CompanyName}", period, [34, 16, 16]);
        int row = AddTable(overview, 4, ["Chỉ số", "Giá trị"],
        [
            ["Tin đang tuyển", model.ActivePostings],
            ["Tin chờ duyệt", model.PendingPostings],
            ["Đơn nhận trong kỳ", model.ReceivedCount],
            ["Đơn nhận kỳ trước", model.PreviousReceivedCount],
            ["Phỏng vấn 7 ngày tới", model.InterviewsNext7Days],
            ["Đã tuyển (các tin đang tuyển)", model.HiredCount],
            ["Chỉ tiêu (các tin đang tuyển)", model.HeadcountTotal],
            ["Đơn bị từ chối trong kỳ", model.RejectedCount],
            ["Đơn tự rút trong kỳ", model.WithdrawnCount]
        ]);
        row = AddTable(overview, row + 1, ["Phễu tuyển dụng (đơn trong kỳ)", "Số đơn", "Tỷ lệ"],
            model.Funnel.Select(stage => new XLCellValue[]
            {
                stage.Label, stage.Count, Ratio(stage.Count, model.ReceivedCount)
            }), percentColumn: 3);
        AddTable(overview, row + 1, ["Đơn nhận từ ngày", "Đến ngày", "Số đơn"],
            model.Trend.Select(bar => new XLCellValue[] { Date(bar.From), Date(bar.To), bar.Count }));

        IXLWorksheet jobs = AddSheet(workbook, "Theo tin", "Hiệu quả từng tin đang tuyển", "Tính đến hiện tại", [46, 12, 12, 12, 12, 12, 14]);
        AddTable(jobs, 4, ["Tin tuyển dụng", "Lượt xem", "Đơn", "Chưa xem", "Đã tuyển", "Chỉ tiêu", "Hạn nộp"],
            model.Jobs.Select(job => new XLCellValue[]
            {
                job.Title, job.Views, job.Applications, job.NewApplications, job.Hired, job.Headcount, Date(job.Deadline)
            }), filter: true);
        SetLandscape(jobs);

        AddApplicants(workbook, "Ứng viên nộp đơn trong kỳ", $"{period} · {applicants.Count} hồ sơ", applicants, forOnePosting: false);
        return Save(workbook);
    }

    // Danh sách của một tin có cột Hạng; danh sách nhiều tin thay bằng cột Tin tuyển dụng.
    // Cách chạy: tạo trang -> đổ từng ứng viên thành một dòng -> định dạng ngày và khổ giấy ngang.
    // Email, điện thoại không được chia sẻ thì ghi rõ thay vì để trống.
    private static void AddApplicants(
        XLWorkbook workbook, string title, string note, IReadOnlyList<ExportApplicant> applicants, bool forOnePosting)
    {
        IXLWorksheet sheet = AddSheet(workbook, "Ứng viên", title, note,
            [forOnePosting ? 9 : 40, 28, 32, 16, 34, 16, 20, 12, 27, 18]);

        AddTable(sheet, 4,
            [forOnePosting ? "Hạng" : "Tin tuyển dụng", "Họ tên", "Email", "Điện thoại", "CV đã nộp",
                "Điểm phù hợp", "Mức độ", "Cách chấm", "Trạng thái", "Ngày nộp"],
            applicants.Select(applicant => new XLCellValue[]
            {
                forOnePosting ? (applicant.Rank is int rank ? rank : Blank.Value) : applicant.JobTitle,
                applicant.Name,
                applicant.EmailShared ? applicant.Email ?? "" : NotShared,
                applicant.PhoneShared ? applicant.PhoneNumber ?? "" : NotShared,
                applicant.CvTitle,
                applicant.Score is int score ? score : Blank.Value,
                applicant.Score is int rated ? EmployerApplicantDisplay.RateLabel(rated) : "Chưa chấm",
                applicant.Score is null ? "" : applicant.IsAiScore ? "AI" : "Hệ thống",
                applicant.Status,
                VietnamTime.FromUtc(applicant.SubmittedAtUtc)
            }), filter: true);

        sheet.Column(10).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
        SetLandscape(sheet);
    }

    // Tạo một trang tính với phông chữ, độ rộng cột, tiêu đề và thiết lập in A4.
    private static IXLWorksheet AddSheet(XLWorkbook workbook, string name, string title, string note, double[] widths)
    {
        IXLWorksheet sheet = workbook.AddWorksheet(name);
        sheet.Style.Font.FontName = "Arial";
        sheet.Style.Font.FontSize = 10;
        for (int index = 0; index < widths.Length; index++) sheet.Column(index + 1).Width = widths[index];

        sheet.Cell(1, 1).SetValue(title).Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Primary);
        sheet.Cell(2, 1).SetValue($"{note} · Xuất lúc {VietnamTime.FromUtc(DateTime.UtcNow):HH:mm dd/MM/yyyy}").Style.Font.SetFontColor(Muted);

        sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        sheet.PageSetup.FitToPages(1, 0);
        return sheet;
    }

    // Ghi một bảng bắt đầu từ dòng startRow, trả về dòng trống ngay sau bảng.
    private static int AddTable(
        IXLWorksheet sheet, int startRow, string[] headers, IEnumerable<XLCellValue[]> rows, int? percentColumn = null, bool filter = false)
    {
        for (int column = 0; column < headers.Length; column++) sheet.Cell(startRow, column + 1).Value = headers[column];

        int row = startRow + 1;
        foreach (XLCellValue[] values in rows)
        {
            for (int column = 0; column < values.Length; column++)
            {
                IXLCell cell = sheet.Cell(row, column + 1);
                cell.Value = values[column];
                if (values[column].IsDateTime) cell.Style.DateFormat.Format = "dd/mm/yyyy";
                if (column + 1 == percentColumn) cell.Style.NumberFormat.Format = "0%";
                // Giá trị chữ và số trong cùng một cột vẫn thẳng hàng với tiêu đề.
                cell.Style.Alignment.Horizontal = values[column].IsText || values[column].IsBlank
                    ? XLAlignmentHorizontalValues.Left
                    : XLAlignmentHorizontalValues.Right;
            }
            row++;
        }

        IXLRange header = sheet.Range(startRow, 1, startRow, headers.Length);
        header.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Primary);
        // Tiêu đề căn theo dữ liệu của cột (số và ngày căn phải).
        for (int column = 1; column <= headers.Length && row > startRow + 1; column++)
        {
            bool isNumber = Enumerable.Range(startRow + 1, row - startRow - 1)
                .Any(index => sheet.Cell(index, column).Value is { IsNumber: true } or { IsDateTime: true });
            if (isNumber) sheet.Cell(startRow, column).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }
        IXLRange table = sheet.Range(startRow, 1, row - 1, headers.Length);
        table.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorderColor(Border);
        table.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(Border);
        table.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

        if (filter)
        {
            table.SetAutoFilter();
            sheet.SheetView.FreezeRows(startRow);
            sheet.PageSetup.SetRowsToRepeatAtTop(startRow, startRow);
        }
        return row;
    }

    // Đặt khổ in ngang cho trang có nhiều cột.
    private static void SetLandscape(IXLWorksheet sheet) => sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;

    // Tỷ lệ giữa hai số, tổng bằng 0 thì trả 0.
    private static double Ratio(int count, int total) => total == 0 ? 0 : (double)count / total;

    // Đổi DateOnly sang DateTime vì Excel chỉ nhận kiểu này.
    private static DateTime Date(DateOnly value) => value.ToDateTime(TimeOnly.MinValue);

    // Ghi tệp Excel ra mảng byte.
    private static byte[] Save(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
