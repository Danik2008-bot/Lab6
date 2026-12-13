using System.Xml.Linq;
using Hospital.BusinessObjects;

namespace Hospital.DataLayer;

/// <summary>Врачи и медсёстры хранятся в одном файле staff.xml.</summary>
public class StaffDao : XmlStore, IStaffDao
{
    public StaffDao(string dataFolder)
        : base(Path.Combine(dataFolder, "staff.xml"), "Staff") { }

    public List<Doctor> GetDoctors() =>
        Load().Root!.Elements("Doctor").Select(ReadDoctor).ToList();

    public List<Nurse> GetNurses() =>
        Load().Root!.Elements("Nurse").Select(ReadNurse).ToList();

    public Staff? GetById(Guid id) =>
        GetDoctors().Cast<Staff>().Concat(GetNurses()).FirstOrDefault(s => s.Id == id);

    public void Save(Staff staff)
    {
        var doc = Load();
        var existing = doc.Root!.Elements()
            .FirstOrDefault(e => (Guid)e.Attribute("Id")! == staff.Id);

        XElement element = staff switch
        {
            Doctor d => new XElement("Doctor",
                Common(d),
                new XAttribute("Specialty", d.Specialty),
                new XAttribute("IsDutyDoctor", d.IsDutyDoctor),
                new XAttribute("DepartmentId", d.DepartmentId?.ToString() ?? "")),
            Nurse n => new XElement("Nurse",
                Common(n),
                new XAttribute("DepartmentId", n.DepartmentId?.ToString() ?? "")),
            _ => throw new NotSupportedException("Неизвестный тип сотрудника.")
        };

        if (existing != null) existing.ReplaceWith(element);
        else doc.Root.Add(element);
        Save(doc);
    }

    private static object[] Common(Person p) => new object[]
    {
        new XAttribute("Id", p.Id),
        new XAttribute("LastName", p.LastName),
        new XAttribute("FirstName", p.FirstName),
        new XAttribute("MiddleName", p.MiddleName),
        new XAttribute("BirthDate", Str(p.BirthDate))
    };

    private static Doctor ReadDoctor(XElement e) => new()
    {
        Id = (Guid)e.Attribute("Id")!,
        LastName = (string?)e.Attribute("LastName") ?? "",
        FirstName = (string?)e.Attribute("FirstName") ?? "",
        MiddleName = (string?)e.Attribute("MiddleName") ?? "",
        BirthDate = ParseDate((string?)e.Attribute("BirthDate")),
        Specialty = (string?)e.Attribute("Specialty") ?? "",
        IsDutyDoctor = (bool?)e.Attribute("IsDutyDoctor") ?? false,
        DepartmentId = ParseNullableGuid((string?)e.Attribute("DepartmentId"))
    };

    private static Nurse ReadNurse(XElement e) => new()
    {
        Id = (Guid)e.Attribute("Id")!,
        LastName = (string?)e.Attribute("LastName") ?? "",
        FirstName = (string?)e.Attribute("FirstName") ?? "",
        MiddleName = (string?)e.Attribute("MiddleName") ?? "",
        BirthDate = ParseDate((string?)e.Attribute("BirthDate")),
        DepartmentId = ParseNullableGuid((string?)e.Attribute("DepartmentId"))
    };
}
