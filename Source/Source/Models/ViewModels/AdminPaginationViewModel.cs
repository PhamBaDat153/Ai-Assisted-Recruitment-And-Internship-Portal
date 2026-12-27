namespace Source.Models.ViewModels;

public sealed record AdminPaginationViewModel(int Page, int TotalPages, Dictionary<string, string> Filters);
