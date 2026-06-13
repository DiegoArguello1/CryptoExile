using CrytoExile.Backend.Controllers;
using CrytoExile.Backend.Data;
using CrytoExile.Backend.Models;
using CrytoExile.Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CrytoExile.Tests;

public class MockCryptoService : ICryptoService
{
    public Task<ExchangePrice?> GetPriceAsync(string cryptoCode, string exchange = "satoshitango")
    {
        var price = new ExchangePrice
        {
            Ask = 1000m,
            TotalAsk = 1010m,
            Bid = 990m,
            TotalBid = 980m,
            Time = 1626027655
        };

        if (cryptoCode.ToLower() == "btc")
        {
            price.Ask = 5000000m;
            price.TotalAsk = 5100000m;
            price.Bid = 4900000m;
            price.TotalBid = 4800000m;
        }

        return Task.FromResult<ExchangePrice?>(price);
    }

    public Task<Dictionary<string, ExchangePrice>?> GetAllPricesAsync(string cryptoCode)
    {
        var dict = new Dictionary<string, ExchangePrice>
        {
            { "satoshitango", new ExchangePrice { Ask = 1000m, TotalAsk = 1010m, Bid = 990m, TotalBid = 980m } }
        };
        return Task.FromResult<Dictionary<string, ExchangePrice>?>(dict);
    }
}

public class TransactionTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _contextOptions;

    public TransactionTests()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        _contextOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new AppDbContext(_contextOptions);
        context.Database.EnsureCreated();

        context.Clients.Add(new Client { Id = 1, Name = "Pedro Gonzales", Email = "pedrogonzales@mail.com" });
        context.SaveChanges();
    }

    private AppDbContext CreateContext() => new AppDbContext(_contextOptions);

    [Fact]
    public async Task CreateTransaction_Purchase_ShouldCalculateCorrectMoneyAndSucceed()
    {
        using var context = CreateContext();
        var controller = new TransactionsController(context, new MockCryptoService());
        var dto = new CreateTransactionDto
        {
            ClientId = 1,
            CryptoCode = "usdc",
            Action = "purchase",
            CryptoAmount = 5.5m,
            DateTime = DateTime.UtcNow
        };

        var result = await controller.CreateTransaction(dto);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var value = createdResult.Value;
        Assert.NotNull(value);
        var moneyProp = value.GetType().GetProperty("money");
        Assert.NotNull(moneyProp);
        var moneyVal = (decimal)moneyProp.GetValue(value)!;
        
        Assert.Equal(5555m, moneyVal);
        
        var tx = await context.Transactions.FirstAsync();
        Assert.Equal(5555m, tx.Money);
        Assert.Equal("purchase", tx.Action);
    }

    [Fact]
    public async Task CreateTransaction_SaleWithoutBalance_ShouldFailWithBadRequest()
    {
        using var context = CreateContext();
        var controller = new TransactionsController(context, new MockCryptoService());
        var dto = new CreateTransactionDto
        {
            ClientId = 1,
            CryptoCode = "usdc",
            Action = "sale",
            CryptoAmount = 2.0m,
            DateTime = DateTime.UtcNow
        };

        var result = await controller.CreateTransaction(dto);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.NotNull(badRequestResult.Value);
    }

    [Fact]
    public async Task CreateTransaction_SaleWithSufficientBalance_ShouldSucceed()
    {
        using var context = CreateContext();
        
        context.Transactions.Add(new Transaction
        {
            ClientId = 1,
            CryptoCode = "usdc",
            Action = "purchase",
            CryptoAmount = 10m,
            Money = 10100m,
            DateTime = DateTime.UtcNow.AddMinutes(-5)
        });
        await context.SaveChangesAsync();

        var controller = new TransactionsController(context, new MockCryptoService());
        var dto = new CreateTransactionDto
        {
            ClientId = 1,
            CryptoCode = "usdc",
            Action = "sale",
            CryptoAmount = 4m,
            DateTime = DateTime.UtcNow
        };

        var result = await controller.CreateTransaction(dto);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        
        var value = createdResult.Value;
        Assert.NotNull(value);
        var moneyProp = value.GetType().GetProperty("money");
        Assert.NotNull(moneyProp);
        var moneyVal = (decimal)moneyProp.GetValue(value)!;
        Assert.Equal(3920m, moneyVal);

        var finalTransactions = await context.Transactions.ToListAsync();
        Assert.Equal(2, finalTransactions.Count);
    }

    [Fact]
    public async Task CreateTransaction_SaleWithInsufficientBalance_ShouldFail()
    {
        using var context = CreateContext();
        
        context.Transactions.Add(new Transaction
        {
            ClientId = 1,
            CryptoCode = "usdc",
            Action = "purchase",
            CryptoAmount = 10m,
            Money = 10100m,
            DateTime = DateTime.UtcNow.AddMinutes(-5)
        });
        await context.SaveChangesAsync();

        var controller = new TransactionsController(context, new MockCryptoService());
        
        var dto = new CreateTransactionDto
        {
            ClientId = 1,
            CryptoCode = "usdc",
            Action = "sale",
            CryptoAmount = 11m,
            DateTime = DateTime.UtcNow
        };

        var result = await controller.CreateTransaction(dto);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
    }
}
