using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.ViewModels;

/// <summary>Параметри за търсене (по два критерия), сортиране и странициране.</summary>
public class ListQuery
{
    public static readonly int[] AllowedPageSizes = { 5, 10, 25, 50 };

    public string? Search1 { get; set; }
    public string? Search2 { get; set; }
    public string? Sort { get; set; }
    public bool Desc { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public void Normalize()
    {
        if (Page < 1) Page = 1;
        if (!AllowedPageSizes.Contains(PageSize)) PageSize = 10;
        Search1 = string.IsNullOrWhiteSpace(Search1) ? null : Search1.Trim();
        Search2 = string.IsNullOrWhiteSpace(Search2) ? null : Search2.Trim();
        Sort = Sort?.Trim().ToLowerInvariant();
    }
}

public interface IPaged
{
    ListQuery Query { get; }
    int TotalCount { get; }
    int TotalPages { get; }
}

public class PagedResult<T> : IPaged
{
    public List<T> Items { get; set; } = new();
    public ListQuery Query { get; set; } = new();
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Query.PageSize));

    public static async Task<PagedResult<T>> CreateAsync(IQueryable<T> source, ListQuery query)
    {
        query.Normalize();
        var total = await source.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)query.PageSize));
        if (query.Page > pages) query.Page = pages;

        var items = await source
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<T> { Items = items, Query = query, TotalCount = total };
    }
}

public class ListToolbar
{
    public ListQuery Query { get; set; } = new();
    public string Label1 { get; set; } = string.Empty;
    public string Label2 { get; set; } = string.Empty;
    public List<(string Value, string Text)> SortOptions { get; set; } = new();
}

public class UserRow
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
}

public class RoomRatingRow
{
    public string Room { get; set; } = string.Empty;
    public double? Average { get; set; }
}
