using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ZhilkomService;

internal sealed class NewRequestForm : Form
{
    readonly ComboBox apartment = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Top,
    };
    readonly ComboBox category = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Top,
    };
    readonly ComboBox priority = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Top,
    };
    readonly TextBox description = new()
    {
        Multiline = true,
        Height = 95,
        Dock = DockStyle.Top,
        MaxLength = 1000,
    };
    public Apartment? Apartment => apartment.SelectedItem as Apartment;
    public string Category => category.Text;
    public string Priority => priority.Text;
    public string Description => description.Text;

    public NewRequestForm(AppStore s)
    {
        Text = "Новая заявка";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(540, 450);
        BackColor = Color.White;
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(22),
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++)
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, i == 3 ? 130 : 56));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        Controls.Add(table);
        Field(table, 0, "Квартира", apartment);
        foreach (var x in s.Apartments)
            apartment.Items.Add(x);
        if (apartment.Items.Count > 0)
            apartment.SelectedIndex = 0;
        Field(table, 1, "Категория", category);
        category.Items.AddRange([
            "Сантехника",
            "Электрика",
            "Отопление",
            "Водоснабжение",
            "Общие помещения",
            "Другое",
        ]);
        category.SelectedIndex = 0;
        Field(table, 2, "Приоритет", priority);
        priority.Items.AddRange(["Обычный", "Высокий"]);
        priority.SelectedIndex = 0;
        Field(table, 3, "Описание", description);
        var bar = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
        };
        var ok = Ui.Btn("Создать заявку", true);
        ok.Click += (_, _) =>
        {
            if (Apartment == null || string.IsNullOrWhiteSpace(Description))
            {
                MessageBox.Show(this, "Выберите квартиру и опишите проблему.");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };
        var cancel = Ui.Btn("Отмена");
        cancel.Click += (_, _) => Close();
        bar.Controls.Add(ok);
        bar.Controls.Add(cancel);
        table.Controls.Add(bar, 0, 4);
        table.SetColumnSpan(bar, 2);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    static void Field(TableLayoutPanel t, int row, string label, Control control)
    {
        t.Controls.Add(
            new Label
            {
                Text = label,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
            },
            0,
            row
        );
        control.Margin = new Padding(3, 6, 3, 6);
        t.Controls.Add(control, 1, row);
    }
}
