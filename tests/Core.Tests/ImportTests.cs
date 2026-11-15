using Core.Services;
using Core.Storage;
using Xunit;

namespace Core.Tests;

public sealed class ImportTests
{
    // 6) Скасування операції через заздалегідь скасований токен
    [Fact]
    public async Task ImportAsync_WhenAlreadyCancelled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var service = new LendingService(new InMemoryBookStore());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ImportAsync(new JsonBookImporter(), "any.json", cts.Token));
    }

    // 7) Пошкоджені дані у тимчасовому файлі викликають DomainException з номером запису
    [Fact]
    public async Task ImportAsync_WithInvalidRecord_ThrowsDomainException_AndDeletesTempFile()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"import_bad_{Guid.NewGuid():N}.json");
        try
        {
            string badJson = """
            [
                { "Id": "BC-101", "Isbn": "978-1111111111", "Title": "Valid", "Year": 2020, "IsIssued": false },
                { "Id": "BAD-ID", "Isbn": "978-2222222222", "Title": "Invalid", "Year": 2020, "IsIssued": false }
            ]
            """;
            await File.WriteAllTextAsync(tempPath, badJson);

            var service = new LendingService(new InMemoryBookStore());
            var ex = await Assert.ThrowsAsync<DomainException>(
                () => service.ImportAsync(new JsonBookImporter(), tempPath));

            Assert.Contains("Запис 2", ex.Message);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }
}
