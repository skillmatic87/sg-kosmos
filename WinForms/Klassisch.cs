using System.Runtime.InteropServices;
using System.Numerics;

namespace Rezeptbuch;

internal class Klassisch : Form
{
    internal static readonly Color Grau=Color.Silver, Blau=Color.Navy;
    internal static readonly Font Fett=new("Tahoma",9.75f,FontStyle.Bold);
    internal static readonly Font Normal=new("Tahoma",9.75f);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);

    protected Klassisch(string title,int width,int height)
    {
        Text="KOSMOS – "+title;
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        Font=Normal;
        BackColor=Grau;
        StartPosition=FormStartPosition.CenterScreen;
        KeyPreview=true;
        using var ico=typeof(Klassisch).Assembly.GetManifestResourceStream("Rezeptbuch.ico")!;
        Icon=new Icon(ico,32,32);
        ClientSize=new(width,height);
        MinimumSize=new(920,640);
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        int color=0x800000;
        DwmSetWindowAttribute(Handle,35,ref color,4);
        var area=Screen.FromControl(this).WorkingArea;
        MinimumSize=new(Math.Min(MinimumSize.Width,area.Width),Math.Min(MinimumSize.Height,area.Height));
        Bounds=new Rectangle(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2),
            Math.Min(area.Width,Width),Math.Min(area.Height,Height));
    }
    internal static TableLayoutPanel Raster(bool horizontal, params int[] sizes)
    {
        var box=new TableLayoutPanel {Dock=DockStyle.Fill,Margin=Padding.Empty,
            ColumnCount=horizontal?sizes.Length:1,RowCount=horizontal?1:sizes.Length};
        if(horizontal) box.RowStyles.Add(new(SizeType.Percent,100));
        else box.ColumnStyles.Add(new(SizeType.Percent,100));
        foreach(var n in sizes)
        {
            var typ=n>0?SizeType.Absolute:SizeType.Percent;
            if(horizontal) box.ColumnStyles.Add(new(typ,Math.Abs(n)));
            else box.RowStyles.Add(new(typ,Math.Abs(n)));
        }
        return box;
    }
    internal static TableLayoutPanel Zeile(params int[] sizes)=>Raster(true,sizes);
    internal static TableLayoutPanel Spalte(params int[] sizes)=>Raster(false,sizes);
    internal static Label Textfeld(string s="",bool fett=false) => new() {Text=s,Dock=DockStyle.Fill,
        TextAlign=ContentAlignment.MiddleLeft,Font=fett?Fett:Normal,AutoEllipsis=true,UseMnemonic=false,Margin=new(3,1,3,1)};
    internal static Label Kopf()
    {
        var l=Textfeld();
        l.BackColor=Blau;
        l.ForeColor=Color.White;
        l.Padding=new(8,0,0,0);
        l.Font=new("Tahoma",12,FontStyle.Bold);
        return l;
    }
    internal static ComboBox Wahl()=>new(){DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,IntegralHeight=true,MaxDropDownItems=14};
    internal static Button Knopf(string name, Action action)
    {
        var b=new Button{Text=name,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,BackColor=Grau,
            MinimumSize=new(0,27),Padding=new(5,1,5,1),Margin=new(2,2,2,2),UseVisualStyleBackColor=false};
        b.Click+=(_,_)=>action();
        return b;
    }
    internal static FlowLayoutPanel Leiste(params Control[] controls)
    {
        var p=new FlowLayoutPanel {Dock=DockStyle.Fill,Margin=Padding.Empty,WrapContents=false};
        p.Controls.AddRange(controls);
        return p;
    }
    internal static GroupBox Gruppe(string titel,Control child)
    {
        var g=new GroupBox {Text=titel,Dock=DockStyle.Fill,Padding=new(6,5,6,6)};
        g.Controls.Add(child);
        return g;
    }
    internal static TableLayoutPanel Werte(string[] names,out Label[] labels)
    {
        var table=Zeile(names.Select(_=>-1).ToArray());
        labels=new Label[names.Length];
        for(int i=0;i<names.Length;i++)
        {
            var cell=Spalte(21,-1);
            var label=Textfeld("–",true);
            label.BorderStyle=BorderStyle.Fixed3D;
            label.ForeColor=Blau;
            label.Padding=new(4,0,0,0);
            cell.Controls.Add(Textfeld(names[i]));
            cell.Controls.Add(label);
            labels[i]=label;
            table.Controls.Add(cell);
        }
        return table;
    }
    internal static void WerteSetzen(Label[] labels,params string[] values)
    {
        for(int i=0;i<labels.Length;i++) labels[i].Text=values.ElementAtOrDefault(i)??"–";
    }
    internal static void Optionen(ComboBox box,IEnumerable<string> options,string? desired=null)
    {
        box.BeginUpdate();
        box.Items.Clear();
        box.Items.AddRange(options.Cast<object>().ToArray());
        if(box.Items.Count>0) box.SelectedIndex=Math.Max(0,box.Items.IndexOf(desired??""));
        box.DropDownWidth=Math.Min(850,box.Items.Cast<string>().Select(t=>TextRenderer.MeasureText(t,box.Font).Width+38).DefaultIfEmpty(160).Max());
        box.EndUpdate();
    }
    internal static TabPage Seite(TabControl tabs,string name,Control child)
    {
        var page=new TabPage(name){Padding=new(5),BackColor=Grau};
        page.Controls.Add(child);
        tabs.TabPages.Add(page);
        return page;
    }
    internal static bool Menge(TextBox box,out BigInteger n)
    {
        bool ok=BigInteger.TryParse(box.Text.Trim(),out n) && n>0 && n<=Format.Limit;
        box.BackColor=ok?Color.White:Color.PeachPuff;
        return ok;
    }
    internal static Control Stueckzahl(TextBox box)
    {
        var p=Zeile(-1,23);
        var buttons=Spalte(-1,-1);
        box.TextAlign=HorizontalAlignment.Right;
        box.MaxLength=12;
        foreach(var diff in new[]{1,-1})
        {
            var b=new Button{Text=diff==1?"▲":"▼",Dock=DockStyle.Fill,TabStop=false,Font=new("Tahoma",6),Margin=Padding.Empty};
            b.Click+=(_,_)=>{if(Menge(box,out var n))box.Text=BigInteger.Clamp(n+diff,1,Format.Limit).ToString();};
            buttons.Controls.Add(b);
        }
        buttons.Margin=new(0,2,1,4);
        p.Controls.Add(box);
        p.Controls.Add(buttons);
        return p;
    }
}

internal sealed class Tabelle : DataGridView
{
    public object? Auswahl => CurrentRow?.Tag;
    readonly Dictionary<string,Bitmap> icons=[];
    readonly int iconSize;
    Bestand? alt;
    public Tabelle(int size,params (string Name,int Breite)[] columns)
    {
        iconSize=size;
        DoubleBuffered=true;
        Dock=DockStyle.Fill;
        BorderStyle=BorderStyle.Fixed3D;
        BackgroundColor=Color.White;
        RowHeadersVisible=false;
        AllowUserToAddRows=AllowUserToDeleteRows=AllowUserToResizeRows=false;
        ReadOnly=true;
        MultiSelect=false;
        SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        CellBorderStyle=DataGridViewCellBorderStyle.None;
        EnableHeadersVisualStyles=false;
        ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.Raised;
        ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        ColumnHeadersHeight=27;
        ColumnHeadersDefaultCellStyle=new(){BackColor=Klassisch.Grau,ForeColor=Color.Black,
            SelectionBackColor=Klassisch.Grau,SelectionForeColor=Color.Black,WrapMode=DataGridViewTriState.False};
        DefaultCellStyle=new(){SelectionBackColor=Klassisch.Blau,SelectionForeColor=Color.White,
            BackColor=Color.White,ForeColor=Color.Black,Padding=new(3,0,2,0)};
        RowTemplate.Height=size+7;
        Columns.Add(new DataGridViewImageColumn{Width=size+10,ImageLayout=DataGridViewImageCellLayout.Zoom,
            SortMode=DataGridViewColumnSortMode.NotSortable,Resizable=DataGridViewTriState.False});
        foreach(var (name,width) in columns)
        {
            var col=new DataGridViewTextBoxColumn {HeaderText=name,SortMode=DataGridViewColumnSortMode.NotSortable};
            if(width<0) { col.MinimumWidth=-width; col.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill; }
            else col.Width=width;
            Columns.Add(col);
        }
    }
    public void Eintrag(Bestand bilder,string item,object key,params string[] text)
    {
        if(alt!=bilder)
        {
            Leeren();
            alt=bilder;
        }
        if(!icons.TryGetValue(item,out var bild)) icons[item]=bild=bilder.Symbol(item,iconSize*2);
        var index=Rows.Add([bild,.. text.Cast<object>()]);
        Rows[index].Tag=key;
    }
    public void Markiere(int i)
    {
        if(i>=0 && i<Rows.Count) CurrentCell=Rows[i].Cells[1];
    }
    void Leeren()
    {
        foreach(var icon in icons.Values) icon.Dispose();
        icons.Clear();
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing) Leeren();
        base.Dispose(disposing);
    }
}
