using CrytoExile.Backend.Data;
using CrytoExile.Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrytoExile.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PortfolioController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICryptoService _cryptoService;

    public PortfolioController(AppDbContext context, ICryptoService cryptoService)
    {
        _context = context;
        _cryptoService = cryptoService;
    }

    [HttpGet("{clientId}")]
    public async Task<ActionResult<object>> GetPortfolio(int clientId)
    {
        var client = await _context.Clients.FindAsync(clientId);
        if (client == null)
        {
            return NotFound(new { message = "Cliente no encontrado" });
        }

        var transactions = await _context.Transactions
            .Where(t => t.ClientId == clientId)
            .ToListAsync();

        var grouped = transactions.GroupBy(t => t.CryptoCode.ToLowerInvariant());
        var assetsList = new List<object>();
        decimal totalValue = 0;

        foreach (var group in grouped)
        {
            var cryptoCode = group.Key;
            
            var totalPurchased = group.Where(t => t.Action == "purchase").Sum(t => t.CryptoAmount);
            var totalSold = group.Where(t => t.Action == "sale").Sum(t => t.CryptoAmount);
            var amountOwned = totalPurchased - totalSold;

            if (amountOwned > 0.00000001m)
            {
                var priceInfo = await _cryptoService.GetPriceAsync(cryptoCode, "satoshitango");
                if (priceInfo == null)
                {
                    var allPrices = await _cryptoService.GetAllPricesAsync(cryptoCode);
                    if (allExchangesHavePrices(allPrices))
                    {
                        priceInfo = allPrices!.First().Value;
                    }
                }

                decimal currentBidPrice = 0;
                if (priceInfo != null)
                {
                    currentBidPrice = priceInfo.TotalBid > 0 ? priceInfo.TotalBid : priceInfo.Bid;
                }

                var currentValue = amountOwned * currentBidPrice;
                totalValue += currentValue;

                var moneySpent = group.Where(t => t.Action == "purchase").Sum(t => t.Money);
                var moneyReceived = group.Where(t => t.Action == "sale").Sum(t => t.Money);
                var netInvestment = moneySpent - moneyReceived;

                assetsList.Add(new
                {
                    crypto_code = cryptoCode,
                    amount = amountOwned,
                    current_unit_price = currentBidPrice,
                    current_value = currentValue,
                    net_investment = netInvestment
                });
            }
        }

        return new
        {
            client_id = client.Id,
            client_name = client.Name,
            client_email = client.Email,
            assets = assetsList,
            total_value = totalValue
        };
    }

    private static bool allExchangesHavePrices(Dictionary<string, ExchangePrice>? prices)
    {
        return prices != null && prices.Count > 0;
    }
}
