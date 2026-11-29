namespace Infrastructure.Persistence;

public sealed class BookCopyRow
{
    public string Id { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public int Year { get; set; }
    public bool IsIssued { get; set; }

    public List<LoanRecordRow> Loans { get; set; } = [];
}
