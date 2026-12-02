$paths = @(
    "C:\Program Files\Git\bin\git.exe"
    "C:\Program Files\Git\cmd\git.exe"
    "C:\Users\Hellison Vidal\AppData\Local\Programs\Git\bin\git.exe"
    "C:\Users\Hellison Vidal\AppData\Local\Programs\Git\cmd\git.exe"
)
foreach ($p in $paths) {
    if (Test-Path $p) { Write-Host "Found: $p" }
}