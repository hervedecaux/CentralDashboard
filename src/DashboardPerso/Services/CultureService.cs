using DashboardPerso.Data;
using DashboardPerso.Models;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Services;

public class CultureService(IDbContextFactory<AppDbContext> dbFactory)
{
    /// <summary>
    /// Éléments d'une liste : à faire d'abord (concerts par date, sinon du plus ancien ajout au plus récent),
    /// puis terminés, du plus récent au plus ancien.
    /// </summary>
    public async Task<List<CultureItem>> GetAllAsync(CultureKind kind)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.CultureItems.AsNoTracking().Where(c => c.Kind == kind).ToListAsync();
        var todo = list.Where(c => !c.IsDone)
            .OrderBy(c => c.EventDate ?? DateOnly.MaxValue)
            .ThenBy(c => c.CreatedAt);
        var done = list.Where(c => c.IsDone)
            .OrderByDescending(c => c.DoneOn)
            .ThenByDescending(c => c.Id);
        return todo.Concat(done).ToList();
    }

    /// <summary>Nombre d'éléments à faire et faits, par liste.</summary>
    public async Task<Dictionary<CultureKind, (int ToDo, int Done)>> GetCountsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var rows = await db.CultureItems.GroupBy(c => new { c.Kind, Done = c.DoneOn != null })
            .Select(g => new { g.Key.Kind, g.Key.Done, Count = g.Count() })
            .ToListAsync();
        return Enum.GetValues<CultureKind>().ToDictionary(k => k, k => (
            rows.Where(r => r.Kind == k && !r.Done).Sum(r => r.Count),
            rows.Where(r => r.Kind == k && r.Done).Sum(r => r.Count)));
    }

    public async Task<CultureItem?> GetAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.CultureItems.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task SaveAsync(CultureItem item)
    {
        Normalize(item);
        await using var db = await dbFactory.CreateDbContextAsync();
        if (item.Id == 0) db.CultureItems.Add(item);
        else db.CultureItems.Update(item);
        await db.SaveChangesAsync();
    }

    /// <summary>Marque l'élément comme lu / vu / écouté à cette date, avec sa note et sa critique éventuelles.</summary>
    public async Task MarkDoneAsync(int id, DateOnly date, int? rating, string? review)
    {
        rating = NormalizeRating(rating);
        review = Clean(review);
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.CultureItems.Where(c => c.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(c => c.DoneOn, date)
            .SetProperty(c => c.Rating, rating)
            .SetProperty(c => c.Review, review));
    }

    /// <summary>Remet l'élément dans la liste à faire ; la note et la critique sont gardées pour la prochaine fois.</summary>
    public async Task MarkToDoAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.CultureItems.Where(c => c.Id == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.DoneOn, (DateOnly?)null));
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.CultureItems.Where(c => c.Id == id).ExecuteDeleteAsync();
    }

    private static void Normalize(CultureItem item)
    {
        item.Title = item.Title.Trim();
        item.Creator = Clean(item.Creator);
        item.Notes = Clean(item.Notes);
        item.Review = Clean(item.Review);
        item.Rating = NormalizeRating(item.Rating);
        if (item.Kind != CultureKind.Concert)
        {
            item.Venue = null;
            item.EventDate = null;
        }
        else item.Venue = Clean(item.Venue);
    }

    private static int? NormalizeRating(int? rating) => rating is >= 1 and <= CultureItem.MaxRating ? rating : null;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
