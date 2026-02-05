using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace BookLibraryCleanArchitecture.IntegrationTests
{
    public static class ApplicationFactory
    {
        public static WebApplicationFactory<BookLibraryCleanArchitecture.Server.Program> Initialize()
        {
            return new WebApplicationFactory<BookLibraryCleanArchitecture.Server.Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        // Remove existing DbContext registration
                        var descriptor = services.SingleOrDefault(
                            d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
                        if (descriptor != null)
                            services.Remove(descriptor);

                        // Add InMemory database
                        services.AddDbContext<ApplicationDbContext>(options =>
                            options.UseInMemoryDatabase("BorrowBookTestDb")
                            .ConfigureWarnings(warnings =>
                            warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

                        // Seed database
                        var sp = services.BuildServiceProvider();
                        using var scope = sp.CreateScope();
                        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        db.Database.EnsureCreated();
                        db.Books.RemoveRange(db.Books); // Clear existing books
                        db.SaveChanges();
                        var newBook = Book.Create(1, "Test Book", "111-222-333", "bentleys", 2010, "fiction", BookStatus.Available, 10, 9, 260);
                        if (!db.Books.Any(b => b.Id == newBook.Id))
                        {
                            //db.Books.Remove(db.Books.First(b => b.Id == newBook.Id));
                            db.Books.Add(newBook);
                            db.SaveChanges();
                        }
                    });
                });
        }
    }
}
