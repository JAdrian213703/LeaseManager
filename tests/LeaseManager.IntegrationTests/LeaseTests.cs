using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LeaseManager.IntegrationTests;

public sealed class LeaseTests : IClassFixture<TestStack>
{
    private readonly TestStack stack;
    public LeaseTests(TestStack stack) => this.stack = stack;

    [Fact]
    public async Task HealthThroughNginx()
    {
        using var http = stack.Client();
        Assert.Equal("Healthy", (await http.GetStringAsync("health")).Trim());
    }

    [Fact]
    public async Task FrontendHeadersAndCompression()
    {
        using var http = stack.Client();
        var home = await http.GetAsync("/");
        Assert.Contains("Lease Manager", await home.Content.ReadAsStringAsync());
        foreach (string key in new[]{"Content-Security-Policy","X-Frame-Options","Referrer-Policy","X-Content-Type-Options"})
            Assert.True(home.Headers.Contains(key),key);
        http.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip");
        var js = await http.GetAsync("js/app.js");
        Assert.Contains("gzip",js.Content.Headers.ContentEncoding);
        Assert.Equal(TimeSpan.FromHours(1),js.Headers.CacheControl!.MaxAge!.Value);
    }

    [Fact]
    public async Task PublicInfoAndCorrelationId()
    {
        using var http = stack.Client();
        var id = Guid.NewGuid().ToString("N");
        http.DefaultRequestHeaders.Add("X-Correlation-ID",id);
        var result = await http.GetAsync("api/info");
        Assert.Equal(HttpStatusCode.OK,result.StatusCode);
        Assert.Equal(id,result.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Theory]
    [InlineData("api/clients")]
    [InlineData("api/contracts")]
    [InlineData("api/profile")]
    public async Task AnonymousIsRejected(string path)
    {
        using var http = stack.Client();
        var response = await http.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
        Assert.Equal("application/problem+json",response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task WrongPassword()
    {
        using var http = stack.Client();
        var result = await http.PostAsJsonAsync("api/auth/login",new {username="testadmin",password="invalid"});
        Assert.Equal(HttpStatusCode.Unauthorized,result.StatusCode);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("User")]
    public async Task CorrectProfile(string role)
    {
        using var http = stack.Client(role=="Admin"?stack.AdminToken:stack.UserToken);
        var profile = await http.GetFromJsonAsync<JsonElement>("api/profile");
        Assert.Equal(role,profile.GetProperty("role").GetString());
        Assert.False(profile.TryGetProperty("passwordHash",out _));
    }

    [Theory]
    [InlineData("api/clients/999999")]
    [InlineData("api/contracts/999999")]
    public async Task OnlyAdminDeletes(string path)
    {
        using var user = stack.Client(stack.UserToken);
        using var admin = stack.Client(stack.AdminToken);
        Assert.Equal(HttpStatusCode.Forbidden,(await user.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await admin.DeleteAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("api/clients?page=0")]
    [InlineData("api/contracts?pageSize=101")]
    [InlineData("api/contracts?minValue=500&maxValue=100")]
    public async Task InvalidFilters(string path)
    {
        using var http = stack.Client(stack.UserToken);
        Assert.Equal(HttpStatusCode.BadRequest,(await http.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task FilterSortAndPage()
    {
        using var http = stack.Client(stack.UserToken);
        var result = await http.GetFromJsonAsync<JsonElement>(
            "api/contracts?status=Active&page=2&pageSize=5&sortBy=netValue&sortOrder=desc");
        Assert.Equal(42,result.GetProperty("totalCount").GetInt32());
        Assert.Equal(9,result.GetProperty("totalPages").GetInt32());
        var rows = result.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(5,rows.Length);
        Assert.All(rows,x=>Assert.Equal("Active",x.GetProperty("status").GetString()));
        var values = rows.Select(r=>r.GetProperty("netValue").GetDecimal()).ToArray();
        Assert.Equal(values.OrderByDescending(x=>x).ToArray(),values);
    }

    [Fact]
    public async Task SearchByClient()
    {
        using var http = stack.Client(stack.UserToken);
        var result = await http.GetFromJsonAsync<JsonElement>("api/clients?search=TransLog");
        Assert.Equal(1,result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task CrudConcurrencyAndPersistence()
    {
        using var user = stack.Client(stack.UserToken);
        using var admin = stack.Client(stack.AdminToken);
        var data = new {name="Firma testowa",nip="9000000016",city="Warszawa",
            email="test@example.com",phone="500600700"};
        var response = await user.PostAsJsonAsync("api/clients",data);
        Assert.Equal(HttpStatusCode.Created,response.StatusCode);
        var client = await response.Content.ReadFromJsonAsync<JsonElement>();
        var clientId = client.GetProperty("id").GetInt32();
        var path = $"api/clients/{clientId}";
        Assert.Equal(HttpStatusCode.Conflict,(await user.PostAsJsonAsync("api/clients",data)).StatusCode);
        var update = new {data.name,data.nip,city="Poznan",data.email,data.phone,
            rowVersion=client.GetProperty("rowVersion").GetString()};
        Assert.Equal(HttpStatusCode.OK,(await user.PutAsJsonAsync(path,update)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await user.PutAsJsonAsync(path,update)).StatusCode);
        var lease = new {name="TEST/001",clientId,assetName="DAF XG",netValue=400000,
            initialPaymentPercent=10,residualValuePercent=20,startDate="2026-01-01",
            endDate="2031-01-01",status="Draft"};
        var created = await user.PostAsJsonAsync("api/contracts",lease);
        Assert.Equal(HttpStatusCode.Created,created.StatusCode);
        var contract = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("testuser",contract.GetProperty("createdBy").GetString());
        Assert.Equal(360000m,contract.GetProperty("financingAmount").GetDecimal());
        var agreement = "api/contracts/"+contract.GetProperty("id").GetInt32();
        var edit = new {lease.name,clientId,lease.assetName,netValue=420000,
            lease.initialPaymentPercent,lease.residualValuePercent,lease.startDate,
            lease.endDate,lease.status,rowVersion=contract.GetProperty("rowVersion").GetString()};
        Assert.Equal(HttpStatusCode.OK,(await user.PutAsJsonAsync(agreement,edit)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await user.PutAsJsonAsync(agreement,edit)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await user.DeleteAsync(agreement)).StatusCode);
        await stack.RestartAsync();
        using var fresh = stack.Client(stack.AdminToken);
        var restored = await fresh.GetFromJsonAsync<JsonElement>(agreement);
        Assert.Equal(420000m,restored.GetProperty("netValue").GetDecimal());
        Assert.Equal("TEST/001",restored.GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.NoContent,(await fresh.DeleteAsync(agreement)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await fresh.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await fresh.GetAsync(path)).StatusCode);
    }
}
