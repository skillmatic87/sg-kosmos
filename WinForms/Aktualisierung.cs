using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Rezeptbuch;

internal record DateiInfo(string Url,long Bytes,string Sha256);
internal record Ausgabe(Version Version,DateiInfo Msi,DateiInfo Portable);
internal record KatalogInfo(Version Version,Version Minimum,DateiInfo Datei,int Anzahl);
internal record Manifest(int Schema,Ausgabe Programm,KatalogInfo Katalog);

internal sealed class Aktualisierung(string basis, HttpClient? client=null)
{
    internal const string Seite="https://skillmatic87.github.io/sg-kosmos/";
    internal const string Repo="https://github.com/skillmatic87/sg-kosmos";
    internal static readonly Version Basis=new(1,0,0);
    internal static readonly Version App=Version.Parse(typeof(Aktualisierung).Assembly.GetName().Version!.ToString(3));
    const int MiB=1024*1024;
    static readonly HttpClient Standard=new(new HttpClientHandler {AllowAutoRedirect=false}) { Timeout=TimeSpan.FromSeconds(30) };
    readonly HttpClient http=client??Standard;
    readonly string ordner=Path.Combine(basis,"Kataloge");
    string Zeiger => Path.Combine(ordner,"aktiv.json");
    string Sicherung => Zeiger+".bak";
    string Archiv(KatalogInfo d)=>Path.Combine(ordner,d.Datei.Sha256.ToLowerInvariant()+".zip");

    static void Pruefe(bool ok)
    {
        if(!ok) throw new InvalidDataException("Die Aktualisierung ist unvollständig, inkompatibel oder beschädigt.");
    }
    static bool Gueltig(Version? v)=>v is {Build:>=0,Revision:-1};
    static bool Datei(DateiInfo? d,long max)=>d!=null && d.Bytes>0 && d.Bytes<=max &&
        Regex.IsMatch(d.Sha256??"",@"\A[0-9a-fA-F]{64}\z");

    internal static void PruefeKatalog(KatalogInfo k)
    {
        Pruefe(Gueltig(k.Version) && Gueltig(k.Minimum) && k.Anzahl is >0 and <=500 && Datei(k.Datei,64*MiB));
        Pruefe(Regex.IsMatch(k.Datei.Url??"",@"\Ahttps://github\.com/skillmatic87/sg-kosmos/releases/download/(?:v|katalog-)[0-9]+\.[0-9]+\.[0-9]+/KOSMOS-Rezepte-"+Regex.Escape(k.Version.ToString())+@"\.zip\z"));
    }
    internal static Manifest Parse(byte[] bytes)
    {
        var m=JsonSerializer.Deserialize<Manifest>(bytes)??throw new InvalidDataException();
        if(m.Schema!=1 || m.Programm==null || m.Katalog==null) throw new InvalidDataException();
        var p=m.Programm;
        string url=$"{Repo}/releases/download/v{p.Version}/KOSMOS-{p.Version}-";
        Pruefe(Gueltig(p.Version) && Datei(p.Msi,512*MiB) && Datei(p.Portable,512*MiB)
            && p.Msi.Url==url+"x64.msi" && p.Portable.Url==url+"Portable.zip");
        PruefeKatalog(m.Katalog);
        return m;
    }

    async Task Hole(string address,Stream dest,long max,CancellationToken cancel)
    {
        var uri=new Uri(address);
        for(int i=0;i<4;i++)
        {
            using var response=await http.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,cancel);
            if((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                if(uri.Host is not "github.com" || response.Headers.Location==null)throw new InvalidDataException();
                uri=new Uri(uri,response.Headers.Location);
                Pruefe(uri.Scheme=="https" && uri.IsDefaultPort && uri.UserInfo=="" &&
                    uri.Host is "release-assets.githubusercontent.com" or "objects.githubusercontent.com");
                continue;
            }
            response.EnsureSuccessStatusCode();
            Pruefe(response.Content.Headers.ContentLength is not long length || length<=max);
            await using var stream=await response.Content.ReadAsStreamAsync(cancel);
            byte[] buffer=new byte[81920];
            int count;
            while((count=await stream.ReadAsync(buffer,cancel))>0)
            {
                Pruefe(dest.Length+count<=max);
                await dest.WriteAsync(buffer.AsMemory(0,count),cancel);
            }
            return;
        }
        throw new InvalidDataException("Zu viele Weiterleitungen.");
    }

    internal async Task<Manifest> Stand(CancellationToken cancel)
    {
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(12));
        using var ms=new MemoryStream();
        await Hole(Seite+"version.json",ms,16384,limit.Token);
        return Parse(ms.ToArray());
    }

    internal static Bestand PruefeArchiv(string path,KatalogInfo k)
    {
        PruefeKatalog(k);
        Pruefe(k.Minimum<=App);
        using var file=File.OpenRead(path);
        Pruefe(file.Length==k.Datei.Bytes && Convert.ToHexString(SHA256.HashData(file)).Equals(k.Datei.Sha256,StringComparison.OrdinalIgnoreCase));
        file.Position=0;
        using var zip=new ZipArchive(file,ZipArchiveMode.Read);
        Pruefe(zip.Entries.Count==k.Anzahl+10);
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var daten=new Dictionary<string,byte[]>();
        long total=0;
        foreach(var e in zip.Entries)
        {
            var name=e.FullName;
            Pruefe(name.Length<=240 && names.Add(name) && !name.Contains('\\') && !name.Contains(':') &&
                name.Split('/').All(t=>t is not ("" or "." or "..")) &&
                (name is "Rezepte.json" or "Suchbilder/index.json" || name.EndsWith(".png",StringComparison.Ordinal)));
            Pruefe(e.Length is >0 and <=8*MiB && (total+=e.Length)<=128*MiB);
            byte[] bytes=new byte[e.Length];
            using var stream=e.Open();
            stream.ReadExactly(bytes);
            Pruefe(stream.ReadByte()==-1);
            daten.Add(name,bytes);
        }
        var result=new Bestand(null,null,daten,k.Version);
        var c=result.Daten;
        Pruefe(c.Rezepte.Count==k.Anzahl && c.Symbole.Count is >0 and <=1024);
        long pixel=0;
        void Grafik(string id,int size=0)
        {
            var data=daten[id];
            Pruefe(data.Length>=33 && data.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})
                && data.AsSpan(12,4).SequenceEqual("IHDR"u8));
            var w=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(16));
            var h=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(20));
            Pruefe(w is >0 and <=8192 && h is >0 and <=8192 && w*h<=16_000_000 && (pixel+=w*h)<=180_000_000);
            if(size!=0)Pruefe(w==size*12 && h==size*((c.Symbole.Count+11)/12));
            using var img=result.Bild(id);
            Pruefe(img!=null && img.Width==w && img.Height==h);
        }
        foreach(int size in new[]{20,26,32,40,48,80,100,120})Grafik($"Suchbilder/symbole-{size}.png",size);
        foreach(var r in c.Rezepte.Values)
        {
            Pruefe(r.Id.StartsWith("Vorlagen/") || r.Id.StartsWith("Entwuerfe/"));
            Grafik(r.Id);
        }
        return result;
    }

    internal Bestand Lokal()
    {
        if(!File.Exists(Zeiger) && !File.Exists(Sicherung))return Bestand.Laden(null);
        foreach(var path in new[]{Zeiger,Sicherung})
        {
            try
            {
                var k=JsonSerializer.Deserialize<KatalogInfo>(File.ReadAllBytes(path))??throw new InvalidDataException();
                PruefeKatalog(k);
                if(k.Version<=Basis)return Bestand.Laden(null);
                return PruefeArchiv(Archiv(k),k);
            }
            catch(Exception e) when(e is not OutOfMemoryException) { /* Den vorherigen Stand versuchen. */ }
        }
        throw new InvalidDataException("Keine intakte lokale Katalogaktualisierung verfügbar.");
    }

    internal async Task<Bestand> Laden(KatalogInfo k,CancellationToken cancel)
    {
        PruefeKatalog(k);
        Pruefe(k.Minimum<=App && k.Version>Basis);
        Directory.CreateDirectory(ordner);
        var temp=Path.Combine(ordner,Guid.NewGuid()+".tmp");
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromMinutes(3));
        try
        {
            await using(var stream=File.Create(temp))
                await Hole(k.Datei.Url,stream,k.Datei.Bytes,limit.Token);
            var result=await Task.Run(()=>PruefeArchiv(temp,k),limit.Token);
            limit.Token.ThrowIfCancellationRequested();
            File.Move(temp,Archiv(k),true);
            await File.WriteAllBytesAsync(temp,JsonSerializer.SerializeToUtf8Bytes(k),limit.Token);
            if(File.Exists(Zeiger))File.Replace(temp,Zeiger,Sicherung);
            else File.Move(temp,Zeiger);
            return result;
        }
        finally { if(File.Exists(temp))File.Delete(temp); }
    }
}
