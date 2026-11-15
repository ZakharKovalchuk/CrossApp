using Core.Reports;
using Xunit;

namespace Core.Tests;

public sealed class ReportServiceTests
{
    // 4) Детермінований топ-N (при збігу року 2020 сортує за назвою: Book Alpha -> Book Beta)
    [Fact]
    public void TopRecent_IsDeterministic()
    {
        var top = ReportService.TopRecent(TestData.Items(), 2);

        Assert.Equal(new[] { "Book Alpha", "Book Beta" }, top.Select(x => x.Title));
    }

    // 5) Перевірка групування на кількох наборах даних
    [Theory]
    [InlineData("2020-ті", 2)]
    [InlineData("2010-ті", 1)]
    [InlineData("1990-ті", 1)]
    public void ByDecade_CountsCorrectlyPerDecade(string decade, int expectedCount)
    {
        var groups = ReportService.ByDecade(TestData.Items());
        var target = groups.Single(g => g.Key == decade);

        Assert.Equal(expectedCount, target.Count);
    }
}
