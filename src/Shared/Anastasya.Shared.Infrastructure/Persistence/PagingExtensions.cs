using Anastasya.Shared.Application.Paging;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Shared.Infrastructure.Persistence;

public static class PagingExtensions
{
    // The query must be ordered, or rows can repeat or go missing between pages
    public static async Task<PagedList<T>> ToPagedListAsync<T>(
        this IOrderedQueryable<T> query,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip(page.Skip).Take(page.Size).ToListAsync(cancellationToken);

        return new PagedList<T>(items, page.Number, page.Size, total);
    }
}
