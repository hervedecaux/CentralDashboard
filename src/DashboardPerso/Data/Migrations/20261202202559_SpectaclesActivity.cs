using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DashboardPerso.Data.Migrations
{
    /// <summary>
    /// Ajoute la sous-catégorie d'activité « Spectacles » sous « Loisirs ».
    /// En SQL plutôt qu'en HasData : l'identifiant est attribué par la base, pour ne pas entrer en conflit
    /// avec une catégorie déjà créée dans Réglages › Activités, et rien n'est ajouté si « Loisirs » a été
    /// supprimée ou si « Spectacles » existe déjà.
    /// </summary>
    public partial class SpectaclesActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO ActivityCategories (Name, Color, ParentId, SortOrder)
                SELECT 'Spectacles', '#1f9e8f', p.Id,
                       COALESCE((SELECT MAX(c.SortOrder) FROM ActivityCategories c WHERE c.ParentId = p.Id), 0) + 1
                FROM ActivityCategories p
                WHERE p.Name = 'Loisirs' AND p.ParentId IS NULL
                  AND NOT EXISTS (SELECT 1 FROM ActivityCategories s WHERE s.Name = 'Spectacles' AND s.ParentId = p.Id)
                LIMIT 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM ActivityCategories
                WHERE Name = 'Spectacles'
                  AND ParentId IN (SELECT Id FROM ActivityCategories WHERE Name = 'Loisirs' AND ParentId IS NULL);
                """);
        }
    }
}
