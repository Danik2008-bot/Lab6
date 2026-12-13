using Hospital.BusinessObjects;
using Hospital.DataLayer;

namespace Hospital.Services;

/// <summary>Начальные данные: отделения, врачи и медсёстры. Создаются один раз, если хранилище пустое.</summary>
internal static class SeedData
{
    public static void EnsureCreated(IDepartmentDao departments, IStaffDao staff)
    {
        if (departments.GetAll().Count > 0)
            return;

        var cardiology = Add(departments, "Кардиологическое");
        var surgery = Add(departments, "Хирургическое");
        var neurology = Add(departments, "Неврологическое");

        // дежурные врачи (приёмное отделение)
        staff.Save(new Doctor { LastName = "Волков", FirstName = "Андрей", MiddleName = "Петрович",
            BirthDate = new DateTime(1980, 3, 14), Specialty = "Терапевт", IsDutyDoctor = true });
        staff.Save(new Doctor { LastName = "Орлова", FirstName = "Светлана", MiddleName = "Игоревна",
            BirthDate = new DateTime(1985, 9, 2), Specialty = "Терапевт", IsDutyDoctor = true });

        AddTeam(staff, cardiology,
            ("Соколов", "Дмитрий", "Алексеевич", "Кардиолог"),
            ("Белова", "Ирина", "Сергеевна", "Кардиолог"),
            ("Кузнецова", "Анна", "Павловна"), ("Попова", "Елена", "Викторовна"));
        AddTeam(staff, surgery,
            ("Морозов", "Игорь", "Николаевич", "Хирург"),
            ("Фёдоров", "Максим", "Олегович", "Хирург"),
            ("Новикова", "Ольга", "Андреевна"), ("Лебедева", "Мария", "Юрьевна"));
        AddTeam(staff, neurology,
            ("Зайцев", "Владимир", "Иванович", "Невролог"),
            ("Тихонова", "Наталья", "Михайловна", "Невролог"),
            ("Крылова", "Татьяна", "Борисовна"), ("Мазур", "Юлия", "Евгеньевна"));
    }

    private static Department Add(IDepartmentDao dao, string name)
    {
        var d = new Department { Name = name };
        dao.Save(d);
        return d;
    }

    private static void AddTeam(IStaffDao staff, Department dep,
        (string last, string first, string middle, string spec) doctor1,
        (string last, string first, string middle, string spec) doctor2,
        (string last, string first, string middle) nurse1,
        (string last, string first, string middle) nurse2)
    {
        foreach (var d in new[] { doctor1, doctor2 })
            staff.Save(new Doctor { LastName = d.last, FirstName = d.first, MiddleName = d.middle,
                BirthDate = new DateTime(1975, 6, 1), Specialty = d.spec, DepartmentId = dep.Id });
        foreach (var n in new[] { nurse1, nurse2 })
            staff.Save(new Nurse { LastName = n.last, FirstName = n.first, MiddleName = n.middle,
                BirthDate = new DateTime(1990, 1, 1), DepartmentId = dep.Id });
    }
}
