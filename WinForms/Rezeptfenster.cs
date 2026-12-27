using System.Numerics;

namespace Rezeptbuch;

internal record Ansicht(string Id="",string Ziel="",BigInteger Anzahl=default,string Suche="",
    string Kategorie=Format.Alle,string Ort=Format.Alle,bool Favoriten=false,int Seite=0);

internal sealed partial class Rezeptfenster : Klassisch
{
    internal Bestand Quelle;
    Katalog K=>Quelle.Daten;
    readonly Einstellungen settings;
    internal Ansicht Sicht=new();
    readonly Stack<Ansicht> zurueck=[],vor=[];
    bool laden;
    internal readonly TextBox suche=new(){Dock=DockStyle.Fill}, menge=new(){Dock=DockStyle.Fill};
    readonly ComboBox kat=Wahl(),ort=Wahl(),ziel=Wahl();
    readonly CheckBox nurFav=new(){Text="Nur Favoriten",Dock=DockStyle.Fill};
    internal readonly Tabelle liste=new(20,("Rezept",-136));
    internal readonly Tabelle[] tabellen=[
        new(32,("Material",-130),("Pro Lauf",83),("Gesamt",95),("Herstellung",139)),
        new(32,("Produkt",-130),("Pro Lauf",83),("Gesamt",95),("Typ",139)),
        new(32,("Rezept",-155),("Ort",135),("Läufe",65),("Dauer",118),("Credits",87)),
        new(32,("Rezept",-150),("Ort",160),("Bedarf pro Lauf",143))];
    readonly TabControl tabs=new(){Dock=DockStyle.Fill};
    readonly Label titel=Kopf(),info=Textfeld(),status=Textfeld(),treffer=Textfeld(),gesamt=Textfeld();
    readonly Label[] details=[Textfeld("",true),Textfeld("",true),Textfeld("",true),Textfeld("",true)];
    readonly Label[] zahlen;
    readonly PictureBox bild=new(){Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BorderStyle=BorderStyle.Fixed3D};
    readonly Button back,next,fav,plan,aktion,original;
    readonly SplitContainer split=new(){Dock=DockStyle.Fill,SplitterWidth=6,Size=new(1100,600),SplitterDistance=345};
    static readonly string[] Seiten=["Zutaten","Produkte","Herstellungswege","Verwendet in"];
    Rezept? Aktiv=>K.Rezepte.GetValueOrDefault(Sicht.Id);
    new int Seite=>Math.Max(0,tabs.SelectedIndex);

    public Rezeptfenster(Bestand quelle,Einstellungen einstellungen,string meldung="") : base("Rezeptbuch",1180,775)
    {
        Quelle=quelle;
        settings=einstellungen;
        SuspendLayout();
        var menu=new MenuStrip {Dock=DockStyle.Fill,BackColor=Grau,Font=Normal,Renderer=new ToolStripSystemRenderer()};
        void Menue(string name,params (string Name,Keys Taste,Action Aktion)[] items)
        {
            var top=new ToolStripMenuItem(name);
            foreach(var (label,key,action) in items)
                top.DropDownItems.Add(new ToolStripMenuItem(label,null,(_,_)=>action()){ShortcutKeys=key});
            menu.Items.Add(top);
        }
        Menue("&Datei",("Rezeptordner auswählen …",Keys.None,Ordner),
            ("Online-Katalog verwenden",Keys.None,()=>{Neu(null,true);if(settings.Online)Pruefen(false,true);}),
            ("Mitgelieferten Katalog verwenden",Keys.None,()=>Neu(null)),("Aktualisieren",Keys.F5,NeuLaden),
            ("Originalbild anzeigen",Keys.None,Bild),("Beenden",Keys.None,Close));
        Menue("&Ansicht",("Suche",Keys.Control|Keys.F,()=>{suche.Focus();suche.SelectAll();}),
            ("Alle anzeigen",Keys.None,Reset),("Zurück",Keys.Alt|Keys.Left,()=>Reise(false)),("Vor",Keys.Alt|Keys.Right,()=>Reise(true)));
        Menue("F&avoriten",("Favorit umschalten",Keys.Control|Keys.D,Favorit),
            ("Nur Favoriten",Keys.None,()=>Zeige(Sicht with{Favoriten=true,Suche="",Kategorie=Format.Alle,Ort=Format.Alle})));
        Menue("&Extras",("Produktionsplan",Keys.Control|Keys.P,Produktionsplan),
            (Seiten[0],Keys.None,()=>tabs.SelectedIndex=0),(Seiten[1],Keys.None,()=>tabs.SelectedIndex=1),
            (Seiten[2],Keys.None,()=>tabs.SelectedIndex=2),(Seiten[3],Keys.None,()=>tabs.SelectedIndex=3));
        Menue("&Hilfe",("Bedienung",Keys.F1,Hilfe),("Nach Updates suchen",Keys.None,()=>Pruefen(false)),
            ("Rezeptdatenbank aktualisieren",Keys.None,()=>Pruefen(false,true)),
            ("Projektwebsite besuchen",Keys.None,()=>Link(Aktualisierung.Seite)),
            ("Fehler melden …",Keys.None,()=>Feedback("fehler")),
            ("Verbesserung vorschlagen …",Keys.None,()=>Feedback("vorschlag")),("Über KOSMOS",Keys.None,()=>
            MessageBox.Show(this,$"KOSMOS   {Aktualisierung.App}  ·  {(Einstellungen.Portabel?"Portable":"Windows x64")}\nKoordiniertes Organisationssystem für Materialwirtschaft und operative Steuerung\n\nSpaceGame – Rezeptbuch und Produktionsplaner\n{K.Rezepte.Count} Varianten\n{Quelle.Anzeige}\n{updateInfo.Text}","Über KOSMOS")));
        UpdateMenue((ToolStripMenuItem)menu.Items[3]);
        MainMenuStrip=menu;
        var main=Spalte(26,38,-1,28);
        Controls.Add(main);
        main.Controls.Add(menu);
        back=Knopf("◀  Zurück",()=>Reise(false));
        next=Knopf("Vor  ▶",()=>Reise(true));
        fav=Knopf("★  Favorit",Favorit);
        plan=Knopf("Produktionsplan",Produktionsplan);
        plan.Font=Fett;
        plan.ForeColor=Blau;
        var bar=Leiste(back,next,Knopf("Aktualisieren",NeuLaden),Knopf("Alle anzeigen",Reset),fav,plan,
            Knopf("Feedback",()=>Link(Aktualisierung.Repo+"/issues/new/choose")));
        bar.BorderStyle=BorderStyle.Fixed3D;
        main.Controls.Add(bar);
        main.Controls.Add(split);
        var left=Spalte(157,-1);
        split.Panel1.Controls.Add(left);
        var filter=Spalte(33,31,31,-1);
        var suchZeile=Zeile(-1,37);
        suchZeile.Controls.Add(suche);
        suchZeile.Controls.Add(Knopf("×",()=>suche.Clear()));
        filter.Controls.Add(suchZeile);
        foreach(var (name,wahl) in new[]{("Kategorie",kat),("Ort",ort)})
        {
            var row=Zeile(88,-1);
            row.Controls.Add(Textfeld(name)); row.Controls.Add(wahl); filter.Controls.Add(row);
            wahl.SelectedIndexChanged+=(_,_)=>Filtern();
        }
        filter.Controls.Add(nurFav);
        left.Controls.Add(Gruppe("Suche und Filter",filter));
        left.Controls.Add(liste);
        var right=Spalte(36,96,116,-1,42,36);
        split.Panel2.Controls.Add(right);
        right.Controls.Add(titel);
        var meta=Zeile(95,-1);
        meta.Controls.Add(bild);
        var fields=Spalte(-1,-1,-1,-1);
        string[] labels=["Kategorie","Herstellung","Pro Durchgang","Ausbeute"];
        for(int i=0;i<4;i++)
        {
            var row=Zeile(128,-1);
            row.Controls.Add(Textfeld(labels[i]));row.Controls.Add(details[i]);fields.Controls.Add(row);
        }
        meta.Controls.Add(fields);right.Controls.Add(meta);
        var calc=Spalte(32,-1);
        var line=Zeile(90,-1,76,120);
        line.Controls.Add(Textfeld("Zielprodukt"));line.Controls.Add(ziel);
        line.Controls.Add(Textfeld("Stückzahl"));line.Controls.Add(Stueckzahl(menge));
        calc.Controls.Add(line);
        calc.Controls.Add(Werte(["Durchgänge","Dauer gesamt","Kosten gesamt","Überschuss"],out zahlen));
        right.Controls.Add(Gruppe("Mengenrechner für diesen Schritt",calc));
        for(int i=0;i<4;i++)
        {
            var grid=tabellen[i];
            Klassisch.Seite(tabs,Seiten[i],grid);
            grid.SelectionChanged+=(_,_)=>Beschreibe();
            grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0) Oeffnen();};
            grid.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Oeffnen();}};
        }
        right.Controls.Add(tabs);right.Controls.Add(info);
        aktion=Knopf("Rezept öffnen",Oeffnen);
        original=Knopf("Originalbild anzeigen",Bild);
        var actions=Zeile(-1,182);
        actions.Controls.Add(Leiste(aktion));actions.Controls.Add(Leiste(original));right.Controls.Add(actions);
        var footer=Zeile(-1,106,168,260);
        foreach(var l in new[]{status,treffer,gesamt,updateInfo}) {l.BorderStyle=BorderStyle.Fixed3D;footer.Controls.Add(l);}
        main.Controls.Add(footer);
        suche.TextChanged+=(_,_)=>Filtern();
        suche.KeyDown+=(_,e)=>{
            if(e.KeyCode is Keys.Enter or Keys.Down && liste.Rows.Count>0)
            { e.SuppressKeyPress=true;liste.Focus();Waehle((Rezept)liste.Rows[0].Tag!); }
            if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Reset();}
        };
        nurFav.CheckedChanged+=(_,_)=>Filtern();
        liste.CellClick+=(_,e)=>{if(!laden && e.RowIndex>=0) Waehle((Rezept)liste.Rows[e.RowIndex].Tag!);};
        liste.KeyUp+=(_,e)=>{if((e.KeyCode is Keys.Up or Keys.Down or Keys.PageDown or Keys.PageUp or Keys.Home or Keys.End)
            && liste.Auswahl is Rezept r) Waehle(r);};
        liste.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter && liste.Auswahl is Rezept r){e.SuppressKeyPress=true;Waehle(r);}};
        tabs.SelectedIndexChanged+=(_,_)=>{if(!laden){Sicht=Sicht with{Seite=Seite};Beschreibe();}};
        menge.TextChanged+=(_,_)=>{if(!laden) Tabellen();};
        ziel.SelectionChangeCommitted+=(_,_)=>{if(ziel.SelectedIndex>=0) Gehe(Sicht with{Ziel=(string)ziel.SelectedItem!,Anzahl=1});};
        FormClosing+=(_,_)=>{
            if(WindowState==FormWindowState.Normal)
            {
                settings.Breite=ClientSize.Width*96/DeviceDpi;
                settings.Hoehe=ClientSize.Height*96/DeviceDpi;
                settings.Spalte=split.SplitterDistance*96/DeviceDpi;
            }
            settings.Speichern();
        };
        if(settings.Breite>=900 && settings.Hoehe>=580) ClientSize=new(settings.Breite,settings.Hoehe);
        var first=K.Rezepte.Values.First();
        FilterOptionen();
        Zeige(new(first.Id,Katalog.Ziel(first,""),1));
        ResumeLayout(true);
        split.Panel1MinSize=244; split.Panel2MinSize=570;
        if(settings.Spalte>0) split.SplitterDistance=Math.Clamp(settings.Spalte*DeviceDpi/96,split.Panel1MinSize,Math.Max(split.Panel1MinSize,split.Width-split.Panel2MinSize-8));
        if(meldung!="")status.Text=meldung;
        Shown+=(_,_)=>{suche.Focus();if(liste.CurrentRow!=null)liste.FirstDisplayedScrollingRowIndex=liste.CurrentRow.Index;};
        FormClosed+=(_,_)=>bild.Image?.Dispose();
        FormClosed+=(_,_)=>ende.Cancel();
        Shown+=(_,_)=>{ if(settings.Automatisch && Faellig(settings.LetztePruefung,DateTimeOffset.UtcNow))Pruefen(true); };
    }

    void FilterOptionen()
    {
        laden=true;
        Optionen(kat,new[]{Format.Alle}.Concat(K.Sortiert.Select(r=>r.Kategorie).Distinct().Order()));
        Optionen(ort,new[]{Format.Alle}.Concat(K.Sortiert.Select(r=>r.Ort).Distinct().Order()));
        gesamt.Text=$"{K.Rezepte.Count} Varianten geladen";
        laden=false;
    }

    void Filtern()
    {
        if(laden)return;
        Sicht=Sicht with {Suche=suche.Text,Kategorie=kat.Text,Ort=ort.Text,Favoriten=nurFav.Checked};
        Liste();
    }

    void Liste()
    {
        var result=K.Suche(Sicht.Suche,Sicht.Kategorie,Sicht.Ort,Sicht.Favoriten?settings.Favoriten:null);
        liste.SuspendLayout();
        liste.Rows.Clear();
        var mehrfach=K.Sortiert.GroupBy(r=>r.Titel).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
        foreach(var r in result)
        {
            var ortText=mehrfach.Contains(r.Titel) ? "  ·  "+(r.Ort.Contains("Bord")?"Bord":r.Ort.Replace(" CEN","")):"";
            var symbol=Katalog.Ziel(r,Sicht.Suche);
            liste.Eintrag(Quelle,symbol==""?r.Produkte.Keys.First():symbol,r,
                (settings.Favoriten.Contains(r.Id)?"★  ":"")+r.Titel+ortText);
        }
        int index=result.FindIndex(x=>x.Id==Sicht.Id);
        if(index>=0) liste.Markiere(index); else liste.ClearSelection();
        liste.ResumeLayout();
        treffer.Text=$"{result.Count} Treffer";
        status.Text=result.Count==0?"Keine Treffer. Suche oder Filter ändern.":index<0?"Rezept auswählen.":
            Quelle.Anzeige;
    }

    void Waehle(Rezept r)=>Gehe(Sicht with{Id=r.Id,Ziel=Katalog.Ziel(r,Sicht.Suche),Anzahl=1,Seite=0});
    void Reset(){Zeige(Sicht with{Suche="",Kategorie=Format.Alle,Ort=Format.Alle,Favoriten=false});suche.Focus();}
    void Favorit()
    {
        if(Aktiv==null)return;
        if(!settings.Favoriten.Add(Sicht.Id)) settings.Favoriten.Remove(Sicht.Id);
        settings.Speichern(); Liste(); Knopfe();
    }
    void Knopfe()
    {
        back.Enabled=zurueck.Count>0;next.Enabled=vor.Count>0;
        fav.Enabled=original.Enabled=Aktiv!=null;
        fav.Text=settings.Favoriten.Contains(Sicht.Id)?"★  Gespeichert":"☆  Favorit";
    }
    void Gehe(Ansicht view)
    {
        if(view==Sicht)return;
        zurueck.Push(Sicht);vor.Clear();Zeige(view);
    }
    internal void Reise(bool weiter)
    {
        if((weiter?vor:zurueck).TryPop(out var view))
        { (weiter?zurueck:vor).Push(Sicht);Zeige(view); }
    }

    internal void Zeige(Ansicht v)
    {
        laden=true;
        var r=K.Rezepte.GetValueOrDefault(v.Id);
        if(r==null && (v.Id!="" || (!K.Quellen.ContainsKey(v.Ziel) && !K.Verwendung.ContainsKey(v.Ziel))))
        {
            r=K.Rezepte.Values.First();
            v=new(r.Id,Katalog.Ziel(r,""),1);
        }
        if(r!=null && !r.Produkte.ContainsKey(v.Ziel)) v=v with{Ziel=Katalog.Ziel(r,""),Anzahl=1};
        kat.SelectedIndex=Math.Max(0,kat.Items.IndexOf(v.Kategorie));
        ort.SelectedIndex=Math.Max(0,ort.Items.IndexOf(v.Ort));
        Sicht=v with{Kategorie=kat.Text,Ort=ort.Text};
        suche.Text=v.Suche;nurFav.Checked=v.Favoriten;
        Liste();Knopfe();
        titel.Text=r?.Titel??v.Ziel;
        bild.Image?.Dispose();
        bild.Image=Quelle.Symbol(v.Ziel!=""?v.Ziel:r!.Produkte.Keys.First(),120);
        Optionen(ziel,r==null ? [v.Ziel] : r.Produkte.Keys,v.Ziel);
        if(v.Ziel=="") ziel.SelectedIndex=-1;
        ziel.Enabled=ziel.Items.Count>1;
        menge.Enabled=v.Ziel!="";
        menge.Text=v.Anzahl.ToString();
        tabs.SelectedIndex=v.Seite;
        laden=false;
        Tabellen();
    }

    void Tabellen()
    {
        laden=true;
        foreach(var t in tabellen)t.Rows.Clear();
        laden=false;
        if(!Menge(menge,out var n))
        {
            WerteSetzen(zahlen);aktion.Enabled=plan.Enabled=false;
            info.Text="Bitte eine ganze Stückzahl von 1 bis 999.999.999 eingeben.";
            return;
        }
        Sicht=Sicht with{Anzahl=n};
        laden=true;
        if(Aktiv is Rezept r)
        {
            var runs=Sicht.Ziel==""?1:r.Laeufe(Sicht.Ziel,n);
            foreach(var (k,v) in r.Zutaten)
            {
                int count=K.Quellen.GetValueOrDefault(k)?.Count??0;
                tabellen[0].Eintrag(Quelle,k,k,k,v.Zahl(),(runs*v).Zahl(),count switch{0=>"Kein Rezept",1=>"1 Rezept",_=>$"{count} Wege"});
            }
            foreach(var (k,v) in r.Produkte)
                tabellen[1].Eintrag(Quelle,k,k,k,v.Zahl(),(runs*v).Zahl(),Sicht.Ziel==""?"Wählbar":k==Sicht.Ziel?"Zielprodukt":"Nebenprodukt");
        }
        foreach(var option in K.Quellen.GetValueOrDefault(Sicht.Ziel)??[])
        {
            var s=new Schritt(option,option.Laeufe(Sicht.Ziel,n));
            tabellen[2].Eintrag(Quelle,Sicht.Ziel,option,option.Titel,option.Ort,s.Laeufe.Zahl(),s.Dauer.Zeit(),s.Kosten.Zahl());
        }
        foreach(var option in K.Verwendung.GetValueOrDefault(Sicht.Ziel)??[])
            tabellen[3].Eintrag(Quelle,option.Produkte.Keys.First(),option,option.Titel,option.Ort,option.Zutaten[Sicht.Ziel].Zahl());
        foreach(var t in tabellen)t.Markiere(0);
        tabellen[2].Markiere(K.Quellen.GetValueOrDefault(Sicht.Ziel)?.FindIndex(x=>x.Id==Sicht.Id)??-1);
        laden=false;Beschreibe();
    }

    Rezept? Gewaehlt=>Seite==2 && tabellen[2].Auswahl is Rezept w ? w : Aktiv;
    void Beschreibe()
    {
        if(laden || menge.BackColor==Color.PeachPuff)return;
        var r=Gewaehlt;
        var item=tabellen[Seite].Auswahl;
        if(r!=null)
        {
            var s=new Schritt(r,Sicht.Ziel==""?1:r.Laeufe(Sicht.Ziel,Sicht.Anzahl));
            WerteSetzen(details,r.Kategorie,r.Ort,$"{((BigInteger)r.Sekunden).Zeit()}  ·  {r.Credits.Zahl()} Credits",r.Ausbeute+" %");
            WerteSetzen(zahlen,s.Laeufe.Zahl(),s.Dauer.Zeit(),s.Kosten.Zahl()+" Cr",
                Sicht.Ziel==""?"–":(s.Ergebnis[Sicht.Ziel]-Sicht.Anzahl).Zahl());
            titel.Text=r.Titel;
        }
        else
        {
            titel.Text=Sicht.Ziel;WerteSetzen(details,"Material",K.Quellen.ContainsKey(Sicht.Ziel)?"Herstellungsweg wählen":"Kein Rezept im Katalog");
            WerteSetzen(zahlen);
        }
        plan.Enabled=r!=null && Sicht.Ziel!="";
        original.Enabled=r!=null;
        aktion.Enabled=item!=null;
        aktion.Text=Seite switch {0 when item is string material && !K.Quellen.ContainsKey(material)=>"Verwendung anzeigen",
            1=>"Produkt auswählen",2=>"Herstellungsweg öffnen",_=>"Rezept öffnen"};
        info.Text=item switch
        {
            string k when Seite==0=>K.Quellen.GetValueOrDefault(k) switch{
                null => k+" – kein eigenes Rezept. Doppelklick zeigt die Verwendung.",
                {Count:1} list => list[0].Anzeige+"  ·  Doppelklick zum Öffnen.",
                var list => $"{k} – {list.Count} Herstellungswege vergleichen."},
            Rezept weg when Seite==2=>weg.Anzeige+"   ·   "+new Schritt(weg,weg.Laeufe(Sicht.Ziel,Sicht.Anzahl)).Einsatz.Liste(),
            Rezept weg=>weg.Anzeige,
            string =>"Doppelklick übernimmt das gewählte Zielprodukt.",
            _=>"Keine Einträge für diese Auswahl."
        };
        if(Sicht.Ziel=="")info.Text="Anzeige für einen Durchgang. Bitte oben ein Zielprodukt auswählen.";
    }

    internal void Oeffnen()
    {
        var item=tabellen[Seite].Auswahl;
        if(item is string name && Seite==0 && Aktiv is Rezept r)
        {
            var anzahl=r.Zutaten[name]*(Sicht.Ziel==""?1:r.Laeufe(Sicht.Ziel,Sicht.Anzahl));
            if(anzahl>Format.Limit){info.Text="Die Teilmenge überschreitet die Eingabegrenze. Bitte den Produktionsplan verwenden.";return;}
            var wege=K.Quellen.GetValueOrDefault(name);
            Gehe(wege?.Count==1?new(wege[0].Id,name,anzahl):new("",name,anzahl,Seite:wege==null?3:2));
        }
        else if(item is string produkt)Gehe(Sicht with{Ziel=produkt,Anzahl=1,Seite=0});
        else if(item is Rezept weg)Gehe(Seite==2?new(weg.Id,Sicht.Ziel,Sicht.Anzahl):new(weg.Id,Katalog.Ziel(weg,""),1));
    }

    void Produktionsplan()
    {
        if(plan.Enabled && Gewaehlt is Rezept r)new Planfenster(Quelle,r,Sicht.Ziel,Sicht.Anzahl).Show(this);
        else info.Text="Bitte Rezept, Zielprodukt und Stückzahl auswählen.";
    }
    void Bild()
    {
        if(Gewaehlt is not Rezept r)return;
        var image=Quelle.Bild(r.Id);
        if(image==null){MessageBox.Show(this,"Das Originalbild ist nicht verfügbar.");return;}
        var a=Screen.FromControl(this).WorkingArea;
        var win=new Form{Text=r.Anzeige,Icon=Icon,AutoScroll=true,StartPosition=FormStartPosition.CenterParent,
            ClientSize=new(Math.Min(a.Width-80,image.Width+20),Math.Min(a.Height-100,image.Height+20)),BackColor=Color.Black};
        win.Controls.Add(new PictureBox{Image=image,Size=image.Size,Location=new(4,4)});
        win.FormClosed+=(_,_)=>image.Dispose();
        win.Show(this);
    }
    void Ordner()
    {
        using var dialog=new FolderBrowserDialog{Description="Ordner mit Rezepte.json auswählen",UseDescriptionForTitle=true,
            SelectedPath=settings.Ordner??"",ShowNewFolderButton=false};
        if(dialog.ShowDialog(this)==DialogResult.OK)Neu(dialog.SelectedPath);
    }
    void NeuLaden()=>Neu(settings.Ordner,settings.Online);

    internal void Neu(string? pfad,bool online=false)
    {
        try{Quelle=online ? updates.Lokal() : Bestand.Laden(pfad);}
        catch(Exception ex){MessageBox.Show(this,"Der bisherige Katalog bleibt geöffnet.\n"+ex.Message,"Fehler beim Einlesen");return;}
        settings.NurMitgeliefert=pfad==null && !online;
        settings.Ordner=pfad;settings.Speichern();FilterOptionen();Zeige(Sicht);
    }
    void Hilfe()=>MessageBox.Show(this,"Strg+F sucht nach Rezepten, Produkten und Zutaten. Enter öffnet den ersten Treffer.\n\n"+
        "Per Doppelklick eine Zutat öffnen. Alt+Links und Alt+Rechts wechseln zwischen Ansichten. Strg+D speichert Favoriten.\n\n"+
        "Strg+P öffnet die Produktionskette für das gewählte Rezept. Bei mehreren Produkten zuerst ein Ziel wählen. "+
        "Im Plan Rohstoffe doppelt anklicken, um Stückpreise einzugeben. Die Dauer gilt für die Herstellung nacheinander.\n\n"+
        "F5 lädt den gewählten Rezeptordner neu. Unter Datei kannst du die Quelle wechseln.","Bedienung");
}
