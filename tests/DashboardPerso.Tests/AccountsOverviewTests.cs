using DashboardPerso.Data;
using DashboardPerso.Models;
using DashboardPerso.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Tests;

public sealed class AccountsOverviewTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly TestDbFactory factory;
    private readonly AccountService accounts;

    public AccountsOverviewTests()
    {
        connection.Open();
        factory = new TestDbFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        accounts = new AccountService(factory);
    }

    public void Dispose() => connection.Dispose();

    private static Expense Op(int account, int day, decimal amount, bool income = false, bool transfer = false, int month = 3) => new()
    {
        AccountId = account, Date = new DateOnly(2026, month, day), Label = "op", Amount = amount, IsIncome = income, IsTransfer = transfer,
    };

    [Fact]
    public async Task La_synthese_totalise_les_soldes_et_deduit_l_encours_des_cartes()
    {
        int livret, card, empty;
        using (var db = factory.CreateDbContext())
        {
            var m = db.Accounts.Single(a => a.Id == Account.MainAccountId);
            m.InitialBalance = 1000m; m.InitialBalanceDate = new DateOnly(2026, 2, 28);
            var l = new Account { Label = "Livret A", Kind = AccountKind.Other, InitialBalance = 5000m, InitialBalanceDate = new DateOnly(2026, 1, 1) };
            var c = new Account { Label = "Visa", Kind = AccountKind.DeferredDebitCard, ImportId = "Carte ••1234" };
            var e = new Account { Label = "Carte inutilisée", Kind = AccountKind.CreditCard };
            db.Accounts.AddRange(l, c, e);
            db.SaveChanges();
            (livret, card, empty) = (l.Id, c.Id, e.Id);
            db.Expenses.AddRange(
                Op(Account.MainAccountId, 2, 2000m, income: true),
                Op(Account.MainAccountId, 5, 300m),
                Op(Account.MainAccountId, 6, 200m, transfer: true),
                Op(Account.MainAccountId, 20, 50m, month: 2), // avant le solde initial et hors mois
                Op(livret, 10, 100m, income: true),
                Op(card, 12, 80m),
                Op(card, 15, 20m),
                Op(card, 16, 10m, income: true));
            db.SaveChanges();
        }

        var overview = await accounts.GetOverviewAsync(2026, 3, new DateOnly(2026, 3, 31));

        Assert.Equal([Account.MainAccountId, livret], overview.BankAccounts.Select(l => l.Account.Id));
        Assert.Equal([card], overview.Cards.Select(l => l.Account.Id));   // carte sans opération omise
        Assert.DoesNotContain(overview.Lines, l => l.Account.Id == empty);

        var main = overview.BankAccounts[0];
        Assert.Equal(2500m, main.Balance!.Theoretical);
        Assert.Equal(2000m, main.MonthIn);
        Assert.Equal(500m, main.MonthOut);          // transferts compris, comme dans le solde
        Assert.Equal(5100m, overview.BankAccounts[1].Balance!.Theoretical);

        Assert.Equal(7600m, overview.TotalBalance);
        Assert.Equal(90m, overview.CardsPending);
        Assert.Equal(7510m, overview.TotalAfterCards);
        Assert.Equal(2100m, overview.MonthIn);
        Assert.Equal(500m, overview.MonthOut);
        Assert.Equal(0, overview.AccountsWithoutBalance);
    }

    [Fact]
    public async Task Un_compte_sans_solde_initial_est_signale_et_exclu_du_total()
    {
        var overview = await accounts.GetOverviewAsync(2026, 3);
        var main = Assert.Single(overview.Lines);
        Assert.Null(main.Balance);
        Assert.Equal(1, overview.AccountsWithoutBalance);
        Assert.Equal(0m, overview.TotalBalance);
    }
}
