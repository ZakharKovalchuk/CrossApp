using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class BookModel
{
    [RegularExpression(@"^BC-\d{3}$", ErrorMessage = "Формат ID: BC-XXX (наприклад, BC-201).")]
    public string? Id { get; set; }

    [Required(ErrorMessage = "ISBN обов'язковий.")]
    [StringLength(32, ErrorMessage = "ISBN не може перевищувати 32 символи.")]
    public string Isbn { get; set; } = "";

    [Required(ErrorMessage = "Назва книги обов'язкова.")]
    [StringLength(200, ErrorMessage = "Назва не може перевищувати 200 символів.")]
    public string Title { get; set; } = "";

    [StringLength(150, ErrorMessage = "Ім'я автора не може перевищувати 150 символів.")]
    public string? Author { get; set; }

    [Range(1450, 2030, ErrorMessage = "Рік видання має бути між 1450 та 2030.")]
    public int Year { get; set; } = DateTime.UtcNow.Year;

    public bool IsIssued { get; set; }
}

public sealed record ApiResult(
    bool Ok,
    string? Message = null,
    Dictionary<string, string[]>? Errors = null);

public sealed record ValidationProblemResponse(
    string? Title,
    string? Detail,
    Dictionary<string, string[]>? Errors);
