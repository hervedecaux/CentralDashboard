using DashboardPerso.Data;
using DashboardPerso.Models;
using DashboardPerso.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Tests;

public sealed class ProjectTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly TestDbFactory factory;
    private readonly ProjectService projects;

    public ProjectTests()
    {
        connection.Open();
        factory = new TestDbFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        projects = new ProjectService(factory);
    }

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task Enregistre_un_projet_avec_ses_devis_puis_les_modifie()
    {
        var p = new Project
        {
            Name = "  Salle de bain ", CostMin = 8000, CostMax = 5000,
            Quotes = [new() { Provider = "Artisan A", Amount = 6200 }, new() { Provider = "Artisan B", Amount = 7400 }]
        };
        await projects.SaveAsync(p);

        var saved = (await projects.GetAsync(p.Id))!;
        Assert.Equal("Salle de bain", saved.Name);
        Assert.Equal((5000m, 8000m), (saved.CostMin!.Value, saved.CostMax!.Value));   // fourchette remise dans l'ordre
        Assert.Equal(2, saved.Quotes.Count);

        // On retire B, on modifie A, on en ajoute un C retenu.
        saved.Quotes.RemoveAll(q => q.Provider == "Artisan B");
        saved.Quotes[0].Amount = 6000;
        saved.Quotes.Add(new ProjectQuote { Provider = "Artisan C", Amount = 5800, IsSelected = true });
        saved.Status = ProjectStatus.Accepted;
        await projects.SaveAsync(saved);

        var again = (await projects.GetAsync(p.Id))!;
        Assert.Equal(ProjectStatus.Accepted, again.Status);
        Assert.Equal(["Artisan A", "Artisan C"], again.Quotes.Select(q => q.Provider).Order());
        Assert.Equal(6000m, again.Quotes.Single(q => q.Provider == "Artisan A").Amount);
        Assert.Equal((5800m, 5800m), again.EstimatedCost);                           // le devis retenu prime

        await using var db = factory.CreateDbContext();
        Assert.Equal(2, await db.ProjectQuotes.CountAsync());
    }

    [Fact]
    public async Task Un_seul_devis_retenu_et_suppression_en_cascade()
    {
        var p = new Project
        {
            Name = "Clôture",
            Quotes = [new() { Provider = "A", Amount = 1, IsSelected = true }, new() { Provider = "B", Amount = 2, IsSelected = true }]
        };
        await projects.SaveAsync(p);
        Assert.Equal(["A"], (await projects.GetAsync(p.Id))!.Quotes.Where(q => q.IsSelected).Select(q => q.Provider));

        await projects.DeleteAsync(p.Id);
        await using var db = factory.CreateDbContext();
        Assert.Equal(0, await db.ProjectQuotes.CountAsync());
    }

    [Fact]
    public void Cout_estime_selon_ce_qui_est_connu()
    {
        Assert.Equal((null, null), new Project().EstimatedCost);
        Assert.Equal((1500m, 1500m), new Project { CostMin = 1500 }.EstimatedCost);
        Assert.Equal((1000m, 2000m), new Project { CostMin = 1000, CostMax = 2000 }.EstimatedCost);
        var withQuotes = new Project { Quotes = [new() { Amount = 300 }, new() { Amount = 900 }] };
        Assert.Equal((300m, 900m), withQuotes.EstimatedCost);
        Assert.Equal("—", new Project().EstimatedCostLabel);
    }

    [Fact]
    public async Task Les_projets_ouverts_passent_avant_les_termines()
    {
        await projects.SaveAsync(new Project { Name = "Fini", Status = ProjectStatus.Done });
        await projects.SaveAsync(new Project { Name = "Accepté", Status = ProjectStatus.Accepted });
        await projects.SaveAsync(new Project { Name = "Idée" });
        Assert.Equal(["Idée", "Accepté", "Fini"], (await projects.GetAllAsync()).Select(p => p.Name));
    }
}
