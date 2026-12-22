# Тесты консольного приложения. Windows PowerShell 5.1 или PowerShell 7.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'SystemSoftware.exe'
$cases = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'expected.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($cases.Count -ne 10) { throw 'Неполный список тестов.' }
$ok = 0
$errors = 0
$failed = @()
$outPath = [IO.Path]::GetTempFileName()
try {
    foreach ($case in $cases) {
        $file = Join-Path $root $case.file
        $sentinel = 'previous-output-' + $case.id
        [IO.File]::WriteAllText($outPath, $sentinel)
        $proc = New-Object System.Diagnostics.Process
        try {
            $si = $proc.StartInfo
            $si.FileName = $exe
            $si.WorkingDirectory = $root
            $si.UseShellExecute = $false
            $si.CreateNoWindow = $true
            $si.RedirectStandardInput = $true
            $si.RedirectStandardOutput = $true
            $si.StandardOutputEncoding = [Text.Encoding]::UTF8
            $si.Arguments = '-input_file "' + $file + '" -output_file "' + $outPath + '"'
            [void]$proc.Start()
            $read = $proc.StandardOutput.ReadToEndAsync()
            foreach ($key in @('2','3','8','q')) { $proc.StandardInput.WriteLine($key) }
            $proc.StandardInput.Close()
            if (-not $proc.WaitForExit(15000)) {
                $proc.Kill()
                throw "Превышено время проверки $($case.id)"
            }
            $log = $read.GetAwaiter().GetResult()
            $status = $proc.ExitCode
        }
        finally { $proc.Dispose() }
        $text = [IO.File]::ReadAllText($outPath)
        if ($case.code -eq 0) {
            $match = ($status -eq 0) -and ($text -ceq ($case.output.Replace("`n", "`r`n") + "`r`n"))
            if ($match) { $ok++ }
        }
        else {
            $match = ($status -eq 1) -and ($text -ceq $sentinel) -and (($log -split '\r?\n') -ccontains $case.error)
            if ($match) { $errors++ }
        }
        if (-not $match) {
            $failed += $case.id
            Write-Warning "Расхождение в тесте $($case.id) — $($case.file), код $status"
        }
    }
}
finally { Remove-Item -LiteralPath $outPath -ErrorAction SilentlyContinue }
Write-Output "Совпадений $($ok + $errors)/$($cases.Count). Обработано $ok. Ожидаемых отказов $errors."
if ($failed.Count -gt 0) { throw ("Проверьте тесты " + ($failed -join ', ')) }
