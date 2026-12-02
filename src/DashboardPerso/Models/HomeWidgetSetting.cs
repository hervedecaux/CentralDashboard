using System.ComponentModel.DataAnnotations;

namespace DashboardPerso.Models;

/// <summary>
/// Affichage d'un widget de la page d'accueil, choisi dans Réglages › Page d'accueil.
/// Un widget sans ligne est affiché : seuls les choix faits par l'utilisateur sont enregistrés.
/// </summary>
public class HomeWidgetSetting
{
    [Key, MaxLength(50)]
    public string Key { get; set; } = "";

    public bool Visible { get; set; } = true;
}
