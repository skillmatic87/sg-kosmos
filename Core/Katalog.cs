using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Rezeptbuch;

public static class Format
{
    public const int Limit = 999_999_999;
    public const string Alle = "Alle";
    public static string Zahl(this BigInteger value) => value.ToString("N0", CultureInfo.GetCultureInfo("de-DE"));
    public static string Zeit(this BigInteger s) => string.Join(" ", new[] {
        s / 3600 > 0 ? (s / 3600).Zahl() + " Std." : null,
        s / 60 % 60 > 0 ? (s / 60 % 60).Zahl() + " Min." : null,
        s % 60 > 0 || s == 0 ? (s % 60).Zahl() + " Sek." : null
    }.Where(x => x != null));
    public static string Liste(this Dictionary<string, BigInteger> items) => items.Count == 0 ? "–" :
        string.Join(", ",items.Select(x => $"{x.Value.Zahl()} × {x.Key}"));
    public static string Norm(string text) => string.Join(" ", Regex.Matches(
        text.ToLowerInvariant().Replace("ß","ss").Normalize(NormalizationForm.FormKC)
            .Replace("ä","ae").Replace("ö","oe").Replace("ü","ue"), @"[\p{L}\p{N}_]+").Select(x => x.Value));
}

public sealed record Rezept(string Id, string Titel, string Ort, string Kategorie, int Sekunden, int Ausbeute,
    BigInteger Credits, Dictionary<string,BigInteger> Zutaten, Dictionary<string,BigInteger> Produkte)
{
    public BigInteger Laeufe(string ziel, BigInteger menge)
    {
        if (menge <= 0 || !Produkte.TryGetValue(ziel,out var n)) throw new ArgumentException("Ziel oder Menge ungültig.");
        return (menge + n - 1) / n;
    }
    public string Anzeige => Titel + "  ·  " + Ort;
}

public sealed class Katalog
{
    public readonly Dictionary<string, Rezept> Rezepte = [];
    public readonly Dictionary<string, List<Rezept>> Quellen = [], Verwendung = [];
    public readonly Dictionary<string, int> Symbole = [];
    public readonly List<Rezept> Sortiert;
    private readonly Dictionary<string,(string Direkt,string Extra)> index = [];
    public static readonly StringComparer Ord = StringComparer.Ordinal;

    public Katalog(byte[] json, byte[]? bilder)
    {
        var kategorien = new Dictionary<string,string>();
        if (bilder is not null)
        {
            using var icons = JsonDocument.Parse(bilder);
            foreach (var item in icons.RootElement.GetProperty("items").EnumerateArray())
                Symbole.Add(item.GetString()!, Symbole.Count);
            foreach (var k in icons.RootElement.GetProperty("kategorien").EnumerateObject())
                kategorien.Add(k.Name,k.Value.GetString()!);
        }
        using var data = JsonDocument.Parse(json.AsMemory(json.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? 3 : 0));
        foreach (var row in data.RootElement.EnumerateArray())
        {
            string Text(string name) => Pflicht(row.GetProperty(name).GetString());
            int Positiv(string name) => row.GetProperty(name).GetInt32() is int n && n>=0 ? n :
                throw new InvalidDataException(name);
            var id = Text("bild").Replace('\\','/');
            if (id.StartsWith('/') || id.Contains(':') || id.Split('/').Any(s=>s is "" or "." or "..")
                || !id.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Bildpfad ungültig.");
            var titel = Text("rezept");
            var r = new Rezept(id,titel,Text("ort"),kategorien.GetValueOrDefault(titel,"Weitere"),
                Positiv("dauer_s"),Positiv("ausbeute_prozent"),Positiv("credits"),
                Paare(row.GetProperty("zutaten")),Paare(row.GetProperty("produkte")));
            if (r.Produkte.Count == 0 || !Rezepte.TryAdd(id,r))
                throw new InvalidDataException("Fehlendes Produkt oder doppelter Bildpfad bei " + titel);
            foreach (var (map,items) in new[]{(Quellen,r.Produkte),(Verwendung,r.Zutaten)})
                foreach(var k in items.Keys)
                {
                    if(!map.TryGetValue(k,out var list)) map[k] = list = [];
                    list.Add(r);
                }
            index[id] = (Format.Norm(titel+" "+string.Join(" ",r.Produkte.Keys)),
                Format.Norm(string.Join(" ",r.Zutaten.Keys)+" "+r.Ort+" "+r.Kategorie));
        }
        if (Rezepte.Count == 0) throw new InvalidDataException("Leerer Katalog.");
        Sortiert = Rezepte.Values.OrderBy(r=>Format.Norm(r.Titel),Ord).ThenBy(r=>r.Ort,Ord).ToList();
    }

    static string Pflicht(string? text) => !string.IsNullOrWhiteSpace(text) ? text : throw new InvalidDataException("Name fehlt.");
    static Dictionary<string,BigInteger> Paare(JsonElement array)
    {
        Dictionary<string,BigInteger> result = [];
        foreach (var pair in array.EnumerateArray())
            if (pair.GetArrayLength()!=2 || !pair[1].TryGetInt64(out long n) || n<=0 ||
                !result.TryAdd(Pflicht(pair[0].GetString()),n))
                throw new InvalidDataException("Material oder Menge ungültig.");
        return result;
    }

    public static string Ziel(Rezept r,string suche)
    {
        if(r.Produkte.Count==1) return r.Produkte.Keys.First();
        var q = Format.Norm(suche);
        var treffer = r.Produkte.Keys.Where(k=>Format.Norm(k).Contains(q)).ToList();
        return treffer.Count==1 ? treffer[0] : "";
    }

    public List<Rezept> Suche(string query, string kategorie, string ort, HashSet<string>? favoriten)
    {
        var tokens = Format.Norm(query).Split(' ',StringSplitOptions.RemoveEmptyEntries);
        List<Rezept> treffer = [], weitere = [];
        foreach (var r in Sortiert)
        {
            if ((kategorie!=Format.Alle && kategorie!=r.Kategorie) || (ort!=Format.Alle && ort!=r.Ort)
                || (favoriten!=null && !favoriten.Contains(r.Id))) continue;
            var (name,extra)=index[r.Id];
            if (tokens.All(t=>name.Contains(t))) treffer.Add(r);
            else if (tokens.All(t=>name.Contains(t)||extra.Contains(t))) weitere.Add(r);
        }
        treffer.AddRange(weitere);
        return treffer;
    }
}
