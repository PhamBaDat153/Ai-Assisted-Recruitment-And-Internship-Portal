using Microsoft.EntityFrameworkCore;

namespace Source.Models.Search;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int TotalPages, int TotalCount)
{
    public static async Task<PagedResult<T>> LoadAsync(IOrderedQueryable<T> query, int page, int pageSize)
    {
        int total = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        int current = Math.Clamp(page, 1, totalPages);
        List<T> items = await query.Skip((current - 1) * pageSize).Take(pageSize).ToListAsync();
        return new(items, current, totalPages, total);
    }
}
