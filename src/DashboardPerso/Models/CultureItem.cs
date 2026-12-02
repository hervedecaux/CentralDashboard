using System.ComponentModel.DataAnnotations;

namespace DashboardPerso.Models;

/// <summary>Les listes de la page Culture.</summary>
public enum CultureKind
{
    [Display(Name = "Livres")] Book = 0,
    [Display(Name = "Films")] Film = 1,
    [Display(Name = "Séries")] Series = 2,
    [Display(Name = "Musique")] Music = 3,
    [Display(Name = "Concerts")] Concert = 4,
    [Display(Name = "Spectacles")] Show = 5
}

/// <summary>Livre, film, série, album, concert ou spectacle : à découvrir, puis lu / vu / écouté avec une note et une critique.</summary>
public class CultureItem
{
    public const int MaxRating = 5;

    public int Id { get; set; }

    public CultureKind Kind { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(200)]
    public string Title { get; set; } = "";

    /// <summary>Auteur, réalisateur, créateur ou artiste selon la liste.</summary>
    [StringLength(200)]
    public string? Creator { get; set; }

    /// <summary>Concerts et spectacles : salle ou ville.</summary>
    [StringLength(200)]
    public string? Venue { get; set; }

    /// <summary>Concerts et spectacles : date de la représentation.</summary>
    public DateOnly? EventDate { get; set; }

    /// <summary>Pourquoi l'ajouter, qui l'a conseillé, où le trouver…</summary>
    [StringLength(2000)]
    public string? Notes { get; set; }

    /// <summary>Date où l'élément a été lu, vu, écouté ou le concert vécu ; null tant qu'il est à faire.</summary>
    public DateOnly? DoneOn { get; set; }

    /// <summary>Note de 1 à 5 étoiles.</summary>
    [Range(1, MaxRating, ErrorMessage = "La note va de 1 à 5 étoiles.")]
    public int? Rating { get; set; }

    [StringLength(4000)]
    public string? Review { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public bool IsDone => DoneOn is not null;

    /// <summary>Concerts et spectacles : listes qui ont une date et un lieu.</summary>
    public static bool IsEvent(CultureKind kind) => kind is CultureKind.Concert or CultureKind.Show;

    /// <summary>« Concert », « Spectacle » : nom d'un élément de la liste.</summary>
    public static string EventLabel(CultureKind kind) => kind == CultureKind.Show ? "Spectacle" : "Concert";

    /// <summary>Participe passé du statut terminé : « Lu », « Vu », « Écouté »…</summary>
    public static string DoneLabel(CultureKind kind) => kind switch
    {
        CultureKind.Book => "Lu",
        CultureKind.Series => "Vue",
        CultureKind.Music => "Écouté",
        _ => "Vu"
    };

    /// <summary>Libellé de la liste à faire : « À lire », « À voir »…</summary>
    public static string ToDoLabel(CultureKind kind) => kind switch
    {
        CultureKind.Book => "À lire",
        CultureKind.Film or CultureKind.Series => "À voir",
        CultureKind.Music => "À écouter",
        _ => "À venir"
    };

    /// <summary>Action du bouton : « Marquer comme lu »…</summary>
    public static string MarkLabel(CultureKind kind) => kind switch
    {
        CultureKind.Book => "Marquer comme lu",
        CultureKind.Film => "Marquer comme vu",
        CultureKind.Series => "Marquer comme vue",
        CultureKind.Music => "Marquer comme écouté",
        _ => "Marquer comme vu"
    };

    public static string CreatorLabel(CultureKind kind) => kind switch
    {
        CultureKind.Book => "Auteur",
        CultureKind.Film => "Réalisateur",
        CultureKind.Series => "Créateur ou plateforme",
        CultureKind.Show => "Artiste ou compagnie",
        _ => "Artiste"
    };

    /// <summary>Segment d'adresse de la liste (culture?liste=livres).</summary>
    public static string Slug(CultureKind kind) => kind switch
    {
        CultureKind.Book => "livres",
        CultureKind.Film => "films",
        CultureKind.Series => "series",
        CultureKind.Music => "musique",
        CultureKind.Show => "spectacles",
        _ => "concerts"
    };

    public static CultureKind? FromSlug(string? slug) =>
        Enum.GetValues<CultureKind>().Cast<CultureKind?>().FirstOrDefault(k => Slug(k!.Value) == slug?.ToLowerInvariant());
}
