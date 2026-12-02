using DashboardPerso.Data;
using DashboardPerso.Models;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Services;

/// <summary>Montants de la liste : total estimé, reste à acheter, et lignes sans prix connu.</summary>
public record ShoppingTotals(int Lines, int CheckedLines, decimal Estimated, decimal Remaining, int WithoutPrice);

/// <summary>Catégories de courses, catalogue d'articles et liste de courses en cours.</summary>
public class ShoppingService(IDbContextFactory<AppDbContext> dbFactory)
{
    // ---------- Catégories ----------

    public async Task<List<ShoppingCategory>> GetCategoriesAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.ShoppingCategories.AsNoTracking().ToListAsync();
        return list.OrderBy(c => c.SortOrder).ThenBy(c => c.Name, StringComparer.CurrentCulture).ToList();
    }

    /// <summary>Nombre d'articles du catalogue par catégorie.</summary>
    public async Task<Dictionary<int, int>> GetArticleCountsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.ShoppingArticles.Where(a => a.CategoryId != null)
            .GroupBy(a => a.CategoryId!.Value)
            .Select(g => new { g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.N);
    }

    public async Task SaveCategoryAsync(ShoppingCategory category)
    {
        category.Name = category.Name.Trim();
        if (string.IsNullOrWhiteSpace(category.Name)) throw new InvalidOperationException("Le nom est obligatoire.");
        await using var db = await dbFactory.CreateDbContextAsync();
        var lower = category.Name.ToLower();
        if (await db.ShoppingCategories.AnyAsync(c => c.Id != category.Id && c.Name.ToLower() == lower))
            throw new InvalidOperationException($"La catégorie « {category.Name} » existe déjà.");
        var entity = new ShoppingCategory { Id = category.Id, Name = category.Name, Color = category.Color, SortOrder = category.SortOrder };
        if (entity.Id == 0)
        {
            entity.SortOrder = (await db.ShoppingCategories.MaxAsync(c => (int?)c.SortOrder) ?? 0) + 1;
            db.ShoppingCategories.Add(entity);
        }
        else db.ShoppingCategories.Update(entity);
        await db.SaveChangesAsync();
        category.Id = entity.Id;
        category.SortOrder = entity.SortOrder;
    }

    /// <summary>Monte (-1) ou descend (+1) la catégorie dans l'ordre d'affichage de la liste.</summary>
    public async Task MoveCategoryAsync(int id, int direction)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var all = (await db.ShoppingCategories.ToListAsync())
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name, StringComparer.CurrentCulture).ToList();
        var index = all.FindIndex(c => c.Id == id);
        var other = index + Math.Sign(direction);
        if (index < 0 || other < 0 || other >= all.Count) return;
        (all[index], all[other]) = (all[other], all[index]);
        for (var i = 0; i < all.Count; i++) all[i].SortOrder = i + 1;
        await db.SaveChangesAsync();
    }

    /// <summary>Supprime la catégorie ; ses articles sont rattachés à une autre catégorie, ou restent sans catégorie.</summary>
    public async Task DeleteCategoryAsync(int id, int? reassignTo)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        if (reassignTo == id) reassignTo = null;
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.ShoppingArticles.Where(a => a.CategoryId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.CategoryId, reassignTo));
        await db.ShoppingCategories.Where(c => c.Id == id).ExecuteDeleteAsync();
        await tx.CommitAsync();
    }

    // ---------- Catalogue d'articles ----------

    /// <summary>Articles triés par catégorie (dans l'ordre des catégories, sans catégorie à la fin) puis par nom.</summary>
    public async Task<List<ShoppingArticle>> GetArticlesAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.ShoppingArticles.AsNoTracking().Include(a => a.Category).ToListAsync();
        return list.OrderBy(a => a.Category?.SortOrder ?? int.MaxValue)
            .ThenBy(a => a.Category?.Name)
            .ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task SaveArticleAsync(ShoppingArticle article)
    {
        article.Name = article.Name.Trim();
        article.Unit = string.IsNullOrWhiteSpace(article.Unit) ? null : article.Unit.Trim();
        if (string.IsNullOrWhiteSpace(article.Name)) throw new InvalidOperationException("Le nom est obligatoire.");
        if (article.Price < 0) throw new InvalidOperationException("Le prix doit être positif.");
        if (article.Price is { } p) article.Price = Math.Round(p, 2);
        await using var db = await dbFactory.CreateDbContextAsync();
        var lower = article.Name.ToLower();
        if (await db.ShoppingArticles.AnyAsync(a => a.Id != article.Id && a.Name.ToLower() == lower))
            throw new InvalidOperationException($"L'article « {article.Name} » existe déjà dans le catalogue.");
        var entity = new ShoppingArticle
        {
            Id = article.Id, Name = article.Name, CategoryId = article.CategoryId, Price = article.Price, Unit = article.Unit,
            CreatedAt = article.Id == 0 ? DateTime.Now : article.CreatedAt,
        };
        if (entity.Id == 0) db.ShoppingArticles.Add(entity);
        else db.ShoppingArticles.Update(entity);
        await db.SaveChangesAsync();
        article.Id = entity.Id;
    }

    /// <summary>Supprime l'article du catalogue (et de la liste s'il y figure).</summary>
    public async Task DeleteArticleAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.ShoppingListItems.Where(i => i.ArticleId == id).ExecuteDeleteAsync();
        await db.ShoppingArticles.Where(a => a.Id == id).ExecuteDeleteAsync();
    }

    // ---------- Liste de courses ----------

    /// <summary>Lignes de la liste, avec article et catégorie, triées par catégorie puis par nom.</summary>
    public async Task<List<ShoppingListItem>> GetListAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.ShoppingListItems.AsNoTracking()
            .Include(i => i.Article).ThenInclude(a => a.Category)
            .ToListAsync();
        return list.OrderBy(i => i.Article.Category?.SortOrder ?? int.MaxValue)
            .ThenBy(i => i.Article.Category?.Name)
            .ThenBy(i => i.Article.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static ShoppingTotals Totals(IReadOnlyCollection<ShoppingListItem> items) => new(
        items.Count,
        items.Count(i => i.IsChecked),
        items.Sum(i => i.EstimatedTotal ?? 0),
        items.Where(i => !i.IsChecked).Sum(i => i.EstimatedTotal ?? 0),
        items.Count(i => i.EstimatedTotal is null));

    /// <summary>Ajoute l'article à la liste ; s'il y est déjà, sa quantité augmente (et il est décoché).</summary>
    public async Task AddToListAsync(int articleId, decimal quantity = 1)
    {
        if (quantity <= 0) quantity = 1;
        await using var db = await dbFactory.CreateDbContextAsync();
        var line = await db.ShoppingListItems.FirstOrDefaultAsync(i => i.ArticleId == articleId);
        if (line is null)
        {
            if (!await db.ShoppingArticles.AnyAsync(a => a.Id == articleId))
                throw new InvalidOperationException("Article introuvable.");
            db.ShoppingListItems.Add(new ShoppingListItem { ArticleId = articleId, Quantity = quantity });
        }
        else
        {
            line.Quantity += quantity;
            line.IsChecked = false;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Change la quantité d'une ligne ; zéro ou moins la retire de la liste.</summary>
    public async Task SetQuantityAsync(int itemId, decimal quantity)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        if (quantity <= 0)
            await db.ShoppingListItems.Where(i => i.Id == itemId).ExecuteDeleteAsync();
        else
            await db.ShoppingListItems.Where(i => i.Id == itemId).ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, quantity));
    }

    public async Task SetCheckedAsync(int itemId, bool isChecked)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.ShoppingListItems.Where(i => i.Id == itemId).ExecuteUpdateAsync(s => s.SetProperty(i => i.IsChecked, isChecked));
    }

    public async Task RemoveFromListAsync(int itemId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.ShoppingListItems.Where(i => i.Id == itemId).ExecuteDeleteAsync();
    }

    /// <summary>Retire de la liste les articles cochés (achetés) ; renvoie leur nombre.</summary>
    public async Task<int> ClearCheckedAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.ShoppingListItems.Where(i => i.IsChecked).ExecuteDeleteAsync();
    }

    public async Task ClearListAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.ShoppingListItems.ExecuteDeleteAsync();
    }
}
