using DashboardPerso.Data;
using DashboardPerso.Models;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Services;

/// <summary>Un widget de la page d'accueil.</summary>
public record HomeWidget(string Key, string Label, string Description, string Group);

/// <summary>Choix des widgets affichés sur la page d'accueil.</summary>
public class HomeWidgetService(IDbContextFactory<AppDbContext> dbFactory)
{
    public const string StatsGroup = "Indicateurs";
    public const string PanelsGroup = "Blocs";

    // Clés des widgets (enregistrées en base : ne pas les renommer).
    public const string OpenTasks = "open-tasks";
    public const string MonthSpent = "month-spent";
    public const string YearSpent = "year-spent";
    public const string LeftToSpend = "left-to-spend";
    public const string MonthIncome = "month-income";
    public const string Balance = "balance";
    public const string DayTasks = "day-tasks";
    public const string DayProgram = "day-program";
    public const string BudgetTracking = "budget";
    public const string Accounts = "accounts";
    public const string LatestExpenses = "latest-expenses";

    /// <summary>Widgets de l'accueil, dans l'ordre de la page.</summary>
    public static readonly IReadOnlyList<HomeWidget> All =
    [
        new(OpenTasks, "Tâches ouvertes", "Nombre de tâches à faire et en retard", StatsGroup),
        new(MonthSpent, "Dépensé ce mois-ci", "Dépenses du mois comparées au budget mensuel", StatsGroup),
        new(YearSpent, "Depuis le 1er janvier", "Dépenses de l'année comparées au prévu à date", StatsGroup),
        new(LeftToSpend, "Reste à dépenser", "Budget du mois restant, avec barre de progression", StatsGroup),
        new(MonthIncome, "Recettes ce mois-ci", "Recettes du mois et solde du mois", StatsGroup),
        new(Balance, "Solde théorique", "Solde de chaque compte bancaire comparé à la banque", StatsGroup),
        new(DayTasks, "Tâches du jour", "Tâches prévues aujourd'hui et prochaines échéances", PanelsGroup),
        new(DayProgram, "Au programme aujourd'hui", "Activités du jour et événements Google Agenda", PanelsGroup),
        new(BudgetTracking, "Budget", "Suivi du budget par catégorie, sur le mois ou l'année", PanelsGroup),
        new(Accounts, "Synthèse des comptes", "Solde des comptes, encours des cartes et mouvements du mois", PanelsGroup),
        new(LatestExpenses, "Dernières dépenses", "Les 8 dernières opérations saisies ou importées", PanelsGroup),
    ];

    /// <summary>
    /// Clé du solde d'un compte bancaire dans le widget « Solde théorique » (une carte par compte) :
    /// permet par exemple de n'afficher que le compte principal.
    /// </summary>
    public static string BalanceAccountKey(int accountId) => $"{Balance}:{accountId}";

    private static bool IsKnown(string key) =>
        All.Any(w => w.Key == key)
        || (key.StartsWith(Balance + ":") && int.TryParse(key[(Balance.Length + 1)..], out var id) && id > 0);

    /// <summary>Clés des widgets (et des soldes de comptes) masqués.</summary>
    public async Task<HashSet<string>> GetHiddenAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var keys = await db.HomeWidgetSettings.Where(s => !s.Visible).Select(s => s.Key).ToListAsync();
        return keys.ToHashSet();
    }

    public async Task SetVisibleAsync(string key, bool visible)
    {
        if (!IsKnown(key)) throw new ArgumentException($"Widget inconnu : {key}", nameof(key));
        await using var db = await dbFactory.CreateDbContextAsync();
        var setting = await db.HomeWidgetSettings.FindAsync(key);
        if (setting is null) db.HomeWidgetSettings.Add(new HomeWidgetSetting { Key = key, Visible = visible });
        else setting.Visible = visible;
        await db.SaveChangesAsync();
    }

    /// <summary>Réaffiche tous les widgets.</summary>
    public async Task ShowAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.HomeWidgetSettings.ExecuteDeleteAsync();
    }
}
