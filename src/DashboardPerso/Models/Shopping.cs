using System.ComponentModel.DataAnnotations;

namespace DashboardPerso.Models;

/// <summary>Catégorie de courses (Alimentaire, Boissons, Hygiène…), modifiable dans Réglages › Catégories de courses.</summary>
public class ShoppingCategory
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80)]
    public string Name { get; set; } = "";

    /// <summary>Couleur d'affichage (format #RRGGBB).</summary>
    [StringLength(7)]
    public string Color { get; set; } = "#2e9e6a";

    /// <summary>Ordre d'affichage des groupes dans la liste de courses.</summary>
    public int SortOrder { get; set; }
}

/// <summary>Article du catalogue, avec un prix indicatif pour estimer le montant de la liste.</summary>
public class ShoppingArticle
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(120)]
    public string Name { get; set; } = "";

    public int? CategoryId { get; set; }
    public ShoppingCategory? Category { get; set; }

    /// <summary>Prix indicatif d'une unité (null si inconnu).</summary>
    [Range(0, 100000, ErrorMessage = "Le prix doit être positif.")]
    public decimal? Price { get; set; }

    /// <summary>Unité de vente facultative : « kg », « pack de 6 », « boîte »…</summary>
    [StringLength(40)]
    public string? Unit { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>Ligne de la liste de courses en cours : un article du catalogue et sa quantité.</summary>
public class ShoppingListItem
{
    public int Id { get; set; }

    public int ArticleId { get; set; }
    public ShoppingArticle Article { get; set; } = default!;

    [Range(0.01, 10000, ErrorMessage = "La quantité doit être positive.")]
    public decimal Quantity { get; set; } = 1;

    /// <summary>Coché une fois dans le caddie.</summary>
    public bool IsChecked { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.Now;

    /// <summary>Montant estimé de la ligne (null si l'article n'a pas de prix).</summary>
    public decimal? EstimatedTotal => Article?.Price is { } p ? p * Quantity : null;
}
