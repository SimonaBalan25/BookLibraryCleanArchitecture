using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.UserAggregate;
using BookLibraryCleanArchitecture.Infrastructure.Persistence;
using BookLibraryCleanArchitecture.IntegrationTests;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;

namespace YourApi.Tests.Integration
{
    [TestClass]
    public class BorrowBookTests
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
        public async Task BorrowBook_Succeeds_WhenBookAvailable()
        {
            // Register and login to get JWT
            var registerResponse = await TokenHelper.RegisterAndLoginTestUserAsync(_client);
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", registerResponse.Key);

            var borrowResponse = await _client.PostAsJsonAsync($"/api/books/borrowAsync?bookId=1&&appUserId={registerResponse.Value}", new { BookId = 1 });
            if (!borrowResponse.IsSuccessStatusCode)
            {
                var err = await borrowResponse.Content.ReadAsStringAsync();
                throw new Exception("User registration failed: " + err);
            }

            Assert.IsTrue(borrowResponse.IsSuccessStatusCode, "Expected success status code.");
            var content = await borrowResponse.Content.ReadAsStringAsync();
            StringAssert.Contains(content, "2");
        }

        [TestMethod]
        public async Task BorrowBook_Fails_WhenBookAlreadyBorrowed()
        {
            // Register and login to get JWT
            var registerResponse = await TokenHelper.RegisterAndLoginTestUserAsync(_client);
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", registerResponse.Key);

            // Borrow once
            await _client.PostAsJsonAsync($"/api/books/borrowAsync?bookId=1&&appUserId={registerResponse.Value}", new { BookId = 1 });

            // Borrow again
            var response = await _client.PostAsJsonAsync($"/api/books/borrowAsync?bookId=1&&appUserId={registerResponse.Value}", new { BookId = 1 });

            Assert.AreEqual(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
            //var content = await response.Content.ReadAsStringAsync();
            //StringAssert.Contains(content, "all copies are already given");
        }

        [TestMethod]
        public async Task BorrowBook_Fails_WhenUserIsBlocked()
        {
            // Register a blocked user
            var registration = new
            {
                Email = "blocked@email.com",
                UserName = "blocked@email.com",
                Password = "Test123$",
                ConfirmPassword = "Test123$",
                FirstName = "Blocked",
                LastName = "User",
                Roles = new[] { "Administrator" }
            };
            await _client.PostAsJsonAsync("/api/accounts/registration", registration);

            // Set user status to Blocked in DB
            ApplicationUser user;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                user = db.Users.First(u => u.Email == registration.Email);
                user.Status = UserStatus.Blocked;
                db.SaveChanges();
            }

            // Login and get token
            var login = new { Email = registration.Email, Password = registration.Password };
            var loginResponse = await _client.PostAsJsonAsync("/api/accounts/login", login);
            var loginContent = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginContent.Token);

            // Try to borrow
            var response = await _client.PostAsJsonAsync($"/api/books/borrowAsync?bookId=1&&appUserId={user.Id}", new { BookId = 1 });
            Assert.AreEqual(System.Net.HttpStatusCode.InternalServerError, response.StatusCode);
            var content = await response.Content.ReadAsStringAsync();
            StringAssert.Contains(content, "blocked");
        }

        [ClassCleanup]
        public static void Cleanup()
        {
            _client.Dispose();
            _factory.Dispose();
        }
    }
}

