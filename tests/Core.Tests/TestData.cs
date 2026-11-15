using Core.Domain;

namespace Core.Tests;

public static class TestData
{
    public static IReadOnlyList<BookCopy> Items() =>
    [
        BookCopy.Create("BC-001", "978-1111111111", "Book Alpha", 2020),
        BookCopy.Create("BC-002", "978-2222222222", "Book Beta", 2020),
        BookCopy.Create("BC-003", "978-3333333333", "Book Gamma", 2010),
        BookCopy.Create("BC-004", "978-4444444444", "Book Delta", 1995)
    ];
}
