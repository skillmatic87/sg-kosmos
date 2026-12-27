using System.Numerics;

namespace Rezeptbuch;

internal sealed class Planfenster : Klassisch
{
    readonly Bestand quelle;
    readonly Rezept root;
    readonly string ziel;
    readonly Dictionary<string,string> wege=[];
    internal readonly Dictionary<string,BigInteger> preise=[];
    readonly HashSet<int> fertig=[];
    internal Plan? plan;
    bool laden;
    internal readonly TextBox menge=new(){Dock=DockStyle.Fill};
    internal readonly ComboBox ort=Wahl(),route=Wahl();
    readonly Label[] werte;
    readonly Label hint=Textfeld(),status=Textfeld(),summe=Textfeld();
    readonly TextBox detail=new(){Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,BackColor=Color.White,
        ScrollBars=ScrollBars.Vertical};
    internal readonly Tabelle roh=new(20,("Rohstoff / Zukauf",-125),("Anzahl",73),("Cr/Stk.",76)),
        schritte=new(32,("Nr.   Vorgang",-158),("Ort",135),("Läufe",67),("Dauer",118),("Credits",88)),
        bilanz=new(20,("Material",-130),("Beschaffen",95),("Produziert",94),("Verbraucht",100),("Ziel",70),("Rest",80)),
        quellen=new(20,("Vorprodukt",-114),("Weg für Restbedarf",285),("Ort",140),("Auswahl",100));
    readonly Button abhaken,kopieren,preis;
    readonly TabControl tabs=new(){Dock=DockStyle.Fill};

    public Planfenster(Bestand daten,Rezept rezept,string produkt,BigInteger n):base("Produktionsplan",1200,710)
    {
        quelle=daten;root=rezept;ziel=produkt;
        SuspendLayout();
        var body=Spalte(57,38,53,-1,36);
        body.Padding=new(7);
        Controls.Add(body);
        var kopf=Zeile(54,-1);
        kopf.BackColor=Blau;
        var bild=new PictureBox{Dock=DockStyle.Fill,Image=daten.Symbol(ziel,80),SizeMode=PictureBoxSizeMode.Zoom};
        kopf.Controls.Add(bild);
        var names=Spalte(31,-1);
        var title=Kopf();title.Text=ziel;names.Controls.Add(title);
        var sub=Textfeld("  "+rezept.Anzeige);sub.ForeColor=Color.White;sub.BackColor=Blau;
        names.Controls.Add(sub);kopf.Controls.Add(names);body.Controls.Add(kopf);
        var row=Zeile(80,115,192,185,-1,178);
        row.Padding=new(0,3,0,0);
        menge.Text=n.ToString();
        row.Controls.Add(Textfeld("Zielmenge"));row.Controls.Add(Stueckzahl(menge));
        row.Controls.Add(Textfeld("Vorprodukte bevorzugt in"));
        Optionen(ort,["Raffinerie CEN","Schmelze an Bord"]);
        row.Controls.Add(ort);row.Controls.Add(Textfeld());
        row.Controls.Add(Leiste(Knopf("Wege zurücksetzen",()=>{wege.Clear();ort.SelectedIndex=0;Berechne();})));
        body.Controls.Add(row);
        body.Controls.Add(Werte(["Fortschritt","Dauer nacheinander","Rezeptkosten","Rohstoffkosten","Gesamtkosten"],out werte));
        var split=new SplitContainer{Dock=DockStyle.Fill,Size=new(1130,440),SplitterWidth=6,SplitterDistance=369,
            Panel1MinSize=275,Panel2MinSize=570};
        body.Controls.Add(split);
        var left=Spalte(-1,34);
        left.Controls.Add(roh);
        var preiseZeile=Zeile(138,-1);
        preis=Knopf("Stückpreis …",Preis);
        preiseZeile.Controls.Add(Leiste(preis));preiseZeile.Controls.Add(summe);left.Controls.Add(preiseZeile);
        split.Panel1.Controls.Add(Gruppe("Vor Beginn beschaffen",left));
        split.Panel2.Controls.Add(tabs);
        var aufgaben=Spalte(-1,133);
        aufgaben.Controls.Add(schritte);
        var info=Zeile(-1,115);
        info.Controls.Add(detail);
        abhaken=Knopf("Abhaken",Haken);info.Controls.Add(Leiste(abhaken));
        aufgaben.Controls.Add(Gruppe("Markierter Schritt",info));
        Seite(tabs,"Vorgangsliste",aufgaben);
        var material=Spalte(-1,35);
        material.Controls.Add(bilanz);
        material.Controls.Add(Textfeld("Rest nach Abzug der gewünschten Zielmenge. Lagerbestände sind nicht eingerechnet."));
        Seite(tabs,"Materialbilanz",material);
        var auswahl=Spalte(-1,109);
        auswahl.Controls.Add(quellen);
        var a=Spalte(32,-1);a.Controls.Add(route);a.Controls.Add(hint);
        auswahl.Controls.Add(Gruppe("Fehlende Menge herstellen mit",a));
        Seite(tabs,"Herstellungswege",auswahl);
        var footer=Zeile(-1,228);
        status.BorderStyle=BorderStyle.Fixed3D;
        footer.Controls.Add(status);
        kopieren=Knopf("Plan kopieren",Kopie);
        footer.Controls.Add(Leiste(kopieren,Knopf("Schließen",Close)));body.Controls.Add(footer);
        menge.TextChanged+=(_,_)=>Berechne();
        ort.SelectionChangeCommitted+=(_,_)=>Berechne();
        route.SelectionChangeCommitted+=(_,_)=>Wechsel();
        quellen.SelectionChanged+=(_,_)=>QuellenInfo();
        roh.SelectionChanged+=(_,_)=>RohInfo();
        schritte.SelectionChanged+=(_,_)=>SchrittInfo();
        schritte.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)Haken();};
        roh.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)Preis();};
        roh.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Preis();}};
        schritte.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Space){e.SuppressKeyPress=true;Haken();}};
        KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape)Close();};
        FormClosed+=(_,_)=>bild.Image?.Dispose();
        Berechne();
        ResumeLayout(true);
    }

    internal void Berechne()
    {
        string? alt=quellen.Auswahl as string;
        laden=true;
        plan=null;
        foreach(var t in new[]{roh,schritte,bilanz,quellen}) t.Rows.Clear();
        route.Items.Clear();route.Enabled=false;
        hint.Text="Keine Vorprodukte mit eigenem Rezept erforderlich.";
        kopieren.Enabled=preis.Enabled=abhaken.Enabled=false;
        detail.Clear();summe.Text="";
        WerteSetzen(werte);
        try
        {
            if(!Menge(menge,out var n)){status.Text="Bitte eine Zielmenge zwischen 1 und 999.999.999 eingeben.";return;}
            plan=new(quelle.Daten,root,ziel,n,ort.SelectedIndex==1,wege);
            fertig.Clear();
            foreach(var (name,anzahl) in plan.Rohstoffe)
                roh.Eintrag(quelle,name,name,name,anzahl.Zahl(),preise.TryGetValue(name,out var wert)?wert.Zahl():"–");
            int i=0;
            foreach(var step in plan.Schritte)
            {
                i++;
                var r=step.Rezept;
                schritte.Eintrag(quelle,r==root?ziel:r.Produkte.Keys.First(),i,$"{i}.  {r.Titel}",r.Ort,
                    step.Laeufe.Zahl(),step.Dauer.Zeit(),step.Kosten.Zahl());
            }
            string Wert(Dictionary<string,BigInteger> map,string k)=>map.TryGetValue(k,out var val)?val.Zahl():"–";
            foreach(var k in plan.Rohstoffe.Keys.Union(plan.Produziert.Keys).OrderBy(Format.Norm,Katalog.Ord))
                bilanz.Eintrag(quelle,k,k,k,Wert(plan.Rohstoffe,k),Wert(plan.Produziert,k),
                    Wert(plan.Verbraucht,k),k==ziel?n.Zahl():"–",Wert(plan.Rest,k));
            foreach(var (k,r) in plan.Wege)
                quellen.Eintrag(quelle,k,k,k,r.Titel,r.Ort,wege.ContainsKey(k)?"Eigener Weg":"Automatisch");
            foreach(var t in new[]{roh,schritte,bilanz,quellen})
            {
                t.Markiere(0);
                foreach(DataGridViewColumn col in t.Columns)
                    if(col.Index>1) col.Width=Math.Max(col.Width,col.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells,true));
            }
            quellen.Markiere(plan.Wege.Keys.ToList().IndexOf(alt??""));
            kopieren.Enabled=true;
        }
        catch(InvalidDataException ex){status.Text=ex.Message;}
        finally{laden=false;}
        if(plan!=null){Kosten();SchrittInfo();QuellenInfo();}
    }

    internal void Kosten()
    {
        if(plan==null)return;
        var (einkauf,offen,gesamt)=plan.Preise(preise);
        WerteSetzen(werte,$"{fertig.Count} von {plan.Schritte.Count}",plan.Dauer.Zeit(),plan.Kosten.Zahl()+" Cr",
            offen.Length switch{0=>einkauf.Zahl()+" Cr",1=>"1 Preis offen",_=>$"{offen.Length} Preise offen"},
            gesamt.HasValue?gesamt.Value.Zahl()+" Cr":"Offen");
        status.Text=fertig.Count==plan.Schritte.Count?"Alle Produktionsschritte erledigt.":
            offen.Length==0?"Alle Rohstoffpreise erfasst. Die Dauer gilt für die Herstellung nacheinander.":
                "Doppelklick auf einen Rohstoff setzt den Stückpreis. Für selbst beschaffte Rohstoffe 0 eintragen.";
        RohInfo();
    }

    void RohInfo()
    {
        if(laden || plan==null)return;
        preis.Enabled=roh.Auswahl!=null;
        if(roh.Auswahl is string k)
            summe.Text=preise.TryGetValue(k,out var wert)?(wert*plan.Rohstoffe[k]).Zahl()+" Cr":"Preis offen";
    }
    void Preis()
    {
        if(roh.Auswahl is not string k || plan==null)return;
        using var dlg=new Form{Text="Stückpreis",Icon=Icon,StartPosition=FormStartPosition.CenterParent,
            Font=Normal,BackColor=Grau,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new(430,136),
            MaximizeBox=false,MinimizeBox=false,AutoScaleDimensions=new(96,96),AutoScaleMode=AutoScaleMode.Dpi};
        var table=Spalte(28,26,34,36);
        table.Padding=new(7);
        var box=new TextBox{Dock=DockStyle.Fill,Text=preise.TryGetValue(k,out var p)?p.ToString():"",MaxLength=12};
        table.Controls.Add(Textfeld(k+" – Credits pro Stück",true));
        table.Controls.Add(Textfeld("0 für selbst beschafft, leer für unbekannt. Nur für diesen Plan."));
        table.Controls.Add(box);
        BigInteger neu=0;
        var ok=Knopf("Übernehmen",()=>{
            if(box.Text.Trim()=="" || (BigInteger.TryParse(box.Text.Trim(),out neu) && neu>=0))dlg.DialogResult=DialogResult.OK;
            else {box.BackColor=Color.PeachPuff;box.Focus();}
        });
        var cancel=Knopf("Abbrechen",()=>dlg.DialogResult=DialogResult.Cancel);
        dlg.AcceptButton=ok;dlg.CancelButton=cancel;
        table.Controls.Add(Leiste(ok,cancel));dlg.Controls.Add(table);
        if(dlg.ShowDialog(this)!=DialogResult.OK)return;
        if(box.Text.Trim()=="")preise.Remove(k);else preise[k]=neu;
        roh.CurrentRow!.Cells[3].Value=preise.ContainsKey(k)?neu.Zahl():"–";
        roh.Columns[3].Width=Math.Max(roh.Columns[3].Width,roh.Columns[3].GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells,true));
        Kosten();
    }

    void SchrittInfo()
    {
        if(laden || plan==null || schritte.Auswahl is not int i)return;
        var s=plan.Schritte[i-1];
        detail.Text=$"{i}.  {s.Laeufe.Zahl()} × {s.Rezept.Anzeige}\r\nEinsatz   {s.Einsatz.Liste()}\r\n"+
            $"Ergebnis   {s.Ergebnis.Liste()}\r\n{s.Dauer.Zeit()}  ·  {s.Kosten.Zahl()} Cr";
        abhaken.Enabled=true;
        abhaken.Text=fertig.Contains(i)?"Rückgängig":"Abhaken";
    }

    internal void Haken()
    {
        if(plan==null || schritte.Auswahl is not int i)return;
        bool done=fertig.Add(i);
        if(!done)fertig.Remove(i);
        var row=schritte.Rows[i-1];
        row.DefaultCellStyle.ForeColor=done?Color.DarkGreen:Color.Black;
        row.Cells[1].Value=$"{i}.  {(done?"✓  ":"")}{plan.Schritte[i-1].Rezept.Titel}";
        if(done)schritte.Markiere(i);
        SchrittInfo();Kosten();
    }

    void QuellenInfo()
    {
        if(laden || plan==null || quellen.Auswahl is not string name)return;
        var r=plan.Wege[name];
        var options=quelle.Daten.Quellen[name];
        Optionen(route,new[]{"Automatisch"}.Concat(options.Select(o=>$"{o.Anzeige}  ·  {o.Produkte[name].Zahl()} Stück pro Lauf")));
        route.Enabled=true;
        route.SelectedIndex=wege.ContainsKey(name)?1+options.IndexOf(r):0;
        hint.Text=plan.Schritte.Any(s=>s.Rezept==r)?"Nebenprodukte werden zuerst angerechnet. Eigene Wege haben Vorrang bei der Ortswahl.":
            name+" fällt bereits in ausreichender Menge als Nebenprodukt an.";
    }

    internal void Wechsel()
    {
        if(quellen.Auswahl is not string name || route.SelectedIndex<0)return;
        if(route.SelectedIndex==0)wege.Remove(name);
        else wege[name]=quelle.Daten.Quellen[name][route.SelectedIndex-1].Id;
        Berechne();
    }

    void Kopie()
    {
        if(plan==null)return;
        try{Clipboard.SetText(plan.Text(preise,fertig));status.Text="Der vollständige Plan liegt in der Zwischenablage.";}
        catch(System.Runtime.InteropServices.ExternalException){status.Text="Zwischenablage belegt. Bitte erneut versuchen.";}
    }
}
