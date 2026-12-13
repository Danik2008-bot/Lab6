using Hospital.BusinessObjects;

namespace Hospital.Services;

/// <summary>Строка списка ЭМК для отображения: уже содержит имена вместо идентификаторов.</summary>
public record EmrListItem(
    Guid EmrId,
    string PatientName,
    string DepartmentName,
    string AttendingDoctorName,
    DateTime AdmittedAt,
    EmrStatus Status);
