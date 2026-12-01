using Plauschzeit.Models;
using Plauschzeit.Services;
using Xunit;

namespace Plauschzeit.Tests;

public class ZeitberechnungTests
{
    private static readonly DateOnly Tag = new(2027, 5, 5);

    private static Rennen Einzelstart(int intervall, params int[] nummern) => new()
    {
        Datum = Tag,
        Startart = Startart.Einzelstart,
        ErsteStartzeit = new TimeOnly(18, 30, 0),
        IntervallSekunden = intervall,
        Starter = nummern.Select(n => new StartEintrag { Nr = n }).ToList()
    };

    private static DateTime Um(int h, int m, int s, int ms = 0) => Tag.ToDateTime(new TimeOnly(h, m, s, ms));

    private static readonly Dictionary<int, Fahrer> KeineFahrer = new();

    [Fact]
    public void Einzelstart_berechnet_Startzeiten_nach_Intervall()
    {
        var r = Einzelstart(30, 1, 2, 3);
        Assert.Equal(new TimeOnly(18, 30, 0), Zeitberechnung.GeplanteStartzeit(r, 0));
        Assert.Equal(new TimeOnly(18, 30, 30), Zeitberechnung.GeplanteStartzeit(r, 1));
        Assert.Equal(new TimeOnly(18, 31, 0), Zeitberechnung.GeplanteStartzeit(r, 2));
    }

    [Fact]
    public void Fahrzeit_wird_abgerundet()
    {
        Assert.Equal(TimeSpan.FromSeconds(754), Zeitberechnung.Fahrzeit(Um(18, 31, 0), Um(18, 43, 34, 999)));
    }

    [Fact]
    public void Rangliste_nach_Fahrzeit_auch_wenn_erster_noch_unterwegs_ist()
    {
        var r = Einzelstart(60, 10, 20);
        // Nr 20 startet 18:31, ist aber schneller
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 20, Zeit = Um(18, 43, 0) }); // 12:00
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 10, Zeit = Um(18, 43, 30) }); // 13:30

        var res = Zeitberechnung.Resultate(r, KeineFahrer);

        Assert.Equal(20, res[0].Nr);
        Assert.Equal(1, res[0].Rang);
        Assert.Equal(TimeSpan.FromMinutes(12), res[0].Fahrzeit);
        Assert.Equal(10, res[1].Nr);
        Assert.Equal(2, res[1].Rang);
    }

    [Fact]
    public void Korrigierte_Startzeit_wird_verwendet()
    {
        var r = Einzelstart(60, 10);
        r.Starter[0].StartzeitKorrigiert = new TimeOnly(18, 35, 0);
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 10, Zeit = Um(18, 45, 0) });

        var res = Zeitberechnung.Resultate(r, KeineFahrer);
        Assert.Equal(TimeSpan.FromMinutes(10), res[0].Fahrzeit);
    }

    [Fact]
    public void Nicht_gestartet_laesst_Startplatz_leer()
    {
        var r = Einzelstart(60, 1, 2, 3);
        r.Starter[1].NichtGestartet = true;
        Assert.Equal(new TimeOnly(18, 32, 0), Zeitberechnung.GeplanteStartzeit(r, 2));

        var res = Zeitberechnung.Resultate(r, KeineFahrer);
        Assert.Contains(res, z => z.Nr == 2 && z.Rang == null && z.Hinweis == "nicht gestartet");
    }

    [Fact]
    public void Gleiche_Zeit_gibt_gleichen_Rang()
    {
        var r = Einzelstart(60, 1, 2, 3);
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 1, Zeit = Um(18, 40, 0, 100) });
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 2, Zeit = Um(18, 41, 0, 900) });
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 3, Zeit = Um(18, 43, 0) });

        var res = Zeitberechnung.Resultate(r, KeineFahrer);
        Assert.Equal(1, res.Single(z => z.Nr == 1).Rang);
        Assert.Equal(1, res.Single(z => z.Nr == 2).Rang);
        Assert.Equal(3, res.Single(z => z.Nr == 3).Rang);
    }

    [Fact]
    public void Handicap_rangiert_nach_Zieleinlauf()
    {
        var r = new Rennen
        {
            Datum = Tag,
            Startart = Startart.Handicap,
            ErsteStartzeit = new TimeOnly(18, 30, 0),
            Starter =
            [
                new StartEintrag { Nr = 1, HandicapSekunden = 0 },
                new StartEintrag { Nr = 2, HandicapSekunden = 120 }
            ]
        };
        Assert.Equal(new TimeOnly(18, 32, 0), Zeitberechnung.GeplanteStartzeit(r, 1));

        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 1, Zeit = Um(18, 50, 0) }); // 20:00, aber zuerst im Ziel
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 2, Zeit = Um(18, 50, 5) }); // 18:05

        var res = Zeitberechnung.Resultate(r, KeineFahrer);
        Assert.Equal(1, res[0].Nr);
        Assert.Equal(1, res[0].Rang);
        Assert.Equal(2, res[1].Rang);
    }

    [Fact]
    public void Unbekannte_Nummer_im_Ziel_wird_gemeldet()
    {
        var r = Einzelstart(60, 1);
        r.Zieleinlaeufe.Add(new Zieleinlauf { Nr = 99, Zeit = Um(18, 40, 0) });
        var res = Zeitberechnung.Resultate(r, KeineFahrer);
        Assert.Contains(res, z => z.Nr == 99 && z.Hinweis == "nicht in der Startliste");
    }

    [Theory]
    [InlineData("90", 90)]
    [InlineData("1:30", 90)]
    [InlineData("1:02:03", 3723)]
    [InlineData("", 0)]
    public void Versatz_parsen(string text, int erwartet)
    {
        Assert.True(Zeitberechnung.TryParseSekunden(text, out var s));
        Assert.Equal(erwartet, s);
    }

    [Fact]
    public void Fahrerliste_aus_Csv_mit_Kopfzeile()
    {
        var (fahrer, fehler) = Csv.LeseFahrer("Nr;Vorname;Nachname;Status\n17801;Hans;Muster;Aktiv\n10001;Eva;Beispiel;Inaktiv\n");
        Assert.Empty(fehler);
        Assert.Equal(2, fahrer.Count);
        Assert.True(fahrer[0].Aktiv);
        Assert.False(fahrer[1].Aktiv);
    }
}
