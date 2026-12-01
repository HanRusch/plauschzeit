using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using Plauschzeit.Models;

namespace Plauschzeit.Services;

/// <summary>Hält alle Daten im Speicher und schreibt sie bei jeder Änderung in den localStorage des Geräts.</summary>
public class DatenSpeicher(IJSRuntime js)
{
    private const string Schluessel = "plauschzeit.v1";

    public static readonly JsonSerializerOptions JsonOptionen = new()
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    private bool geladen;

    public AppDaten Daten { get; private set; } = new();

    public event Action? Geaendert;

    public async Task LadenAsync()
    {
        if (geladen) return;
        var json = await js.InvokeAsync<string?>("pz.laden", Schluessel);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                Daten = JsonSerializer.Deserialize<AppDaten>(json, JsonOptionen) ?? new AppDaten();
            }
            catch (JsonException)
            {
                // Beschädigte Daten nicht überschreiben, sondern sichern
                await js.InvokeVoidAsync("pz.speichern", Schluessel + ".defekt." + DateTime.Now.Ticks, json);
                Daten = new AppDaten();
            }
        }
        geladen = true;
        await js.InvokeVoidAsync("pz.persistentAnfragen");
    }

    public async Task SpeichernAsync()
    {
        var json = JsonSerializer.Serialize(Daten, JsonOptionen);
        await js.InvokeVoidAsync("pz.speichern", Schluessel, json);
        Geaendert?.Invoke();
    }

    public async Task AllesLoeschenAsync()
    {
        Daten = new AppDaten();
        await SpeichernAsync();
    }

    public Rennen? FindeRennen(Guid id) => Daten.Rennen.FirstOrDefault(r => r.Id == id);

    public Dictionary<int, Fahrer> FahrerNachNr() =>
        Daten.Fahrer.GroupBy(f => f.Nr).ToDictionary(g => g.Key, g => g.First());

    public string ExportiereAlles() => JsonSerializer.Serialize(Daten, JsonOptionen);

    public async Task ImportiereAllesAsync(string json)
    {
        var neu = JsonSerializer.Deserialize<AppDaten>(json, JsonOptionen)
                  ?? throw new InvalidOperationException("Leere Datei");
        Daten = neu;
        await SpeichernAsync();
    }

    /// <summary>Exportiert ein Rennen inkl. der darin vorkommenden Fahrer, damit ein zweites Gerät es übernehmen kann.</summary>
    public string ExportiereRennen(Rennen r)
    {
        var nummern = r.Starter.Select(s => s.Nr).ToHashSet();
        var paket = new AppDaten
        {
            Fahrer = Daten.Fahrer.Where(f => nummern.Contains(f.Nr)).ToList(),
            Rennen = [r]
        };
        return JsonSerializer.Serialize(paket, JsonOptionen);
    }

    /// <summary>Übernimmt Rennen (und fehlende Fahrer) aus einer Datei. Ein vorhandenes Rennen mit gleicher Id wird ersetzt.</summary>
    public async Task<int> ImportiereRennenAsync(string json)
    {
        var paket = JsonSerializer.Deserialize<AppDaten>(json, JsonOptionen)
                    ?? throw new InvalidOperationException("Leere Datei");
        foreach (var f in paket.Fahrer.Where(f => Daten.Fahrer.All(x => x.Nr != f.Nr)))
        {
            Daten.Fahrer.Add(f);
        }
        foreach (var r in paket.Rennen)
        {
            // Zieleinläufe, die nur auf diesem Gerät erfasst wurden, nicht verlieren
            var bisher = Daten.Rennen.FirstOrDefault(x => x.Id == r.Id);
            if (bisher is not null)
            {
                var ids = r.Zieleinlaeufe.Select(z => z.Id).ToHashSet();
                r.Zieleinlaeufe.AddRange(bisher.Zieleinlaeufe.Where(z => !ids.Contains(z.Id)));
                Daten.Rennen.Remove(bisher);
            }
            Daten.Rennen.Add(r);
        }
        await SpeichernAsync();
        return paket.Rennen.Count;
    }
}
