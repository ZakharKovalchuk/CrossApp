using System.Text.RegularExpressions;
using Core.Dto;

namespace Core.Domain;

public sealed class BookCopy
{
    public string Id { get; }
    public string Isbn { get; }
    public string Title { get; }
    public int Year { get; }
    public bool IsIssued { get; private set; }

    private BookCopy(string id, string isbn, string title, int year, bool isIssued)
    {
        Id = id;
        Isbn = isbn;
        Title = title;
        Year = year;
        IsIssued = isIssued;
    }

    public static BookCopy Create(string id, string isbn, string title, int year, bool isIssued = false)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор не може бути порожнім.", nameof(id));

        if (!Regex.IsMatch(id, @"^BC-[A-Za-z0-9]{3,}$"))
            throw new ArgumentException($"Ідентифікатор '{id}' не відповідає шаблону 'BC-XXX'.", nameof(id));

        if (string.IsNullOrWhiteSpace(isbn))
            throw new ArgumentException("ISBN не може бути порожнім.", nameof(isbn));

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Назва книги не може бути порожньою.", nameof(title));

        if (year < 1450 || year > DateTime.UtcNow.Year)
            throw new ArgumentException($"Рік видання ({year}) є некоректним.", nameof(year));

        return new BookCopy(id, isbn, title, year, isIssued);
    }

    public static BookCopy Reconstitute(string id, string isbn, string title, int year, bool isIssued) =>
        new(id, isbn, title, year, isIssued);

    public BookDto ToDto() => new(Id, Isbn, Title, Year);

    public static BookCopy FromDto(BookDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return Create(dto.Id, dto.Isbn, dto.Title, dto.Year);
    }

    public void Issue()
    {
        if (IsIssued)
            throw new DomainException($"Примірник '{Id}' ({Title}) уже видано, повторна видача неможлива.");

        IsIssued = true;
    }

    public void Return()
    {
        if (!IsIssued)
            throw new DomainException($"Примірник '{Id}' ({Title}) не був виданий, повернення неможливе.");

        IsIssued = false;
    }
}
