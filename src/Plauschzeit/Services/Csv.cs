using System.Text;
using Plauschzeit.Models;

namespace Plauschzeit.Services;

public static class Csv
{
    /// <summary>
    /// Liest eine Fahrerliste. Erwartet pro Zeile: Nr;Vorname;Nachname[;Status].
    /// Trennzeichen ; , oder Tab. Eine Kopfzeile wird übersprungen, wenn die erste Spalte keine Zahl ist.
    /// </summary>
    public static (List<Fahrer> Fahrer, List<string> Fehler) LeseFahrer(string text)
    {
        var fahrer = new List<Fahrer>();
        var fehler = new List<string>();
        var zeilen = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        for (var i = 0; i < zeilen.Length; i++)
        {
            var zeile = zeilen[i].Trim();
            if (zeile.Length == 0) continue;

            var trenner = zeile.Contains('\t') ? '\t' : zeile.Contains(';') ? ';' : ',';
            var teile = zeile.Split(trenner).Select(t => t.Trim().Trim('"')).ToArray();

            if (!int.TryParse(teile[0], out var nr))
            {
                if (i == 0) continue; // Kopfzeile
                fehler.Add($"Zeile {i + 1}: '{teile[0]}' ist keine Nummer");
                continue;
            }
            if (teile.Length < 3)
            {
                fehler.Add($"Zeile {i + 1}: zu wenige Spalten");
                continue;
            }

            var aktiv = teile.Length < 4 || !teile[3].StartsWith("inaktiv", StringComparison.OrdinalIgnoreCase);
            fahrer.Add(new Fahrer { Nr = nr, Vorname = teile[1], Nachname = teile[2], Aktiv = aktiv });
        }

        return (fahrer, fehler);
    }

    public static string SchreibeResultate(Rennen r, IEnumerable<ResultatZeile> zeilen)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Rang;Nr;Name;Startzeit;Zielzeit;Fahrzeit;Fahrzeit_Sekunden;Hinweis");
        foreach (var z in zeilen)
        {
            sb.Append(z.Rang?.ToString() ?? "").Append(';')
              .Append(z.Nr).Append(';')
              .Append(Feld(z.Name)).Append(';')
              .Append(z.Startzeit == default ? "" : z.Startzeit.ToString("HH:mm:ss")).Append(';')
              .Append(z.Zielzeit?.ToString("HH:mm:ss") ?? "").Append(';')
              .Append(Zeitberechnung.FormatDauer(z.Fahrzeit)).Append(';')
              .Append(z.Fahrzeit.HasValue ? ((int)z.Fahrzeit.Value.TotalSeconds).ToString() : "").Append(';')
              .Append(Feld(z.Hinweis ?? ""))
              .AppendLine();
        }
        return sb.ToString();
    }

    private static string Feld(string s) =>
        s.Contains(';') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
