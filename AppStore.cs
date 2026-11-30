using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ZhilkomService;

internal sealed class AppStore
{
    readonly object gate = new();
    readonly string folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ДомСервис",
        "App_Data"
    );
    int sequence;
    public List<ServiceRequest> Requests { get; private set; } = [];
    public List<Apartment> Apartments { get; private set; } = [];
    public List<AppUser> Users { get; } =
    [
        new(1, "admin", "admin123", "Ирина Орлова", "Администратор"),
        new(2, "dispatcher", "disp123", "Ольга Диспетчерова", "Диспетчер"),
        new(3, "plumber", "plumb123", "Алексей Слесарев", "Слесарь"),
        new(4, "plumber2", "plumb123", "Павел Мастер", "Слесарь"),
    ];
    string RequestPath => Path.Combine(folder, "zhkh-data.json");
    string ApartmentPath => Path.Combine(folder, "apartments.json");

    public AppStore()
    {
        Directory.CreateDirectory(folder);
        Apartments =
        [
            new(1, "ул. Лесная, 12, кв. 8", "Анна Смирнова", "+7 900 123-45-01"),
            new(2, "ул. Лесная, 12, кв. 17", "Иван Петров", "+7 900 123-45-02"),
            new(3, "пр-т Мира, 5, кв. 24", "Мария Волкова", "+7 900 123-45-03"),
            new(4, "ул. Садовая, 31, кв. 6", "Сергей Кузнецов", "+7 900 123-45-04"),
        ];
        try
        {
            if (File.Exists(ApartmentPath))
                Apartments = JsonSerializer.Deserialize<List<Apartment>>(
                    File.ReadAllText(ApartmentPath)
                ) ?? Apartments;
        }
        catch { }
        try
        {
            if (File.Exists(RequestPath))
                Requests = JsonSerializer.Deserialize<List<ServiceRequest>>(
                    File.ReadAllText(RequestPath)
                ) ?? [];
        }
        catch { }
        if (Requests.Count == 0)
            Seed();
        sequence = Requests.Count + 1;
        Save();
        SaveApartments();
    }

    void Seed()
    {
        var n = DateTime.UtcNow;
        Requests =
        [
            new()
            {
                Id = 1,
                Number = "ЖКХ-26-0001",
                ApartmentId = 1,
                Apartment = Apartments[0].Address,
                Resident = Apartments[0].Resident,
                Category = "Сантехника",
                Description = "Подтекает кран на кухне.",
                Status = "Новая",
                CreatedAt = n.AddHours(-5),
                History = [new("Новая", n.AddHours(-5), "Ольга Диспетчерова")],
            },
            new()
            {
                Id = 2,
                Number = "ЖКХ-26-0002",
                ApartmentId = 2,
                Apartment = Apartments[1].Address,
                Resident = Apartments[1].Resident,
                Category = "Электрика",
                Description = "Не работает свет в коридоре.",
                Priority = "Высокий",
                Status = "Назначена",
                AssignedUserId = 3,
                AssignedTo = Users[2].Name,
                CreatedAt = n.AddDays(-1),
                History =
                [
                    new("Новая", n.AddDays(-1), "Диспетчер"),
                    new("Назначена", n.AddHours(-20), "Диспетчер"),
                ],
            },
            new()
            {
                Id = 3,
                Number = "ЖКХ-26-0003",
                ApartmentId = 3,
                Apartment = Apartments[2].Address,
                Resident = Apartments[2].Resident,
                Category = "Отопление",
                Description = "Радиатор холодный в спальне.",
                Priority = "Высокий",
                Status = "Выполнена",
                AssignedUserId = 3,
                AssignedTo = Users[2].Name,
                CreatedAt = n.AddDays(-3),
                CompletedAt = n.AddDays(-2),
                Cost = 1800,
                History =
                [
                    new("Новая", n.AddDays(-3), "Диспетчер"),
                    new("Назначена", n.AddDays(-3).AddHours(1), "Диспетчер"),
                    new("В работе", n.AddDays(-2).AddHours(-3), "Алексей Слесарев"),
                    new("Выполнена", n.AddDays(-2), "Алексей Слесарев"),
                ],
            },
        ];
    }

    public int NextId() => Requests.Count == 0 ? 1 : Requests.Max(x => x.Id) + 1;

    public int NextSequence() => sequence++;

    public int NextApartmentId() => Apartments.Count == 0 ? 1 : Apartments.Max(x => x.Id) + 1;

    public void Save()
    {
        lock (gate)
            File.WriteAllText(
                RequestPath,
                JsonSerializer.Serialize(
                    Requests,
                    new JsonSerializerOptions { WriteIndented = true }
                )
            );
    }

    public void SaveApartments()
    {
        lock (gate)
            File.WriteAllText(
                ApartmentPath,
                JsonSerializer.Serialize(
                    Apartments,
                    new JsonSerializerOptions { WriteIndented = true }
                )
            );
    }

    public int ImportApartments(string path)
    {
        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheets.FirstOrDefault(x => x.FirstRowUsed() is not null);
        if (sheet is null)
            throw new InvalidDataException("В файле Excel нет листа с данными.");

        var header = sheet.FirstRowUsed()!;
        var headerRow = header.RowNumber();
        var lastColumn = header.LastCellUsed()?.Address.ColumnNumber ?? 0;
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var column = 1; column <= lastColumn; column++)
        {
            var name = header.Cell(column).GetString().Trim();
            if (name.Length > 0)
                headers.TryAdd(name, column);
        }
        int Find(params string[] names) =>
            names.Select(name => headers.GetValueOrDefault(name)).FirstOrDefault(column => column > 0);
        var addressColumn = Find("адрес", "address");
        var residentColumn = Find("житель", "фио", "resident", "name");
        var phoneColumn = Find("телефон", "phone");
        if (addressColumn == 0 || residentColumn == 0)
            throw new InvalidDataException(
                "В первой строке нужны заголовки «Адрес» и «Житель». Колонка «Телефон» необязательна."
            );

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? headerRow;
        var count = 0;
        foreach (var row in Enumerable.Range(headerRow + 1, lastRow - headerRow))
        {
            var address = sheet.Cell(row, addressColumn).GetString().Trim();
            var resident = sheet.Cell(row, residentColumn).GetString().Trim();
            if (address.Length == 0 || resident.Length == 0)
                continue;
            var phone = phoneColumn == 0 ? "" : sheet.Cell(row, phoneColumn).GetString().Trim();
            var old = Apartments.FirstOrDefault(x =>
                x.Address.Equals(address, StringComparison.OrdinalIgnoreCase)
            );
            if (old != null)
                Apartments[Apartments.IndexOf(old)] = old with
                {
                    Resident = resident,
                    Phone = phone,
                };
            else
                Apartments.Add(new(NextApartmentId(), address, resident, phone));
            count++;
        }
        if (count == 0)
            throw new InvalidDataException("Не найдено корректных строк для импорта.");
        SaveApartments();
        return count;
    }

    public void ExportExcel(string path, AppUser user)
    {
        var list =
            user.Role == "Слесарь"
                ? Requests.Where(x => x.AssignedUserId == user.Id).ToList()
                : Requests.ToList();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Заявки");
        var headers = new[]
        {
            "Номер",
            "Адрес",
            "Житель",
            "Категория",
            "Описание",
            "Статус",
            "Исполнитель",
            "Создана",
            "Завершена",
            "Стоимость",
        };
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = sheet.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#3569DC");
            cell.Style.Font.FontColor = XLColor.White;
        }
        for (int i = 0; i < list.Count; i++)
        {
            var r = list[i];
            var row = i + 2;
            sheet.Cell(row, 1).Value = r.Number;
            sheet.Cell(row, 2).Value = r.Apartment;
            sheet.Cell(row, 3).Value = r.Resident;
            sheet.Cell(row, 4).Value = r.Category;
            sheet.Cell(row, 5).Value = r.Description;
            sheet.Cell(row, 6).Value = r.Status;
            sheet.Cell(row, 7).Value = r.AssignedTo ?? "";
            sheet.Cell(row, 8).Value = r.CreatedAt.ToLocalTime();
            sheet.Cell(row, 8).Style.DateFormat.Format = "dd.mm.yyyy hh:mm";
            if (r.CompletedAt.HasValue)
            {
                sheet.Cell(row, 9).Value = r.CompletedAt.Value.ToLocalTime();
                sheet.Cell(row, 9).Style.DateFormat.Format = "dd.mm.yyyy hh:mm";
            }
            if (r.Cost.HasValue)
            {
                sheet.Cell(row, 10).Value = (double)r.Cost.Value;
                sheet.Cell(row, 10).Style.NumberFormat.Format = "#,##0.00";
            }
        }
        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, list.Count + 1, headers.Length).SetAutoFilter();
        sheet.Columns().AdjustToContents();
        workbook.SaveAs(path);
    }
}
