using Plauschzeit.Models;

namespace Plauschzeit.Services;

public record ResultatZeile(
    int? Rang,
    int Nr,
    string Name,
    DateTime Startzeit,
    DateTime? Zielzeit,
    TimeSpan? Fahrzeit,
    string? Hinweis);

public static class Zeitberechnung
{
    /// <summary>Geplante Startzeit gemäss Startart. Der Index ist die Position in der Startliste;
    /// bei Einzelstart bleibt der Startplatz eines nicht gestarteten Fahrers leer.</summary>
    public static TimeOnly GeplanteStartzeit(Rennen r, int index)
    {
        var s = r.Starter[index];
        return r.Startart switch
        {
            Startart.Einzelstart => r.ErsteStartzeit.Add(TimeSpan.FromSeconds((long)index * r.IntervallSekunden)),
            Startart.Massenstart => r.ErsteStartzeit,
            Startart.Handicap => r.ErsteStartzeit.Add(TimeSpan.FromSeconds(s.HandicapSekunden)),
            _ => r.ErsteStartzeit
        };
    }

    public static TimeOnly EffektiveStartzeit(Rennen r, int index) =>
        r.Starter[index].StartzeitKorrigiert ?? GeplanteStartzeit(r, index);

    public static DateTime StartzeitAlsDatum(Rennen r, int index) =>
        r.Datum.ToDateTime(EffektiveStartzeit(r, index));

    /// <summary>Fahrzeit auf ganze Sekunden abgerundet.</summary>
    public static TimeSpan Fahrzeit(DateTime start, DateTime ziel)
    {
        var diff = ziel - start;
        return TimeSpan.FromSeconds(Math.Floor(diff.TotalSeconds));
    }

    public static List<ResultatZeile> Resultate(Rennen r, IReadOnlyDictionary<int, Fahrer> fahrer)
    {
        var zeilen = new List<ResultatZeile>();
        var einlaeufeProNr = r.Zieleinlaeufe
            .Where(z => z.Nr.HasValue)
            .GroupBy(z => z.Nr!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(z => z.Zeit).ToList());

        for (var i = 0; i < r.Starter.Count; i++)
        {
            var s = r.Starter[i];
            var name = fahrer.TryGetValue(s.Nr, out var f) ? f.Name : "(unbekannt)";
            var start = StartzeitAlsDatum(r, i);

            if (s.NichtGestartet)
            {
                zeilen.Add(new ResultatZeile(null, s.Nr, name, start, null, null, "nicht gestartet"));
                continue;
            }

            if (!einlaeufeProNr.TryGetValue(s.Nr, out var einlaeufe))
            {
                zeilen.Add(new ResultatZeile(null, s.Nr, name, start, null, null, "kein Zieleinlauf"));
                continue;
            }

            var ziel = einlaeufe[0].Zeit;
            string? hinweis = einlaeufe.Count > 1 ? $"{einlaeufe.Count} Zieleinläufe erfasst – erster zählt" : null;
            if (ziel <= start)
            {
                hinweis = "Zielzeit vor Startzeit – prüfen";
            }
            zeilen.Add(new ResultatZeile(null, s.Nr, name, start, ziel, Fahrzeit(start, ziel), hinweis));
        }

        // Rangierung: Handicap nach Zieleinlauf (wer zuerst im Ziel ist, gewinnt), sonst nach Fahrzeit.
        var gewertet = zeilen
            .Where(z => z.Fahrzeit.HasValue && z.Fahrzeit.Value > TimeSpan.Zero)
            .OrderBy(z => r.Startart == Startart.Handicap ? z.Zielzeit!.Value.Ticks : z.Fahrzeit!.Value.Ticks)
            .ToList();

        var result = new List<ResultatZeile>();
        int rang = 0;
        long? letzterWert = null;
        for (var i = 0; i < gewertet.Count; i++)
        {
            var z = gewertet[i];
            // Gleiche Zeit (auf die Sekunde) = gleicher Rang
            long wert = r.Startart == Startart.Handicap
                ? (long)Math.Floor((z.Zielzeit!.Value - DateTime.MinValue).TotalSeconds)
                : (long)z.Fahrzeit!.Value.TotalSeconds;
            if (letzterWert != wert)
            {
                rang = i + 1;
                letzterWert = wert;
            }
            result.Add(z with { Rang = rang });
        }

        result.AddRange(zeilen.Where(z => !gewertet.Contains(z)).OrderBy(z => z.Nr));

        // Unbekannte Startnummern im Ziel melden
        var bekannte = r.Starter.Select(s => s.Nr).ToHashSet();
        foreach (var nr in einlaeufeProNr.Keys.Where(n => !bekannte.Contains(n)).OrderBy(n => n))
        {
            var name = fahrer.TryGetValue(nr, out var f) ? f.Name : "(unbekannt)";
            var ziel = einlaeufeProNr[nr][0].Zeit;
            result.Add(new ResultatZeile(null, nr, name, default, ziel, null, "nicht in der Startliste"));
        }

        return result;
    }

    public static string FormatDauer(TimeSpan? t)
    {
        if (t is null) return "";
        var v = t.Value;
        return v.TotalHours >= 1
            ? $"{(int)v.TotalHours}:{v.Minutes:00}:{v.Seconds:00}"
            : $"{v.Minutes}:{v.Seconds:00}";
    }

    /// <summary>Parst "90", "1:30" oder "1:02:03" in Sekunden.</summary>
    public static bool TryParseSekunden(string? text, out int sekunden)
    {
        sekunden = 0;
        if (string.IsNullOrWhiteSpace(text)) return true;
        var teile = text.Trim().Split(':');
        if (teile.Length > 3) return false;
        int total = 0;
        foreach (var t in teile)
        {
            if (!int.TryParse(t, out var n) || n < 0) return false;
            total = total * 60 + n;
        }
        sekunden = total;
        return true;
    }
}
