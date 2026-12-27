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
            try { quelle=Bestand.Laden(settings.Ordner); }
            catch(Exception) when(settings.Ordner!=null)
            {
                quelle=Bestand.Laden(null);
                hinweis="Externer Katalog nicht lesbar. Mitgelieferter Bestand aktiv. F5 versucht es erneut.";
            }
            Application.Run(new Rezeptfenster(quelle,settings,hinweis));
        }
        catch(Exception ex)
        {
            MessageBox.Show("KOSMOS konnte nicht gestartet werden.\n"+ex.Message,"KOSMOS",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }
}
