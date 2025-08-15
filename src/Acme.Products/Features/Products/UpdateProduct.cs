using Acme.Products.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acme.Products.Features.Products;

public static class UpdateProduct
{
    public record Request(string Name, decimal Price);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/products/{id:guid}", Handle)
           .WithTags("Products")
           .Produces(StatusCodes.Status204NoContent)
           .ProducesProblem(StatusCodes.Status404NotFound);

    public class Handler(AppDbContext db)
    {
        public async Task<Results<NoContent, NotFound>> Execute(Guid id, Request req, CancellationToken ct)
        {
            var entity = await db.Products.FindAsync([id], ct);
            if (entity is null) return TypedResults.NotFound();

            if (!string.IsNullOrWhiteSpace(req.Name)) entity.Name = req.Name.Trim();
            entity.Price = req.Price;

            await db.SaveChangesAsync(ct);
            return TypedResults.NoContent();
        }
    }

    private static async Task<IResult> Handle(Guid id, Request req, Handler handler, CancellationToken ct) =>
        (IResult)await handler.Execute(id, req, ct);
}
