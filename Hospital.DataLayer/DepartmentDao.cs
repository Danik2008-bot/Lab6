using System.Xml.Linq;
using Hospital.BusinessObjects;

namespace Hospital.DataLayer;

public class DepartmentDao : XmlStore, IDepartmentDao
{
    public DepartmentDao(string dataFolder)
        : base(Path.Combine(dataFolder, "departments.xml"), "Departments") { }

    public List<Department> GetAll() =>
        Load().Root!.Elements("Department").Select(Read).ToList();

    public Department? GetById(Guid id) => GetAll().FirstOrDefault(d => d.Id == id);

    public void Save(Department department)
    {
        var doc = Load();
        var existing = doc.Root!.Elements("Department")
            .FirstOrDefault(e => (Guid)e.Attribute("Id")! == department.Id);

        var element = new XElement("Department",
            new XAttribute("Id", department.Id),
            new XAttribute("Name", department.Name));

        if (existing != null) existing.ReplaceWith(element);
        else doc.Root.Add(element);
        Save(doc);
    }

    private static Department Read(XElement e) => new()
    {
        Id = (Guid)e.Attribute("Id")!,
        Name = (string?)e.Attribute("Name") ?? ""
    };
}
