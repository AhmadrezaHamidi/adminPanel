using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace FacilityManagement.Application.Handler.Shared;

/// <summary>
/// خروجی اکسل (xlsx) بدون کتابخانه: یک شیت راست‌به‌چپ، سرتیتر پررنگ، متن به‌صورت inlineStr و عدد به‌صورت عدد.
/// متن در xlsx فرمول اجرا نمی‌کند، پس مشکل «CSV injection» خروجی قبلی این‌جا وجود ندارد.
/// خروجی یک MemoryStream در ابتدای جریان است که مستقیم به ذخیره‌ساز (Minio) داده می‌شود.
/// </summary>
public static class Xlsx
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static MemoryStream Build(string sheetName, IReadOnlyList<string> header, IEnumerable<IEnumerable<object?>> rows)
    {
        var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "[Content_Types].xml", w =>
            {
                w.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
                Default(w, "rels", "application/vnd.openxmlformats-package.relationships+xml");
                Default(w, "xml", "application/xml");
                Override(w, "/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                Override(w, "/xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                Override(w, "/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
                w.WriteEndElement();
            });
            Write(zip, "_rels/.rels", w => Relationships(w,
                ("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml")));
            Write(zip, "xl/_rels/workbook.xml.rels", w => Relationships(w,
                ("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml"),
                ("rId2", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml")));
            Write(zip, "xl/workbook.xml", w =>
            {
                w.WriteStartElement("workbook", Main);
                w.WriteAttributeString("xmlns", "r", null, R);
                w.WriteStartElement("sheets", Main);
                w.WriteStartElement("sheet", Main);
                w.WriteAttributeString("name", SheetName(sheetName));
                w.WriteAttributeString("sheetId", "1");
                w.WriteAttributeString("id", R, "rId1");
                w.WriteEndElement();
                w.WriteEndElement();
                w.WriteEndElement();
            });
            Write(zip, "xl/styles.xml", Styles);
            Write(zip, "xl/worksheets/sheet1.xml", w =>
            {
                w.WriteStartElement("worksheet", Main);
                w.WriteStartElement("sheetViews", Main);
                w.WriteStartElement("sheetView", Main);
                w.WriteAttributeString("rightToLeft", "1");
                w.WriteAttributeString("workbookViewId", "0");
                w.WriteEndElement();
                w.WriteEndElement();
                w.WriteStartElement("sheetData", Main);
                var r = 1;
                Row(w, r++, header.Cast<object?>(), style: 1);
                foreach (var row in rows) Row(w, r++, row, style: 0);
                w.WriteEndElement();
                w.WriteEndElement();
            });
        }
        output.Position = 0;
        return output;
    }

    /// <summary>متن نمایشی هر مقدار؛ همان قالب خروجی‌های قبلی (تاریخ شمسی، بله/خیر).</summary>
    public static string Text(object? v) => v switch
    {
        null => "",
        DateOnly d => Jalali.Format(d),
        DateTime t => $"{Jalali.Format(DateOnly.FromDateTime(t))} {t:HH:mm}",
        bool b => b ? "بله" : "خیر",
        decimal m => m.ToString("0.##", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "",
    };

    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private static void Row(XmlWriter w, int index, IEnumerable<object?> values, int style)
    {
        w.WriteStartElement("row", Main);
        w.WriteAttributeString("r", index.ToString(CultureInfo.InvariantCulture));
        var col = 0;
        foreach (var value in values)
        {
            var reference = Column(col++) + index.ToString(CultureInfo.InvariantCulture);
            if (value is null) continue;
            w.WriteStartElement("c", Main);
            w.WriteAttributeString("r", reference);
            if (style != 0) w.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
            if (Number(value) is { } number)
            {
                w.WriteElementString("v", Main, number);
            }
            else
            {
                w.WriteAttributeString("t", "inlineStr");
                w.WriteStartElement("is", Main);
                w.WriteStartElement("t", Main);
                w.WriteAttributeString("xml", "space", null, "preserve");
                w.WriteString(Clean(Text(value)));
                w.WriteEndElement();
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static string? Number(object value) => value switch
    {
        int or long or short or byte => Convert.ToString(value, CultureInfo.InvariantCulture),
        decimal m => m.ToString(CultureInfo.InvariantCulture),
        double d when double.IsFinite(d) => d.ToString("R", CultureInfo.InvariantCulture),
        _ => null,
    };

    private static string Column(int index)
    {
        var name = "";
        for (index++; index > 0; index = (index - 1) / 26) name = (char)('A' + (index - 1) % 26) + name;
        return name;
    }

    /// <summary>کاراکترهای کنترلی در XML مجاز نیستند.</summary>
    private static string Clean(string s) =>
        s.Any(ch => ch < ' ' && ch is not ('\t' or '\n' or '\r'))
            ? new string(s.Where(ch => ch >= ' ' || ch is '\t' or '\n' or '\r').ToArray())
            : s;

    /// <summary>نام شیت حداکثر ۳۱ حرف و بدون : \ / ? * [ ]</summary>
    private static string SheetName(string name)
    {
        var clean = new string((name ?? "Sheet1").Where(ch => !":\\/?*[]".Contains(ch)).ToArray()).Trim();
        if (clean.Length == 0) clean = "Sheet1";
        return clean.Length > 31 ? clean[..31] : clean;
    }

    private static void Styles(XmlWriter w)
    {
        w.WriteStartElement("styleSheet", Main);
        w.WriteStartElement("fonts", Main);
        w.WriteAttributeString("count", "2");
        w.WriteStartElement("font", Main); Val(w, "sz", "11"); Val(w, "name", "Tahoma"); w.WriteEndElement();
        w.WriteStartElement("font", Main); w.WriteElementString("b", Main, ""); Val(w, "sz", "11"); Val(w, "name", "Tahoma"); w.WriteEndElement();
        w.WriteEndElement();
        w.WriteStartElement("fills", Main);
        w.WriteAttributeString("count", "2");
        Fill(w, "none");
        Fill(w, "gray125");
        w.WriteEndElement();
        w.WriteStartElement("borders", Main);
        w.WriteAttributeString("count", "1");
        w.WriteStartElement("border", Main);
        foreach (var side in new[] { "left", "right", "top", "bottom", "diagonal" }) w.WriteElementString(side, Main, "");
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteStartElement("cellStyleXfs", Main);
        w.WriteAttributeString("count", "1");
        Xf(w, 0, withXfId: false);
        w.WriteEndElement();
        w.WriteStartElement("cellXfs", Main);
        w.WriteAttributeString("count", "2");
        Xf(w, 0, withXfId: true);
        Xf(w, 1, withXfId: true);
        w.WriteEndElement();
        w.WriteStartElement("cellStyles", Main);
        w.WriteAttributeString("count", "1");
        w.WriteStartElement("cellStyle", Main);
        w.WriteAttributeString("name", "Normal");
        w.WriteAttributeString("xfId", "0");
        w.WriteAttributeString("builtinId", "0");
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteEndElement();
    }

    private static void Xf(XmlWriter w, int fontId, bool withXfId)
    {
        w.WriteStartElement("xf", Main);
        w.WriteAttributeString("numFmtId", "0");
        w.WriteAttributeString("fontId", fontId.ToString(CultureInfo.InvariantCulture));
        w.WriteAttributeString("fillId", "0");
        w.WriteAttributeString("borderId", "0");
        if (withXfId)
        {
            w.WriteAttributeString("xfId", "0");
            if (fontId != 0) w.WriteAttributeString("applyFont", "1");
        }
        w.WriteEndElement();
    }

    private static void Fill(XmlWriter w, string pattern)
    {
        w.WriteStartElement("fill", Main);
        w.WriteStartElement("patternFill", Main);
        w.WriteAttributeString("patternType", pattern);
        w.WriteEndElement();
        w.WriteEndElement();
    }

    private static void Val(XmlWriter w, string element, string value)
    {
        w.WriteStartElement(element, Main);
        w.WriteAttributeString("val", value);
        w.WriteEndElement();
    }

    private static void Default(XmlWriter w, string extension, string contentType)
    {
        w.WriteStartElement("Default", "http://schemas.openxmlformats.org/package/2006/content-types");
        w.WriteAttributeString("Extension", extension);
        w.WriteAttributeString("ContentType", contentType);
        w.WriteEndElement();
    }

    private static void Override(XmlWriter w, string part, string contentType)
    {
        w.WriteStartElement("Override", "http://schemas.openxmlformats.org/package/2006/content-types");
        w.WriteAttributeString("PartName", part);
        w.WriteAttributeString("ContentType", contentType);
        w.WriteEndElement();
    }

    private static void Relationships(XmlWriter w, params (string Id, string Type, string Target)[] items)
    {
        const string ns = "http://schemas.openxmlformats.org/package/2006/relationships";
        w.WriteStartElement("Relationships", ns);
        foreach (var (id, type, target) in items)
        {
            w.WriteStartElement("Relationship", ns);
            w.WriteAttributeString("Id", id);
            w.WriteAttributeString("Type", type);
            w.WriteAttributeString("Target", target);
            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    private static void Write(ZipArchive zip, string path, Action<XmlWriter> body)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Fastest);
        using var stream = entry.Open();
        using var w = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        w.WriteStartDocument(true);
        body(w);
        w.WriteEndDocument();
    }
}
