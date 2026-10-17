# =====================================================================
#  export-identity-source.ps1 — خروجی کل پروژه در «یک» فایل متنی (برای بررسی و دادن به Claude)
#
#  استفاده: این فایل را در ریشهٔ پروژه بگذار (کنار IdentityService.sln) و اجرا کن:
#     powershell -ExecutionPolicy Bypass -File .\export-identity-source.ps1
#  خروجی: identity-export.txt کنار همین اسکریپت؛ آخر کار خودش در Notepad باز می‌شود.
#
#  داخل فایل خروجی، به ترتیب:
#     ۱. وضعیت git (شاخه، commit، فایل‌های تغییرکرده)
#     ۲. پروژه‌ها و وابستگی‌هایشان (csproj)
#     ۳. فهرست همهٔ تایپ‌ها (class / interface / enum / record) با امضای اعضا — مثل inventory دامنه
#     ۴. Endpointها (Route / Http* / Authorize / Anonymous / Require*)
#     ۵. متن کامل همهٔ فایل‌های کد، SQL، تنظیمات (بدون bin/obj)
#
#  امنیت: فایل‌های کلید/گواهی (pem, pfx, key, .env, secrets.json) اصلاً نمی‌آیند؛
#  رمز، کلید، توکن و ConnectionString داخل json/config با ***REDACTED*** عوض می‌شود.
#  با این حال قبل از فرستادن فایل را یک بار در Notepad ببین (جست‌وجوی password و secret).
#
#  سوییچ‌ها:
#     -InventoryOnly   فقط بخش ۱ تا ۴ (بدون متن کامل فایل‌ها؛ فایل خیلی کوچک‌تر می‌شود)
#     -SkipTests       پوشه‌های test/tests نیایند
#     -IncludePrivate  اعضای private هم در فهرست تایپ‌ها بیایند
#     -OutFile <مسیر>  مسیر خروجی دلخواه
#     -NoOpen          در Notepad باز نشود
# =====================================================================
param(
    [string]$Root = (Get-Location).Path,
    [string]$OutFile,
    [switch]$InventoryOnly,
    [switch]$SkipTests,
    [switch]$IncludePrivate,
    [switch]$NoOpen
)

$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path -LiteralPath $Root).Path.TrimEnd('\', '/')
if (-not $OutFile) { $OutFile = Join-Path $Root 'identity-export.txt' }
$OutFile = [IO.Path]::GetFullPath($OutFile)
$utf8Bom = New-Object System.Text.UTF8Encoding($true)

function Say($icon, $msg) { Write-Host "$icon $msg" }

# ---------------------------------------------------------------------
#  پارسر سبک C# (بدون نیاز به Roslyn/پکیج؛ C# 5 تا روی PowerShell 5.1 هم کامپایل شود)
# ---------------------------------------------------------------------
$parserSource = @'
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

public class InvType
{
    public string Kind;
    public string FullName;
    public string Base = "";
    public bool Partial;
    public List<string> Files = new List<string>();
    public List<string[]> Members = new List<string[]>();
    public HashSet<string> Seen = new HashSet<string>();
}

public class InvFrame
{
    public string Kind;   // ns | type | body
    public string Name;
    public InvType Type;
    public InvType MemType;
    public int MemIdx = -1;
    public int Start;
}

public static class InvParser
{
    static readonly Regex Ws = new Regex(@"\s+", RegexOptions.Compiled);
    static readonly Regex AttrRx = new Regex(@"^\[[^\]]*\]\s*", RegexOptions.Compiled);
    static readonly Regex NsRx = new Regex(@"^namespace\s+([\w.]+)$", RegexOptions.Compiled);
    static readonly Regex LeadRx = new Regex(@"^(?:(?:public|protected|internal|private|static|readonly|virtual|override|abstract|sealed|async|extern|new|partial|const|volatile|unsafe|required|implicit|explicit)\s+)*", RegexOptions.Compiled);
    static readonly Regex AccessorRx = new Regex(@"^(?:\s|;|get|set|init|private|protected|internal|public)*$", RegexOptions.Compiled);
    static readonly Regex WhereRx = new Regex(@"\swhere\s.*$", RegexOptions.Compiled | RegexOptions.Singleline);
    static readonly Regex TypeRx = new Regex(
        @"^(?<mods>(?:(?:public|internal|protected|private|static|sealed|abstract|partial|readonly|unsafe|file|new|ref)\s+)*)" +
        @"(?<kind>class|interface|enum|struct|record\s+struct|record\s+class|record)\s+(?<name>[A-Za-z_]\w*)\s*" +
        @"(?<gen><(?:[^<>]|<(?:[^<>]|<[^<>]*>)*>)*>)?\s*" +
        @"(?<ps>\((?:[^()]|\((?:[^()]|\([^()]*\))*\))*\))?\s*(?::\s*(?<base>.*))?$",
        RegexOptions.Compiled | RegexOptions.Singleline);

    static string Norm(string s) { return Ws.Replace(s, " ").Trim(); }

    static string StripAttrs(string h)
    {
        while (true)
        {
            Match m = AttrRx.Match(h);
            if (!m.Success) return h;
            h = h.Substring(m.Length);
        }
    }

    // رشته‌ها به "" و کامنت/دستورهای # حذف می‌شوند تا شمارش {} درست باشد
    static string Clean(string s)
    {
        StringBuilder sb = new StringBuilder(s.Length);
        int i = 0, n = s.Length;
        bool lineStart = true;
        while (i < n)
        {
            char c = s[i];
            if (c == '\n') { sb.Append(c); i++; lineStart = true; continue; }
            if (lineStart && c == '#') { while (i < n && s[i] != '\n') i++; continue; }
            if (c == '/' && i + 1 < n && s[i + 1] == '/') { while (i < n && s[i] != '\n') i++; continue; }
            if (c == '/' && i + 1 < n && s[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < n && !(s[i] == '*' && s[i + 1] == '/')) { if (s[i] == '\n') sb.Append('\n'); i++; }
                i += 2; sb.Append(' '); continue;
            }
            if (!char.IsWhiteSpace(c)) lineStart = false;

            bool verbatim = false;
            if (c == '$' || c == '@')
            {
                int k = i;
                while (k < n && (s[k] == '$' || s[k] == '@')) { if (s[k] == '@') verbatim = true; k++; }
                if (k < n && s[k] == '"') { i = k; c = '"'; }
                else { sb.Append(s[i]); i++; continue; }
            }
            if (c == '"')
            {
                if (i + 2 < n && s[i + 1] == '"' && s[i + 2] == '"')
                {
                    int q = 0, k2 = i;
                    while (k2 < n && s[k2] == '"') { q++; k2++; }
                    int end = s.IndexOf(new string('"', q), k2, StringComparison.Ordinal);
                    i = end < 0 ? n : end + q;
                    sb.Append("\"\""); continue;
                }
                i++;
                if (verbatim)
                {
                    while (i < n)
                    {
                        if (s[i] == '"') { if (i + 1 < n && s[i + 1] == '"') { i += 2; continue; } break; }
                        i++;
                    }
                }
                else
                {
                    while (i < n && s[i] != '"' && s[i] != '\n') { if (s[i] == '\\') i++; i++; }
                }
                i++; sb.Append("\"\""); continue;
            }
            if (c == '\'')
            {
                i++;
                while (i < n && s[i] != '\'' && s[i] != '\n') { if (s[i] == '\\') i++; i++; }
                i++; sb.Append("''"); continue;
            }
            sb.Append(c); i++;
        }
        return sb.ToString();
    }

    static string CurNs(List<InvFrame> st, string fileNs)
    {
        for (int k = st.Count - 1; k >= 0; k--) if (st[k].Kind == "ns") return st[k].Name;
        return fileNs ?? "";
    }

    static InvType AddType(string head, List<InvFrame> st, string fileNs, string rel, Dictionary<string, InvType> map)
    {
        string h = StripAttrs(Norm(head));
        Match m = TypeRx.Match(h);
        if (!m.Success) return null;

        string kind = Regex.Replace(m.Groups["kind"].Value, @"\s+", " ");
        string name = m.Groups["name"].Value + m.Groups["gen"].Value;
        string full;
        InvFrame outer = null;
        for (int k = st.Count - 1; k >= 0; k--) { if (st[k].Kind == "type") { outer = st[k]; break; } if (st[k].Kind == "body") break; }
        if (outer != null) full = outer.Name + "." + name;
        else { string ns = CurNs(st, fileNs); full = ns.Length > 0 ? ns + "." + name : name; }

        InvType t;
        if (!map.TryGetValue(full, out t))
        {
            t = new InvType(); t.Kind = kind; t.FullName = full;
            map[full] = t;
        }
        if (m.Groups["mods"].Value.Contains("partial")) t.Partial = true;
        string b = m.Groups["base"].Success ? WhereRx.Replace(" " + m.Groups["base"].Value, "").Trim() : "";
        if (b.Length > 0 && t.Base.Length == 0) t.Base = b;
        if (!t.Files.Contains(rel)) t.Files.Add(rel);

        if (m.Groups["ps"].Success && m.Groups["ps"].Value.Length > 2)
        {
            string ps = m.Groups["ps"].Value;
            ps = ps.Substring(1, ps.Length - 2);
            bool isRec = kind.StartsWith("record", StringComparison.Ordinal);
            foreach (string p in SplitTop(ps)) AddRaw(t, isRec ? "Property" : "CtorParam", (isRec ? "public " : "") + Norm(p));
        }
        return t;
    }

    static List<string> SplitTop(string s)
    {
        List<string> parts = new List<string>();
        int depth = 0; StringBuilder cur = new StringBuilder();
        foreach (char c in s)
        {
            if (c == '<' || c == '(' || c == '[') depth++;
            else if (c == '>' || c == ')' || c == ']') depth--;
            if (c == ',' && depth == 0) { parts.Add(cur.ToString()); cur.Length = 0; }
            else cur.Append(c);
        }
        if (cur.ToString().Trim().Length > 0) parts.Add(cur.ToString());
        return parts;
    }

    static int AddRaw(InvType t, string kind, string text)
    {
        string key = kind + "|" + text;
        if (!t.Seen.Add(key)) return -1;
        t.Members.Add(new string[] { kind, text });
        return t.Members.Count - 1;
    }

    static int FirstAssign(string h)
    {
        for (int i = 0; i < h.Length; i++)
        {
            if (h[i] != '=') continue;
            char prev = i > 0 ? h[i - 1] : ' ';
            char next = i + 1 < h.Length ? h[i + 1] : ' ';
            if (next == '>' || next == '=' || prev == '=' || prev == '!' || prev == '<' || prev == '>') continue;
            return i;
        }
        return -1;
    }

    static int AddMember(InvType t, string head, bool hasBody, bool incPrivate)
    {
        string h = StripAttrs(Norm(head));
        if (h.Length == 0 || h[0] == '=' || t.Kind == "enum") return -1;

        string lead = LeadRx.Match(h).Value;
        bool isIface = t.Kind == "interface";
        bool vis = Regex.IsMatch(lead, @"\b(public|protected|internal)\b") && !Regex.IsMatch(lead, @"\bprivate\b");
        if (!isIface && !vis && !incPrivate) return -1;
        if (Regex.IsMatch(lead, @"\bprivate\b") && !incPrivate) return -1;

        string rest = h.Substring(lead.Length);
        int idxParen = h.IndexOf('(');
        int idxEq = FirstAssign(h);
        int idxArrow = h.IndexOf("=>", StringComparison.Ordinal);
        bool parenFirst = idxParen >= 0 && (idxEq < 0 || idxParen < idxEq) && (idxArrow < 0 || idxParen < idxArrow);

        string kind; string sig = h;
        if (Regex.IsMatch(lead, @"\bconst\b")) { kind = "Const"; }
        else if (rest.StartsWith("event ", StringComparison.Ordinal)) { kind = "Event"; }
        else if (rest.StartsWith("delegate ", StringComparison.Ordinal)) { kind = "Delegate"; }
        else if (parenFirst)
        {
            string before = h.Substring(0, idxParen);
            before = Regex.Replace(before, @"<[^<>]*(?:<[^<>]*>[^<>]*)*>\s*$", "");
            int sp = before.LastIndexOf(' ');
            string nm = (sp >= 0 ? before.Substring(sp + 1) : before).Trim();
            string shortName = t.FullName; int dot = shortName.LastIndexOf('.'); if (dot >= 0) shortName = shortName.Substring(dot + 1);
            int lt = shortName.IndexOf('<'); if (lt >= 0) shortName = shortName.Substring(0, lt);
            kind = nm == shortName ? "Constructor" : "Method";
            if (idxArrow > 0) sig = h.Substring(0, idxArrow).Trim();
            sig = WhereRx.Replace(sig, "");
            sig = hasBody || idxArrow > 0 ? sig + " { ... }" : sig;
        }
        else if (idxArrow >= 0 || hasBody)
        {
            if (idxEq >= 0 && idxArrow < 0) { kind = "Field"; sig = h.Substring(0, idxEq).Trim(); }
            else
            {
                kind = "Property";
                sig = idxArrow >= 0 ? h.Substring(0, idxArrow).Trim() + " => ..." : h + " { ... }";
            }
        }
        else
        {
            kind = "Field";
            if (idxEq >= 0) sig = h.Substring(0, idxEq).Trim();
        }
        if (kind == "Const" && idxEq >= 0 && h.Length - idxEq < 80) sig = h;
        return AddRaw(t, kind, sig);
    }

    public static void ParseFile(string text, string rel, Dictionary<string, InvType> map, bool incPrivate)
    {
        string s = Clean(text);
        List<InvFrame> st = new List<InvFrame>();
        string fileNs = null;
        StringBuilder buf = new StringBuilder();
        int n = s.Length;

        for (int i = 0; i < n; i++)
        {
            char c = s[i];
            if (c == '{')
            {
                string head = buf.ToString(); buf.Length = 0;
                InvFrame top = st.Count > 0 ? st[st.Count - 1] : null;
                if (top == null || top.Kind == "ns" || top.Kind == "type")
                {
                    string hn = StripAttrs(Norm(head));
                    Match nm = NsRx.Match(hn);
                    if (nm.Success && (top == null || top.Kind == "ns"))
                    {
                        InvFrame f = new InvFrame(); f.Kind = "ns";
                        string parent = CurNs(st, fileNs);
                        f.Name = parent.Length > 0 ? parent + "." + nm.Groups[1].Value : nm.Groups[1].Value;
                        st.Add(f); continue;
                    }
                    InvType t = AddType(hn, st, fileNs, rel, map);
                    if (t != null)
                    {
                        if (t.Kind == "enum")
                        {
                            int depth = 1, j = i + 1;
                            while (j < n && depth > 0) { if (s[j] == '{') depth++; else if (s[j] == '}') depth--; j++; }
                            string inner = s.Substring(i + 1, Math.Max(0, j - i - 2));
                            foreach (string part in SplitTop(inner))
                            {
                                string v = StripAttrs(Norm(part));
                                int eq = v.IndexOf('='); if (eq >= 0) v = v.Substring(0, eq).Trim();
                                if (v.Length > 0) AddRaw(t, "EnumValue", v);
                            }
                            i = j - 1; continue;
                        }
                        InvFrame f = new InvFrame(); f.Kind = "type"; f.Type = t; f.Name = t.FullName;
                        st.Add(f); continue;
                    }
                    InvFrame body = new InvFrame(); body.Kind = "body"; body.Start = i + 1;
                    if (top != null && top.Kind == "type")
                    {
                        int idx = AddMember(top.Type, hn, true, incPrivate);
                        body.MemType = top.Type; body.MemIdx = idx;
                    }
                    st.Add(body);
                }
                else
                {
                    InvFrame body = new InvFrame(); body.Kind = "body"; body.Start = i + 1;
                    st.Add(body);
                }
            }
            else if (c == '}')
            {
                buf.Length = 0;
                if (st.Count == 0) continue;
                InvFrame f = st[st.Count - 1];
                st.RemoveAt(st.Count - 1);
                if (f.Kind == "body" && f.MemType != null && f.MemIdx >= 0)
                {
                    string acc = s.Substring(f.Start, Math.Max(0, i - f.Start));
                    string[] mem = f.MemType.Members[f.MemIdx];
                    if (mem[0] == "Property" && acc.Length < 80 && AccessorRx.IsMatch(acc))
                        mem[1] = mem[1].Replace(" { ... }", " { " + Norm(acc) + " }");
                }
            }
            else if (c == ';')
            {
                string head = buf.ToString(); buf.Length = 0;
                InvFrame top = st.Count > 0 ? st[st.Count - 1] : null;
                if (top != null && top.Kind == "body") continue;
                string hn = StripAttrs(Norm(head));
                if (top == null || top.Kind == "ns")
                {
                    Match nm = NsRx.Match(hn);
                    if (nm.Success && top == null) { fileNs = nm.Groups[1].Value; continue; }
                    AddType(hn, st, fileNs, rel, map);
                }
                else if (top.Kind == "type")
                {
                    if (AddType(hn, st, fileNs, rel, map) == null)
                        AddMember(top.Type, hn, false, incPrivate);
                }
            }
            else buf.Append(c);
        }
    }

    static string NameOf(string sig)
    {
        int cut = sig.Length;
        foreach (string stop in new string[] { " {", "(", " =>", " =", "<" })
        {
            int k = sig.IndexOf(stop, StringComparison.Ordinal);
            if (k >= 0 && k < cut) cut = k;
        }
        string head = sig.Substring(0, cut).Trim();
        int sp = head.LastIndexOf(' ');
        return sp >= 0 ? head.Substring(sp + 1) : head;
    }

    public static string Format(InvType t)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append("[").Append(t.Kind).Append("] ").Append(t.FullName);
        if (t.Base.Length > 0) sb.Append(" : ").Append(t.Base);
        if (t.Partial) sb.Append(" (partial)");
        sb.AppendLine();
        sb.Append("    files: ").AppendLine(string.Join(", ", t.Files.ToArray()));
        List<string[]> ms = new List<string[]>(t.Members);
        ms.Sort(delegate (string[] a, string[] b)
        {
            int c = string.CompareOrdinal(a[0], b[0]);
            if (c != 0) return c;
            c = string.CompareOrdinal(NameOf(a[1]), NameOf(b[1]));
            return c != 0 ? c : string.CompareOrdinal(a[1], b[1]);
        });
        foreach (string[] m in ms)
            sb.Append("    - ").Append(m[0].PadRight(12)).AppendLine(m[1]);
        return sb.ToString();
    }
}
'@
if (-not ('InvParser' -as [type])) {
    if ($PSVersionTable.PSVersion.Major -le 5) { Add-Type -TypeDefinition $parserSource -Language CSharp -ReferencedAssemblies 'System.Core' }
    else { Add-Type -TypeDefinition $parserSource -Language CSharp }
}

# ---------------------------------------------------------------------
#  پیدا کردن فایل‌ها
# ---------------------------------------------------------------------
$excludeDirRx   = '(^|[\\/])(bin|obj|\.git|\.vs|\.idea|\.vscode|node_modules|packages|TestResults|publish|\.nuget|pemFile|\.secrets|secrets)([\\/]|$)'
$testDirRx      = '(^|[\\/])(test|tests)([\\/]|$)'
$secretExtRx    = '\.(pem|pfx|key|p12|snk|jks|keystore|crt|cer|der|ppk)$'
$secretNameRx   = '^(\.env.*|secrets\.json|id_rsa.*|.*\.user|.*\.pubxml)$'
$textExtRx      = '\.(cs|csproj|sln|props|targets|json|config|xml|sql|md|yml|yaml|txt|http|cshtml|razor|ps1|py|sh|editorconfig|gitignore|gitattributes|dockerfile|ts|tsx|js|css|html)$'
$maxFileBytes   = 1MB

Say '🔎' "ریشهٔ پروژه: $Root"
$all = Get-ChildItem -LiteralPath $Root -Recurse -File -Force -ErrorAction SilentlyContinue
$files = New-Object System.Collections.ArrayList
$excluded = New-Object System.Collections.ArrayList
$self = $MyInvocation.MyCommand.Path

foreach ($f in $all) {
    $rel = $f.FullName.Substring($Root.Length).TrimStart('\', '/')
    if ($f.FullName -eq $OutFile -or ($self -and $f.FullName -eq $self)) { continue }
    if ($rel -match $excludeDirRx) { continue }
    if ($SkipTests -and $rel -match $testDirRx) { continue }
    if ($f.Name -match $secretExtRx -or $f.Name -match $secretNameRx) { [void]$excluded.Add("$rel  (فایل کلید/محرمانه)"); continue }
    if ($f.Name -notmatch $textExtRx -and $f.Extension -ne '') { continue }
    if ($f.Name -eq 'identity-export.txt') { continue }
    if ($f.Name -match '\.Designer\.cs$|ModelSnapshot\.cs$') { continue }   # کد تولیدشدهٔ Migration؛ حجم زیاد، ارزش کم
    [void]$files.Add([pscustomobject]@{ Rel = $rel; Full = $f.FullName; Size = $f.Length })
}
Say '📄' "$($files.Count) فایل متنی پیدا شد."

# ---------------------------------------------------------------------
#  پاک‌سازی رمزها
# ---------------------------------------------------------------------
$secretWords = 'password|passwd|pwd|secret|apikey|api[-_]?key|accesskey|privatekey|signingkey|token|credential|connectionstring|jwt|salt|encryptor|bearer'
$rxJson   = New-Object System.Text.RegularExpressions.Regex ('(?im)("[^"\r\n]*(?:' + $secretWords + ')[^"\r\n]*"\s*:\s*)"(?:[^"\\\r\n]|\\.)*"')
$rxJsonKey= New-Object System.Text.RegularExpressions.Regex ('(?im)("(?:key|keys|value)"\s*:\s*)"(?:[^"\\\r\n]|\\.)*"')
$rxYaml   = New-Object System.Text.RegularExpressions.Regex ('(?im)^(\s*[\w.-]*(?:' + $secretWords + ')[\w.-]*\s*:\s*)\S.*$')
$rxConnKv = New-Object System.Text.RegularExpressions.Regex ('(?i)\b(password|pwd|user id|uid)\s*=\s*[^;"''\r\n]*')
$rxUrlCred= New-Object System.Text.RegularExpressions.Regex ('(?i)(\w+://[^:/\s"'']+:)[^@/\s"'']+@')
$rxXmlAdd = New-Object System.Text.RegularExpressions.Regex ('(?i)(<add\s+key\s*=\s*"[^"]*(?:' + $secretWords + ')[^"]*"\s+value\s*=\s*)"[^"]*"')
$rxXmlAttr= New-Object System.Text.RegularExpressions.Regex ('(?i)\b(connectionString|password|pwd)(\s*=\s*)"[^"]*"')
$rxCsLit  = New-Object System.Text.RegularExpressions.Regex ('(?i)(\b\w*(?:password|passwd|pwd|secret|apikey|accesskey|privatekey|signingkey|encryptorkey)\w*\s*(?:=|:)\s*)"(?!\*\*\*)[^"\s]{4,120}"')
$rxPrivKey= New-Object System.Text.RegularExpressions.Regex ('-----BEGIN [A-Z ]*PRIVATE KEY-----')

$redactLog = New-Object System.Collections.ArrayList
$codeWarn  = New-Object System.Collections.ArrayList
function Protect-Text([string]$text, [string]$rel, [string]$ext) {
    $count = 0
    if ($ext -in '.json', '.config', '.xml', '.yml', '.yaml', '.props', '.targets', '.txt', '.http') {
        if ($ext -eq '.json') { $count += $rxJsonKey.Matches($text).Count; $text = $rxJsonKey.Replace($text, '$1"***REDACTED***"') }
        foreach ($rx in @($rxJson, $rxXmlAdd)) { $count += $rx.Matches($text).Count; $text = $rx.Replace($text, '$1"***REDACTED***"') }
        $count += $rxXmlAttr.Matches($text).Count; $text = $rxXmlAttr.Replace($text, '$1$2"***REDACTED***"')
        $count += $rxConnKv.Matches($text).Count;  $text = $rxConnKv.Replace($text, '$1=***REDACTED***')
        $count += $rxUrlCred.Matches($text).Count; $text = $rxUrlCred.Replace($text, '$1***@')
        if ($ext -in '.yml', '.yaml') { $count += $rxYaml.Matches($text).Count; $text = $rxYaml.Replace($text, '$1***REDACTED***') }
    }
    elseif ($ext -eq '.cs') {
        # کد دست‌نخورده می‌ماند؛ فقط شماره خط‌هایی که شبیه رمز واقعی‌اند گزارش می‌شود (بدون خود مقدار)
        $ln = 0
        foreach ($line in ($text -split "`r?`n")) {
            $ln++
            $mm = $rxCsLit.Match($line)
            if ($mm.Success) {
                $v = [regex]::Match($mm.Value, '"([^"]*)"$').Groups[1].Value
                if ($v.Length -ge 8 -and $v -match '\d' -and $v -match '[A-Za-z]' -and $v -notmatch '[.\-]') { [void]$codeWarn.Add("${rel}:$ln") }
            }
        }
    }
    if ($count -gt 0) { [void]$redactLog.Add("$rel  ($count مورد)") }
    return $text
}

# ---------------------------------------------------------------------
#  خواندن فایل‌ها (یک بار) و ساخت متن پاک‌سازی‌شده
# ---------------------------------------------------------------------
$content = @{}      # Rel -> متن اصلی (برای inventory)
$safe    = @{}      # Rel -> متن پاک‌سازی‌شده (برای خروجی)
$skipped = New-Object System.Collections.ArrayList
foreach ($f in $files) {
    if ($f.Size -gt $maxFileBytes) { [void]$skipped.Add("$($f.Rel)  (بزرگ: $([math]::Round($f.Size/1KB)) KB)"); continue }
    $text = [IO.File]::ReadAllText($f.Full)
    if ($rxPrivKey.IsMatch($text)) { [void]$excluded.Add("$($f.Rel)  (کلید خصوصی داخل متن)"); continue }
    if ($text.IndexOf([char]0) -ge 0) { continue }   # باینری
    $ext = [IO.Path]::GetExtension($f.Rel).ToLowerInvariant()
    $content[$f.Rel] = $text
    $safe[$f.Rel] = Protect-Text $text $f.Rel $ext
}
$relList = @($content.Keys | Sort-Object)

# ---------------------------------------------------------------------
#  git
# ---------------------------------------------------------------------
$gitText = ''
if ((Get-Command git -ErrorAction SilentlyContinue) -and ((& git -C $Root rev-parse --is-inside-work-tree 2>$null) -eq 'true')) {
    $remote = (& git -C $Root remote get-url origin 2>$null) -replace '//[^@/]+@', '//'
    $gitText = @(
        "branch : $(& git -C $Root rev-parse --abbrev-ref HEAD 2>$null)"
        "commit : $(& git -C $Root rev-parse HEAD 2>$null)"
        "remote : $remote"
        ''
        '--- آخرین ۲۰ commit ---'
        (& git -C $Root log -20 --format='%h %ad %an  %s' --date=short 2>$null)
        ''
        '--- فایل‌های تغییرکرده و commit‌نشده (git status --short) ---'
        (& git -C $Root status --short 2>$null)
    ) -join "`n"
}
else { $gitText = '(پوشه ریپوی git نیست یا git نصب نیست)' }

# ---------------------------------------------------------------------
#  پروژه‌ها (csproj)
# ---------------------------------------------------------------------
$projects = New-Object System.Collections.ArrayList
$projText = New-Object System.Text.StringBuilder
foreach ($rel in ($relList | Where-Object { $_ -like '*.csproj' })) {
    $dir = Split-Path $rel -Parent
    [void]$projects.Add([pscustomobject]@{ Dir = $dir; Name = [IO.Path]::GetFileNameWithoutExtension($rel); Rel = $rel })
    [void]$projText.AppendLine("[project] $rel")
    try {
        $xml = [xml]$content[$rel]
        $tf = @($xml.SelectNodes('//TargetFramework | //TargetFrameworks') | ForEach-Object { $_.InnerText }) -join ','
        if ($tf) { [void]$projText.AppendLine("    framework : $tf") }
        foreach ($n in $xml.SelectNodes('//ProjectReference')) { [void]$projText.AppendLine("    ref       : $($n.Include)") }
        foreach ($n in $xml.SelectNodes('//PackageReference')) { [void]$projText.AppendLine("    package   : $($n.Include) $($n.Version)") }
    }
    catch { [void]$projText.AppendLine('    (csproj قابل خواندن نبود)') }
    [void]$projText.AppendLine()
}

# ---------------------------------------------------------------------
#  inventory تایپ‌ها (به تفکیک پروژه)
# ---------------------------------------------------------------------
Say '🧩' 'ساخت فهرست تایپ‌ها...'
$invText = New-Object System.Text.StringBuilder
$maps = @{}
$noProject = '(بدون پروژه)'
foreach ($rel in ($relList | Where-Object { $_ -like '*.cs' })) {
    $best = $null
    foreach ($p in $projects) {
        $d = $p.Dir
        $inside = ($d -eq '' -or $d -eq $null) -or $rel.StartsWith($d + '\') -or $rel.StartsWith($d + '/')
        if ($inside -and ($best -eq $null -or $d.Length -gt $best.Dir.Length)) { $best = $p }
    }
    $key = if ($best) { $best.Rel } else { $noProject }
    if (-not $maps.ContainsKey($key)) { $maps[$key] = New-Object 'System.Collections.Generic.Dictionary[string,InvType]' }
    try { [InvParser]::ParseFile($content[$rel], $rel, $maps[$key], [bool]$IncludePrivate) }
    catch { [void]$invText.AppendLine("# خطا در خواندن ${rel}: $($_.Exception.Message)") }
}
$totalTypes = 0
foreach ($key in ($maps.Keys | Sort-Object)) {
    $m = $maps[$key]
    $totalTypes += $m.Count
    [void]$invText.AppendLine("=== $key  —  $($m.Count) تایپ ===")
    [void]$invText.AppendLine()
    foreach ($name in ($m.Keys | Sort-Object)) { [void]$invText.AppendLine([InvParser]::Format($m[$name])) }
}

# ---------------------------------------------------------------------
#  Endpointها
# ---------------------------------------------------------------------
$epText = New-Object System.Text.StringBuilder
foreach ($rel in ($relList | Where-Object { $_ -like '*.cs' })) {
    $text = $content[$rel]
    if ($text -notmatch '\[(Route|Http(Get|Post|Put|Delete|Patch)|ApiController)') { continue }
    [void]$epText.AppendLine("# $rel")
    $attrs = New-Object System.Collections.ArrayList
    $open = 0
    foreach ($line in ($text -split "`r?`n")) {
        $t = $line.Trim()
        if ($open -gt 0) { $open += ([regex]::Matches($t, '\[').Count - [regex]::Matches($t, '\]').Count); continue }   # ادامهٔ Attribute چندخطی
        if ($t.StartsWith('[')) {
            $open = [regex]::Matches($t, '\[').Count - [regex]::Matches($t, '\]').Count
            if ($open -lt 0) { $open = 0 }
            if ($t -match '^\[(Route|Http|ApiController|ApiVersion|Authorize|AllowAnonymous|Anonymous|Require|Facility)') {
                # فقط بخش اول Attribute (تا اولین پرانتز بسته) را نگه می‌داریم تا طولانی نشود
                $short = $t; if ($short.Length -gt 140) { $short = $short.Substring(0, 140) + '...]' }
                [void]$attrs.Add($short)
            }
            continue
        }
        if ($t -eq '' -or $t.StartsWith('//')) { continue }
        if ($attrs.Count -gt 0 -and $t -match '^(public|internal|protected)') {
            [void]$epText.AppendLine('  ' + ($attrs -join ' ') + '  =>  ' + $t)
        }
        $attrs.Clear()
    }
    [void]$epText.AppendLine()
}

# ---------------------------------------------------------------------
#  نوشتن فایل نهایی
# ---------------------------------------------------------------------
Say '📝' "نوشتن $OutFile ..."
$sb = New-Object System.Text.StringBuilder
$bar = '=' * 78
[void]$sb.AppendLine($bar)
[void]$sb.AppendLine("IDENTITY PROJECT EXPORT  —  $Root")
[void]$sb.AppendLine("تاریخ: $(Get-Date -Format 'yyyy-MM-dd HH:mm')   فایل‌ها: $($relList.Count)   تایپ‌ها: $totalTypes   حالت: $(if ($InventoryOnly) { 'فقط فهرست' } else { 'کامل با متن فایل‌ها' })")
[void]$sb.AppendLine($bar)
[void]$sb.AppendLine()
[void]$sb.AppendLine("##### ۱. GIT #####"); [void]$sb.AppendLine($gitText); [void]$sb.AppendLine()
[void]$sb.AppendLine("##### ۲. PROJECTS #####"); [void]$sb.AppendLine($projText.ToString())
[void]$sb.AppendLine("##### ۳. TYPE INVENTORY #####"); [void]$sb.AppendLine($invText.ToString())
[void]$sb.AppendLine("##### ۴. ENDPOINTS #####"); [void]$sb.AppendLine($epText.ToString())
[void]$sb.AppendLine("##### ۵. گزارش پاک‌سازی #####")
[void]$sb.AppendLine("فایل‌های حذف‌شده (محرمانه): $($excluded.Count)"); foreach ($x in $excluded) { [void]$sb.AppendLine("  - $x") }
[void]$sb.AppendLine("فایل‌های ردشده (بزرگ): $($skipped.Count)"); foreach ($x in $skipped) { [void]$sb.AppendLine("  - $x") }
[void]$sb.AppendLine("فایل‌هایی که مقدارشان ***REDACTED*** شد: $($redactLog.Count)"); foreach ($x in $redactLog) { [void]$sb.AppendLine("  - $x") }
[void]$sb.AppendLine("خط‌های کد که شبیه رمز/کلید ثابت‌اند (مقدار پاک نشده؛ بررسی کن): $($codeWarn.Count)"); foreach ($x in $codeWarn) { [void]$sb.AppendLine("  - $x") }
[void]$sb.AppendLine()
[void]$sb.AppendLine("فهرست فایل‌ها:")
foreach ($rel in $relList) { [void]$sb.AppendLine("  $rel") }
[void]$sb.AppendLine()

if (-not $InventoryOnly) {
    [void]$sb.AppendLine("##### ۶. FILES (متن کامل) #####")
    foreach ($rel in $relList) {
        [void]$sb.AppendLine()
        [void]$sb.AppendLine("<<<<<<<<<< FILE: $rel >>>>>>>>>>")
        [void]$sb.AppendLine($safe[$rel].TrimEnd())
        [void]$sb.AppendLine("<<<<<<<<<< END: $rel >>>>>>>>>>")
    }
}

[IO.File]::WriteAllText($OutFile, $sb.ToString(), $utf8Bom)
$mb = [math]::Round((Get-Item -LiteralPath $OutFile).Length / 1MB, 2)
Say '✅' "تمام شد: $OutFile  ($mb MB، $($relList.Count) فایل، $totalTypes تایپ)"
if ($mb -gt 8 -and -not $InventoryOnly) { Say '⚠' 'فایل بزرگ است؛ اگر آپلودش سخت بود با -InventoryOnly یا -SkipTests دوباره بگیر.' }
Say 'ℹ' 'قبل از فرستادن، یک بار در Notepad دنبال password و secret بگرد.'

if (-not $NoOpen -and $env:OS -eq 'Windows_NT') { Start-Process notepad.exe -ArgumentList "`"$OutFile`"" }
