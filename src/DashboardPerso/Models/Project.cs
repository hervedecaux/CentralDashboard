using System.ComponentModel.DataAnnotations;

namespace DashboardPerso.Models;

public enum ProjectStatus
{
    [Display(Name = "Définition")] Definition = 0,
    [Display(Name = "Accepté")] Accepted = 1,
    [Display(Name = "En cours")] InProgress = 2,
    [Display(Name = "Réalisé")] Done = 3,
    [Display(Name = "Abandonné")] Abandoned = 4
}

/// <summary>
/// Projet (travaux, achat important…) avec son coût estimé, fixe ou en fourchette, et son statut.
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

    public bool IsClosed => Status is ProjectStatus.Done or ProjectStatus.Abandoned;

    public bool IsRange => CostMin is not null && CostMax is not null && CostMax != CostMin;

    /// <summary>Coût pour les totaux : (montant, montant) pour un coût fixe, (min, max) pour une fourchette.</summary>
    public (decimal? Min, decimal? Max) EstimatedCost => (CostMin ?? CostMax, CostMax ?? CostMin);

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
