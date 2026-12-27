using System.IO.Compression;
using System.Text.Json;

namespace Rezeptbuch;

internal sealed class Bestand
{
    public readonly Katalog Daten;
    public readonly string? Pfad;
    readonly Dictionary<string,byte[]> intern;
    readonly Dictionary<string,Bitmap> atlas = [];
    static readonly Lazy<Dictionary<string,byte[]>> archiv=new(()=>
    {
        using var zip=new ZipArchive(typeof(Bestand).Assembly.GetManifestResourceStream("Katalog.zip")!);
        return zip.Entries.ToDictionary(e=>e.FullName,e=>{
            using var stream=e.Open();
            using var output=new MemoryStream();
            stream.CopyTo(output);
            return output.ToArray();
        });
    });

    Bestand(string? ordner, byte[]? json)
    {
        intern=archiv.Value;
        Pfad=ordner;
        var index=Datei("Suchbilder/index.json") ?? intern["Suchbilder/index.json"];
        Daten=new Katalog(json ?? intern["Rezepte.json"],index);
    }

    public static Bestand Laden(string? ordner) => new(ordner,ordner==null ? null : File.ReadAllBytes(Path.Combine(ordner,"Rezepte.json")));

    byte[]? Datei(string id)
    {
        if(Pfad==null) return null;
        var file=Path.Combine(Pfad,id);
        return File.Exists(file) ? File.ReadAllBytes(file) : null;
    }

    public Bitmap? Bild(string id)
    {
        try
        {
            var bytes=Datei(id) ?? intern.GetValueOrDefault(id);
            if(bytes==null) return null;
            using var ms=new MemoryStream(bytes);
            using var bild=new Bitmap(ms);
            return new Bitmap(bild);
        }
        catch(Exception ex) when(ex is IOException or ArgumentException or UnauthorizedAccessException or OutOfMemoryException) { return null; }
    }

    public Bitmap Symbol(string name, int size)
    {
        var result=new Bitmap(size,size);
        using var g=Graphics.FromImage(result);
        g.Clear(Color.Gray);
        if (!Daten.Symbole.TryGetValue(name,out var pos)) return result;
        int tile=new[] {20,26,32,40,48,80,100,120}.MinBy(s=>Math.Abs(s-size));
        string id=$"Suchbilder/symbole-{tile}.png";
        if (!atlas.TryGetValue(id,out var sheet))
        {
            sheet=Bild(id);
            if(sheet==null) return result;
            atlas.Add(id,sheet);
        }
        g.DrawImage(sheet,new Rectangle(0,0,size,size),new Rectangle(pos%12*tile,pos/12*tile,tile,tile),GraphicsUnit.Pixel);
        return result;
    }
}

internal sealed class Einstellungen
{
    public string? Ordner {get;set;}
    public HashSet<string> Favoriten {get;set;}=[];
    public int Breite {get;set;}
    public int Hoehe {get;set;}
    public int Spalte {get;set;}
    public static string Basis => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SpaceGame-Rezeptbuch");
    static string Datei => Path.Combine(Basis,"Einstellungen.json");
    public static Einstellungen Lesen()
    {
        if(File.Exists(Datei))
        {
            try
            {
                var e=JsonSerializer.Deserialize<Einstellungen>(File.ReadAllBytes(Datei));
                if(e?.Favoriten!=null) return e;
            }
            catch(Exception ex) when(ex is IOException or JsonException or UnauthorizedAccessException) {}
            MessageBox.Show("Einstellungen konnten nicht gelesen werden. Die Standardwerte werden verwendet.");
        }
        string quelle=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"ChatGPT","Space-game");
        var settings=new Einstellungen {Ordner=File.Exists(Path.Combine(quelle,"Rezepte.json"))?quelle:null};
        var fav=Path.Combine(quelle,"Favoriten.json");
        if(File.Exists(fav))
        {
            try { settings.Favoriten=JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllBytes(fav)) ?? []; }
            catch(Exception ex) when(ex is IOException or JsonException or UnauthorizedAccessException)
            { MessageBox.Show("Die bisherigen Favoriten konnten nicht importiert werden."); }
        }
        return settings;
    }
    public void Speichern()
    {
        try
        {
            Directory.CreateDirectory(Basis);
            var temp=Datei+"."+Guid.NewGuid()+".tmp";
            File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(this));
            File.Move(temp,Datei,true);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        { MessageBox.Show("Einstellungen konnten nicht gespeichert werden.\n"+e.Message); }
    }
}
