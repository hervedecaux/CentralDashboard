using DashboardPerso.Data;
using DashboardPerso.Models;
using DashboardPerso.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Tests;

public sealed class ShoppingTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly ShoppingService shopping;

    public ShoppingTests()
    {
        connection.Open();
        var factory = new TestDbFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        shopping = new ShoppingService(factory);
    }

    public void Dispose() => connection.Dispose();

    private async Task<ShoppingArticle> Article(string name, decimal? price, int? categoryId = null)
    {
        var a = new ShoppingArticle { Name = name, Price = price, CategoryId = categoryId };
        await shopping.SaveArticleAsync(a);
        return a;
    }

    [Fact]
    public async Task Categories_de_depart_dans_l_ordre()
    {
        var categories = await shopping.GetCategoriesAsync();
        Assert.Equal(["Alimentaire", "Boissons", "Hygiène", "Produits ménagers"], categories.Select(c => c.Name));
    }

    [Fact]
    public async Task Total_estime_et_reste_a_acheter()
    {
        var lait = await Article("Lait", 1.15m, 1);
        var eau = await Article("Eau gazeuse", 0.60m, 2);
        var savon = await Article("Savon", null, 3);

        await shopping.AddToListAsync(lait.Id, 2);
        await shopping.AddToListAsync(eau.Id, 6);
        await shopping.AddToListAsync(savon.Id);

        var list = await shopping.GetListAsync();
        Assert.Equal(["Lait", "Eau gazeuse", "Savon"], list.Select(i => i.Article.Name));   // groupé par catégorie
        var totals = ShoppingService.Totals(list);
        Assert.Equal(5.90m, totals.Estimated);
        Assert.Equal(1, totals.WithoutPrice);

        await shopping.SetCheckedAsync(list[1].Id, true);
        totals = ShoppingService.Totals(await shopping.GetListAsync());
        Assert.Equal(2.30m, totals.Remaining);
        Assert.Equal(1, totals.CheckedLines);

        Assert.Equal(1, await shopping.ClearCheckedAsync());
        Assert.Equal(2, (await shopping.GetListAsync()).Count);
    }

    [Fact]
    public async Task Ajouter_un_article_deja_present_augmente_la_quantite_et_le_decoche()
    {
        var cafe = await Article("Café", 4.20m);
        await shopping.AddToListAsync(cafe.Id);
        var line = (await shopping.GetListAsync()).Single();
        await shopping.SetCheckedAsync(line.Id, true);

        await shopping.AddToListAsync(cafe.Id);
        line = (await shopping.GetListAsync()).Single();
        Assert.Equal(2, line.Quantity);
        Assert.False(line.IsChecked);

        await shopping.SetQuantityAsync(line.Id, 0);
        Assert.Empty(await shopping.GetListAsync());
    }

    [Fact]
    public async Task Article_en_double_refuse_sans_tenir_compte_de_la_casse()
    {
        await Article("Beurre", 2.10m);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Article("  beurre ", 2m));
    }

    [Fact]
    public async Task Supprimer_une_categorie_rattache_ou_libere_ses_articles()
    {
        var a = await Article("Liquide vaisselle", 1.90m, 4);
        var b = await Article("Éponges", 1.20m, 3);

        await shopping.DeleteCategoryAsync(4, reassignTo: 3);
        await shopping.DeleteCategoryAsync(3, reassignTo: null);

        var articles = await shopping.GetArticlesAsync();
        Assert.All(articles, x => Assert.Null(x.CategoryId));
        Assert.Equal(2, articles.Count);
    }

    [Fact]
    public async Task Supprimer_un_article_le_retire_de_la_liste()
    {
        var a = await Article("Pain", 1.30m);
        await shopping.AddToListAsync(a.Id);
        await shopping.DeleteArticleAsync(a.Id);
        Assert.Empty(await shopping.GetListAsync());
        Assert.Empty(await shopping.GetArticlesAsync());
    }

    [Fact]
    public async Task Deplacer_une_categorie_change_l_ordre_de_la_liste()
    {
        await shopping.MoveCategoryAsync(4, -1);
        var names = (await shopping.GetCategoriesAsync()).Select(c => c.Name);
        Assert.Equal(["Alimentaire", "Boissons", "Produits ménagers", "Hygiène"], names);
    }
}
