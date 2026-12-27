using System.Diagnostics;

namespace Rezeptbuch;

internal sealed partial class Rezeptfenster
{
    readonly Aktualisierung updates=new(Einstellungen.Basis);
    readonly CancellationTokenSource ende=new();
    readonly Label updateInfo=Textfeld();
    bool prueft;

    internal static bool Faellig(DateTimeOffset? letzte, DateTimeOffset jetzt)=>
        letzte==null || letzte>jetzt || jetzt-letzte>=TimeSpan.FromDays(1);

    void UpdateMenue(ToolStripMenuItem menu)
    {
        void Status(string text)=>updateInfo.Text=$"KOSMOS {Aktualisierung.App}  ·  {text}";
        Status(settings.Automatisch?"Automatische Prüfung":"Manuelle Prüfung");
        var auto=new ToolStripMenuItem("Automatisch nach Updates suchen")
            {Checked=settings.Automatisch,CheckOnClick=true};
        auto.Click+=(_,_)=>{
            settings.Automatisch=auto.Checked;
            settings.Speichern();
            Status(auto.Checked?"Automatische Prüfung":"Manuelle Prüfung");
        };
        menu.DropDownItems.Add(auto);
        Text+=$"  {Aktualisierung.App}"+(Einstellungen.Portabel?"  ·  Portable":"");
    }

    void Feedback(string art)=>Link(Aktualisierung.Repo+"/issues/new?template="+art+".yml");
    void Link(string url)
    {
        try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Browser konnte nicht geöffnet werden");}
    }

    void Angebot(Ausgabe p)
    {
        using var dlg=new Form{Text="KOSMOS – Aktualisierung verfügbar",Icon=Icon,BackColor=Grau,
            Font=Normal,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
            MinimizeBox=false,MaximizeBox=false,AutoScaleDimensions=new(96,96),AutoScaleMode=AutoScaleMode.Dpi,
            ClientSize=new(460,154)};
        var body=Spalte(37,-1,42);
        body.Padding=new Padding(8);
        var title=Kopf();
        title.Text=$"KOSMOS {p.Version} ist verfügbar";
        body.Controls.Add(title);
        body.Controls.Add(Textfeld($"Installiert   {Aktualisierung.App}   ·   {(Einstellungen.Portabel?"Portable ZIP":"Windows-Installer")}\nDer Download öffnet sich in deinem Browser."));
        var download=Knopf("Herunterladen",()=>{Link((Einstellungen.Portabel?p.Portable:p.Msi).Url);dlg.Close();});
        var changes=Knopf("Änderungen anzeigen",()=>Link(Aktualisierung.Repo+"/releases/tag/v"+p.Version));
        var later=Knopf("Später",dlg.Close);
        dlg.CancelButton=later;
        body.Controls.Add(Leiste(download,changes,later));
        dlg.Controls.Add(body);
        dlg.ShowDialog(this);
    }

    async void Pruefen(bool automatisch,bool nurKatalog=false)
    {
        if(prueft)return;
        prueft=true;
        void Status(string text)=>updateInfo.Text=$"KOSMOS {Aktualisierung.App}  ·  {text}";
        try
        {
            if(nurKatalog && !settings.Online)
            {
                if(MessageBox.Show(this,"Zum Online-Katalog wechseln? Dein bisheriger Ordner bleibt unverändert.",
                    "KOSMOS",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                Neu(null,true);
                if(!settings.Online)return;
            }
            settings.LetztePruefung=DateTimeOffset.UtcNow;
            settings.Speichern();
            Status("Prüfe Updates …");
            var m=await updates.Stand(ende.Token);
            if(IsDisposed || ende.IsCancellationRequested || automatisch && !settings.Automatisch)return;
            bool neuer=m.Programm.Version>Aktualisierung.App;
            if(neuer && !nurKatalog) Angebot(m.Programm);
            string meldung=neuer ? "Programmupdate verfügbar" : "Programm aktuell";
            if(settings.Online && m.Katalog.Version>Quelle.Version)
            {
                if(m.Katalog.Minimum>Aktualisierung.App) meldung="Katalog benötigt KOSMOS "+m.Katalog.Minimum;
                else if(Einstellungen.Schreibschutz) meldung="Katalog schreibgeschützt";
                else
                {
                    Status("Rezeptdaten werden geprüft …");
                    var bestand=await updates.Laden(m.Katalog,ende.Token);
                    if(IsDisposed || ende.IsCancellationRequested || !settings.Online)return;
                    Quelle=bestand;
                    FilterOptionen();
                    Zeige(Sicht);
                    meldung="Katalog "+bestand.Version+" geladen";
                }
            }
            else if(settings.Online)meldung=neuer ? meldung : "Alles aktuell";
            Status(meldung);
            if(!automatisch && (!neuer || nurKatalog))
                MessageBox.Show(this,$"{meldung}\n\n{Quelle.Anzeige}\n{K.Rezepte.Count} Rezeptvarianten","KOSMOS");
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            if(IsDisposed || ende.IsCancellationRequested)return;
            Status("Update nicht verfügbar");
            if(!automatisch)MessageBox.Show(this,"Der aktive Katalog bleibt erhalten.\n\n"+ex.Message,
                "Aktualisierung nicht möglich",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        finally { prueft=false; }
    }
}
