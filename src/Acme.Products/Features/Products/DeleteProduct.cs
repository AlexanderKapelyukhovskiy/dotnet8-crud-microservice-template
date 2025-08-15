using Acme.Products.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acme.Products.Features.Products;

public static class DeleteProduct
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/products/{id:guid}", Handle)
           .WithTags("Products")
           .Produces(StatusCodes.Status204NoContent)
           .ProducesProblem(StatusCodes.Status404NotFound);

    public class Handler(AppDbContext db)
    {
        public async Task<Results<NoContent, NotFound>> Execute(Guid id, CancellationToken ct)
        {
            var entity = await db.Products.FindAsync([id], ct);
            if (entity is null) return TypedResults.NotFound();

            db.Products.Remove(entity);
            await db.SaveChangesAsync(ct);
            return TypedResults.NoContent();
        }
    }

    private static async Task<IResult> Handle(Guid id, Handler handler, CancellationToken ct) =>
        (IResult)await handler.Execute(id, ct);
}
