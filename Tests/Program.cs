using Rezeptbuch;
using System.Numerics;
using System.Text.Json;

internal static class Program
{
    internal static void Check(bool success, string message)
    {
        if(!success) throw new Exception(message);
    }

    [STAThread]
    static void Main(string[] args)
    {
        if(args.Contains("--paket") || args.Contains("--online"))
        {
            var m=Aktualisierung.Parse(File.ReadAllBytes("docs/version.json"));
            if(args.Contains("--online"))
            {
                var server=new Aktualisierung(Path.GetTempPath()).Stand(default).GetAwaiter().GetResult();
                Check(server==m,"Öffentliches Manifest stimmt nicht mit dem Release überein");
            }
            var pfad=Path.Combine("Release",Path.GetFileName(m.Katalog.Datei.Url));
            var daten=Aktualisierung.PruefeArchiv(pfad,m.Katalog);
            Console.WriteLine($"KOSMOS {m.Programm.Version}, Katalog {daten.Version}, {daten.Daten.Rezepte.Count} Varianten geprüft.");
            return;
        }
        var source=Bestand.Laden(null);
        var c=source.Daten;
        Check(c.Rezepte.Count>=118 && c.Rezepte.Values.All(r=>source.Bild(r.Id)!=null),"Katalogbilder");
        Check(c.Suche("Fracht II","Alle","Alle",null)[0].Titel=="Frachtraumerweiterung II bauen","Suche");
        Check(c.Suche("Duesen","Alle","Alle",null)[0].Titel=="Düsen gießen","Suche Umlaut");
        Check(c.Suche("CO/O2","Alle","Alle",null).Count>0,"Tiefstellung");
        using var all=JsonDocument.Parse(File.ReadAllBytes("Tests/Vergleich.json"));
        int i=0;
        foreach(var v in all.RootElement.EnumerateArray())
        {
            i++;
            string Read(string k)=>v.GetProperty(k).GetString()!;
            var plan=new Plan(c,c.Rezepte[Read("root")],Read("target"),v.GetProperty("amount").GetInt32(),
                v.GetProperty("board").GetBoolean(),v.GetProperty("choices").Deserialize<Dictionary<string,string>>());
            void Assert(bool b,string k)=>Check(b,$"Fall {i}, {plan.Ziel} × {plan.Menge} – {k}");
            void Map(string name,Dictionary<string, BigInteger> map)
            {
                var wanted=v.GetProperty(name);
                Assert(wanted.EnumerateObject().Count()==map.Count &&
                    wanted.EnumerateObject().All(x=>map.TryGetValue(x.Name,out var n) && n==x.Value.GetInt64()),name);
            }
            Map("made",plan.Produziert);
            Map("used",plan.Verbraucht);
            Map("raw",plan.Rohstoffe);
            Map("remaining",plan.Rest);
            Assert(v.GetProperty("steps").EnumerateArray().Select(s=>(s[0].GetString()!,(BigInteger)s[1].GetInt64()))
                .SequenceEqual(plan.Schritte.Select(s=>(s.Rezept.Id,s.Laeufe))),"Schritte");
            var sources=v.GetProperty("sources");
            Assert(sources.EnumerateObject().Count()==plan.Wege.Count &&
                sources.EnumerateObject().All(x=>plan.Wege[x.Name].Id==x.Value.GetString()),"Quellen");
            Assert(v.GetProperty("credits").GetInt64()==plan.Kosten && v.GetProperty("seconds").GetInt64()==plan.Dauer,"Kosten/Zeit");
        }
        Console.WriteLine($"{i} Produktionspläne stimmen mit der Python-Referenz überein.");
        var root=c.Rezepte["Vorlagen/221357.png"];
        var ziel=root.Produkte.Keys.First();
        var p=new Plan(c,root,ziel,1);
        Check(p.Kosten==39764 && p.Dauer==900 && p.Rest["Leiterkabel"]==42,"Fracht");
        var b=new Plan(c,root,ziel,1,true);
        Check(b.Kosten==31800 && b.Dauer==1980,"Bord");
        Check(p.Preise([]).Gesamt is null && p.Preise(new() {["Großes Schrottteil"]=3,["Silikatgestein"]=0}).Gesamt==40064,"Preise");
        Check(p.Text([], [2]).Contains("[x] 2."),"Erledigt");
        var gross=new Plan(c,root,ziel,Format.Limit);
        Check(gross.Preise(gross.Rohstoffe.ToDictionary(x=>x.Key,x=>(BigInteger)999999999999)).Gesamt>long.MaxValue,"Zahlenbereich");
        var loop=root with {Id="Test/Kreis.png",Zutaten=new() { [ziel]=1 }};
        c.Quellen[ziel].Add(loop);
        try { new Plan(c,loop,ziel,1,false,new(){[ziel]=loop.Id}); throw new Exception("Kreis fehlt"); }
        catch(InvalidDataException) {}
        c.Quellen[ziel].Remove(loop);
        UpdateTests.Start().GetAwaiter().GetResult();
        if(args.Contains("--fenster")) Fenstertests.Start();
    }
}
