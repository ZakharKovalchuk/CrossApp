using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class InMemoryBookStore : IBookStore
{
    private readonly Lock _sync = new();
    private readonly Dictionary<string, BookCopy> _items = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryBookStore(IEnumerable<BookCopy>? initial = null)
    {
        if (initial is null) return;
        foreach (var item in initial)
            _items[item.Id] = item;
    }

    public IReadOnlyList<BookCopy> List()
    {
        lock (_sync)
            return _items.Values.ToList();
    }

    public BookCopy? GetById(string id)
    {
        lock (_sync)
            return _items.TryGetValue(id, out var copy) ? copy : null;
    }

    public IReadOnlyList<BookCopy> Find(Func<BookCopy, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        lock (_sync)
            return _items.Values.Where(predicate).ToList();
    }

    public void Add(BookCopy item)
    {
        lock (_sync)
        {
            if (_items.ContainsKey(item.Id))
                throw new DomainException($"Примірник з id='{item.Id}' уже існує у сховищі.");
            _items[item.Id] = item;
        }
    }

    public void Update(BookCopy item)
    {
        lock (_sync)
        {
            if (!_items.ContainsKey(item.Id))
                throw new DomainException($"Примірник з id='{item.Id}' не знайдено для оновлення.");
            _items[item.Id] = item;
        }
    }

    public bool Remove(string id)
    {
        lock (_sync)
            return _items.Remove(id);
    }
}
