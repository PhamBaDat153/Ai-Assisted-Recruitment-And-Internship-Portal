using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Models.ViewModels;

public sealed record AdminAuditLogViewModel(
    PagedResult<AuditLog> Results, DateOnly From, DateOnly To, byte? Category, bool? Success, string? Keyword);
