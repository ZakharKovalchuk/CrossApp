using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<BookCopyRow> BookCopies => Set<BookCopyRow>();
    public DbSet<LoanRecordRow> LoanRecords => Set<LoanRecordRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var book = modelBuilder.Entity<BookCopyRow>();
        book.HasKey(b => b.Id);
        book.Property(b => b.Id).HasMaxLength(32);
        book.Property(b => b.Isbn).IsRequired().HasMaxLength(32);
        book.Property(b => b.Title).IsRequired().HasMaxLength(200);
        book.Property(b => b.Year).IsRequired();
        book.Property(b => b.IsIssued).IsRequired();
        book.HasIndex(b => b.Isbn);

        book.HasMany(b => b.Loans)
            .WithOne(l => l.BookCopy)
            .HasForeignKey(l => l.BookCopyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LoanRecordRow>(loan =>
        {
            loan.HasKey(x => x.Id);
            loan.Property(x => x.BookCopyId).IsRequired().HasMaxLength(32);
            loan.Property(x => x.ReaderName).IsRequired().HasMaxLength(120);
            loan.Property(x => x.IssuedAt).IsRequired();
        });
    }
}
