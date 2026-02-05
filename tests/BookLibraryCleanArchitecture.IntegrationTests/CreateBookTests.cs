

using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using BookLibraryCleanArchitecture.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NLog.Config;
using System.Net.Http.Json;

namespace BookLibraryCleanArchitecture.IntegrationTests
{
    public class CreateBookTests
    {
        private static WebApplicationFactory<BookLibraryCleanArchitecture.Server.Program> _factory = null!;
        private static HttpClient _client = null!;

        [ClassInitialize]
        public static void ClassInit(TestContext context)
        {
            _factory = ApplicationFactory.Initialize();

            _client = _factory.CreateClient();
        }

        [TestMethod]
        public async Task CreateBook_Succeeds_WhenValid()
        {
            // Register and login as admin
            var registerResponse = await TokenHelper.RegisterAndLoginTestUserAsync(_client);
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", registerResponse.Key);

            // Add required authors to DB
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                db.Authors.Add(Author.Create(1, "Author1", "Country1"));
                db.SaveChanges();
            }

            // Prepare book DTO
            var bookDto = new
            {
                Title = "Integration Test Book",
                ISBN = "999-999-999",
                Publisher = "TestPub",
                ReleaseYear = 2024,
                Genre = "Test",
                Status = BookStatus.Available,
                NumberOfCopies = 2,
                LoanedQuantity = 0,
                NumberOfPages = 123,
                Authors = new[] { 1 }
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/books", bookDto);

            // Assert
            Assert.AreEqual(System.Net.HttpStatusCode.Created, response.StatusCode);
            var content = await response.Content.ReadAsStringAsync();
            StringAssert.Contains(content, "Integration Test Book");
        }

        [TestMethod]
        public async Task CreateBook_Fails_WhenAuthorNotFound()
        {
            var registerResponse = await TokenHelper.RegisterAndLoginTestUserAsync(_client);
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", registerResponse.Key);

            var bookDto = new
            {
                Title = "Book With Missing Author",
                ISBN = "888-888-888",
                Publisher = "TestPub",
                ReleaseYear = 2024,
                Genre = "Test",
                Status = BookStatus.Available,
                NumberOfCopies = 2,
                LoanedQuantity = 0,
                NumberOfPages = 123,
                Authors = new[] { 999 } // Non-existent author
            };

            var response = await _client.PostAsJsonAsync("/api/books", bookDto);

            Assert.AreEqual(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
            var content = await response.Content.ReadAsStringAsync();
            StringAssert.Contains(content, "Some authors were not found");
        }
    }
}
