using System.Xml.Linq;
using Hospital.BusinessObjects;

namespace Hospital.DataLayer;

public class PatientDao : XmlStore, IPatientDao
{
    public PatientDao(string dataFolder)
        : base(Path.Combine(dataFolder, "patients.xml"), "Patients") { }

    public List<Patient> GetAll() =>
        Load().Root!.Elements("Patient").Select(Read).ToList();

    public Patient? GetById(Guid id) => GetAll().FirstOrDefault(p => p.Id == id);

    public void Save(Patient patient)
    {
        var doc = Load();
        var existing = doc.Root!.Elements("Patient")
            .FirstOrDefault(e => (Guid)e.Attribute("Id")! == patient.Id);

        var element = new XElement("Patient",
            new XAttribute("Id", patient.Id),
            new XAttribute("LastName", patient.LastName),
            new XAttribute("FirstName", patient.FirstName),
            new XAttribute("MiddleName", patient.MiddleName),
            new XAttribute("BirthDate", Str(patient.BirthDate)),
            new XAttribute("Gender", patient.Gender),
            new XAttribute("Phone", patient.Phone),
            new XAttribute("Address", patient.Address));

        if (existing != null) existing.ReplaceWith(element);
        else doc.Root.Add(element);
        Save(doc);
    }

    public void Delete(Guid id)
    {
        var doc = Load();
        doc.Root!.Elements("Patient")
            .Where(e => (Guid)e.Attribute("Id")! == id)
            .Remove();
        Save(doc);
    }

    private static Patient Read(XElement e) => new()
    {
        Id = (Guid)e.Attribute("Id")!,
        LastName = (string?)e.Attribute("LastName") ?? "",
        FirstName = (string?)e.Attribute("FirstName") ?? "",
        MiddleName = (string?)e.Attribute("MiddleName") ?? "",
        BirthDate = ParseDate((string?)e.Attribute("BirthDate")),
        Gender = Enum.Parse<Gender>((string?)e.Attribute("Gender") ?? nameof(Gender.Male)),
        Phone = (string?)e.Attribute("Phone") ?? "",
        Address = (string?)e.Attribute("Address") ?? ""
    };
}
