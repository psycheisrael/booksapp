using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shelved.Web.Models.Entities;

namespace Shelved.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IDataProtectionKeyContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<BookCategory> BookCategories => Set<BookCategory>();
    public DbSet<Review> Reviews => Set<Review>();

    /// <summary>Sign-in cookie encryption keys, stored in the DB so logins survive restarts and work across servers.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(u =>
        {
            u.Property(x => x.DisplayName).HasMaxLength(50).IsRequired();
        });

        builder.Entity<Book>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Author).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(4000);
            b.Property(x => x.Isbn).HasMaxLength(13);
            b.Property(x => x.UploadedCoverPath).HasMaxLength(300);
            b.Property(x => x.ExternalCoverUrl).HasMaxLength(500);
            b.Property(x => x.OpenLibraryKey).HasMaxLength(50);
            b.Ignore(x => x.CoverUrl);
            b.HasIndex(x => x.Title);
            b.HasIndex(x => x.Author);

            b.HasOne(x => x.CreatedByUser)
                .WithMany(u => u.BooksAdded)
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Category>(c =>
        {
            c.Property(x => x.Name).HasMaxLength(50).IsRequired();
            c.HasIndex(x => x.Name).IsUnique();
            c.HasData(SeedData.Categories);
        });

        builder.Entity<BookCategory>(bc =>
        {
            bc.HasKey(x => new { x.BookId, x.CategoryId });
            bc.HasOne(x => x.Book).WithMany(b => b.BookCategories).HasForeignKey(x => x.BookId);
            bc.HasOne(x => x.Category).WithMany(c => c.BookCategories).HasForeignKey(x => x.CategoryId);
        });

        builder.Entity<Review>(r =>
        {
            r.Property(x => x.Comment).HasMaxLength(2000);
            r.HasIndex(x => new { x.BookId, x.UserId }).IsUnique();
            r.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));

            r.HasOne(x => x.Book).WithMany(b => b.Reviews)
                .HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Cascade);
            // Restrict here: SQL Server forbids multiple cascade paths (User->Book->Review and User->Review).
            r.HasOne(x => x.User).WithMany(u => u.Reviews)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
