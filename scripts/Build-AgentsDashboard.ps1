<#
  Build-AgentsDashboard.ps1 - writes local-run\dashboard.html from local-run\agents-status.json (agents) and
  PLANNER.md (task table). The page reloads itself every 30 s; panel-hub reruns this script after each change.
  Usage: powershell -ExecutionPolicy Bypass -File scripts\Build-AgentsDashboard.ps1 [-Open]
#>
param([switch]$Open)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'local-run'
$utf8 = [Text.UTF8Encoding]::new($false)
$state = [IO.File]::ReadAllText((Join-Path $out 'agents-status.json'), $utf8) | ConvertFrom-Json
function Enc([string]$s) { [Net.WebUtility]::HtmlEncode($s) }

$tasks = foreach ($line in [IO.File]::ReadAllLines((Join-Path $root 'PLANNER.md'), $utf8)) {
  if ($line -match '^\| (Q\d+|T\d+|U\d+|R[\d,\-R]+) \|') {
    $c = $line.Trim('|').Split('|') | ForEach-Object { $_.Trim() }
    [pscustomobject]@{ Id = $c[0]; Owner = $c[1]; Task = $c[2]; Status = $c[5] }
  }
}
$kind = { param($s) if ($s -match '^done') { 'done' } elseif ($s -match '^running') { 'running' } elseif ($s -match '^blocked') { 'blocked' } else { 'open' } }
$count = @{}; foreach ($t in $tasks) { $k = & $kind $t.Status; $count[$k] = 1 + [int]$count[$k] }
$busy = @($state.agents | Where-Object status -eq 'running').Count

$cards = ($state.agents | ForEach-Object {
  "<div class='card $($_.status)'><div class='n'>$(Enc $_.name)</div><div class='r'>$(Enc $_.role)</div>" +
  "<div class='s'>$(if ($_.status -eq 'running') { 'در حال کار' } else { 'بیکار' })</div><div class='t'>$(Enc $_.task)</div></div>"
}) -join "`n"
$rows = ($tasks | ForEach-Object {
  "<tr class='$(& $kind $_.Status)'><td>$(Enc $_.Id)</td><td>$(Enc $_.Owner)</td><td>$(Enc $_.Task)</td><td>$(Enc $_.Status)</td></tr>"
}) -join "`n"

$html = @"
<!doctype html><html lang="fa" dir="rtl"><head><meta charset="utf-8"><meta http-equiv="refresh" content="30">
<meta name="viewport" content="width=device-width,initial-scale=1"><title>داشبورد agentها</title><style>
:root{--bg:#f6f7f9;--fg:#1d2330;--mut:#6b7280;--card:#fff;--line:#e3e6ea;--run:#2563eb;--done:#15803d;--blk:#b91c1c;--open:#6b7280}
@media (prefers-color-scheme:dark){:root{--bg:#111418;--fg:#e6e8eb;--mut:#9aa1ab;--card:#1a1f25;--line:#2a3038;--run:#60a5fa;--done:#4ade80;--blk:#f87171;--open:#9aa1ab}}
body{margin:0;padding:16px;background:var(--bg);color:var(--fg);font:14px/1.6 Tahoma,Segoe UI,sans-serif}
h1{font-size:18px;margin:0 0 4px}.mut{color:var(--mut);font-size:12px}
.kpi{display:flex;gap:10px;flex-wrap:wrap;margin:14px 0}.kpi div{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:8px 14px}
.kpi b{font-size:20px;display:block}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(220px,1fr));gap:10px}
.card{background:var(--card);border:1px solid var(--line);border-right:4px solid var(--open);border-radius:8px;padding:10px}
.card.running{border-right-color:var(--run)}.n{font-weight:bold;direction:ltr;text-align:right}.r,.s{color:var(--mut);font-size:12px}
.card.running .s{color:var(--run);font-weight:bold}.t{margin-top:4px}
table{width:100%;border-collapse:collapse;margin-top:16px;background:var(--card)}td{border-bottom:1px solid var(--line);padding:6px;vertical-align:top}
tr.done td:last-child{color:var(--done)}tr.running td:last-child{color:var(--run);font-weight:bold}tr.blocked td:last-child{color:var(--blk)}
.wrap{overflow-x:auto}</style></head><body>
<h1>داشبورد agentهای پروژهٔ پنل</h1><div class="mut">به‌روزرسانی: $(Enc $state.updated) · صفحه هر ۳۰ ثانیه تازه می‌شود</div>
<div class="kpi"><div><b>$(@($state.agents).Count)</b>agent</div><div><b>$busy</b>در حال کار</div>
<div><b>$([int]$count.done)</b>تسک انجام‌شده</div><div><b>$([int]$count.running)</b>در جریان</div><div><b>$([int]$count.blocked)</b>منتظر OmidBank/دیگر</div><div><b>$([int]$count.open)</b>باز</div></div>
<div class="grid">$cards</div>
<div class="wrap"><table><tr><td><b>#</b></td><td><b>صاحب</b></td><td><b>تسک</b></td><td><b>وضعیت</b></td></tr>$rows</table></div>
</body></html>
"@
$file = Join-Path $out 'dashboard.html'
[IO.File]::WriteAllText($file, $html, $utf8)
"Dashboard: $file"
if ($Open) { Start-Process $file }
