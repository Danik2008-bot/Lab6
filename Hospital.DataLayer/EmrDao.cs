using System.Xml.Linq;
using Hospital.BusinessObjects;

namespace Hospital.DataLayer;

/// <summary>ЭМК хранятся вместе с назначениями (элементы Injection, Tablet, Diagnostic, Preventive).</summary>
public class EmrDao : XmlStore, IEmrDao
{
    public EmrDao(string dataFolder)
        : base(Path.Combine(dataFolder, "emrs.xml"), "Emrs") { }

    public List<Emr> GetAll() =>
        Load().Root!.Elements("Emr").Select(Read).ToList();

    public Emr? GetById(Guid id) => GetAll().FirstOrDefault(e => e.Id == id);

    public Emr? GetActiveByPatient(Guid patientId) =>
        GetAll().FirstOrDefault(e => e.PatientId == patientId && e.Status == EmrStatus.Active);

    public void Save(Emr emr)
    {
        var doc = Load();
        var existing = doc.Root!.Elements("Emr")
            .FirstOrDefault(e => (Guid)e.Attribute("Id")! == emr.Id);

        var element = new XElement("Emr",
            new XAttribute("Id", emr.Id),
            new XAttribute("PatientId", emr.PatientId),
            new XAttribute("CreatedByDoctorId", emr.CreatedByDoctorId),
            new XAttribute("CreatedAt", Str(emr.CreatedAt)),
            new XAttribute("InitialDiagnosis", emr.InitialDiagnosis),
            new XAttribute("DepartmentId", emr.DepartmentId),
            new XAttribute("AttendingDoctorId", emr.AttendingDoctorId?.ToString() ?? ""),
            new XAttribute("Status", emr.Status),
            new XAttribute("DischargedAt", emr.DischargedAt.HasValue ? Str(emr.DischargedAt.Value) : ""),
            new XAttribute("DischargeReason", emr.DischargeReason),
            new XElement("Appointments", emr.Appointments.Select(Write)));

        if (existing != null) existing.ReplaceWith(element);
        else doc.Root.Add(element);
        Save(doc);
    }

    public void Delete(Guid id)
    {
        var doc = Load();
        doc.Root!.Elements("Emr")
            .Where(e => (Guid)e.Attribute("Id")! == id)
            .Remove();
        Save(doc);
    }

    // ---------- запись назначений ----------

    private static XElement Write(Appointment a)
    {
        string name = a switch
        {
            InjectionAppointment => "Injection",
            TabletAppointment => "Tablet",
            DiagnosticAppointment => "Diagnostic",
            PreventiveAppointment => "Preventive",
            _ => throw new NotSupportedException("Неизвестный тип назначения.")
        };

        var e = new XElement(name,
            new XAttribute("Id", a.Id),
            new XAttribute("Title", a.Title),
            new XAttribute("PrescribedAt", Str(a.PrescribedAt)),
            new XAttribute("PrescribedByDoctorId", a.PrescribedByDoctorId),
            new XAttribute("Status", a.Status),
            new XAttribute("CompletedAt", a.CompletedAt.HasValue ? Str(a.CompletedAt.Value) : ""),
            new XAttribute("CompletedByStaffId", a.CompletedByStaffId?.ToString() ?? ""),
            new XAttribute("CompletedByName", a.CompletedByName));

        if (a is InjectionAppointment inj)
            e.Add(new XAttribute("Count", inj.Count));
        if (a is TabletAppointment tab)
        {
            e.Add(new XAttribute("Dosage", tab.Dosage));
            e.Add(new XAttribute("Days", tab.Days));
        }
        return e;
    }

    // ---------- чтение ----------

    private static Emr Read(XElement e)
    {
        var emr = new Emr
        {
            Id = (Guid)e.Attribute("Id")!,
            PatientId = (Guid)e.Attribute("PatientId")!,
            CreatedByDoctorId = (Guid)e.Attribute("CreatedByDoctorId")!,
            CreatedAt = ParseDate((string?)e.Attribute("CreatedAt")),
            InitialDiagnosis = (string?)e.Attribute("InitialDiagnosis") ?? "",
            DepartmentId = (Guid)e.Attribute("DepartmentId")!,
            AttendingDoctorId = ParseNullableGuid((string?)e.Attribute("AttendingDoctorId")),
            Status = Enum.Parse<EmrStatus>((string?)e.Attribute("Status") ?? nameof(EmrStatus.Active)),
            DischargedAt = ParseNullableDate((string?)e.Attribute("DischargedAt")),
            DischargeReason = (string?)e.Attribute("DischargeReason") ?? ""
        };

        var appointments = e.Element("Appointments")?.Elements() ?? Enumerable.Empty<XElement>();
        foreach (var a in appointments)
            emr.Appointments.Add(ReadAppointment(a));
        return emr;
    }

    private static Appointment ReadAppointment(XElement e)
    {
        Appointment a = e.Name.LocalName switch
        {
            "Injection" => new InjectionAppointment { Count = ParseInt((string?)e.Attribute("Count")) },
            "Tablet" => new TabletAppointment
            {
                Dosage = (string?)e.Attribute("Dosage") ?? "",
                Days = ParseInt((string?)e.Attribute("Days"))
            },
            "Diagnostic" => new DiagnosticAppointment(),
            "Preventive" => new PreventiveAppointment(),
            _ => throw new InvalidDataException($"Неизвестный элемент назначения: {e.Name}")
        };

        a.Id = (Guid)e.Attribute("Id")!;
        a.Title = (string?)e.Attribute("Title") ?? "";
        a.PrescribedAt = ParseDate((string?)e.Attribute("PrescribedAt"));
        a.PrescribedByDoctorId = (Guid)e.Attribute("PrescribedByDoctorId")!;
        a.Status = Enum.Parse<AppointmentStatus>((string?)e.Attribute("Status") ?? nameof(AppointmentStatus.Prescribed));
        a.CompletedAt = ParseNullableDate((string?)e.Attribute("CompletedAt"));
        a.CompletedByStaffId = ParseNullableGuid((string?)e.Attribute("CompletedByStaffId"));
        a.CompletedByName = (string?)e.Attribute("CompletedByName") ?? "";
        return a;
    }
}
