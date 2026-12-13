using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Xunit;

namespace LeaseManager.IntegrationTests;

public sealed class TestStack : IAsyncLifetime
{
    private readonly string project = "lmtest-" + Guid.NewGuid().ToString("N");
    private readonly string adminPassword = Secret();
    private readonly string userPassword = Secret();
    private readonly string sqlPassword = Secret();
    private readonly string jwt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    private readonly DirectoryInfo root = FindRoot();
    private string fingerprint = "";
    public string UserToken { get; private set; } = "";
    public string AdminToken { get; private set; } = "";
    private static string Secret() => "Test!7a" + Convert.ToHexString(RandomNumberGenerator.GetBytes(18));

    private static DirectoryInfo FindRoot()
    {
        for (DirectoryInfo? d = new(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "compose.yaml"))) return d;
        throw new FileNotFoundException("Missing compose.yaml in project root.");
    }

    private async Task<string> Compose(params string[] args)
    {
        var info = new ProcessStartInfo("docker")
        {
            WorkingDirectory = root.FullName, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var arg in new[] {"compose","-p",project,"-f","compose.yaml","-f",
            "tests/LeaseManager.IntegrationTests/compose.test.yaml"}.Concat(args))
            info.ArgumentList.Add(arg);
        var env = info.Environment;
        env["MSSQL_SA_PASSWORD"] = sqlPassword;
        env["MSSQL_DATABASE"] = "LeaseManagerTests";
        env["MSSQL_PID"] = "Developer";
        env["ADMIN_USERNAME"] = "testadmin";
        env["USER_USERNAME"] = "testuser";
        env["ADMIN_PASSWORD"] = adminPassword;
        env["USER_PASSWORD"] = userPassword;
        env["JWT_KEY"] = jwt;
        env["JWT_EXPIRATION_MINUTES"] = "60";
        using var process = Process.Start(info) ?? throw new Exception("Cannot start Docker.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = await stdout;
        var errors = await stderr;
        if (process.ExitCode != 0)
            throw new Exception($"Docker Compose failed ({project}): {errors}");
        return output;
    }

    public async Task InitializeAsync()
    {
        await Compose("up","--build","-d","--wait","--wait-timeout","240");
        var pem = await Compose("exec","-T","nginx","cat","/etc/nginx/local-tls/cert.pem");
        using var cert = X509Certificate2.CreateFromPem(pem);
        fingerprint = cert.GetCertHashString(HashAlgorithmName.SHA256);
        UserToken = await Login("testuser",userPassword);
        AdminToken = await Login("testadmin",adminPassword);
    }

    public async Task RestartAsync()
    {
        await Compose("down");
        await Compose("up","-d","--wait","--wait-timeout","240");
    }

    // Only the randomly named test project owns these volumes.
    public async Task DisposeAsync() => await Compose("down","-v","--remove-orphans");

    public HttpClient Client(string? token = null)
    {
        var handler = new HttpClientHandler { AllowAutoRedirect = false };
        handler.ServerCertificateCustomValidationCallback = (request,cert,chain,errors) =>
            request.RequestUri?.Host == "127.0.0.1" && cert != null &&
            (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) == 0 &&
            cert.GetCertHashString(HashAlgorithmName.SHA256) == fingerprint;
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://127.0.0.1:19443/") };
        if (token != null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",token);
        return client;
    }

    private async Task<string> Login(string username,string password)
    {
        using var http = Client();
        using var result = await http.PostAsJsonAsync("api/auth/login",new { username,password });
        result.EnsureSuccessStatusCode();
        return (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }
}
