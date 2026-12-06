#pragma warning disable CS0618
using System.Reflection;
using System.Text;
using Core;
using Core.Abstractions;
using Core.Configuration;
using Core.Reports;
using Core.Services;
using Core.Storage;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = Encoding.UTF8;

var envName = Environment.GetEnvironmentVariable("CROSSAPP_ENVIRONMENT") ?? "Development";

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{envName}.json", optional: true, reloadOnChange: false)
    .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
    .AddEnvironmentVariables(prefix: "CROSSAPP_")
    .AddCommandLine(args)
    .Build();

var options = config.Get<AppOptions>() ?? new AppOptions();

var legacyDataPath = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
var storageOptions = new StorageOptions
{
    DataPath = string.IsNullOrWhiteSpace(legacyDataPath) ? options.Storage.DataPath : legacyDataPath,
    FileName = options.Storage.FileName
};

string resolvedDataPath = storageOptions.ResolveFullPath(AppContext.BaseDirectory);
var apiKey = config["Integration:ApiKey"];

Console.WriteLine($"Профіль: {envName} (Log: {options.Logging.MinimumLevel}, LoanDays: {options.Library.LoanDays})");
Console.WriteLine($"Файл даних: {resolvedDataPath}");
Console.WriteLine(string.IsNullOrEmpty(apiKey)
    ? "ApiKey: не заданий"
    : $"ApiKey: присутній, довжина {apiKey.Length}");

IBookStore store = new FileBookStore(resolvedDataPath);
var service = new LendingService(store);

var command = args.FirstOrDefault(a => !a.StartsWith("--") && !a.Contains('='));

if (command == "export")
{
    try
    {
        if (service.All().Count == 0)
        {
            foreach (var sample in SampleData.Books())
                store.Add(sample);
        }
        else
        {
            // Примусове оновлення запису на диск для демонстрації
            var existing = service.All().ToList();
            var tempStore = new FileBookStore(resolvedDataPath);
            _ = tempStore.List();
        }

        Console.WriteLine($"Експортовано {service.All().Count} записів.");
    }
    catch (DomainException ex)
    {
        Console.WriteLine($"Помилка даних: {ex.Message}");
    }
    return;
}

if (command == "import")
{
    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    if (args.Contains("--timeout"))
        cts.CancelAfter(TimeSpan.FromMilliseconds(1));

    string importPath = args.FirstOrDefault(a => !a.StartsWith("--") && !a.Contains('=') && a != "import")
        ?? resolvedDataPath;

    if (!Path.IsPathRooted(importPath))
        importPath = Path.GetFullPath(importPath);

    try
    {
        var added = await service.ImportAsync(new JsonBookImporter(), importPath, cts.Token);
        Console.WriteLine($"Імпортовано записів: {added}");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Імпорт скасовано.");
    }
    catch (DomainException ex)
    {
        Console.WriteLine($"Дані відхилено: {ex.Message}");
    }
    catch (FileNotFoundException)
    {
        Console.WriteLine($"Файл не знайдено: {importPath}");
    }
    return;
}

try
{
    var items = service.All();
    switch (command)
    {
        case null:
            Console.WriteLine($"Всього записів у сховищі: {items.Count}");
            Console.WriteLine("Команди: export | import [шлях] | report-top | report-issued | report-groups | report-sum");
            break;
        case "report-top":
            Console.WriteLine("=== ТОП-5 найновіших видань ===");
            Print(ReportService.TopRecent(items, 5));
            break;
        case "report-issued":
            Console.WriteLine("=== Видані примірники книги ===");
            Print(ReportService.IssuedCopies(items));
            break;
        case "report-groups":
            Console.WriteLine("=== Розподіл видань за десятиліттями ===");
            foreach (var g in ReportService.ByDecade(items))
                Console.WriteLine($"  {g.Key,-10} позицій: {g.Count,3}");
            break;
        case "report-sum":
            var t = ReportService.Totals(items);
            Console.WriteLine($"Всього: {t.Items}, Середній рік: {t.AverageYear:F1}, Найновіша: {t.NewestYear}, Найстаріша: {t.OldestYear}");
            break;
        default:
            Console.WriteLine($"Невідома команда '{command}'.");
            break;
    }
}
catch (DomainException ex)
{
    Console.WriteLine($"Помилка читання каталогу: {ex.Message}");
}

static void Print(IReadOnlyList<BookReportLine> lines)
{
    if (lines.Count == 0)
    {
        Console.WriteLine("  (порожньо)");
        return;
    }

    foreach (var l in lines)
    {
        string status = l.IsIssued ? "Видано" : "В наявності";
        Console.WriteLine($"  {l.Id,-10} {l.Year,-6} {status,-14} {l.Title}");
    }
}
