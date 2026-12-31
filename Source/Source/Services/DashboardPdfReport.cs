using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Source.Models.ViewModels;
using Source.Utilities;

namespace Source.Services;

/// <summary>
/// Tạo báo cáo PDF từ chính dữ liệu của hai dashboard, nên số liệu luôn khớp với trang đang xem.
/// Báo cáo nhà tuyển dụng không ghi tên ứng viên; danh sách ứng viên nằm trong tệp Excel.
/// </summary>
public static class DashboardPdfReport
{
    public const string ContentType = "application/pdf";

    private const string FontName = "Be Vietnam Pro";
    private const float BarAreaHeight = 95;

    private static readonly Color Primary = Color.FromHex("#1F6AA2");
    private static readonly Color Secondary = Color.FromHex("#D97706");
    private static readonly Color Danger = Color.FromHex("#B91C1C");
    private static readonly Color TextColor = Color.FromHex("#1F2937");
    private static readonly Color Muted = Color.FromHex("#6B7280");
    private static readonly Color Line = Color.FromHex("#DBE4EF");
    private static readonly Color Track = Color.FromHex("#EEF3F8");

    private sealed record Kpi(string Label, string Value, string Note);

    private sealed record Bar(DateOnly From, int First, int Second = 0)
    {
        public int Total => First + Second;
    }

    // Gọi một lần khi khởi động ứng dụng (Program.cs).
    public static void Configure()
    {
        // Giấy phép Community: miễn phí cho cá nhân, mục đích học tập và tổ chức doanh thu dưới 1 triệu USD/năm.
        QuestPDF.Settings.License = LicenseType.Community;
        // Tên tin có thể chứa emoji hoặc chữ mà phông không có: bỏ qua ký tự đó thay vì làm hỏng cả báo cáo.
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;

        foreach (string file in new[] { "BeVietnamPro-Regular.ttf", "BeVietnamPro-Bold.ttf" })
        {
            FontManager.RegisterFontFromEmbeddedResource(typeof(DashboardPdfReport).Assembly, $"Source.Resources.Fonts.{file}");
        }
    }

    // Tạo báo cáo PDF cho nhà tuyển dụng: chỉ số, việc cần xử lý, biểu đồ đơn nhận, phễu và bảng từng tin.
    public static byte[] CreateForEmployer(EmployerDashboardViewModel model) =>
        Create("Báo cáo tuyển dụng", model.CompanyName, model.Period, model.Trend, column =>
        {
            string period = model.Period.Label.ToLowerInvariant();

            column.Item().Element(item => Kpis(item,
            [
                new("Tin đang tuyển", Number(model.ActivePostings),
                    model.PendingPostings > 0 ? $"{model.PendingPostings} tin chờ duyệt" : "Không có tin chờ duyệt"),
                new("Đơn nhận được", Number(model.ReceivedCount), CompareText(model.ReceivedCount, model.PreviousReceivedCount)),
                new("Phỏng vấn 7 ngày tới", Number(model.InterviewsNext7Days), $"{model.WaitingInterviewCount} lời mời chờ chọn giờ"),
                new("Đã tuyển / chỉ tiêu", $"{model.HiredCount} / {model.HeadcountTotal}", "Của các tin đang tuyển")
            ]));

            Section(column, "Cần xử lý", "Tính đến hiện tại", body =>
            {
                if (model.Tasks.Count == 0) Empty(body, "Không có việc nào đang chờ.");
                else Bullets(body, model.Tasks.Select(task => (Number(task.Count), Describe(task))));
            });

            Section(column, BarTitle("Đơn nhận", model.Period), model.Period.Label, body =>
            {
                if (model.ReceivedCount == 0) Empty(body, $"Không có đơn nào trong {period}.");
                else Bars(body, model.Trend.Select(bar => new Bar(bar.From, bar.Count)).ToList());
            });

            Section(column, "Phễu tuyển dụng", $"{model.ReceivedCount} đơn · {model.Period.Label}", body =>
            {
                if (model.ReceivedCount == 0)
                {
                    Empty(body, "Chưa có đơn để tính.");
                    return;
                }
                Stages(body, model.Funnel,
                    $"Đã dừng: {model.RejectedCount} bị từ chối, {model.WithdrawnCount} tự rút. Mỗi đơn được tính tới bước xa nhất từng đạt.");
            });

            Section(column, "Hiệu quả từng tin đang tuyển", "Tính đến hiện tại", body =>
            {
                if (model.Jobs.Count == 0)
                {
                    Empty(body, "Hiện không có tin nào đang tuyển.");
                    return;
                }
                Table(body, [4.2f, 1, 0.8f, 1.1f, 1.1f, 1.3f],
                    ["Tin tuyển dụng", "Lượt xem", "Đơn", "Chưa xem", "Đã tuyển", "Hạn nộp"],
                    model.Jobs.Select(job => new[]
                    {
                        job.Title, Number(job.Views), Number(job.Applications), Number(job.NewApplications),
                        $"{job.Hired} / {job.Headcount}", job.Deadline.ToString("dd/MM/yyyy")
                    }));
            });
        });

    // Tạo báo cáo PDF cho Admin: chỉ số, biểu đồ, hành trình sinh viên, hàng đợi duyệt, kỹ năng và tình trạng hệ thống.
    public static byte[] CreateForAdmin(AdminDashboardViewModel model) =>
        Create("Báo cáo hệ thống", "UEF Network", model.Period, model.ApplicationTrend, column =>
        {
            string period = model.Period.Label.ToLowerInvariant();

            column.Item().Element(item => Kpis(item,
            [
                new("Người dùng", Number(model.UserCount), $"+{Number(model.NewUserCount)} trong kỳ"),
                new("Công ty đã xác minh", Number(model.VerifiedCompanyCount), $"+{Number(model.NewVerifiedCompanyCount)} trong kỳ"),
                new("Tin đang tuyển", Number(model.ActivePostingCount), $"Của {model.HiringCompanyCount} công ty"),
                new("Đơn ứng tuyển", Number(model.ApplicationCount), CompareText(model.ApplicationCount, model.PreviousApplicationCount))
            ]));

            Section(column, BarTitle("Đơn ứng tuyển", model.Period), model.Period.Label, body =>
            {
                if (model.ApplicationCount == 0) Empty(body, $"Không có đơn nào trong {period}.");
                else Bars(body, model.ApplicationTrend.Select(bar => new Bar(bar.From, bar.Count)).ToList());
            });

            Section(column, BarTitle("Người dùng mới", model.Period), model.Period.Label, body =>
            {
                List<Bar> bars = model.UserTrend.Select(bar => new Bar(bar.From, bar.Students, bar.Employers)).ToList();
                if (bars.Sum(bar => bar.Total) == 0) Empty(body, $"Không có sinh viên hay nhà tuyển dụng mới trong {period}.");
                else Bars(body, bars, "Sinh viên", "Nhà tuyển dụng");
            });

            Section(column, "Hành trình sinh viên", "Toàn thời gian", body =>
            {
                if (model.StudentJourney[0].Count == 0) Empty(body, "Chưa có sinh viên nào đăng ký.");
                else Stages(body, model.StudentJourney, "Đếm theo sinh viên, tính cả hồ sơ từng đạt bước đó rồi dừng lại.");
            });

            int waiting = model.PendingCompanies + model.PendingPostings;
            Section(column, "Hàng đợi duyệt", $"{model.PendingCompanies} công ty · {model.PendingPostings} tin tuyển dụng", body =>
            {
                if (model.Queue.Count == 0)
                {
                    Empty(body, "Không có công ty hay tin nào đang chờ duyệt.");
                    return;
                }
                body.Column(rows =>
                {
                    rows.Item().Element(item => Table(item, [3.4f, 0.9f, 3.4f, 1], ["Tên", "Loại", "Thông tin", "Đã chờ"],
                        model.Queue.Select(entry => new[]
                        {
                            entry.Name, entry.IsCompany ? "Công ty" : "Tin",
                            entry.BlockedReason is null ? entry.Detail : $"{entry.Detail}. {entry.BlockedReason}",
                            entry.WaitingDays == 0 ? "Hôm nay" : $"{entry.WaitingDays} ngày"
                        }), textColumns: 3));
                    if (waiting > model.Queue.Count)
                    {
                        rows.Item().PaddingTop(5).Text($"Còn {waiting - model.Queue.Count} mục khác đang chờ.").FontSize(8).FontColor(Muted);
                    }
                });
            });

            Section(column, "Kỹ năng được cần nhiều nhất", "Trong các tin đang tuyển", body =>
            {
                if (model.Skills.Count == 0)
                {
                    Empty(body, "Các tin đang tuyển chưa khai báo kỹ năng.");
                    return;
                }
                Table(body, [3, 1.2f, 1.2f, 1.6f], ["Kỹ năng", "Tin yêu cầu", "Sinh viên có", "Nhận xét"],
                    model.Skills.Select(skill => new[]
                    {
                        skill.Name, Number(skill.PostingCount), Number(skill.StudentCount), skill.IsScarce ? "Thiếu" : "Đủ"
                    }));
            });

            Section(column, "Tình trạng hệ thống", "Tính đến hiện tại", body =>
            {
                List<(string, string)> issues = new (int Count, string Text)[]
                {
                    (model.FailedEmailCount, $"email gửi thất bại trong {AdminDashboardRules.EmailErrorDays} ngày qua"),
                    (model.OverduePostingCount, "tin đã qua hạn nộp nhưng vẫn ở trạng thái đang đăng"),
                    (model.UnapprovedSkillCount, "kỹ năng chờ duyệt"),
                    (model.SuspendedUserCount, "tài khoản đang bị đình chỉ")
                }.Where(issue => issue.Count > 0).Select(issue => (Number(issue.Count), issue.Text)).ToList();

                if (issues.Count == 0) Empty(body, "Không có vấn đề nào cần chú ý.");
                else Bullets(body, issues);
            });

            Section(column, "Thao tác quản trị gần đây", $"{model.RecentActions.Items.Count} thao tác mới nhất", body =>
            {
                if (model.RecentActions.Items.Count == 0)
                {
                    Empty(body, "Chưa có thao tác quản trị nào được ghi lại.");
                    return;
                }
                Table(body, [4, 2, 1.4f], ["Thao tác", "Người thực hiện", "Thời gian"],
                    model.RecentActions.Items.Select(entry => new[]
                    {
                        entry.Text, entry.Actor ?? "Không rõ", VietnamTime.FromUtc(entry.OccurredAtUtc).ToString("HH:mm dd/MM/yyyy")
                    }), textColumns: 2);
            });
        });

    // ----- Khung trang -----

    // Cách chạy: dựng trang A4 với tiêu đề và số trang, gọi content để đổ các phần vào, rồi xuất ra mảng byte.
    private static byte[] Create(
        string title, string subject, DashboardPeriod period, IReadOnlyList<DashboardBar> trend, Action<ColumnDescriptor> content)
    {
        string exportedAt = VietnamTime.FromUtc(DateTime.UtcNow).ToString("HH:mm dd/MM/yyyy");
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginHorizontal(40);
            page.MarginVertical(34);
            page.DefaultTextStyle(style => style.FontFamily(FontName).FontSize(9.5f).FontColor(TextColor).LineHeight(1.35f));

            page.Content().Column(column =>
            {
                column.Spacing(16);
                column.Item().BorderBottom(1.5f).BorderColor(Primary).PaddingBottom(10).Column(heading =>
                {
                    heading.Item().Text(title).FontSize(19).Bold().FontColor(Primary);
                    heading.Item().Text(subject).FontSize(12).Bold();
                    heading.Item().PaddingTop(3)
                        .Text($"Kỳ báo cáo: {period.Label} ({trend[0].From:dd/MM/yyyy} – {trend[^1].To:dd/MM/yyyy}) · Xuất lúc {exportedAt}")
                        .FontColor(Muted);
                });
                content(column);
            });

            page.Footer().PaddingTop(10).DefaultTextStyle(style => style.FontSize(8).FontColor(Muted)).Row(row =>
            {
                row.RelativeItem().Text($"UEF Network · {title}");
                row.AutoItem().Text(text =>
                {
                    text.Span("Trang ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }))
        .WithMetadata(new DocumentMetadata { Title = $"{title} - {subject}", Author = "UEF Network", Language = "vi-VN" })
        .GeneratePdf();
    }

    // Khối vừa một trang thì không bị tách; bảng dài hơn một trang vẫn chia trang và lặp lại dòng tiêu đề.
    private static void Section(ColumnDescriptor column, string title, string note, Action<IContainer> body) =>
        column.Item().PreventPageBreak().Column(section =>
        {
            section.Item().PaddingBottom(6).Row(row =>
            {
                row.RelativeItem().Text(title).FontSize(12).Bold();
                row.AutoItem().AlignBottom().Text(note).FontSize(8.5f).FontColor(Muted);
            });
            body(section.Item());
        });

    // ----- Các khối nội dung -----

    private static void Kpis(IContainer container, IReadOnlyList<Kpi> items) => container.Row(row =>
    {
        row.Spacing(8);
        foreach (Kpi item in items)
        {
            row.RelativeItem().Border(0.75f).BorderColor(Line).CornerRadius(5).Padding(9).Column(column =>
            {
                column.Item().Text(item.Label).FontSize(8.5f).FontColor(Muted);
                column.Item().Text(item.Value).FontSize(17).Bold();
                column.Item().Text(item.Note).FontSize(7.5f).FontColor(Muted);
            });
        }
    });

    // Vẽ biểu đồ cột; có hai tên thì mỗi cột gồm hai phần chồng lên nhau. Chiều cao tính theo cột lớn nhất.
    private static void Bars(IContainer container, IReadOnlyList<Bar> bars, string? firstName = null, string? secondName = null)
    {
        int max = Math.Max(bars.Max(bar => bar.Total), 1);
        container.Column(column =>
        {
            if (firstName is not null && secondName is not null)
            {
                column.Item().PaddingBottom(4).Row(row =>
                {
                    row.Spacing(5);
                    Legend(row, Primary, firstName);
                    Legend(row, Secondary, secondName);
                });
            }

            column.Item().Row(row =>
            {
                row.Spacing(5);
                foreach (Bar bar in bars)
                {
                    row.RelativeItem().Column(cell =>
                    {
                        cell.Item().Height(BarAreaHeight + 14).AlignBottom().Column(stack =>
                        {
                            stack.Item().AlignCenter().Text(Number(bar.Total)).FontSize(8).Bold();
                            if (bar.Second > 0) stack.Item().Height(BarAreaHeight * bar.Second / max).Background(Secondary);
                            if (bar.First > 0) stack.Item().Height(BarAreaHeight * bar.First / max).Background(Primary);
                        });
                        cell.Item().BorderTop(0.75f).BorderColor(Line).PaddingTop(2).AlignCenter()
                            .Text(bar.From.ToString("dd/MM")).FontSize(7).FontColor(Muted);
                    });
                }
            });
            column.Item().PaddingTop(3).Text("Nhãn là ngày bắt đầu của mỗi cột.").FontSize(8).FontColor(Muted);
        });
    }

    // Một ô màu và tên trong chú thích biểu đồ.
    private static void Legend(RowDescriptor row, Color color, string label)
    {
        row.AutoItem().AlignMiddle().Width(8).Height(8).Background(color);
        row.AutoItem().PaddingRight(8).Text(label).FontSize(8.5f);
    }

    // Vẽ các thanh ngang của phễu, độ dài theo phần trăm.
    private static void Stages(IContainer container, IReadOnlyList<DashboardStage> stages, string note) => container.Column(column =>
    {
        column.Spacing(5);
        foreach (DashboardStage stage in stages)
        {
            int percent = Math.Clamp(stage.Percent, 0, 100);
            column.Item().Row(row =>
            {
                row.ConstantItem(90).Text(stage.Label);
                row.RelativeItem().AlignMiddle().Height(9).Background(Track).Row(track =>
                {
                    if (percent > 0) track.RelativeItem(percent).Background(Primary);
                    if (percent < 100) track.RelativeItem(100 - percent);
                });
                row.ConstantItem(80).AlignRight().Text(text =>
                {
                    text.Span(Number(stage.Count)).Bold();
                    text.Span($" · {stage.Percent}%");
                });
            });
        }
        column.Item().Text(note).FontSize(8).FontColor(Muted);
    });

    // Danh sách gồm số lượng và nội dung.
    private static void Bullets(IContainer container, IEnumerable<(string Count, string Text)> items) => container.Column(column =>
    {
        foreach ((string count, string text) in items)
        {
            column.Item().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(4).Row(row =>
            {
                row.ConstantItem(34).Text(count).Bold().FontColor(Danger);
                row.RelativeItem().Text(text);
            });
        }
    });

    // textColumns = số cột chữ đầu tiên (căn trái); các cột còn lại là số hoặc ngày (căn phải).
    // Cách chạy: khai báo cột theo tỷ lệ -> hàng tiêu đề (lặp lại ở mỗi trang) -> các dòng dữ liệu.
    private static void Table(
        IContainer container, float[] widths, string[] headers, IEnumerable<string[]> rows, int textColumns = 1) => container.Table(table =>
    {
        table.ColumnsDefinition(columns =>
        {
            foreach (float width in widths) columns.RelativeColumn(width);
        });

        table.Header(header =>
        {
            for (int index = 0; index < headers.Length; index++)
            {
                IContainer cell = header.Cell().Background(Track).PaddingVertical(4).PaddingHorizontal(5);
                (index < textColumns ? cell : cell.AlignRight()).Text(headers[index]).FontSize(8.5f).Bold();
            }
        });

        foreach (string[] values in rows)
        {
            for (int index = 0; index < values.Length; index++)
            {
                IContainer cell = table.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(4).PaddingHorizontal(5);
                (index < textColumns ? cell : cell.AlignRight()).Text(values[index]).FontSize(8.5f);
            }
        }
    });

    // Dòng chữ mờ khi phần đó không có dữ liệu.
    private static void Empty(IContainer container, string text) => container.Text(text).FontColor(Muted);

    // ----- Chữ -----

    private static string Number(int value) => value.ToString("N0");

    // Tiêu đề biểu đồ, ghi rõ mỗi cột là một hay hai tuần.
    private static string BarTitle(string subject, DashboardPeriod period) =>
        $"{subject} {(period.BarDays == 7 ? "theo tuần" : "mỗi 2 tuần")}";

    // Câu so sánh với kỳ trước (tăng, giảm hoặc bằng).
    private static string CompareText(int current, int previous)
    {
        int change = current - previous;
        return change == 0 ? "Bằng kỳ trước" : $"{(change > 0 ? "+" : "−")}{Number(Math.Abs(change))} so với kỳ trước";
    }

    // Mô tả bằng chữ của từng loại việc cần xử lý.
    private static string Describe(EmployerDashboardTask task) => task.Kind switch
    {
        EmployerDashboardTaskKind.OverdueApplications => $"đơn mới nộp đã quá {EmployerDashboardRules.OverdueDays} ngày chưa nhận",
        EmployerDashboardTaskKind.InterviewResults => "buổi phỏng vấn đã xong, chưa ghi kết quả",
        EmployerDashboardTaskKind.ExpiringInterviewSlots => "lời mời phỏng vấn sắp hoặc đã hết khung giờ mà ứng viên chưa chọn",
        EmployerDashboardTaskKind.RejectedPostings => "tin bị từ chối duyệt, cần sửa và gửi lại",
        EmployerDashboardTaskKind.ExpiringPostings => $"tin hết hạn trong {EmployerDashboardRules.DeadlineWarningDays} ngày tới",
        _ => "tin nhắn chưa đọc từ ứng viên"
    };
}
