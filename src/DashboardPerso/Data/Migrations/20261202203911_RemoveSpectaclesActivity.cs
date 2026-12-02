using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DashboardPerso.Data.Migrations
{
    /// <summary>
    /// Retire la sous-catégorie d'activité « Loisirs › Spectacles » ajoutée par SpectaclesActivity :
    /// les spectacles ont leur propre liste dans la page Culture. Elle n'est supprimée que si aucune
    /// activité, aucun créneau de la semaine type ni aucune tâche ne l'utilise.
    /// </summary>
    public partial class RemoveSpectaclesActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM ActivityCategories
                WHERE Name = 'Spectacles'
                  AND ParentId IN (SELECT Id FROM ActivityCategories WHERE Name = 'Loisirs' AND ParentId IS NULL)
                  AND Id NOT IN (SELECT CategoryId FROM PlannedActivities)
                  AND Id NOT IN (SELECT CategoryId FROM WeeklySlots)
                  AND Id NOT IN (SELECT ActivityCategoryId FROM Tasks WHERE ActivityCategoryId IS NOT NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
