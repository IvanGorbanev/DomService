using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ZhilkomService;

internal sealed class LoginForm : Form
{
    readonly AppStore store;
    readonly TextBox login = new() { Text = "dispatcher", Width = 300 };
    readonly TextBox password = new()
    {
        Text = "disp123",
        UseSystemPasswordChar = true,
        Width = 300,
    };
    readonly Label error = new() { AutoSize = true, ForeColor = Color.Firebrick };

    public LoginForm(AppStore s)
    {
        store = s;
        Text = "ДомСервис — вход";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(430, 500);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Ui.Back;
        var panel = new Panel
        {
            Size = new Size(350, 430),
            BackColor = Color.White,
            Padding = new Padding(25),
            Location = new Point(40, 35),
            BorderStyle = BorderStyle.FixedSingle,
        };
        Controls.Add(panel);
        panel.Controls.Add(
            new Label
            {
                Text = "Д",
                Size = new Size(48, 48),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Ui.Blue,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                Location = new Point(25, 22),
            }
        );
        panel.Controls.Add(
            new Label
            {
                Text = "УПРАВЛЯЮЩАЯ КОМПАНИЯ",
                AutoSize = true,
                ForeColor = Ui.Muted,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Location = new Point(25, 85),
            }
        );
        panel.Controls.Add(
            new Label
            {
                Text = "ДомСервис",
                AutoSize = true,
                ForeColor = Ui.Ink,
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                Location = new Point(25, 107),
            }
        );
        panel.Controls.Add(
            new Label
            {
                Text = "Рабочее место для заявок жильцов",
                AutoSize = true,
                ForeColor = Ui.Muted,
                Location = new Point(25, 147),
            }
        );
        panel.Controls.Add(
            new Label
            {
                Text = "Логин",
                AutoSize = true,
                Location = new Point(25, 190),
            }
        );
        login.Location = new Point(25, 212);
        panel.Controls.Add(login);
        panel.Controls.Add(
            new Label
            {
                Text = "Пароль",
                AutoSize = true,
                Location = new Point(25, 250),
            }
        );
        password.Location = new Point(25, 272);
        panel.Controls.Add(password);
        var enter = Ui.Btn("Войти в систему", true);
        enter.Location = new Point(25, 315);
        enter.Width = 300;
        enter.Height = 40;
        enter.Click += (_, _) => Login();
        panel.Controls.Add(enter);
        error.Location = new Point(25, 362);
        panel.Controls.Add(error);
        panel.Controls.Add(
            new Label
            {
                Text = "Демо-доступ: dispatcher / disp123\nadmin / admin123 · plumber / plumb123",
                AutoSize = true,
                ForeColor = Ui.Muted,
                Location = new Point(25, 390),
            }
        );
        AcceptButton = enter;
    }

    void Login()
    {
        var u = store.Users.FirstOrDefault(x =>
            x.Login.Equals(login.Text.Trim(), StringComparison.OrdinalIgnoreCase)
            && x.Password == password.Text
        );
        if (u == null)
        {
            error.Text = "Неверный логин или пароль";
            return;
        }
        Hide();
        using var f = new MainForm(store, u);
        f.ShowDialog(this);
        Close();
    }
}
