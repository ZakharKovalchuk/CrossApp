using System.Security.Cryptography;
using Api.Contracts;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class BookEndpoints
{
    public static void MapBooks(this WebApplication app)
    {
        var group = app.MapGroup("/api/books").WithTags("Books");

        // GET /api/books та GET /api/books?search=...
        group.MapGet("/", (string? search, IBookStore store) =>
        {
            var items = string.IsNullOrWhiteSpace(search)
                ? store.List()
                : store.Find(b =>
                    b.Title.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
                    b.Isbn.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

            var dtos = items.Select(b => b.ToDto()).ToList();
            return TypedResults.Ok(dtos);
        });

        // GET /api/books/{id}
        group.MapGet("/{id}", Results<Ok<BookDto>, ProblemHttpResult> (string id, IBookStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(found.ToDto())
                : TypedResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Примірник не знайдено",
                    detail: $"Примірник з ідентифікатором '{id}' відсутній у каталозі."));

        // POST /api/books
        group.MapPost("/", Results<Created<BookDto>, ValidationProblem, ProblemHttpResult> (
            SaveBookRequest request,
            IBookStore store) =>
        {
            if (!request.TryValidate(requireId: false, out var errors))
                return TypedResults.ValidationProblem(errors);

            string id = string.IsNullOrWhiteSpace(request.Id)
                ? $"BC-{RandomNumberGenerator.GetInt32(100, 1000)}"
                : request.Id.Trim().ToUpperInvariant();

            if (store.GetById(id) is not null)
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Конфлікт ідентифікаторів",
                    detail: $"Примірник з id='{id}' уже існує.");

            try
            {
                var created = BookCopy.Create(
                    id,
                    request.Isbn.Trim(),
                    request.Title.Trim(),
                    request.Year,
                    request.IsIssued);

                store.Add(created);
                return TypedResults.Created($"/api/books/{created.Id}", created.ToDto());
            }
            catch (ArgumentException ex)
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["request"] = [ex.Message]
                });
            }
        });

        // PUT /api/books/{id}
        group.MapPut("/{id}", Results<Ok<BookDto>, ProblemHttpResult, ValidationProblem> (
            string id,
            SaveBookRequest request,
            IBookStore store) =>
        {
            if (!request.TryValidate(requireId: false, out var errors))
                return TypedResults.ValidationProblem(errors);

            if (store.GetById(id) is null)
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Примірник не знайдено",
                    detail: $"Примірник з ідентифікатором '{id}' відсутній у каталозі.");

            try
            {
                var replacement = BookCopy.Create(
                    id.Trim().ToUpperInvariant(),
                    request.Isbn.Trim(),
                    request.Title.Trim(),
                    request.Year,
                    request.IsIssued);

                store.Update(replacement);
                return TypedResults.Ok(replacement.ToDto());
            }
            catch (ArgumentException ex)
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["request"] = [ex.Message]
                });
            }
        });

        // DELETE /api/books/{id}
        group.MapDelete("/{id}", Results<NoContent, ProblemHttpResult> (string id, IBookStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Примірник не знайдено",
                    detail: $"Примірник з ідентифікатором '{id}' відсутній у каталозі."));
    }
}
