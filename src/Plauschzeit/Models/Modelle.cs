namespace Plauschzeit.Models;

public enum Startart
{
    Einzelstart,
    Massenstart,
    Handicap
}

public class Fahrer
{
    public int Nr { get; set; }
    public string Vorname { get; set; } = "";
    public string Nachname { get; set; } = "";
    public bool Aktiv { get; set; } = true;

    public string Name => $"{Vorname} {Nachname}".Trim();
}

public class Rennen
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Plauschzeitfahren";
    public DateOnly Datum { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string Strecke { get; set; } = "";
    public Startart Startart { get; set; } = Startart.Einzelstart;
    public TimeOnly ErsteStartzeit { get; set; } = new(18, 30, 0);
    public int IntervallSekunden { get; set; } = 60;
    public List<StartEintrag> Starter { get; set; } = new();
    public List<Zieleinlauf> Zieleinlaeufe { get; set; } = new();
}

public class StartEintrag
{
    public int Nr { get; set; }

    /// <summary>Nur bei Handicap: Startversatz in Sekunden nach der ersten Startzeit.</summary>
    public int HandicapSekunden { get; set; }

    /// <summary>Gesetzt, wenn der Fahrer nicht zur geplanten Zeit gestartet ist.</summary>
    public TimeOnly? StartzeitKorrigiert { get; set; }

    public bool NichtGestartet { get; set; }
}

public class Zieleinlauf
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Zeit { get; set; }
    public int? Nr { get; set; }
}

public class AppDaten
{
    public int Version { get; set; } = 1;
    public List<Fahrer> Fahrer { get; set; } = new();
    public List<Rennen> Rennen { get; set; } = new();
}
