using DashboardPerso.Data;
using DashboardPerso.Models;
using DashboardPerso.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DashboardPerso.Tests;

public sealed class CultureTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly CultureService culture;

    public CultureTests()
    {
        connection.Open();
        var factory = new TestDbFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        culture = new CultureService(factory);
    }

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task Marque_un_livre_comme_lu_avec_note_et_critique()
    {
        var book = new CultureItem { Kind = CultureKind.Book, Title = "  Le Comte de Monte-Cristo ", Creator = " Dumas ", Notes = "  " };
        await culture.SaveAsync(book);

        var saved = (await culture.GetAsync(book.Id))!;
        Assert.Equal("Le Comte de Monte-Cristo", saved.Title);
        Assert.Equal("Dumas", saved.Creator);
        Assert.Null(saved.Notes);
        Assert.False(saved.IsDone);

        await culture.MarkDoneAsync(book.Id, new DateOnly(2026, 11, 29), 5, "  Magistral.  ");
        var read = (await culture.GetAsync(book.Id))!;
        Assert.Equal(new DateOnly(2026, 11, 29), read.DoneOn);
        Assert.Equal(5, read.Rating);
        Assert.Equal("Magistral.", read.Review);

        // Remis « à lire » : l'avis est gardé, mais l'élément n'est plus terminé.
        await culture.MarkToDoAsync(book.Id);
        var again = (await culture.GetAsync(book.Id))!;
        Assert.False(again.IsDone);
        Assert.Equal(5, again.Rating);

        await culture.DeleteAsync(book.Id);
        Assert.Null(await culture.GetAsync(book.Id));
    }

    [Fact]
    public async Task Une_note_hors_limites_ou_une_critique_vide_est_ignoree()
    {
        var film = new CultureItem { Kind = CultureKind.Film, Title = "Film" };
        await culture.SaveAsync(film);
        await culture.MarkDoneAsync(film.Id, new DateOnly(2026, 11, 1), 9, "   ");
        var saved = (await culture.GetAsync(film.Id))!;
        Assert.Null(saved.Rating);
        Assert.Null(saved.Review);
        Assert.True(saved.IsDone);
    }

    [Fact]
    public async Task Lieu_et_date_sont_reserves_aux_concerts()
    {
        var album = new CultureItem { Kind = CultureKind.Music, Title = "Album", Venue = "Olympia", EventDate = new DateOnly(2027, 1, 1) };
        await culture.SaveAsync(album);
        var saved = (await culture.GetAsync(album.Id))!;
        Assert.Null(saved.Venue);
        Assert.Null(saved.EventDate);

        var concert = new CultureItem { Kind = CultureKind.Concert, Title = "Concert", Venue = " Olympia ", EventDate = new DateOnly(2027, 1, 1) };
        await culture.SaveAsync(concert);
        Assert.Equal("Olympia", (await culture.GetAsync(concert.Id))!.Venue);

        var show = new CultureItem { Kind = CultureKind.Show, Title = "Spectacle", Venue = "Théâtre du Châtelet", EventDate = new DateOnly(2027, 2, 1) };
        await culture.SaveAsync(show);
        var savedShow = (await culture.GetAsync(show.Id))!;
        Assert.Equal("Théâtre du Châtelet", savedShow.Venue);
        Assert.Equal(new DateOnly(2027, 2, 1), savedShow.EventDate);
    }

    [Fact]
    public async Task Les_listes_sont_separees_et_les_elements_a_faire_passent_en_premier()
    {
        await culture.SaveAsync(new CultureItem { Kind = CultureKind.Concert, Title = "Plus tard", EventDate = new DateOnly(2027, 6, 1) });
        await culture.SaveAsync(new CultureItem { Kind = CultureKind.Concert, Title = "Bientôt", EventDate = new DateOnly(2027, 1, 15) });
        var past = new CultureItem { Kind = CultureKind.Concert, Title = "Passé" };
        await culture.SaveAsync(past);
        await culture.MarkDoneAsync(past.Id, new DateOnly(2026, 10, 1), 4, null);
        await culture.SaveAsync(new CultureItem { Kind = CultureKind.Series, Title = "Série" });

        Assert.Equal(["Bientôt", "Plus tard", "Passé"], (await culture.GetAllAsync(CultureKind.Concert)).Select(c => c.Title));

        var counts = await culture.GetCountsAsync();
        Assert.Equal((2, 1), counts[CultureKind.Concert]);
        Assert.Equal((1, 0), counts[CultureKind.Series]);
        Assert.Equal((0, 0), counts[CultureKind.Book]);
    }

    [Fact]
    public void Adresse_des_listes()
    {
        foreach (var k in Enum.GetValues<CultureKind>())
            Assert.Equal(k, CultureItem.FromSlug(CultureItem.Slug(k)));
        Assert.Null(CultureItem.FromSlug("inconnu"));
    }
}
