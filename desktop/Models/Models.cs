namespace LaundrifyDesktop.Models;

public class ApiEnvelope<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
}

public class LoginData { public string Token { get; set; } = ""; }

public class Customer
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Whatsapp { get; set; } = "";
    public string? Address { get; set; }
    public string? RegDate { get; set; }
}

public class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public string Unit { get; set; } = "kg";
    public string Category { get; set; } = "Laundry kiloan";
    public string ProcessingTime { get; set; } = "2 hari";
    public decimal MinOrder { get; set; }
    public string Status { get; set; } = "Aktif";
    public bool IsPopular { get; set; }
}

public class Order
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string Customer { get; set; } = "";
    public string Service { get; set; } = "";
    public string Date { get; set; } = "";
    public string Status { get; set; } = "Menunggu";
    public decimal Amount { get; set; }
    public decimal Weight { get; set; }
}

public class IdPayload { public string? Id { get; set; } }

public static class OrderStatuses
{
    public static readonly string[] All = { "Menunggu", "Dalam Proses", "Selesai", "Dibatalkan" };
    public static readonly string[] ForCreate = { "Menunggu", "Dalam Proses" };
}
