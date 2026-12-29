using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FotoAL.Api.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FotoAL.Tests;

public class FotoALIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FotoALIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<FotoALDbContext>));
                if (descriptor != null) services.Remove(descriptor);
                var dbName = "FotoALTestDb_" + Guid.NewGuid();
                services.AddDbContext<FotoALDbContext>(opt => opt.UseInMemoryDatabase(dbName));
            });
        });
    }

    private async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var res = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task Test_PublicStores_And_DoubleBookingPrevention()
    {
        var client = _factory.CreateClient();
        var storesRes = await client.GetFromJsonAsync<JsonElement>("/api/stores");
        var firstStore = storesRes.GetProperty("items")[0];
        var slug = firstStore.GetProperty("slug").GetString()!;

        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/stores/{slug}");
        var storeId = detail.GetProperty("id").GetGuid();
        var serviceId = detail.GetProperty("services")[0].GetProperty("id").GetGuid();

        var token = await LoginAsync(client, "zeynep@example.com", "Musteri123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var startUtc = DateTime.UtcNow.Date.AddDays(2).AddHours(10);
        var r1 = await client.PostAsJsonAsync("/api/appointments", new { storeId, serviceId, startAtUtc = startUtc, customerNote = "Test 1" });
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);

        // Second booking at same slot should be rejected with 409 Conflict
        var r2 = await client.PostAsJsonAsync("/api/appointments", new { storeId, serviceId, startAtUtc = startUtc, customerNote = "Test 2" });
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
    }

    [Fact]
    public async Task Test_WalkInDelivery_PendingClaim_And_OtpVerification()
    {
        var client = _factory.CreateClient();

        // Photographer logs in and creates walk-in delivery for unregistered phone
        var photoToken = await LoginAsync(client, "ahmet@yilmazfotograf.com", "Foto123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", photoToken);

        var myStores = await client.GetFromJsonAsync<JsonElement>("/api/stores/my");
        var storeId = myStores[0].GetProperty("id").GetGuid();

        var walkInPhone = "05551234567";
        var createRes = await client.PostAsJsonAsync("/api/deliveries", new
        {
            storeId,
            title = "Sokaktan Gelen Biyometrik",
            shootType = "Biyometrik",
            customerPhone = walkInPhone
        });
        createRes.EnsureSuccessStatusCode();
        var createdJson = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("AwaitingAccountMatch", createdJson.GetProperty("status").GetString());

        // New customer registers with that phone
        var custClient = _factory.CreateClient();
        var regRes = await custClient.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "Ali",
            lastName = "Demir",
            email = "ali.demir@example.com",
            phoneNumber = walkInPhone,
            password = "Password123!",
            role = "Customer"
        });
        regRes.EnsureSuccessStatusCode();
        var regJson = await regRes.Content.ReadFromJsonAsync<JsonElement>();
        var custToken = regJson.GetProperty("token").GetString()!;
        custClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", custToken);

        // Request mock OTP
        var otpReq = await custClient.PostAsJsonAsync("/api/auth/otp/request", new { contactType = 2, targetValue = walkInPhone });
        otpReq.EnsureSuccessStatusCode();
        var otpJson = await otpReq.Content.ReadFromJsonAsync<JsonElement>();
        var devCode = otpJson.GetProperty("devCode").GetString()!;

        // Verify OTP -> should claim the pending delivery
        var verifyRes = await custClient.PostAsJsonAsync("/api/auth/otp/verify", new { contactType = 2, targetValue = walkInPhone, code = devCode });
        verifyRes.EnsureSuccessStatusCode();
        var verifyJson = await verifyRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, verifyJson.GetProperty("claimedDeliveriesCount").GetInt32());

        // Customer's Fotoğraf Kasam now has the delivery
        var vault = await custClient.GetFromJsonAsync<JsonElement>("/api/deliveries/vault");
        Assert.Equal(1, vault.GetArrayLength());
    }

    [Fact]
    public async Task Test_Unauthorized_FileAccess_Returns_401()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync($"/api/deliveries/files/{Guid.NewGuid()}?token=invalid_token");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}
