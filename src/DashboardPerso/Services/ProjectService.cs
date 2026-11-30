using DashboardPerso.Data;
using DashboardPerso.Models;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Services;

public class ProjectService(IDbContextFactory<AppDbContext> dbFactory)
{
    /// <summary>Projets avec leurs devis : ouverts d'abord, par avancement puis date souhaitée.</summary>
    public async Task<List<Project>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.Projects.AsNoTracking().Include(p => p.Quotes).ToListAsync();
        return list
            .OrderBy(p => p.IsClosed)
            .ThenBy(p => p.Status)
            .ThenBy(p => p.TargetDate ?? DateOnly.MaxValue)
            .ThenBy(p => p.Name)
            .ToList();
    }

    public async Task<Project?> GetAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var project = await db.Projects.AsNoTracking().Include(p => p.Quotes).FirstOrDefaultAsync(p => p.Id == id);
        if (project is not null)
            project.Quotes = project.Quotes.OrderBy(q => q.Date ?? DateOnly.MaxValue).ThenBy(q => q.Id).ToList();
        return project;
    }

    /// <summary>
    /// Enregistre le projet et ses devis : les devis retirés de la liste sont supprimés.
    /// Un seul devis peut être retenu ; une fourchette inversée est remise dans l'ordre.
    /// </summary>
    public async Task SaveAsync(Project project)
    {
        Normalize(project);
        await using var db = await dbFactory.CreateDbContextAsync();
        if (project.Id == 0)
        {
            db.Projects.Add(project);
            await db.SaveChangesAsync();
            return;
        }

        var existing = await db.Projects.Include(p => p.Quotes).FirstOrDefaultAsync(p => p.Id == project.Id)
                       ?? throw new InvalidOperationException("Projet introuvable.");
        db.Entry(existing).CurrentValues.SetValues(project);

        var keptIds = project.Quotes.Where(q => q.Id != 0).Select(q => q.Id).ToHashSet();
        db.ProjectQuotes.RemoveRange(existing.Quotes.Where(q => !keptIds.Contains(q.Id)));
        foreach (var quote in project.Quotes)
        {
            quote.ProjectId = existing.Id;
            if (quote.Id != 0 && existing.Quotes.FirstOrDefault(q => q.Id == quote.Id) is { } current)
                db.Entry(current).CurrentValues.SetValues(quote);
            else
                existing.Quotes.Add(new ProjectQuote
                {
                    Provider = quote.Provider, Amount = quote.Amount, Date = quote.Date,
                    Notes = quote.Notes, IsSelected = quote.IsSelected
                });
        }
        await db.SaveChangesAsync();
    }

    public async Task SetStatusAsync(int id, ProjectStatus status)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Projects.Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, status));
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync();   // les devis suivent (cascade)
    }

    private static void Normalize(Project project)
    {
        project.Name = project.Name.Trim();
        project.Description = string.IsNullOrWhiteSpace(project.Description) ? null : project.Description.Trim();
        if (project.CostMin is null && project.CostMax is not null) (project.CostMin, project.CostMax) = (project.CostMax, null);
        if (project.CostMin is { } min && project.CostMax is { } max)
        {
            if (max < min) (project.CostMin, project.CostMax) = (max, min);
            else if (max == min) project.CostMax = null;
        }
        foreach (var q in project.Quotes)
        {
            q.Provider = q.Provider.Trim();
            q.Notes = string.IsNullOrWhiteSpace(q.Notes) ? null : q.Notes.Trim();
        }
        // Un seul devis retenu : on garde le premier coché.
        var selected = project.Quotes.FirstOrDefault(q => q.IsSelected);
        foreach (var q in project.Quotes) q.IsSelected = ReferenceEquals(q, selected);
    }
}
