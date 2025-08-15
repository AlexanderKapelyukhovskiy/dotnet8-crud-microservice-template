using Acme.Products.Data;
using Microsoft.EntityFrameworkCore;

namespace Acme.Products.Features.Products;

public static class ListProducts
{
    public record Item(Guid Id, string Name, decimal Price, DateTime CreatedUtc);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/products", Handle)
           .WithTags("Products")
           .Produces<IReadOnlyList<Item>>();

    public class Handler(AppDbContext db)
    {
        public async Task<IReadOnlyList<Item>> Execute(CancellationToken ct) =>
            await db.Products.AsNoTracking()
                .OrderByDescending(x => x.CreatedUtc)
                .Select(x => new Item(x.Id, x.Name, x.Price, x.CreatedUtc))
                .ToListAsync(ct);
    }

    private static async Task<IResult> Handle(Handler handler, CancellationToken ct) =>
        Results.Ok(await handler.Execute(ct));
}
