using DashboardPerso.Data;
using DashboardPerso.Models;
using DashboardPerso.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Tests;

public sealed class ProjectTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly ProjectService projects;

    public ProjectTests()
    {
        connection.Open();
        var factory = new TestDbFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        projects = new ProjectService(factory);
    }

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task Enregistre_modifie_et_supprime_un_projet()
    {
        var p = new Project { Name = "  Salle de bain ", CostMin = 8000, CostMax = 5000 };
        await projects.SaveAsync(p);

        var saved = (await projects.GetAsync(p.Id))!;
        Assert.Equal("Salle de bain", saved.Name);
        Assert.Equal((5000m, 8000m), (saved.CostMin!.Value, saved.CostMax!.Value));   // fourchette remise dans l'ordre
        Assert.True(saved.IsRange);

        saved.Status = ProjectStatus.Accepted;
        saved.CostMax = null;
        await projects.SaveAsync(saved);
        var again = (await projects.GetAsync(p.Id))!;
        Assert.Equal(ProjectStatus.Accepted, again.Status);
        Assert.Equal((5000m, 5000m), again.EstimatedCost);

        await projects.SetStatusAsync(p.Id, ProjectStatus.Done);
        Assert.Equal(ProjectStatus.Done, (await projects.GetAsync(p.Id))!.Status);

        await projects.DeleteAsync(p.Id);
        Assert.Null(await projects.GetAsync(p.Id));
    }

    [Fact]
    public void Cout_estime_fixe_ou_fourchette()
    {
        Assert.Equal((null, null), new Project().EstimatedCost);
        Assert.Equal("—", new Project().EstimatedCostLabel);
        Assert.Equal((1500m, 1500m), new Project { CostMin = 1500 }.EstimatedCost);
        Assert.Equal((1000m, 2000m), new Project { CostMin = 1000, CostMax = 2000 }.EstimatedCost);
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
