using System.ComponentModel.DataAnnotations;

namespace DashboardPerso.Models;

public enum ProjectStatus
{
    [Display(Name = "Définition")] Definition = 0,
    [Display(Name = "Devis en cours")] Quoting = 1,
    [Display(Name = "Accepté")] Accepted = 2,
    [Display(Name = "En cours")] InProgress = 3,
    [Display(Name = "Réalisé")] Done = 4,
    [Display(Name = "Abandonné")] Abandoned = 5
}

/// <summary>
/// Projet (travaux, achat important…) avec son coût estimé — fixe ou en fourchette — et les devis reçus.
/// </summary>
public class Project
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(150)]
    public string Name { get; set; } = "";

    [StringLength(4000)]
    public string? Description { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Definition;

    /// <summary>Coût estimé : montant fixe, ou bas de la fourchette quand <see cref="CostMax"/> est renseigné.</summary>
    [Range(0, 100_000_000, ErrorMessage = "Le coût doit être positif.")]
    public decimal? CostMin { get; set; }

    /// <summary>Haut de la fourchette ; null pour un coût fixe.</summary>
    [Range(0, 100_000_000, ErrorMessage = "Le coût doit être positif.")]
    public decimal? CostMax { get; set; }

    /// <summary>Date souhaitée de réalisation.</summary>
    public DateOnly? TargetDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<ProjectQuote> Quotes { get; set; } = [];

    public bool IsClosed => Status is ProjectStatus.Done or ProjectStatus.Abandoned;

    public bool IsRange => CostMin is not null && CostMax is not null && CostMax != CostMin;

    public ProjectQuote? SelectedQuote => Quotes.FirstOrDefault(q => q.IsSelected);

    /// <summary>
    /// Coût retenu pour les totaux : le devis accepté s'il y en a un, sinon le coût saisi,
    /// sinon l'écart entre le devis le moins cher et le plus cher. (null, null) si rien n'est connu.
    /// </summary>
    public (decimal? Min, decimal? Max) EstimatedCost
    {
        get
        {
            if (SelectedQuote is { } q) return (q.Amount, q.Amount);
            if (CostMin is not null || CostMax is not null)
                return (CostMin ?? CostMax, CostMax ?? CostMin);
            if (Quotes.Count > 0) return (Quotes.Min(x => x.Amount), Quotes.Max(x => x.Amount));
            return (null, null);
        }
    }

    public static string FormatCost(decimal? min, decimal? max) => (min, max) switch
    {
        (null, null) => "—",
        ({ } a, { } b) when a != b => $"{a:C0} – {b:C0}",
        ({ } a, _) => a.ToString("C0"),
        (_, { } b) => b.ToString("C0"),
    };

    public string EstimatedCostLabel
    {
        get
        {
            var (min, max) = EstimatedCost;
            return FormatCost(min, max);
        }
    }
}

/// <summary>Devis reçu pour un projet.</summary>
public class ProjectQuote
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    /// <summary>Entreprise, artisan ou vendeur.</summary>
    [StringLength(150)]
    public string Provider { get; set; } = "";

    public decimal Amount { get; set; }

    public DateOnly? Date { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>Devis retenu : son montant devient le coût du projet.</summary>
    public bool IsSelected { get; set; }
}
