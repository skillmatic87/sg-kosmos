using Rezeptbuch;
using System.Runtime.InteropServices;
using System.Drawing.Imaging;
using static Program;

internal static class Fenstertests
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
    static void Bild(Form form,string name)
    {
        Application.DoEvents();
        form.Refresh();
        static IEnumerable<string> Trace(Control parent,int level)
        {
            foreach(Control c in parent.Controls)
            {
                if(!c.Visible)continue;
                yield return new string(' ',level)+c.GetType().Name+" "+c.Bounds+" "+c.Text.Split('\n')[0];
                foreach(string s in Trace(c,level+1))yield return s;
            }
        }
        File.WriteAllLines("Tests/bin/"+name+".log",Trace(form,0));
        using var bitmap=new Bitmap(form.Width,form.Height);
        using var g=Graphics.FromImage(bitmap);
        var dc=g.GetHdc();
        try { Check(PrintWindow(form.Handle,dc,2),"Screenshot"); }
        finally { g.ReleaseHdc(dc); }
        bitmap.Save("Release/"+name+".png",ImageFormat.Png);
    }

    public static void Start()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Directory.CreateDirectory("Release");
        var source=Bestand.Laden(null);
        if(File.Exists("../Rezepte.json"))
            Check(Bestand.Laden(Path.GetFullPath("..")).Daten.Rezepte.Count>=118,"Externer Katalog");
        using var main=new Rezeptfenster(source,new Einstellungen{Automatisch=false});
        main.Show();
        Check(main.Text.StartsWith("KOSMOS – Rezeptbuch  "+Aktualisierung.App),"Programmname");
        Bild(main,"Rezeptbuch");
        main.suche.Text="Fracht II";
        Check(main.liste.Rows.Count>0,"Live-Suche");
        main.menge.Text="2";
        main.Oeffnen();
        Check(main.Sicht.Ziel=="Steuereinheit" && main.Sicht.Anzahl==6,"Zutat öffnen");
        main.tabellen[0].Markiere(1);
        main.Oeffnen();
        Check(main.Sicht.Ziel=="Leiterkabel" && main.tabellen[2].Rows.Count==5,"Varianten");
        main.Oeffnen();
        Check(main.Sicht.Id=="Vorlagen/221448.png" && main.Sicht.Anzahl==6,"Alternativweg");
        main.Reise(false); main.Reise(false); main.Reise(false);
        Check(main.Sicht.Anzahl==2 && main.Sicht.Suche=="Fracht II","Zurück");
        main.suche.Clear();
        var root=source.Daten.Rezepte["Vorlagen/221357.png"];
        using var plan=new Planfenster(source,root,root.Produkte.Keys.First(),1);
        plan.Show(main);
        Check(plan.Text=="KOSMOS – Produktionsplan","Planname");
        Bild(plan,"Produktionsplan");
        Check(plan.schritte.Rows.Count==5 && plan.roh.Rows.Count==2,"Frachtplan");
        plan.Haken();
        Check(plan.schritte.Auswahl is 2,"Checkliste");
        plan.ort.SelectedIndex=1; plan.Berechne();
        Check(plan.plan!.Dauer==1980,"Bord");
        plan.quellen.Markiere(0);plan.route.SelectedIndex=1;plan.Wechsel();
        Check(plan.plan!.Wege["Aluminium"].Ort=="Raffinerie CEN","Auswahl");
        plan.menge.Text="0";Check(plan.plan==null && plan.schritte.Rows.Count==0,"Eingabefehler");
        plan.menge.Text="4";Check(plan.plan!.Menge==4,"Mengenänderung");
        plan.Hide();
        foreach(var r in source.Daten.Sortiert)
        foreach(var name in r.Produkte.Keys)
        {
            main.Zeige(new(r.Id,name,3));
            Check(main.tabellen[0].Rows.Count==r.Zutaten.Count && main.tabellen[1].Rows.Count==r.Produkte.Count,r.Id);
        }
        main.Zeige(new(root.Id,root.Produkte.Keys.First(),1));
        main.ClientSize=new(920,620);
        Bild(main,"Klein");
        foreach(var scale in new[]{1.25f,1.5f})
        {
            using var fenster=new Rezeptfenster(source,new Einstellungen{Automatisch=false});
            fenster.Show();
            fenster.Scale(new SizeF(scale,scale));
            fenster.Location=Point.Empty;
            Bild(fenster,"Skala"+(int)(scale*100));
        }
        Console.WriteLine("Fenstertests bestanden.");
    }
}
