# Windows PowerShell 5.1 -STA
Push-Location (Join-Path $PSScriptRoot 'course_work\Variant40')
try {
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Windows.Forms
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path SystemSoftware.exe).Path)
$t=$a.GetType("SystemSoftware.Interface.MainForm")
$f=[Activator]::CreateInstance($t)
function Invoke-Handler($n){$t.GetMethod($n,[Reflection.BindingFlags]"NonPublic,Instance").Invoke($f,@($f,[EventArgs]::Empty))}
function Read-Control($n){$t.GetField($n,[Reflection.BindingFlags]"NonPublic,Instance").GetValue($f)}
Invoke-Handler OnFormLoad
$cases=Get-Content checks/expected.json -Raw -Encoding UTF8 | ConvertFrom-Json
if ($cases.Count -ne 10) {throw "Incomplete test set"}
foreach ($case in $cases) {
    Invoke-Handler OnRefreshAll
    (Read-Control tbSourceCode).Text=[IO.File]::ReadAllText((Resolve-Path -LiteralPath $case.file).Path)
    Invoke-Handler OnFirstRun
    if (!(Read-Control tbError).Text) {Invoke-Handler OnSecRun}
    $err=(Read-Control tbError).Text
    $out=(Read-Control tbAssemblerCode).Text.Replace("`r","").TrimEnd("`n")
    if ($err -cne $case.error -or (!$case.code -and $out -cne $case.output) -or (Read-Control btn_save).Enabled -ne ($case.code -eq 0)) {
        throw "Case $($case.id): $err / $($case.error) / $out"
    }
}
"GUI handlers 10/10"
} finally {
    if ($f) {$f.Dispose()}
    Pop-Location
}
