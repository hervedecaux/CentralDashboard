using DashboardPerso.Data;
using DashboardPerso.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Tests;

public sealed class HomeWidgetTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly HomeWidgetService widgets;

    public HomeWidgetTests()
    {
        connection.Open();
        var factory = new TestDbFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        widgets = new HomeWidgetService(factory);
    }

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task Tous_les_widgets_sont_affiches_par_defaut()
    {
        Assert.Empty(await widgets.GetHiddenAsync());
    }

    [Fact]
    public async Task Masque_puis_reaffiche_un_widget()
    {
        await widgets.SetVisibleAsync(HomeWidgetService.Accounts, false);
        await widgets.SetVisibleAsync(HomeWidgetService.LatestExpenses, false);
        Assert.Equal([HomeWidgetService.Accounts, HomeWidgetService.LatestExpenses], (await widgets.GetHiddenAsync()).Order());

        await widgets.SetVisibleAsync(HomeWidgetService.Accounts, true);
        Assert.Equal([HomeWidgetService.LatestExpenses], await widgets.GetHiddenAsync());

        await widgets.ShowAllAsync();
        Assert.Empty(await widgets.GetHiddenAsync());
    }

    [Fact]
    public async Task Masque_le_solde_d_un_compte_en_particulier()
    {
        await widgets.SetVisibleAsync(HomeWidgetService.BalanceAccountKey(2), false);
        Assert.Equal(["balance:2"], await widgets.GetHiddenAsync());
        await Assert.ThrowsAsync<ArgumentException>(() => widgets.SetVisibleAsync("balance:abc", false));
    }

    [Fact]
    public async Task Refuse_un_widget_inconnu()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => widgets.SetVisibleAsync("inconnu", false));
    }

    [Fact]
    public void Les_cles_des_widgets_sont_uniques()
    {
        Assert.Equal(HomeWidgetService.All.Count, HomeWidgetService.All.Select(w => w.Key).Distinct().Count());
    }
}
