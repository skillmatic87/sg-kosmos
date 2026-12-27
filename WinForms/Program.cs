namespace Rezeptbuch;
internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            var settings=Einstellungen.Lesen();
            Bestand quelle;
            string hinweis="";
            try { quelle=settings.Online ? new Aktualisierung(Einstellungen.Basis).Lokal() : Bestand.Laden(settings.Ordner); }
            catch(Exception) when(settings.Online || settings.Ordner!=null)
            {
                quelle=Bestand.Laden(null);
                hinweis="Katalog nicht lesbar. Mitgelieferter Bestand aktiv. F5 versucht es erneut.";
            }
            Application.Run(new Rezeptfenster(quelle,settings,hinweis));
        }
        catch(Exception ex)
        {
            MessageBox.Show("KOSMOS konnte nicht gestartet werden.\n"+ex.Message,"KOSMOS",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }
}
