using DashboardPerso.Data;
using DashboardPerso.Models;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Services;

public class ProjectService(IDbContextFactory<AppDbContext> dbFactory)
{
    /// <summary>Projets : ouverts d'abord, par avancement puis date souhaitée.</summary>
    public async Task<List<Project>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.Projects.AsNoTracking().ToListAsync();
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
        return await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    }

    /// <summary>Enregistre le projet ; une fourchette inversée est remise dans l'ordre.</summary>
    public async Task SaveAsync(Project project)
    {
        Normalize(project);
        await using var db = await dbFactory.CreateDbContextAsync();
        if (project.Id == 0) db.Projects.Add(project);
        else db.Projects.Update(project);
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
        await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync();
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
    }
}
