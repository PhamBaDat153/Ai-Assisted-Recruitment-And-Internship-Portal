namespace Source.Models.ViewModels
{
    // Phần đầu của một trang thông tin (Views/Info/_InfoHead.cshtml).
    public sealed record InfoHeadViewModel(string Crumb, string Heading, string Lead, DateOnly? UpdatedOn = null);
}
