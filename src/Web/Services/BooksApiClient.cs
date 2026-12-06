using System.Net;
using Web.Contracts;

namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
    public async Task<List<BookModel>> ListAsync(string? search = null, CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(search)
            ? "api/books"
            : $"api/books?search={Uri.EscapeDataString(search.Trim())}";

        return await http.GetFromJsonAsync<List<BookModel>>(url, ct) ?? [];
    }

    public async Task<BookModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/books/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookModel>(ct);
    }

    public Task<ApiResult> CreateAsync(BookModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/books", model, ct);

    public Task<ApiResult> UpdateAsync(BookModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/books/{Uri.EscapeDataString(model.Id ?? "")}", model, ct);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"api/books/{Uri.EscapeDataString(id)}", ct);
            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Книгу не знайдено — можливо, її вже видалили.");

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "API недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, BookModel model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(model)
            };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
                var detail = problem?.Detail;
                return new ApiResult(false, string.IsNullOrWhiteSpace(detail) ? "Конфлікт даних (409)." : detail);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
                return new ApiResult(
                    false,
                    problem?.Title ?? "Дані не пройшли перевірку.",
                    problem?.Errors);
            }

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "API недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}
