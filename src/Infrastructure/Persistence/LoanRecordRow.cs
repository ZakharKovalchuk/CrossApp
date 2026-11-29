namespace Infrastructure.Persistence;

public sealed class LoanRecordRow
{
    public int Id { get; set; }
    public string BookCopyId { get; set; } = "";
    public string ReaderName { get; set; } = "";
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset? ReturnedAt { get; set; }

    public BookCopyRow BookCopy { get; set; } = null!;
}
