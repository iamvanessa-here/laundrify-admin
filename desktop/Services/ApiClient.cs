using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LaundrifyDesktop.Models;

namespace LaundrifyDesktop.Services;

public class ApiException : Exception
{
    /// <summary>Kode HTTP (0 bila server tidak terjangkau); 409 = data duplikat.</summary>
    public int StatusCode { get; }

    public ApiException(string message, int statusCode = 0) : base(message) => StatusCode = statusCode;
}

/// <summary>Satu HttpClient untuk seluruh aplikasi; token disimpan di memori saja.</summary>
public sealed class ApiClient
{
    public static ApiClient Instance { get; } = new();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public string BaseUrl { get; private set; } = "http://localhost:3001";
    public string? Token { get; private set; }
    public string? Username { get; private set; }

    public async Task LoginAsync(string baseUrl, string username, string password)
    {
        BaseUrl = baseUrl.TrimEnd('/');
        var data = await SendAsync<LoginData>(HttpMethod.Post, "/auth/login", new { username, password }, auth: false);
        Token = data!.Token;
        Username = username.Trim();
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
    }

    public async Task LogoutAsync()
    {
        try { await SendAsync<object>(HttpMethod.Post, "/auth/logout"); } catch { /* abaikan */ }
        Token = null;
        Username = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public Task<List<Customer>?> GetCustomersAsync() => SendAsync<List<Customer>>(HttpMethod.Get, "/customers");
    public Task<Customer?> CreateCustomerAsync(Customer c) => SendAsync<Customer>(HttpMethod.Post, "/customers", c);
    public Task<Customer?> UpdateCustomerAsync(Customer c) => SendAsync<Customer>(HttpMethod.Put, $"/customers/{c.Id}", c);

    public Task<List<Service>?> GetServicesAsync() => SendAsync<List<Service>>(HttpMethod.Get, "/services");
    public Task<Service?> CreateServiceAsync(Service s) => SendAsync<Service>(HttpMethod.Post, "/services", s);
    public Task<Service?> UpdateServiceAsync(Service s) => SendAsync<Service>(HttpMethod.Put, $"/services/{s.Id}", s);
    public Task DeleteServiceAsync(int id) => SendAsync<object>(HttpMethod.Delete, $"/services/{id}");

    public Task<List<Order>?> GetOrdersAsync(string? status = null, string? q = null)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(status)) parts.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(q)) parts.Add($"q={Uri.EscapeDataString(q)}");
        var qs = parts.Count > 0 ? "?" + string.Join("&", parts) : "";
        return SendAsync<List<Order>>(HttpMethod.Get, "/orders" + qs);
    }
    public Task<Order?> CreateOrderAsync(Order o) => SendAsync<Order>(HttpMethod.Post, "/orders", o);
    public Task<Order?> UpdateOrderStatusAsync(string id, string status) =>
        SendAsync<Order>(HttpMethod.Put, $"/orders/{id}", new { status });
    public Task DeleteOrderAsync(string id) => SendAsync<object>(HttpMethod.Delete, $"/orders/{id}");

    /// <summary>Pesan sukses terakhir dari API (field "message"), untuk ditampilkan ke pengguna.</summary>
    public string? LastMessage { get; private set; }

    private async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body = null, bool auth = true)
    {
        using var req = new HttpRequestMessage(method, $"{BaseUrl}/api/v1{path}");
        if (body != null) req.Content = JsonContent.Create(body, options: Json);
        if (!auth) req.Headers.Authorization = null;

        HttpResponseMessage res;
        try
        {
            res = await _http.SendAsync(req);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException("Tidak dapat terhubung ke server");
        }

        using (res)
        {
            ApiEnvelope<T>? env = null;
            try { env = await res.Content.ReadFromJsonAsync<ApiEnvelope<T>>(Json); } catch { /* bukan JSON */ }

            if (!res.IsSuccessStatusCode || env is not { Success: true })
            {
                var msg = env?.Message ?? $"HTTP {(int)res.StatusCode}";
                if (!string.IsNullOrEmpty(env?.Error)) msg += $": {env!.Error}";
                throw new ApiException(msg, (int)res.StatusCode);
            }

            LastMessage = env.Message;
            return env.Data;
        }
    }
}
