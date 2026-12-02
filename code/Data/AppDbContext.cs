using System;
using Microsoft.EntityFrameworkCore;
using MyDotnetProject.Models.Library;
using MyDotnetProject.Models.User;
namespace MyDotnetProject.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {

    }
    public DbSet<Users> Users {set; get;}
    public DbSet<Category> Categories { get; set; }
    public DbSet<Author> Authors { get; set; }
    public DbSet<Publisher> Publishers { get; set; }
    public DbSet<Book> Books { get; set; }
    public DbSet<Loan> Loans { get; set; }
    public DbSet<LoanItem> LoanItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        modelBuilder.Entity<Publisher>().HasIndex(p => p.Name).IsUnique();

        modelBuilder.Entity<Book>(b =>
        {
            b.HasIndex(x => x.Isbn).IsUnique();

            // Không cho xóa danh mục / tác giả / NXB khi vẫn còn sách
            b.HasOne(x => x.Category).WithMany(c => c.Books)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Author).WithMany(a => a.Books)
                .HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Publisher).WithMany(p => p.Books)
                .HasForeignKey(x => x.PublisherId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Loan>(l =>
        {
            // Không cho xóa user đã có phiếu mượn; xóa phiếu thì xóa luôn các dòng sách
            l.HasOne(x => x.User).WithMany()
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            l.HasMany(x => x.Items).WithOne(i => i.Loan)
                .HasForeignKey(i => i.LoanId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LoanItem>(i =>
        {
            i.Property(x => x.FineAmount).HasPrecision(18, 2);
            i.HasOne(x => x.Book).WithMany()
                .HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Restrict);
            i.HasIndex(x => x.ReturnedDate);
        });
    }
}
