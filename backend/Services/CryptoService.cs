using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrytoExile.Backend.Services;

public interface ICryptoService
{
    Task<ExchangePrice?> GetPriceAsync(string cryptoCode, string exchange = "satoshitango");
    Task<Dictionary<string, ExchangePrice>?> GetAllPricesAsync(string cryptoCode);
}

public class ExchangePrice
{
    [JsonPropertyName("ask")]
    public decimal Ask { get; set; }

    [JsonPropertyName("totalAsk")]
    public decimal TotalAsk { get; set; }

    [JsonPropertyName("bid")]
    public decimal Bid { get; set; }

    [JsonPropertyName("totalBid")]
    public decimal TotalBid { get; set; }

    [JsonPropertyName("time")]
    public long Time { get; set; }
}

public class CryptoService : ICryptoService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CryptoService> _logger;

    public CryptoService(HttpClient httpClient, ILogger<CryptoService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "CrytoExile/1.0");
    }

    public async Task<ExchangePrice?> GetPriceAsync(string cryptoCode, string exchange = "satoshitango")
    {
        try
        {
            var coin = cryptoCode.ToLowerInvariant();
            var url = $"https://criptoya.com/api/{exchange}/{coin}/ars/1";
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Error fetching price from CriptoYa ({Url}): {StatusCode}", url, response.StatusCode);
                var allPrices = await GetAllPricesAsync(coin);
                if (allPrices != null && allPrices.TryGetValue(exchange, out var fallbackPrice))
                {
                    return fallbackPrice;
                }
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<ExchangePrice>(content, options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception while fetching price for {CryptoCode} on {Exchange}", cryptoCode, exchange);
            return null;
        }
    }

    public async Task<Dictionary<string, ExchangePrice>?> GetAllPricesAsync(string cryptoCode)
    {
        try
        {
            var coin = cryptoCode.ToLowerInvariant();
            var url = $"https://criptoya.com/api/{coin}/ars/1";
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Error fetching all prices from CriptoYa ({Url}): {StatusCode}", url, response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<Dictionary<string, ExchangePrice>>(content, options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception while fetching all prices for {CryptoCode}", cryptoCode);
            return null;
        }
    }
}
