using System.Text.Encodings.Web;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

[Obsolete("Замінено на EfBookStore у lab11. Збережено лише для зворотної сумісності CLI з JSON-файлом із lab05.")]
public sealed class FileBookStore(string path) : IBookStore
{
    private readonly string _path = path ?? throw new ArgumentNullException(nameof(path));
    private readonly Dictionary<string, BookCopy> _cache = new(StringComparer.OrdinalIgnoreCase);
    private bool _loaded;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private void EnsureLoaded()
    {
        if (_loaded) return;

        if (!File.Exists(_path))
        {
            _loaded = true;
            return;
        }

        string json = File.ReadAllText(_path);
        if (string.IsNullOrWhiteSpace(json))
        {
            _loaded = true;
            return;
        }

        List<BookDto>? dtos;
        try
        {
            dtos = JsonSerializer.Deserialize<List<BookDto>>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new DomainException($"Пошкоджений JSON у файлі сховища '{Path.GetFileName(_path)}': {ex.Message}", ex);
        }

        _cache.Clear();
        if (dtos is not null)
        {
            for (int i = 0; i < dtos.Count; i++)
            {
                try
                {
                    var copy = BookCopy.FromDto(dtos[i]);
                    _cache[copy.Id] = copy;
                }
                catch (ArgumentException ex)
                {
                    throw new DomainException($"Некоректний запис #{i + 1} у файлі '{Path.GetFileName(_path)}': {ex.Message}", ex);
                }
            }
        }

        _loaded = true;
    }

    private void Flush()
    {
        var dtos = _cache.Values.Select(b => b.ToDto()).ToList();
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var tmpPath = _path + ".tmp";
        File.WriteAllText(tmpPath, JsonSerializer.Serialize(dtos, JsonOptions));
        File.Move(tmpPath, _path, overwrite: true);
    }

    public IReadOnlyList<BookCopy> List()
    {
        EnsureLoaded();
        return _cache.Values.ToList();
    }

    public BookCopy? GetById(string id)
    {
        EnsureLoaded();
        return _cache.TryGetValue(id, out var copy) ? copy : null;
    }

    public IReadOnlyList<BookCopy> Find(Func<BookCopy, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        EnsureLoaded();
        return _cache.Values.Where(predicate).ToList();
    }

    public void Add(BookCopy item)
    {
        EnsureLoaded();
        if (_cache.ContainsKey(item.Id))
            throw new DomainException($"Примірник з id='{item.Id}' уже існує у сховищі.");

        _cache[item.Id] = item;
        Flush();
    }

    public void Update(BookCopy item)
    {
        EnsureLoaded();
        if (!_cache.ContainsKey(item.Id))
            throw new DomainException($"Примірник з id='{item.Id}' не знайдено для оновлення.");

        _cache[item.Id] = item;
        Flush();
    }

    public bool Remove(string id)
    {
        EnsureLoaded();
        if (!_cache.Remove(id))
            return false;

        Flush();
        return true;
    }
}
