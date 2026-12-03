using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SportClub.Api.Tests;

/// <summary>
/// Käivitab päris API mälus (WebApplicationFactory) eraldi SQLite andmebaasiga.
/// Migratsioonid ja algandmed tehakse nagu päris käivitamisel.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"sportclub-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseSetting("Email:User", "");      // kirju ei saadeta
        builder.UseSetting("Email:Password", "");
    }

    /// <summary>Logib sisse ja tagastab kliendi, millel on JWT päises.</summary>
    public async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<LoginBody>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    /// <summary>Registreerib uue kliendi (ilma kuukaardita) ja logib sisse.</summary>
    public async Task<HttpClient> NewClientAsync()
    {
        var email = $"t{Guid.NewGuid():N}@mail.ee";
        var res = await CreateClient().PostAsJsonAsync("/api/auth/register", new { name = "Test Klient", email, password = "Parool123" });
        res.EnsureSuccessStatusCode();
        return await LoginAsync(email, "Parool123");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_dbPath); } catch { /* ignore */ }
    }

    private record LoginBody(string Token, string Role, string Name);
}
