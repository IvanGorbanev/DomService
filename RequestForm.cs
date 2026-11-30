using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ZhilkomService;

internal sealed class RequestForm : Form
{
    readonly AppStore store;
    readonly AppUser user;
    readonly ServiceRequest item;
    readonly FlowLayoutPanel actions = new() { Dock = DockStyle.Fill, WrapContents = true };
    readonly ComboBox plumber = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    readonly NumericUpDown cost = new()
    {
        Minimum = 0,
        Maximum = 10000000,
        DecimalPlaces = 2,
        Width = 130,
    };
    readonly TextBox note = new() { Width = 210, MaxLength = 300 };

    public RequestForm(AppStore s, AppUser u, ServiceRequest r)
    {
        store = s;
        user = u;
        item = r;
        Text = $"Карточка заявки {r.Number}";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(700, 620);
        MinimumSize = new Size(620, 520);
        BackColor = Color.White;
        Build();
    }

    void Build()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(22),
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        Controls.Add(root);
        root.Controls.Add(
            new Label
            {
                Text = $"{item.Number}   ·   {item.Status}",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Ui.Navy,
                TextAlign = ContentAlignment.MiddleLeft,
            },
            0,
            0
        );
        root.Controls.Add(
            new Label
            {
                Text = string.Join(
                    Environment.NewLine,
                    new[]
                    {
                        $"Адрес: {item.Apartment}",
                        $"Житель: {item.Resident}",
                        $"Категория: {item.Category}   ·   Приоритет: {item.Priority}",
                        $"Исполнитель: {item.AssignedTo ?? "не назначен"}",
                        $"Создана: {item.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}",
                    }
                ),
                Dock = DockStyle.Fill,
                Font = Ui.Body,
            },
            0,
            1
        );
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
        };
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        body.Controls.Add(
            new TextBox
            {
                Text = item.Description,
                Multiline = true,
                ReadOnly = true,
                Dock = DockStyle.Fill,
                BackColor = Ui.Back,
            },
            0,
            0
        );
        var history = new ListBox { Dock = DockStyle.Fill };
        foreach (var h in item.History.OrderByDescending(x => x.AtUtc))
            history.Items.Add($"{h.Status} — {h.AtUtc.ToLocalTime():dd.MM HH:mm} — {h.Actor}");
        body.Controls.Add(history, 0, 1);
        root.Controls.Add(body, 0, 2);
        root.Controls.Add(actions, 0, 3);
        BuildActions();
    }

    void BuildActions()
    {
        bool dispatch = user.Role is "Администратор" or "Диспетчер";
        bool admin = user.Role == "Администратор",
            owner = item.AssignedUserId == user.Id;
        if (dispatch && (item.Status is "Новая" or "Назначена"))
        {
            actions.Controls.Add(
                new Label
                {
                    Text = "Назначить:",
                    AutoSize = true,
                    Padding = new Padding(5, 9, 0, 0),
                }
            );
            foreach (var p in store.Users.Where(x => x.Role == "Слесарь"))
                plumber.Items.Add(p);
            if (item.AssignedUserId is int id)
                for (int i = 0; i < plumber.Items.Count; i++)
                    if (((AppUser)plumber.Items[i]!).Id == id)
                        plumber.SelectedIndex = i;
            if (plumber.SelectedIndex < 0 && plumber.Items.Count > 0)
                plumber.SelectedIndex = 0;
            actions.Controls.Add(plumber);
            var b = Ui.Btn("Назначить", true);
            b.Click += (_, _) =>
            {
                if (plumber.SelectedItem is not AppUser p)
                {
                    Warn("В справочнике нет слесарей.");
                    return;
                }
                item.AssignedUserId = p.Id;
                item.AssignedTo = p.Name;
                ChangeStatus("Назначена");
            };
            actions.Controls.Add(b);
        }
        if (item.Status == "Назначена" && (admin || owner))
        {
            var b = Ui.Btn("Взять в работу", true);
            b.Click += (_, _) => ChangeStatus("В работе");
            actions.Controls.Add(b);
        }
        if (item.Status == "В работе" && (admin || owner))
        {
            actions.Controls.Add(
                new Label
                {
                    Text = "Стоимость ₽",
                    AutoSize = true,
                    Padding = new Padding(4, 9, 0, 0),
                }
            );
            actions.Controls.Add(cost);
            actions.Controls.Add(
                new Label
                {
                    Text = "Результат",
                    AutoSize = true,
                    Padding = new Padding(4, 9, 0, 0),
                }
            );
            actions.Controls.Add(note);
            var b = Ui.Btn("Выполнена", true);
            b.Click += (_, _) =>
            {
                item.Cost = cost.Value;
                item.WorkNote = note.Text.Trim();
                ChangeStatus("Выполнена");
            };
            actions.Controls.Add(b);
        }
        if (dispatch && item.Status == "Выполнена")
        {
            var b = Ui.Btn("Закрыть заявку", true);
            b.Click += (_, _) => ChangeStatus("Закрыта");
            actions.Controls.Add(b);
        }
        if (dispatch && (item.Status is "Новая" or "Назначена"))
        {
            var b = Ui.Btn("Отклонить");
            b.Click += (_, _) =>
            {
                var reason = Prompt(this);
                if (string.IsNullOrWhiteSpace(reason))
                    return;
                item.RejectionReason = reason;
                ChangeStatus("Отклонена");
            };
            actions.Controls.Add(b);
        }
    }

    void ChangeStatus(string status)
    {
        var now = DateTime.UtcNow;
        item.Status = status;
        if (status == "Выполнена")
            item.CompletedAt = now;
        if (status is "Закрыта" or "Отклонена")
            item.ClosedAt = now;
        item.History.Add(new(status, now, user.Name));
        store.Save();
        DialogResult = DialogResult.OK;
        Close();
    }

    void Warn(string text) =>
        MessageBox.Show(this, text, "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    static string? Prompt(IWin32Window owner)
    {
        using var f = new Form
        {
            Text = "Причина отклонения",
            Size = new Size(410, 175),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
        };
        var t = new TextBox
        {
            Location = new Point(15, 20),
            Width = 360,
            MaxLength = 300,
        };
        var ok = Ui.Btn("Отклонить", true);
        ok.Location = new Point(245, 70);
        ok.Click += (_, _) =>
        {
            f.DialogResult = DialogResult.OK;
            f.Close();
        };
        f.Controls.Add(t);
        f.Controls.Add(ok);
        f.AcceptButton = ok;
        return f.ShowDialog(owner) == DialogResult.OK ? t.Text : null;
    }
}
