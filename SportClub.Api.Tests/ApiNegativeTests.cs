using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SportClub.Api.Tests;

/// <summary>
/// API testid HTTP tasemel: iga positiivse testi kõrval on NEGATIIVNE vastandtest.
/// Negatiivne test läheb läbi, kui API lükkab valed või vales formaadis andmed tagasi
/// (400/401/403/404, ProblemDetails), mitte ei jookse kokku (500) ega salvesta neid.
/// </summary>
public class ApiNegativeTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ApiNegativeTests(ApiFactory factory) => _factory = factory;

    private static StringContent Json(string raw) => new(raw, Encoding.UTF8, "application/json");

    /// <summary>Kontrollib, et vastus on tagasilükkamine (mitte 500) ja keha on ProblemDetails.</summary>
    private static async Task AssertRejectedAsync(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"Oodati {(int)expected}, saadi {(int)res.StatusCode}: {body}");
        Assert.NotEqual(HttpStatusCode.InternalServerError, res.StatusCode);
        if (body.Length > 0)
        {
            using var doc = JsonDocument.Parse(body);
            Assert.True(doc.RootElement.TryGetProperty("title", out _), "Vastus peab olema ProblemDetails (title).");
        }
    }

    private static string FutureDate(int days = 20) => DateTime.Today.AddDays(days).ToString("yyyy-MM-dd");

    // ---------- Sisselogimine ----------

    [Fact]
    public async Task Login_ValidCredentials_Returns200AndToken()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "klient@sportclub.ee", password = "Klient123!" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("token", await res.Content.ReadAsStringAsync());
    }

    /// <summary>Vastandtest: vale e-posti kuju, tühjad väljad, vale parool, katkine JSON.</summary>
    [Theory]
    [InlineData("""{"email":"pole-email","password":"Klient123!"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"email":"","password":""}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"email":"klient@sportclub.ee","password":"vale"}""", HttpStatusCode.Unauthorized)]
    [InlineData("""{"email":"klient@sportclub.ee","password":""", HttpStatusCode.BadRequest)]   // katkine JSON
    [InlineData("""{"email":123,"password":true}""", HttpStatusCode.BadRequest)]                 // vale tüüp
    [InlineData("see ei ole json", HttpStatusCode.BadRequest)]
    public async Task Login_InvalidOrMalformed_IsRejected(string raw, HttpStatusCode expected)
    {
        var res = await _factory.CreateClient().PostAsync("/api/auth/login", Json(raw));

        await AssertRejectedAsync(res, expected);
    }

    // ---------- Registreerimine ----------

    [Fact]
    public async Task Register_ValidData_Returns201()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { name = "Uus Klient", email = $"u{Guid.NewGuid():N}@mail.ee", password = "Parool123" });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.DoesNotContain("password", (await res.Content.ReadAsStringAsync()).ToLowerInvariant());
    }

    /// <summary>Vastandtest: vigane e-post, liiga lühike parool/nimi, puuduvad väljad, juba olemasolev e-post.</summary>
    [Theory]
    [InlineData("Uus Klient", "pole-email", "Parool123", HttpStatusCode.BadRequest)]
    [InlineData("Uus Klient", "a@mail.ee", "lühike", HttpStatusCode.BadRequest)]
    [InlineData("U", "b@mail.ee", "Parool123", HttpStatusCode.BadRequest)]
    [InlineData(null, null, null, HttpStatusCode.BadRequest)]
    [InlineData("Mari Tamm", "klient@sportclub.ee", "Parool123", HttpStatusCode.Conflict)]
    public async Task Register_InvalidData_IsRejected(string? name, string? email, string? password, HttpStatusCode expected)
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", new { name, email, password });

        await AssertRejectedAsync(res, expected);
    }

    // ---------- Tunniplaan ----------

    [Fact]
    public async Task GetSessions_ValidFilter_Returns200()
    {
        var res = await _factory.CreateClient().GetAsync($"/api/sessions?from={DateTime.Today:yyyy-MM-dd}&to={FutureDate(7)}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    /// <summary>Vastandtest: vale kuupäeva kuju, olematu kuupäev, from > to, olematu tüüp.</summary>
    [Theory]
    [InlineData("from=27.11.2026")]
    [InlineData("from=2026-13-45")]
    [InlineData("from=2026-02-30")]
    [InlineData("from=homme")]
    [InlineData("from=2026-12-10&to=2026-12-01")]
    [InlineData("type=Olematu%20treening")]
    public async Task GetSessions_WrongFormat_IsRejected(string query)
    {
        var res = await _factory.CreateClient().GetAsync($"/api/sessions?{query}");

        await AssertRejectedAsync(res, HttpStatusCode.BadRequest);
    }

    // ---------- Treeningu lisamine (admin) ----------

    [Fact]
    public async Task CreateSession_ValidData_Returns201()
    {
        var admin = await _factory.LoginAsync("admin@sportclub.ee", "Admin123!");

        var res = await admin.PostAsJsonAsync("/api/sessions",
            new { typeId = 1, trainerId = 1, date = FutureDate(25), time = "06:15", durationMinutes = 45, capacity = 10 });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
    }

    /// <summary>Vastandtest: vale kuupäeva/kellaaja kuju, kohti 0, kestus liiga pikk, minevik, puuduv tüüp.</summary>
    [Theory]
    [InlineData("""{"typeId":1,"trainerId":1,"date":"27.11.2026","time":"18:00","durationMinutes":60,"capacity":10}""")]
    [InlineData("""{"typeId":1,"trainerId":1,"date":"{FUTURE}","time":"25:99","durationMinutes":60,"capacity":10}""")]
    [InlineData("""{"typeId":1,"trainerId":1,"date":"{FUTURE}","time":"18:00","durationMinutes":60,"capacity":0}""")]
    [InlineData("""{"typeId":1,"trainerId":1,"date":"{FUTURE}","time":"18:00","durationMinutes":1000,"capacity":10}""")]
    [InlineData("""{"typeId":1,"trainerId":1,"date":"2020-01-01","time":"18:00","durationMinutes":60,"capacity":10}""")]
    [InlineData("""{"typeId":0,"trainerId":1,"date":"{FUTURE}","time":"18:00","durationMinutes":60,"capacity":10}""")]
    [InlineData("""{"typeId":"jooga","trainerId":1,"date":"{FUTURE}","time":"18:00"}""")]
    public async Task CreateSession_InvalidData_IsRejected(string raw)
    {
        var admin = await _factory.LoginAsync("admin@sportclub.ee", "Admin123!");

        var res = await admin.PostAsync("/api/sessions", Json(raw.Replace("{FUTURE}", FutureDate(26))));

        await AssertRejectedAsync(res, HttpStatusCode.BadRequest);
    }

    // ---------- Kuukaardi ost ----------

    [Fact]
    public async Task BuyPass_ValidCard_Returns201()
    {
        var client = await _factory.NewClientAsync();

        var res = await client.PostAsJsonAsync("/api/passes",
            new { planId = 2, cardNumber = "4242 4242 4242 4242", cardHolder = "Test Klient", expiry = "12/30", cvc = "123" });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
    }

    /// <summary>Vastandtest: tähtedega kaart, vale Luhn, vale kehtivuse kuju, aegunud, lühike CVC, planId 0.</summary>
    [Theory]
    [InlineData(2, "4242 4242 abcd 4242", "12/30", "123")]
    [InlineData(2, "4242 4242 4242 4241", "12/30", "123")]
    [InlineData(2, "4242 4242 4242 4242", "12/2030", "123")]
    [InlineData(2, "4242 4242 4242 4242", "13/30", "123")]
    [InlineData(2, "4242 4242 4242 4242", "01/20", "123")]
    [InlineData(2, "4242 4242 4242 4242", "12/30", "1")]
    [InlineData(0, "4242 4242 4242 4242", "12/30", "123")]
    public async Task BuyPass_InvalidCard_IsRejected(int planId, string cardNumber, string expiry, string cvc)
    {
        var client = await _factory.NewClientAsync();

        var res = await client.PostAsJsonAsync("/api/passes", new { planId, cardNumber, cardHolder = "Test Klient", expiry, cvc });

        await AssertRejectedAsync(res, HttpStatusCode.BadRequest);
        // Kuukaarti ei tekkinud
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/passes/my")).StatusCode);
    }

    // ---------- Broneerimine ----------

    [Fact]
    public async Task GetMyBookings_WithToken_Returns200()
    {
        var client = await _factory.LoginAsync("klient@sportclub.ee", "Klient123!");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/bookings/my")).StatusCode);
    }

    /// <summary>Vastandtest: ilma tokenita, võltsitud token, vale roll, vigane id.</summary>
    [Fact]
    public async Task Booking_WithoutTokenOrWrongRoleOrBadId_IsRejected()
    {
        var anonymous = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("/api/sessions/1/bookings", null)).StatusCode);

        var forged = _factory.CreateClient();
        forged.DefaultRequestHeaders.Authorization = new("Bearer", "eyJhbGciOiJIUzI1NiJ9.eyJyb2xlIjoiQWRtaW4ifQ.vale-allkiri");
        Assert.Equal(HttpStatusCode.Unauthorized, (await forged.PostAsync("/api/sessions/1/bookings", null)).StatusCode);

        var trainer = await _factory.LoginAsync("treener@sportclub.ee", "Treener123!");
        Assert.Equal(HttpStatusCode.Forbidden, (await trainer.PostAsync("/api/sessions/1/bookings", null)).StatusCode);

        var client = await _factory.LoginAsync("klient@sportclub.ee", "Klient123!");
        await AssertRejectedAsync(await client.PostAsync("/api/sessions/0/bookings", null), HttpStatusCode.BadRequest);
        await AssertRejectedAsync(await client.DeleteAsync("/api/bookings/-5"), HttpStatusCode.BadRequest);
        await AssertRejectedAsync(await client.PostAsync("/api/sessions/999999/bookings", null), HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync("/api/sessions/abc/bookings", null)).StatusCode);
    }

    // ---------- Kohalolu (treener) ----------

    [Fact]
    public async Task TrainerSessions_WithTrainerToken_Returns200()
    {
        var trainer = await _factory.LoginAsync("treener@sportclub.ee", "Treener123!");

        Assert.Equal(HttpStatusCode.OK, (await trainer.GetAsync("/api/trainer/sessions")).StatusCode);
    }

    /// <summary>Vastandtest: attended ei ole true/false, puudub või kehaks on katkine JSON.</summary>
    [Theory]
    [InlineData("""{"attended":"võib-olla"}""")]
    [InlineData("""{"attended":null}""")]
    [InlineData("""{}""")]
    [InlineData("""{"attended":tru""")]
    public async Task Attendance_WrongFormat_IsRejected(string raw)
    {
        var trainer = await _factory.LoginAsync("treener@sportclub.ee", "Treener123!");

        var res = await trainer.PatchAsync("/api/bookings/1/attendance", Json(raw));

        await AssertRejectedAsync(res, HttpStatusCode.BadRequest);
    }
}
