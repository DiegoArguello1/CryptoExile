using CrytoExile.Backend.Data;
using CrytoExile.Backend.Models;
using CrytoExile.Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CrytoExile.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICryptoService _cryptoService;

    public TransactionsController(AppDbContext context, ICryptoService cryptoService)
    {
        _context = context;
        _cryptoService = cryptoService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetTransactions([FromQuery] int? clientId)
    {
        var query = _context.Transactions
            .Include(t => t.Client)
            .AsQueryable();

        if (clientId.HasValue)
        {
            query = query.Where(t => t.ClientId == clientId.Value);
        }

        var list = await query
            .OrderByDescending(t => t.DateTime)
            .ToListAsync();

        return list.Select(t => new
        {
            id = t.Id.ToString(),
            crypto_code = t.CryptoCode,
            action = t.Action,
            client_id = t.ClientId,
            client_name = t.Client?.Name ?? "Desconocido",
            crypto_amount = t.CryptoAmount,
            money = t.Money,
            datetime = t.DateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        }).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetTransaction(int id)
    {
        var transaction = await _context.Transactions.Include(t => t.Client).FirstOrDefaultAsync(t => t.Id == id);
        if (transaction == null)
        {
            return NotFound(new { message = "Transacción no encontrada" });
        }

        return new
        {
            _id = transaction.Id.ToString(),
            crypto_code = transaction.CryptoCode,
            crypto_amount = transaction.CryptoAmount,
            client_id = transaction.ClientId,
            client_name = transaction.Client?.Name ?? "Desconocido",
            money = transaction.Money,
            action = transaction.Action,
            datetime = transaction.DateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        };
    }

    [HttpPost]
    public async Task<ActionResult<object>> CreateTransaction(CreateTransactionDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var client = await _context.Clients.FindAsync(dto.ClientId);
        if (client == null)
        {
            return BadRequest(new { message = "El cliente especificado no existe." });
        }

        var cryptoCode = dto.CryptoCode.ToLowerInvariant().Trim();

        if (dto.Action == "sale")
        {
            var purchases = await _context.Transactions
                .Where(t => t.ClientId == dto.ClientId && t.CryptoCode == cryptoCode && t.Action == "purchase")
                .SumAsync(t => t.CryptoAmount);

            var sales = await _context.Transactions
                .Where(t => t.ClientId == dto.ClientId && t.CryptoCode == cryptoCode && t.Action == "sale")
                .SumAsync(t => t.CryptoAmount);

            var currentBalance = purchases - sales;
            if (currentBalance < dto.CryptoAmount)
            {
                return BadRequest(new { message = $"Saldo insuficiente de {cryptoCode.ToUpper()}. Saldo disponible: {currentBalance.ToString("0.########")}, solicitado: {dto.CryptoAmount.ToString("0.########")}." });
            }
        }

        var priceInfo = await _cryptoService.GetPriceAsync(cryptoCode, "satoshitango");
        if (priceInfo == null)
        {
            var allExchanges = await _cryptoService.GetAllPricesAsync(cryptoCode);
            if (allExchanges != null && allExchanges.Any())
            {
                priceInfo = allExchanges.First().Value;
            }
        }

        if (priceInfo == null)
        {
            return BadRequest(new { message = $"No se pudo obtener la cotización de {cryptoCode.ToUpper()} desde CriptoYa." });
        }

        var unitPrice = dto.Action == "purchase" 
            ? (priceInfo.TotalAsk > 0 ? priceInfo.TotalAsk : priceInfo.Ask)
            : (priceInfo.TotalBid > 0 ? priceInfo.TotalBid : priceInfo.Bid);

        var money = dto.CryptoAmount * unitPrice;

        var transaction = new Transaction
        {
            ClientId = dto.ClientId,
            CryptoCode = cryptoCode,
            Action = dto.Action,
            CryptoAmount = dto.CryptoAmount,
            Money = money,
            DateTime = dto.DateTime
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTransaction), new { id = transaction.Id }, new
        {
            id = transaction.Id.ToString(),
            crypto_code = transaction.CryptoCode,
            action = transaction.Action,
            client_id = transaction.ClientId,
            crypto_amount = transaction.CryptoAmount,
            money = transaction.Money,
            datetime = transaction.DateTime
        });
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> PatchTransaction(int id, [FromBody] UpdateTransactionDto dto)
    {
        var transaction = await _context.Transactions.FindAsync(id);
        if (transaction == null)
        {
            return NotFound(new { message = "Transacción no encontrada" });
        }

        if (dto.CryptoCode != null) transaction.CryptoCode = dto.CryptoCode.ToLowerInvariant().Trim();
        if (dto.Action != null) transaction.Action = dto.Action;
        if (dto.ClientId.HasValue) transaction.ClientId = dto.ClientId.Value;
        if (dto.CryptoAmount.HasValue) transaction.CryptoAmount = dto.CryptoAmount.Value;
        if (dto.Money.HasValue) transaction.Money = dto.Money.Value;
        if (dto.DateTime.HasValue) transaction.DateTime = dto.DateTime.Value;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTransaction(int id)
    {
        var transaction = await _context.Transactions.FindAsync(id);
        if (transaction == null)
        {
            return NotFound(new { message = "Transacción no encontrada" });
        }

        _context.Transactions.Remove(transaction);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public class CreateTransactionDto
{
    [Required(ErrorMessage = "La criptomoneda es obligatoria")]
    public string CryptoCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "La acción (compra/venta) es obligatoria")]
    [RegularExpression("purchase|sale", ErrorMessage = "La acción debe ser 'purchase' o 'sale'")]
    public string Action { get; set; } = string.Empty;

    [Required(ErrorMessage = "El cliente es obligatorio")]
    public int ClientId { get; set; }

    [Required(ErrorMessage = "La cantidad es obligatoria")]
    [Range(0.00000001, double.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0")]
    public decimal CryptoAmount { get; set; }

    [Required(ErrorMessage = "La fecha y hora es obligatoria")]
    public DateTime DateTime { get; set; }
}

public class UpdateTransactionDto
{
    public string? CryptoCode { get; set; }
    public string? Action { get; set; }
    public int? ClientId { get; set; }
    public decimal? CryptoAmount { get; set; }
    public decimal? Money { get; set; }
    public DateTime? DateTime { get; set; }
}
