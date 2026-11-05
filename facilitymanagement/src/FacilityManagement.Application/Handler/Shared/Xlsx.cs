using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace FacilityManagement.Application.Handler.Shared;

/// <summary>
/// خروجی اکسل (xlsx) بدون کتابخانه: یک شیت راست‌به‌چپ، متن به‌صورت inlineStr و عدد به‌صورت عدد.
/// قالب: سرتیتر پررنگ با زمینهٔ رنگی و ثابت (Freeze)، فیلتر روی سرتیتر، عرض ستون به اندازهٔ محتوا، کادر دور خانه‌ها،
/// مبلغ‌ها با جداکنندهٔ هزارگان (ستونی که عنوانش «(ریال)» دارد)، تاریخ شمسی با رقم لاتین (مثل 1403/02/15) وسط‌چین.
/// متن در xlsx فرمول اجرا نمی‌کند، پس مشکل «CSV injection» خروجی قبلی این‌جا وجود ندارد.
/// خروجی یک MemoryStream در ابتدای جریان است.
/// </summary>
public static class Xlsx
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <param name="textInput">برای قالب‌هایی که کاربر پر می‌کند (ایمپورت پرسنل): همهٔ ستون‌ها قالب «متن» می‌گیرند
    /// تا اکسل صفر اول کد ملی و موبایل را حذف نکند.</param>
    public static MemoryStream Build(string sheetName, IReadOnlyList<string> header, IEnumerable<IEnumerable<object?>> rows, bool textInput = false)
    {
        var data = rows.Select(r => r.ToList()).ToList();
        var money = header.Select(h => h.Contains("(ریال)", StringComparison.Ordinal)).ToArray();
        var lastColumn = Column(Math.Max(header.Count, 1) - 1);
        var lastRow = (data.Count + 1).ToString(CultureInfo.InvariantCulture);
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
                w.WriteStartElement("definedNames", Main);
                w.WriteStartElement("definedName", Main);
                w.WriteAttributeString("name", "_xlnm._FilterDatabase");
                w.WriteAttributeString("localSheetId", "0");
                w.WriteAttributeString("hidden", "1");
                w.WriteString($"'{SheetName(sheetName).Replace("'", "''")}'!$A$1:${lastColumn}${lastRow}");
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
                w.WriteStartElement("pane", Main);               // سرتیتر موقع اسکرول ثابت می‌ماند
                w.WriteAttributeString("ySplit", "1");
                w.WriteAttributeString("topLeftCell", "A2");
                w.WriteAttributeString("activePane", "bottomLeft");
                w.WriteAttributeString("state", "frozen");
                w.WriteEndElement();
                w.WriteEndElement();
                w.WriteEndElement();
                Columns(w, header, data, money, textInput);
                w.WriteStartElement("sheetData", Main);
                var r = 1;
                Row(w, r++, header.Cast<object?>(), _ => HeaderStyle);
                foreach (var row in data) Row(w, r++, row, col => textInput ? TextInputStyle : -1, money);
                w.WriteEndElement();
                w.WriteStartElement("autoFilter", Main);
                w.WriteAttributeString("ref", $"A1:{lastColumn}{lastRow}");
                w.WriteEndElement();
                w.WriteEndElement();
            });
        }
        output.Position = 0;
        return output;
    }

    /// <summary>متن نمایشی هر مقدار: تاریخ شمسی با رقم لاتین (قابل مرتب‌سازی و فیلتر در اکسل)، بله/خیر.</summary>
    public static string Text(object? v) => v switch
    {
        null => "",
        DateOnly d => JalaliLatin(d),
        DateTime t => $"{JalaliLatin(DateOnly.FromDateTime(t))} {t:HH:mm}",
        bool b => b ? "بله" : "خیر",
        decimal m => m.ToString("0.##", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "",
    };

    private static string JalaliLatin(DateOnly date)
    {
        var (y, m, d) = Jalali.Of(date);
        return string.Create(CultureInfo.InvariantCulture, $"{y:D4}/{m:D2}/{d:D2}");
    }

    // شمارهٔ استایل‌ها در styles.xml (cellXfs)
    private const int HeaderStyle = 1, TextStyle = 2, NumberStyle = 3, MoneyStyle = 4, DecimalStyle = 5, CenterStyle = 6,
        TextInputStyle = 7, WrapStyle = 8;
    private const int WrapAfter = 60;

    private static int StyleOf(object value, bool money) => value switch
    {
        decimal or double => DecimalStyle,
        int or long or short or byte => money ? MoneyStyle : NumberStyle,
        DateOnly or DateTime or bool => CenterStyle,
        _ => Text(value).Length > WrapAfter ? WrapStyle : TextStyle,
    };

    /// <summary>عرض هر ستون به اندازهٔ بلندترین مقدارش (حداقل ۱۰، حداکثر ۵۰ کاراکتر).</summary>
    private static void Columns(XmlWriter w, IReadOnlyList<string> header, List<List<object?>> data, bool[] money, bool textInput)
    {
        w.WriteStartElement("cols", Main);
        for (var i = 0; i < header.Count; i++)
        {
            var longest = data.Select(row => i < row.Count && row[i] is { } v ? Shown(v, i < money.Length && money[i]).Length : 0)
                .Append(header[i].Length).Max();
            var width = Math.Clamp(longest * 1.15 + 3, 10, 50);
            w.WriteStartElement("col", Main);
            w.WriteAttributeString("min", (i + 1).ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("max", (i + 1).ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("width", width.ToString("0.##", CultureInfo.InvariantCulture));
            w.WriteAttributeString("customWidth", "1");
            if (textInput) w.WriteAttributeString("style", TextInputStyle.ToString(CultureInfo.InvariantCulture));
            w.WriteEndElement();
        }
        w.WriteEndElement();
    }

    /// <summary>متنی که اکسل نشان می‌دهد (برای عرض ستون): مبلغ با جداکنندهٔ هزارگان.</summary>
    private static string Shown(object v, bool money) =>
        money && v is long or int ? Convert.ToInt64(v, CultureInfo.InvariantCulture).ToString("#,0", CultureInfo.InvariantCulture) : Text(v);

    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    /// <param name="fixedStyle">استایل ثابت ستون، یا -1 یعنی از روی نوع مقدار (StyleOf)</param>
    private static void Row(XmlWriter w, int index, IEnumerable<object?> values, Func<int, int> fixedStyle, bool[]? money = null)
    {
        w.WriteStartElement("row", Main);
        w.WriteAttributeString("r", index.ToString(CultureInfo.InvariantCulture));
        var col = 0;
        foreach (var value in values)
        {
            var c = col++;
            var reference = Column(c) + index.ToString(CultureInfo.InvariantCulture);
            if (value is null) continue;
            var style = fixedStyle(c);
            if (style < 0) style = StyleOf(value, money != null && c < money.Length && money[c]);
            w.WriteStartElement("c", Main);
            w.WriteAttributeString("r", reference);
            w.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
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
        w.WriteStartElement("numFmts", Main);
        w.WriteAttributeString("count", "2");
        NumFmt(w, 164, "#,##0");      // مبلغ ریالی
        NumFmt(w, 165, "#,##0.0");    // درصد و اعشاری
        w.WriteEndElement();
        w.WriteStartElement("fonts", Main);
        w.WriteAttributeString("count", "2");
        w.WriteStartElement("font", Main); Val(w, "sz", "11"); Val(w, "name", "Tahoma"); w.WriteEndElement();
        w.WriteStartElement("font", Main); w.WriteElementString("b", Main, ""); Val(w, "sz", "11"); Val(w, "name", "Tahoma"); w.WriteEndElement();
        w.WriteEndElement();
        w.WriteStartElement("fills", Main);
        w.WriteAttributeString("count", "3");
        Fill(w, "none");
        Fill(w, "gray125");
        w.WriteStartElement("fill", Main);                 // زمینهٔ سرتیتر
        w.WriteStartElement("patternFill", Main);
        w.WriteAttributeString("patternType", "solid");
        w.WriteStartElement("fgColor", Main); w.WriteAttributeString("rgb", "FFD9E1F2"); w.WriteEndElement();
        w.WriteStartElement("bgColor", Main); w.WriteAttributeString("indexed", "64"); w.WriteEndElement();
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteStartElement("borders", Main);
        w.WriteAttributeString("count", "2");
        w.WriteStartElement("border", Main);
        foreach (var side in new[] { "left", "right", "top", "bottom", "diagonal" }) w.WriteElementString(side, Main, "");
        w.WriteEndElement();
        w.WriteStartElement("border", Main);               // کادر نازک خاکستری
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            w.WriteStartElement(side, Main);
            w.WriteAttributeString("style", "thin");
            w.WriteStartElement("color", Main); w.WriteAttributeString("rgb", "FFBFBFBF"); w.WriteEndElement();
            w.WriteEndElement();
        }
        w.WriteElementString("diagonal", Main, "");
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteStartElement("cellStyleXfs", Main);
        w.WriteAttributeString("count", "1");
        Xf(w, 0, 0, 0, 0, null, false, withXfId: false);
        w.WriteEndElement();
        w.WriteStartElement("cellXfs", Main);
        w.WriteAttributeString("count", "9");
        Xf(w, 0, 0, 0, 0, null, false, withXfId: true);           // 0 پیش‌فرض
        Xf(w, 0, 1, 2, 1, "center", true, withXfId: true);        // 1 سرتیتر
        Xf(w, 0, 0, 0, 1, null, false, withXfId: true);           // 2 متن
        Xf(w, 1, 0, 0, 1, "center", false, withXfId: true);       // 3 عدد (شماره، تعداد)
        Xf(w, 164, 0, 0, 1, null, false, withXfId: true);         // 4 مبلغ
        Xf(w, 165, 0, 0, 1, "center", false, withXfId: true);     // 5 اعشاری/درصد
        Xf(w, 0, 0, 0, 1, "center", false, withXfId: true);       // 6 تاریخ، بله/خیر
        Xf(w, 49, 0, 0, 1, null, false, withXfId: true);          // 7 قالب «متن» (@) برای ورود اطلاعات
        Xf(w, 0, 0, 0, 1, null, true, withXfId: true);            // 8 متن بلند با شکست خط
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

    private static void NumFmt(XmlWriter w, int id, string code)
    {
        w.WriteStartElement("numFmt", Main);
        w.WriteAttributeString("numFmtId", id.ToString(CultureInfo.InvariantCulture));
        w.WriteAttributeString("formatCode", code);
        w.WriteEndElement();
    }

    private static void Xf(XmlWriter w, int numFmtId, int fontId, int fillId, int borderId, string? horizontal, bool wrap, bool withXfId)
    {
        w.WriteStartElement("xf", Main);
        w.WriteAttributeString("numFmtId", numFmtId.ToString(CultureInfo.InvariantCulture));
        w.WriteAttributeString("fontId", fontId.ToString(CultureInfo.InvariantCulture));
        w.WriteAttributeString("fillId", fillId.ToString(CultureInfo.InvariantCulture));
        w.WriteAttributeString("borderId", borderId.ToString(CultureInfo.InvariantCulture));
        if (withXfId)
        {
            w.WriteAttributeString("xfId", "0");
            if (numFmtId != 0) w.WriteAttributeString("applyNumberFormat", "1");
            if (fontId != 0) w.WriteAttributeString("applyFont", "1");
            if (fillId != 0) w.WriteAttributeString("applyFill", "1");
            if (borderId != 0) w.WriteAttributeString("applyBorder", "1");
        }
        if (horizontal != null || wrap)
        {
            w.WriteAttributeString("applyAlignment", "1");
            w.WriteStartElement("alignment", Main);
            if (horizontal != null) w.WriteAttributeString("horizontal", horizontal);
            w.WriteAttributeString("vertical", "center");
            if (wrap) w.WriteAttributeString("wrapText", "1");
            w.WriteEndElement();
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
