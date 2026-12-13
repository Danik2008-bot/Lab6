using System.Globalization;
using System.Xml.Linq;

namespace Hospital.DataLayer;

/// <summary>
/// Общая часть DAO: чтение и запись одного XML-файла, вспомогательные методы
/// для преобразования значений (всегда в инвариантной культуре).
/// </summary>
public abstract class XmlStore
{
    private readonly string _path;
    private readonly string _rootName;

    protected XmlStore(string path, string rootName)
    {
        _path = path;
        _rootName = rootName;
    }

    protected XDocument Load()
    {
        if (!File.Exists(_path))
            return new XDocument(new XElement(_rootName));
        return XDocument.Load(_path);
    }

    protected void Save(XDocument doc)
    {
        string? dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        // сначала пишем во временный файл, чтобы не потерять данные при сбое
        string tmp = _path + ".tmp";
        doc.Save(tmp);
        File.Move(tmp, _path, overwrite: true);
    }

    protected static string Str(DateTime value) => value.ToString("o", CultureInfo.InvariantCulture);

    protected static DateTime ParseDate(string? value) =>
        DateTime.Parse(value ?? "", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    protected static DateTime? ParseNullableDate(string? value) =>
        string.IsNullOrEmpty(value) ? null : ParseDate(value);

    protected static Guid? ParseNullableGuid(string? value) =>
        string.IsNullOrEmpty(value) ? null : Guid.Parse(value);

    protected static int ParseInt(string? value) =>
        int.Parse(value ?? "0", CultureInfo.InvariantCulture);
}
