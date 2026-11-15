using Core.Events;
using Core.Services;
using Core.Storage;
using Xunit;

namespace Core.Tests;

public sealed class CatalogServiceTests
{
    // 1) Інваріант (варіант Бібліотека): повторна видача кидає DomainException і зберігає стан
    [Fact]
    public void IssueCopy_WhenAlreadyIssued_ThrowsDomainException_AndKeepsState()
    {
        var store = new InMemoryBookStore();
        var service = new LendingService(store);
        var book = service.AddBook("978-0132350884", "Clean Code", 2008);
        var dueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(14));
        service.IssueCopy(book.Id, "READER-1", dueDate);

        Assert.Throws<DomainException>(() => service.IssueCopy(book.Id, "READER-2", dueDate));
        Assert.True(store.GetById(book.Id)!.IsIssued);
    }

    // 2) Інваріант (варіант Бібліотека): повернення невиданого примірника кидає DomainException
    [Fact]
    public void ReturnCopy_WhenNotIssued_ThrowsDomainException()
    {
        var store = new InMemoryBookStore();
        var service = new LendingService(store);
        var book = service.AddBook("978-0134494166", "Clean Architecture", 2017);

        Assert.Throws<DomainException>(() => service.ReturnCopy(book.Id));
        Assert.False(store.GetById(book.Id)!.IsIssued);
    }

    // 3) Подія з тижня 6 піднімається рівно один раз
    [Fact]
    public void AddBook_RaisesChangedExactlyOnce()
    {
        var service = new LendingService(new InMemoryBookStore());
        var events = new List<LibraryChangedEventArgs>();
        service.Changed += (_, e) => events.Add(e);

        service.AddBook("978-0201633610", "Design Patterns", 1994);

        Assert.Single(events);
        Assert.Equal(LibraryChangeKind.BookAdded, events[0].Kind);
    }
}
