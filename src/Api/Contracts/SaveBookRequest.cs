using System.Text.RegularExpressions;

namespace Api.Contracts;

public sealed record SaveBookRequest(
    string? Id,
    string Isbn,
    string Title,
    string? Author,
    int Year,
    bool IsIssued = false)
{
    private static readonly Regex IdPattern = new(@"^BC-\d{3}$", RegexOptions.Compiled);

    public bool TryValidate(bool requireId, out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();

        if (requireId)
        {
            if (string.IsNullOrWhiteSpace(Id) || !IdPattern.IsMatch(Id.Trim()))
                found[nameof(Id)] = ["Ідентифікатор обов'язковий і має відповідати шаблону 'BC-XXX' (наприклад, BC-201)."];
        }
        else if (!string.IsNullOrWhiteSpace(Id) && !IdPattern.IsMatch(Id.Trim()))
        {
            found[nameof(Id)] = ["Ідентифікатор має відповідати шаблону 'BC-XXX' (наприклад, BC-201)."];
        }

        if (string.IsNullOrWhiteSpace(Isbn) || Isbn.Trim().Length > 32)
            found[nameof(Isbn)] = ["ISBN обов'язковий (до 32 символів)."];

        if (string.IsNullOrWhiteSpace(Title) || Title.Trim().Length > 200)
            found[nameof(Title)] = ["Назва обов'язкова (до 200 символів)."];

        if (Author is not null && Author.Length > 150)
            found[nameof(Author)] = ["Ім'я автора не може перевищувати 150 символів."];

        int maxYear = DateTime.UtcNow.Year + 1;
        if (Year < 1450 || Year > maxYear)
            found[nameof(Year)] = [$"Рік видання має бути в діапазоні від 1450 до {maxYear}."];

        errors = found;
        return found.Count == 0;
    }
}
