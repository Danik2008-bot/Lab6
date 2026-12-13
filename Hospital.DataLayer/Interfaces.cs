using Hospital.BusinessObjects;

namespace Hospital.DataLayer;

public interface IPatientDao
{
    List<Patient> GetAll();
    Patient? GetById(Guid id);
    /// <summary>Добавляет пациента или обновляет существующего (по Id).</summary>
    void Save(Patient patient);
    void Delete(Guid id);
}

public interface IDepartmentDao
{
    List<Department> GetAll();
    Department? GetById(Guid id);
    void Save(Department department);
}

public interface IStaffDao
{
    List<Doctor> GetDoctors();
    List<Nurse> GetNurses();
    Staff? GetById(Guid id);
    void Save(Staff staff);
}

public interface IEmrDao
{
    List<Emr> GetAll();
    Emr? GetById(Guid id);
    Emr? GetActiveByPatient(Guid patientId);
    void Save(Emr emr);
    void Delete(Guid id);
}
