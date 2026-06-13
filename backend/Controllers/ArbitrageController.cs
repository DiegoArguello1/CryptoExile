using CrytoExile.Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace CrytoExile.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArbitrageController : ControllerBase
{
    private readonly ICryptoService _cryptoService;

    public ArbitrageController(ICryptoService cryptoService)
    {
        _cryptoService = cryptoService;
    }

    [HttpGet("{crypto}")]
    public async Task<ActionResult<object>> GetArbitrage(string crypto)
    {
        var cryptoCode = crypto.ToLowerInvariant().Trim();
        var allPrices = await _cryptoService.GetAllPricesAsync(cryptoCode);
        if (allPrices == null || !allPrices.Any())
        {
            return BadRequest(new { message = $"No se pudo obtener información de exchanges para {cryptoCode.ToUpper()}." });
        }

        var exchangeList = allPrices.Select(p => new
        {
            exchange = p.Key,
            ask = p.Value.Ask,
            totalAsk = p.Value.TotalAsk > 0 ? p.Value.TotalAsk : p.Value.Ask,
            bid = p.Value.Bid,
            totalBid = p.Value.TotalBid > 0 ? p.Value.TotalBid : p.Value.Bid,
            time = p.Value.Time
        }).ToList();

        var buyOptions = exchangeList
            .Where(e => e.totalAsk > 0)
            .OrderBy(e => e.totalAsk)
            .ToList();

        var sellOptions = exchangeList
            .Where(e => e.totalBid > 0)
            .OrderByDescending(e => e.totalBid)
            .ToList();

        return new
        {
            crypto_code = cryptoCode,
            best_buy = buyOptions.FirstOrDefault(),
            best_sell = sellOptions.FirstOrDefault(),
            worst_buy = buyOptions.LastOrDefault(),
            worst_sell = sellOptions.LastOrDefault(),
            all_options = exchangeList
        };
    }
}
