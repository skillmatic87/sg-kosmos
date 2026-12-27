using Rezeptbuch;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using static Program;

internal static class UpdateTests
{
    sealed class Antwort(Func<HttpRequestMessage,HttpResponseMessage> antwort) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            return Task.FromResult(antwort(req));
        }
    }

    static async Task Abweisen(Func<Task> test,string name)
    {
        try { await test(); }
        catch(Exception ex) when(ex is InvalidDataException or IOException or OperationCanceledException or HttpRequestException or UnauthorizedAccessException) { return; }
        throw new Exception("Abweisung fehlt: "+name);
    }

    public static async Task Start()
    {
        string root=Directory.CreateTempSubdirectory("KOSMOS-Tests-").FullName;
        try
        {
            var bytes=await File.ReadAllBytesAsync("WinForms/Katalog.zip");
            var d=new DateiInfo(Aktualisierung.Repo+"/releases/download/v1.1.0/KOSMOS-Rezepte-1.0.1.zip",
                bytes.Length,Convert.ToHexString(SHA256.HashData(bytes)));
            var k=new KatalogInfo(new(1,0,1),new(1,1,0),d,118);
            var app=Aktualisierung.Repo+"/releases/download/v1.1.0/KOSMOS-1.1.0-";
            var m=new Manifest(1,new(new(1,1,0),d with{Url=app+"x64.msi"},d with{Url=app+"Portable.zip"}),k);
            byte[] payload=bytes;
            using var client=new HttpClient(new Antwort(r=>new(HttpStatusCode.OK){
                Content=new ByteArrayContent(r.RequestUri!.Host=="skillmatic87.github.io"?JsonSerializer.SerializeToUtf8Bytes(m):payload)}));
            var u=new Aktualisierung(root,client);
            Check(await u.Stand(default)==m,"Manifest");
            Check(Rezeptfenster.Faellig(null,DateTimeOffset.UtcNow) &&
                !Rezeptfenster.Faellig(DateTimeOffset.UtcNow.AddHours(-23),DateTimeOffset.UtcNow),"Prüfrhythmus");
            var alt=JsonSerializer.Deserialize<Einstellungen>("""{"Ordner":"Sammler","Favoriten":["a"]}""")!;
            Check(!alt.Online && alt.Favoriten.Contains("a") && alt.Automatisch,"Migration");
            Check(Einstellungen.Profil("USB","lokal",true)==Path.Combine("USB","Daten") &&
                  Einstellungen.Profil("USB","lokal",false)!=Einstellungen.Profil("USB","lokal",true),"Getrennte Profile");
            Check(u.Lokal().Version==Aktualisierung.Basis,"Offline");
            Check((await u.Laden(k,default)).Daten.Rezepte.Count==118 && u.Lokal().Version==k.Version,"Aktivierbarer Katalog");
            await Abweisen(()=>u.Laden(k with{Minimum=new(99,0,0)},default),"Mindestversion");
            await Abweisen(()=>u.Laden(k with{Datei=d with{Url="https://example.org/a"}},default),"Fremdhost");
            await Abweisen(()=>u.Laden(k with{Datei=d with{Bytes=70_000_000}},default),"Größenlimit");
            await Abweisen(()=>u.Laden(k with{Datei=d with{Sha256=new string('a',64)}},default),"SHA-256");
            await Abweisen(()=>u.Laden(k,new CancellationToken(true)),"Abbruch");
            payload=bytes[..5000];
            await Abweisen(()=>u.Laden(k,default),"Unvollständige Übertragung");
            using(var output=new MemoryStream())
            {
                output.Write(bytes);
                using(var zip=new ZipArchive(output,ZipArchiveMode.Update,true))
                {
                    var path="Vorlagen/221357.png";
                    zip.GetEntry(path)!.Delete();
                    using var file=zip.CreateEntry(path).Open();
                    file.Write(new byte[50]);
                }
                payload=output.ToArray();
            }
            var invalid=d with{Bytes=payload.Length,Sha256=Convert.ToHexString(SHA256.HashData(payload))};
            await Abweisen(()=>u.Laden(k with{Datei=invalid},default),"Beschädigtes PNG");
            Check(u.Lokal().Version==k.Version,"Alter Katalog nach Abbruch");
            payload=bytes;
            var k2=k with{Version=new(1,0,2),Datei=d with{Url=d.Url.Replace("Rezepte-1.0.1","Rezepte-1.0.2")}};
            await u.Laden(k2,default);
            File.WriteAllText(Path.Combine(root,"Kataloge","aktiv.json"),"!");
            Check(u.Lokal().Version==k.Version,"Rückfall auf Sicherung");
            var nichtBeschreibbar=Path.Combine(root,"datei");
            File.WriteAllText(nichtBeschreibbar,"unverändert");
            await Abweisen(()=>new Aktualisierung(nichtBeschreibbar,client).Laden(k,default),"Profil nicht beschreibbar");
            Check(File.ReadAllText(nichtBeschreibbar)=="unverändert","Kein Überschreiben");
            Console.WriteLine("Update-, Archiv-, Profil- und Wiederherstellungstests bestanden.");
        }
        finally { Directory.Delete(root,true); }
    }
}
