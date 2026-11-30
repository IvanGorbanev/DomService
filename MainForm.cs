using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ZhilkomService;

internal sealed class MainForm : Form
{
    readonly AppStore store;
    readonly AppUser user;
    readonly DataGridView requests = Ui.Grid(),
        apartments = Ui.Grid();
    readonly ComboBox filter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 145 };
    readonly TextBox search = new() { Width = 240, PlaceholderText = "Поиск по адресу или заявке" };
    readonly FlowLayoutPanel stats = new() { Dock = DockStyle.Fill, WrapContents = false };
    readonly Label analytics = new() { AutoSize = true, Font = new Font("Segoe UI", 11) };

    public MainForm(AppStore s, AppUser u)
    {
        store = s;
        user = u;
        Text = "ДомСервис — заявки ЖКХ";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 640);
        Size = new Size(1180, 760);
        BackColor = Ui.Back;
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);
        var head = new Panel { Dock = DockStyle.Fill };
        head.Controls.Add(
            new Label
            {
                Text = "ЗАЯВКИ ЖКХ",
                AutoSize = true,
                ForeColor = Ui.Muted,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Location = new Point(0, 2),
            }
        );
        head.Controls.Add(
            new Label
            {
                Text = "ДомСервис",
                AutoSize = true,
                ForeColor = Ui.Navy,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                Location = new Point(0, 21),
            }
        );
        var who = new Label
        {
            Text = $"{u.Name} · {u.Role}",
            AutoSize = true,
            ForeColor = Ui.Ink,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
        };
        head.Controls.Add(who);
        head.Resize += (_, _) => who.Location = new Point(head.Width - who.Width - 5, 25);
        root.Controls.Add(head, 0, 0);
        root.Controls.Add(stats, 0, 1);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var reqTab = new TabPage("Заявки") { BackColor = Color.White };
        tabs.TabPages.Add(reqTab);
        BuildRequests(reqTab);
        if (u.Role != "Слесарь")
        {
            var dir = new TabPage("Квартиры и жильцы") { BackColor = Color.White };
            tabs.TabPages.Add(dir);
            BuildApartments(dir);
        }
        var stat = new TabPage("Статистика") { BackColor = Color.White };
        stat.Controls.Add(analytics);
        analytics.Location = new Point(28, 25);
        tabs.TabPages.Add(stat);
        root.Controls.Add(tabs, 0, 2);
        RefreshAll();
    }

    void BuildRequests(TabPage page)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(9),
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        page.Controls.Add(layout);
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 5, 0, 0),
        };
        filter.Items.AddRange(
            new object[]
            {
                "Все статусы",
                "Новая",
                "Назначена",
                "В работе",
                "Выполнена",
                "Закрыта",
                "Отклонена",
            }
        );
        filter.SelectedIndex = 0;
        filter.SelectedIndexChanged += (_, _) => RefreshRequests();
        bar.Controls.Add(filter);
        search.TextChanged += (_, _) => RefreshRequests();
        bar.Controls.Add(search);
        if (user.Role != "Слесарь")
        {
            var add = Ui.Btn("＋ Новая заявка", true);
            add.Click += (_, _) => Create();
            bar.Controls.Add(add);
        }
        {
            var b = Ui.Btn("Экспорт в Excel");
            b.Click += (_, _) => ExportExcel();
            bar.Controls.Add(b);
        }
        layout.Controls.Add(bar, 0, 0);
        foreach (
            var c in new[]
            {
                ("Number", "Заявка"),
                ("Address", "Адрес и житель"),
                ("Category", "Категория"),
                ("Assigned", "Исполнитель"),
                ("Status", "Статус"),
                ("Created", "Создана"),
                ("Cost", "Стоимость"),
            }
        )
            requests.Columns.Add(c.Item1, c.Item2);
        requests.Columns[0].FillWeight = 75;
        requests.Columns[1].FillWeight = 150;
        requests.Columns[2].FillWeight = 90;
        requests.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && requests.Rows[e.RowIndex].Tag is ServiceRequest r)
                Open(r);
        };
        layout.Controls.Add(requests, 0, 1);
        layout.Controls.Add(
            new Label
            {
                Text = "Дважды щёлкните заявку, чтобы открыть карточку",
                AutoSize = true,
                ForeColor = Ui.Muted,
            },
            0,
            2
        );
    }

    void BuildApartments(TabPage page)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(10),
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(layout);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill };
        bar.Controls.Add(
            new Label
            {
                Text = "Справочник квартир и жильцов",
                AutoSize = true,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Margin = new Padding(4, 10, 15, 4),
            }
        );
        var imp = Ui.Btn("Импорт из Excel");
        imp.Click += (_, _) => ImportExcel();
        bar.Controls.Add(imp);
        layout.Controls.Add(bar, 0, 0);
        apartments.Columns.Add("Address", "Адрес квартиры");
        apartments.Columns.Add("Resident", "Житель");
        apartments.Columns.Add("Phone", "Телефон");
        layout.Controls.Add(apartments, 0, 1);
    }

    void RefreshAll()
    {
        RefreshRequests();
        apartments.Rows.Clear();
        foreach (var a in store.Apartments)
            apartments.Rows.Add(a.Address, a.Resident, a.Phone);
        var items =
            user.Role == "Слесарь"
                ? store.Requests.Where(x => x.AssignedUserId == user.Id).ToList()
                : store.Requests.ToList();
        var done = items.Where(x => x.CompletedAt.HasValue).ToList();
        var days =
            done.Count == 0 ? 0 : done.Average(x => (x.CompletedAt!.Value - x.CreatedAt).TotalDays);
        var revenue = done.Sum(x => x.Cost ?? 0m);
        stats.Controls.Clear();
        Card("Всего заявок", items.Count.ToString(), "Обращения жильцов");
        Card("В работе", items.Count(x => x.Status == "В работе").ToString(), "Назначены слесарям");
        Card("Выполнено", done.Count.ToString(), "Выполненные работы");
        Card("Сумма работ", $"{revenue:N0} ₽", $"Средний срок {days:N1} дн.");
        var reportLines = new List<string> { "Заявки по статусам", "" };
        reportLines.AddRange(items.GroupBy(x => x.Status).Select(g => $"{g.Key}: {g.Count()}"));
        reportLines.AddRange([
            "",
            $"Стоимость работ: {revenue:N2} ₽",
            $"Средний срок выполнения: {days:N1} дня",
            $"Всего заявок: {items.Count}",
        ]);
        analytics.Text = string.Join(Environment.NewLine, reportLines);
    }

    void Card(string title, string value, string note)
    {
        var p = new Panel
        {
            Width = 245,
            Height = 88,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 12, 0),
            BorderStyle = BorderStyle.FixedSingle,
        };
        p.Controls.Add(
            new Label
            {
                Text = title,
                AutoSize = true,
                ForeColor = Ui.Muted,
                Location = new Point(12, 7),
            }
        );
        p.Controls.Add(
            new Label
            {
                Text = value,
                AutoSize = true,
                Font = new Font("Segoe UI", 17, FontStyle.Bold),
                ForeColor = Ui.Ink,
                Location = new Point(12, 26),
            }
        );
        p.Controls.Add(
            new Label
            {
                Text = note,
                AutoSize = true,
                Font = new Font("Segoe UI", 8),
                ForeColor = Ui.Muted,
                Location = new Point(12, 62),
            }
        );
        stats.Controls.Add(p);
    }

    void RefreshRequests()
    {
        if (requests.Columns.Count == 0)
            return;
        var items =
            user.Role == "Слесарь"
                ? store.Requests.Where(x => x.AssignedUserId == user.Id)
                : store.Requests.AsEnumerable();
        if (filter.SelectedItem is string f && f != "Все статусы")
            items = items.Where(x => x.Status == f);
        var q = search.Text.Trim();
        if (q.Length > 0)
            items = items.Where(x =>
                $"{x.Number} {x.Apartment} {x.Resident} {x.Category}".Contains(
                    q,
                    StringComparison.CurrentCultureIgnoreCase
                )
            );
        requests.Rows.Clear();
        foreach (var r in items.OrderByDescending(x => x.CreatedAt))
        {
            var i = requests.Rows.Add(
                r.Number,
                $"{r.Apartment} — {r.Resident}",
                r.Category,
                r.AssignedTo ?? "Не назначен",
                r.Status,
                r.CreatedAt.ToLocalTime()
                    .ToString("dd MMM HH:mm", CultureInfo.GetCultureInfo("ru-RU")),
                r.Cost is null ? "—" : $"{r.Cost:N2} ₽"
            );
            requests.Rows[i].Tag = r;
        }
    }

    void Create()
    {
        using var f = new NewRequestForm(store);
        if (f.ShowDialog(this) != DialogResult.OK)
            return;
        var a = f.Apartment!;
        var r = new ServiceRequest
        {
            Id = store.NextId(),
            Number = $"ЖКХ-{DateTime.UtcNow:yy}-{store.NextSequence():0000}",
            ApartmentId = a.Id,
            Apartment = a.Address,
            Resident = a.Resident,
            Category = f.Category,
            Description = f.Description.Trim(),
            Priority = f.Priority,
            Status = "Новая",
            CreatedAt = DateTime.UtcNow,
            History = [new("Новая", DateTime.UtcNow, user.Name)],
        };
        store.Requests.Add(r);
        store.Save();
        RefreshAll();
    }

    void Open(ServiceRequest r)
    {
        using var f = new RequestForm(store, user, r);
        f.ShowDialog(this);
        RefreshAll();
    }

    void ImportExcel()
    {
        using var d = new OpenFileDialog
        {
            Filter = "Книга Excel (*.xlsx)|*.xlsx",
            Title = "Импорт квартир и жильцов",
        };
        if (d.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            var n = store.ImportApartments(d.FileName);
            RefreshAll();
            MessageBox.Show(
                this,
                $"Импортировано строк: {n}",
                "Готово",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }
        catch (Exception e)
        {
            MessageBox.Show(
                this,
                e.Message,
                "Ошибка импорта",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        }
    }

    void ExportExcel()
    {
        using var d = new SaveFileDialog
        {
            Filter = "Книга Excel (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            AddExtension = true,
            FileName = "zhkh-requests.xlsx",
            Title = "Экспорт заявок в Excel",
        };
        if (d.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            store.ExportExcel(d.FileName, user);
            MessageBox.Show(
                this,
                "Файл Excel сохранён.",
                "Экспорт",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }
        catch (Exception e)
        {
            MessageBox.Show(
                this,
                e.Message,
                "Ошибка экспорта",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }
}
