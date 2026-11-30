using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ZhilkomService;

internal sealed record AppUser(int Id, string Login, string Password, string Name, string Role)
{
    public override string ToString() => Name;
}

internal sealed record Apartment(int Id, string Address, string Resident, string Phone)
{
    public override string ToString() => Address + " — " + Resident;
}

internal sealed record HistoryEntry(string Status, DateTime AtUtc, string Actor);

internal sealed class ServiceRequest
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int ApartmentId { get; set; }
    public string Apartment { get; set; } = "";
    public string Resident { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string Priority { get; set; } = "Обычный";
    public string Status { get; set; } = "Новая";
    public int? AssignedUserId { get; set; }
    public string? AssignedTo { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal? Cost { get; set; }
    public string? WorkNote { get; set; }
    public string? RejectionReason { get; set; }
    public List<HistoryEntry> History { get; set; } = [];
}
