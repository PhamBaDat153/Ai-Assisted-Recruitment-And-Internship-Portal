namespace Source.Models.Search;

public sealed record AuditLogQuery(DateTime FromUtc, DateTime ToUtc, byte? Category, bool? Success = null, string? Keyword = null);
