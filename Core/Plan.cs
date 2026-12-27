using System.Numerics;
using System.Text;

namespace Rezeptbuch;

public sealed record Schritt(Rezept Rezept, BigInteger Laeufe)
{
    public BigInteger Kosten => Laeufe * Rezept.Credits;
    public BigInteger Dauer => Laeufe * Rezept.Sekunden;
    public Dictionary<string, BigInteger> Einsatz => Rezept.Zutaten.ToDictionary(x=>x.Key,x=>x.Value*Laeufe);
    public Dictionary<string, BigInteger> Ergebnis => Rezept.Produkte.ToDictionary(x=>x.Key,x=>x.Value*Laeufe);
}

public sealed class Plan
{
    public string Ziel { get; }
    public BigInteger Menge { get; }
    public List<Schritt> Schritte { get; } = [];
    public readonly Dictionary<string, BigInteger> Rohstoffe = [], Produziert = [], Verbraucht = [], Rest = [];
    public Dictionary<string, Rezept> Wege { get; } = [];
    public BigInteger Kosten { get; }
    public BigInteger Dauer { get; }

    static Rezept Standard(List<Rezept> wege, bool bord)
    {
        string[] spezial = ["Beschädigte","Wrackteile","Bio-Treibstoff","Metallsplitter einschmelzen","aus Hanf"];
        string bevorzugt = bord ? "Schmelze an Bord" : "Raffinerie CEN";
        return wege.OrderBy(r=>spezial.Any(s=>r.Titel.Contains(s)))
            .ThenBy(r=>r.Ort!="Fabrik CEN" && r.Ort!=bevorzugt).ThenBy(r=>r.Produkte.Count)
            .ThenBy(r=>Format.Norm(r.Titel),Katalog.Ord).ThenBy(r=>r.Ort,Katalog.Ord).ThenBy(r=>r.Id,Katalog.Ord).First();
    }

    // Register the recipe and then its producers. Preserve FIFO ties like graphlib.
    static List<Rezept> Reihenfolge(IEnumerable<Rezept> recipes)
    {
        var sorted = recipes.OrderBy(r=>Format.Norm(r.Titel),Katalog.Ord)
            .ThenBy(r=>r.Ort,Katalog.Ord).ThenBy(r=>r.Id,Katalog.Ord).ToArray();
        Dictionary<Rezept,int> grad = [];
        Dictionary<Rezept,List<Rezept>> folge = [];
        foreach (var r in sorted)
        {
            grad.TryAdd(r,0);
            foreach (var vor in sorted.Where(x=>x.Produkte.Keys.Any(r.Zutaten.ContainsKey)))
            {
                grad.TryAdd(vor,0);
                grad[r]++;
                if (!folge.TryGetValue(vor,out var next)) folge[vor]=next=[];
                next.Add(r);
            }
        }
        Queue<Rezept> bereit = new(grad.Keys.Where(r=>grad[r]==0));
        List<Rezept> result=[];
        while(bereit.TryDequeue(out var r))
        {
            result.Add(r);
            if(folge.TryGetValue(r,out var next))
                foreach(var other in next)
                    if(--grad[other]==0) bereit.Enqueue(other);
        }
        if(result.Count!=sorted.Length) throw new InvalidDataException("Kreis im Herstellungsweg. Bitte anderen Weg wählen.");
        return result;
    }

    public Plan(Katalog katalog, Rezept root, string ziel, BigInteger menge, bool bord=false,
        Dictionary<string,string>? auswahl=null)
    {
        Ziel=ziel;
        Menge=menge;
        Schritt ende=new(root,root.Laeufe(ziel,menge));
        Dictionary<string,Rezept> wege=[];
        HashSet<Rezept> rezepte=[];
        Stack<string> pending=new(root.Zutaten.Keys);
        while(pending.TryPop(out var k))
        {
            if(wege.ContainsKey(k) || !katalog.Quellen.TryGetValue(k,out var optionen)) continue;
            var r=auswahl!=null && auswahl.TryGetValue(k,out var id)
                ? optionen.FirstOrDefault(x=>x.Id==id) ?? throw new InvalidDataException("Unbekannter Weg für "+k)
                : Standard(optionen,bord);
            if(r==root) throw new InvalidDataException("Kreis im Herstellungsweg für "+k);
            wege[k]=r;
            if(rezepte.Add(r)) foreach(var input in r.Zutaten.Keys) pending.Push(input);
        }
        var order=Reihenfolge(rezepte);
        var bedarf=ende.Einsatz;
        Dictionary<Rezept,BigInteger> laeufe=[];
        void Buche(Rezept r,BigInteger n)
        {
            foreach(var (k,v) in r.Zutaten) bedarf[k]=bedarf.GetValueOrDefault(k)+v*n;
            foreach(var (k,v) in r.Produkte) bedarf[k]=bedarf.GetValueOrDefault(k)-v*n;
        }
        // Negative balances are reusable byproducts, including across branches.
        foreach(var r in order.AsEnumerable().Reverse())
        {
            var n=r.Produkte.Where(x=>wege.GetValueOrDefault(x.Key)==r)
                .Select(x=>BigInteger.Max(0,bedarf.GetValueOrDefault(x.Key)+x.Value-1)/x.Value).Max();
            laeufe[r]=n;
            Buche(r,n);
        }
        foreach(var r in order.AsEnumerable().Reverse())
        {
            var trim=BigInteger.Min(laeufe[r],r.Produkte.Min(x=>BigInteger.Max(0,-bedarf[x.Key])/x.Value));
            laeufe[r]-=trim;
            Buche(r,-trim);
        }
        foreach(var (k,n) in bedarf.OrderBy(x=>Format.Norm(x.Key),Katalog.Ord))
            if(n>0)
            {
                if(wege.ContainsKey(k)) throw new InvalidDataException("Fehlendes Zwischenprodukt "+k);
                Rohstoffe[k]=n;
            }
        foreach(var r in order.Where(x=>laeufe[x]>0)) Schritte.Add(new(r,laeufe[r]));
        Schritte.Add(ende);
        var lager=new Dictionary<string,BigInteger>(Rohstoffe);
        foreach(var s in Schritte)
        {
            Kosten+=s.Kosten;
            Dauer+=s.Dauer;
            foreach(var (k,n) in s.Einsatz)
            {
                if(lager.GetValueOrDefault(k)<n) throw new InvalidDataException("Zu wenig "+k+" für "+s.Rezept.Titel);
                lager[k]-=n;
                Verbraucht[k]=Verbraucht.GetValueOrDefault(k)+n;
            }
            foreach(var (k,n) in s.Ergebnis)
            {
                lager[k]=lager.GetValueOrDefault(k)+n;
                Produziert[k]=Produziert.GetValueOrDefault(k)+n;
            }
        }
        lager[ziel]-=menge;
        foreach(var (k,n) in lager.OrderBy(x=>Format.Norm(x.Key),Katalog.Ord))
        {
            if(n!=0) Rest[k]=n;
            if(Verbraucht.ContainsKey(k) && wege.TryGetValue(k,out var r)) Wege[k]=r;
        }
    }

    public (BigInteger Einkauf, string[] Offen, BigInteger? Gesamt) Preise(Dictionary<string,BigInteger> preise)
    {
        var offen=Rohstoffe.Keys.Where(k=>!preise.ContainsKey(k)).ToArray();
        var einkauf=Rohstoffe.Aggregate(BigInteger.Zero,(sum,x)=>sum+x.Value*preise.GetValueOrDefault(x.Key));
        return (einkauf,offen,offen.Length==0 ? Kosten+einkauf : null);
    }

    public string Text(Dictionary<string,BigInteger> preise, HashSet<int> fertig)
    {
        var (einkauf,offen,gesamt)=Preise(preise);
        var text=new StringBuilder().AppendLine($"Produktionsplan für {Menge.Zahl()} × {Ziel}")
            .AppendLine($"Dauer nacheinander   {Dauer.Zeit()}").AppendLine($"Rezeptkosten   {Kosten.Zahl()} Cr")
            .AppendLine($"Erfasste Einkaufskosten   {einkauf.Zahl()} Cr")
            .AppendLine(gesamt.HasValue ? $"Gesamtkosten   {gesamt.Value.Zahl()} Cr" :
                "Gesamtkosten offen – fehlende Preise für "+string.Join(", ",offen))
            .AppendLine().AppendLine("Vor Beginn beschaffen");
        foreach(var (name,n) in Rohstoffe)
        {
            var kosten=preise.TryGetValue(name,out var p) ? $"{p.Zahl()} Cr pro Stück = {(p*n).Zahl()} Cr" : "Preis offen";
            text.AppendLine($"{n.Zahl()} × {name}   ({kosten})");
        }
        text.AppendLine().AppendLine("Vorgangsliste");
        int i=0;
        foreach(var s in Schritte)
        {
            i++;
            text.AppendLine($"[{(fertig.Contains(i)?"x":" ")}] {i}. {s.Laeufe.Zahl()} × {s.Rezept.Titel}  ·  {s.Rezept.Ort}")
                .AppendLine("    Einsatz   "+s.Einsatz.Liste()).AppendLine("    Ergebnis   "+s.Ergebnis.Liste())
                .AppendLine($"    {s.Dauer.Zeit()}  ·  {s.Kosten.Zahl()} Cr");
        }
        return text.AppendLine().AppendLine("Nach Abzug der Zielmenge übrig").Append(Rest.Liste()).ToString();
    }
}
