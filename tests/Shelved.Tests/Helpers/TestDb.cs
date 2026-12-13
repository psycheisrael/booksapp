using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Shelved.Web.Data;
using Shelved.Web.Models.Entities;
using Shelved.Web.Models.ViewModels;
using Shelved.Web.Services;

namespace Shelved.Tests.Helpers;

/// <summary>
/// A real relational database (SQLite in-memory) so constraints, cascades and LINQ translation are exercised,
/// not just LINQ-to-objects like the EF InMemory provider.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public ApplicationDbContext Db { get; }
    public FakeImageStorage Images { get; } = new();

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        Db = NewContext();
        Db.Database.EnsureCreated();
    }

    public ApplicationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

    public BookService Books() => new(Db, Images, NullLogger<BookService>.Instance);
    public ReviewService Reviews() => new(Db, NullLogger<ReviewService>.Instance);

    public ApplicationUser AddUser(string name)
    {
        var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), UserName = name, NormalizedUserName = name.ToUpperInvariant(), DisplayName = name };
        Db.Users.Add(user);
        Db.SaveChanges();
        return user;
    }

    public async Task<int> AddBookAsync(string userId, string title, string author = "Some Author", params int[] categoryIds) =>
        await Books().CreateAsync(new BookFormViewModel
        {
            Title = title,
            Author = author,
            CategoryIds = categoryIds.Length > 0 ? categoryIds.ToList() : new List<int> { 1 },
        }, userId);

    public async Task RateAsync(int bookId, string userId, int rating) =>
        await Reviews().AddAsync(new ReviewFormViewModel { BookId = bookId, Rating = rating }, userId);

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}

public sealed class FakeImageStorage : IImageStorage
{
    public List<string> Deleted { get; } = new();

    public Task<string> SaveCoverAsync(IFormFile file, CancellationToken ct = default) =>
        Task.FromResult($"/uploads/{file.FileName}");

    public Task DeleteAsync(string? publicPath, CancellationToken ct = default)
    {
        if (publicPath is not null) Deleted.Add(publicPath);
        return Task.CompletedTask;
    }
}
