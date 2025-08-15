using Acme.Products.Data;
using Acme.Products.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Acme.Products.Features.Products;

public static class CreateProduct
{
    public record Request(string Name, decimal Price);
    public record Response(Guid Id, string Name, decimal Price, DateTime CreatedUtc);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/products", Handle)
           .WithTags("Products")
           .Produces<Response>(StatusCodes.Status201Created)
           .ProducesProblem(StatusCodes.Status400BadRequest);

    public class Handler(AppDbContext db)
    {
        public async Task<Results<Created<Response>, ProblemHttpResult>> Execute(Request req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Name))
                return TypedResults.Problem("Name is required.", statusCode: 400);

            var entity = new Product
            {
                Id = Guid.NewGuid(),
                Name = req.Name.Trim(),
                Price = req.Price,
                CreatedUtc = DateTime.UtcNow
            };

            db.Products.Add(entity);
            await db.SaveChangesAsync(ct);

            return TypedResults.Created($"/products/{entity.Id}",
                new Response(entity.Id, entity.Name, entity.Price, entity.CreatedUtc));
        }
    }

    private static async Task<IResult> Handle(Request req, Handler handler, CancellationToken ct) =>
        await handler.Execute(req, ct);
}
