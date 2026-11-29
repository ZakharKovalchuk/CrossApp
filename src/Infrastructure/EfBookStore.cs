using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfBookStore(AppDbContext db) : IBookStore
{
    private static BookCopy ToDomain(BookCopyRow row) =>
        BookCopy.Create(row.Id, row.Isbn, row.Title, row.Year, row.IsIssued);

    private static BookCopyRow ToRow(BookCopy item) => new()
    {
        Id = item.Id,
        Isbn = item.Isbn,
        Title = item.Title,
        Year = item.Year,
        IsIssued = item.IsIssued
    };

    public IReadOnlyList<BookCopy> List() =>
        db.BookCopies
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public BookCopy? GetById(string id) =>
        db.BookCopies
            .AsNoTracking()
            .SingleOrDefault(x => x.Id == id) is { } row
                ? ToDomain(row)
                : null;

    public void Add(BookCopy item)
    {
        db.BookCopies.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(BookCopy item)
    {
        var row = db.BookCopies.Single(x => x.Id == item.Id);
        row.Isbn = item.Isbn;
        row.Title = item.Title;
        row.Year = item.Year;
        row.IsIssued = item.IsIssued;
        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.BookCopies.SingleOrDefault(x => x.Id == id);
        if (row is null)
            return false;

        db.BookCopies.Remove(row);
        db.SaveChanges();
        return true;
    }

    public IReadOnlyList<BookCopy> Find(Func<BookCopy, bool> predicate) =>
        db.BookCopies
            .AsNoTracking()
            .AsEnumerable()
            .Select(ToDomain)
            .Where(predicate)
            .ToList();
}
