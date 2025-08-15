using Acme.Products.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Acme.Products.Features.Products;

public static class GetProductById
{
    public record Response(Guid Id, string Name, decimal Price, DateTime CreatedUtc);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/products/{id:guid}", Handle)
           .WithTags("Products")
           .Produces<Response>()
           .ProducesProblem(StatusCodes.Status404NotFound);

    public class Handler(AppDbContext db)
    {
        public async Task<Results<Ok<Response>, NotFound>> Execute(Guid id, CancellationToken ct)
        {
            var e = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
            if (e is null) return TypedResults.NotFound();
            return TypedResults.Ok(new Response(e.Id, e.Name, e.Price, e.CreatedUtc));
        }
    }

    private static async Task<IResult> Handle(Guid id, Handler handler, CancellationToken ct) =>
        (IResult)await handler.Execute(id, ct);
}
