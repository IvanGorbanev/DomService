using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ZhilkomService;

internal static class Ui
{
    public static readonly Color Blue = Color.FromArgb(53, 105, 220),
        Navy = Color.FromArgb(22, 43, 77),
        Ink = Color.FromArgb(25, 37, 58),
        Muted = Color.FromArgb(125, 137, 157),
        Line = Color.FromArgb(230, 235, 243),
        Back = Color.FromArgb(245, 247, 251);
    public static readonly Font Body = new("Segoe UI", 9.5f);

    public static Button Btn(string text, bool primary = false)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(12, 7, 12, 7),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            BackColor = primary ? Blue : Color.White,
            ForeColor = primary ? Color.White : Ink,
            Margin = new Padding(4),
        };
        b.FlatAppearance.BorderColor = primary ? Blue : Line;
        return b;
    }

    public static DataGridView Grid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Line,
            EnableHeadersVisualStyles = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
        };
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 252);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        g.ColumnHeadersHeight = 38;
        g.DefaultCellStyle.Font = Body;
        g.DefaultCellStyle.ForeColor = Ink;
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 239, 255);
        g.DefaultCellStyle.SelectionForeColor = Ink;
        g.RowTemplate.Height = 38;
        return g;
    }
}
