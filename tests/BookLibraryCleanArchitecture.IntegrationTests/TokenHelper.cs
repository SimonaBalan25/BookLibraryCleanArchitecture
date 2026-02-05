using System.Net.Http.Json;

namespace BookLibraryCleanArchitecture.IntegrationTests
{
    public static class TokenHelper
    {
        public static async Task<KeyValuePair<string,string>> RegisterAndLoginTestUserAsync(HttpClient client)
        {
            // 1. Register
            var registration = new
            {
                Email = "testuser@email.com",
                UserName = "testuser@email.com",
                Password = "Test123$",
                ConfirmPassword = "Test123$",
                FirstName = "Test",
                LastName = "User",
                Roles = new[] { "Administrator" },
            };
            var registerResponse = await client.PostAsJsonAsync("/api/accounts/registration", registration);
            var registerContent = await registerResponse.Content.ReadFromJsonAsync<RegisterResponseDto>();
            var appUserId = registerContent.userId;

            if (!registerResponse.IsSuccessStatusCode)
            {
                var err = await registerResponse.Content.ReadAsStringAsync();
                if (err.Contains("is already taken"))
                {
                    // User already exists, proceed to login
                }
                else
                {
                    throw new Exception("User registration failed: " + err);
                }
            }

            // 2. Login
            var login = new
            {
                Email = registration.Email,
                Password = registration.Password
            };
            var loginResponse = await client.PostAsJsonAsync("/api/accounts/login", login);
            loginResponse.EnsureSuccessStatusCode();

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
            return new KeyValuePair<string, string>(loginContent.Token, appUserId);
        }
    }

    public class AuthResponseDto
    {
        public bool IsAuthSuccessful { get; set; }
        public string Token { get; set; }
    }

    public class RegisterResponseDto
    {
        public string userId { get; set; }
        public IEnumerable<string> Errors { get; set; } = new List<string>();
    }
}
