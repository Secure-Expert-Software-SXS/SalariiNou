# Lucru local: aduce toate datele de pe Supabase (baza principală a echipei) pe PostgreSQL-ul de pe calculator, apoi
# pornește programul pe calculator, cu baza de pe calculator. Ce se lucrează aici NU ajunge pe Supabase.
#
#   powershell -ExecutionPolicy Bypass -File tools\lucru-local.ps1            (aduce datele, apoi pornește)
#   powershell -ExecutionPolicy Bypass -File tools\lucru-local.ps1 -FaraCopie (pornește cu datele de pe calculator de acum)
#
# Setările vin din .env.local: DB_CONEXIUNE (Supabase) și DB_CONEXIUNE_POSTGRES (PostgreSQL-ul de pe calculator).
# Programul se deschide la http://localhost:5056. Se oprește cu Ctrl+C.
param([switch]$FaraCopie)

$ErrorActionPreference = 'Stop'
$radacina = Split-Path -Parent $PSScriptRoot
Set-Location $radacina

$fisier = Join-Path $radacina '.env.local'
if (-not (Test-Path $fisier)) { throw 'Lipsește .env.local (setările calculatorului).' }
$linie = Get-Content -Encoding UTF8 $fisier | Where-Object { $_ -like 'DB_CONEXIUNE_POSTGRES=*' } | Select-Object -First 1
if (-not $linie) { throw 'Lipsește DB_CONEXIUNE_POSTGRES în .env.local (PostgreSQL-ul de pe calculator).' }
$local = $linie.Substring('DB_CONEXIUNE_POSTGRES='.Length)

if (-not $FaraCopie) {
    Write-Host 'Datele de pe calculator se înlocuiesc cu cele de pe Supabase (pe Supabase nu se schimbă nimic).'
    $r = Read-Host 'Continuați? (D/N)'
    if ($r -notmatch '^[dDyY]') { Write-Host 'Nu am schimbat nimic.'; exit 1 }
    dotnet run --project src/Salarii.Administrare -- migrare-postgres --da
    if ($LASTEXITCODE -ne 0) { throw 'Copierea de pe Supabase nu a reușit; programul nu pornește.' }
}

# Interfața construită, dacă lipsește sau sursele sunt mai noi.
$dist = Join-Path $radacina 'web\dist\index.html'
$surse = Get-ChildItem (Join-Path $radacina 'web\src') -Recurse -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not (Test-Path $dist) -or $surse.LastWriteTime -gt (Get-Item $dist).LastWriteTime) {
    Write-Host 'Construiesc interfața...'
    Push-Location (Join-Path $radacina 'web')
    $env:BAZA_INTERFATA = '/'
    npm run build
    Pop-Location
}

# Programul lucrează acum pe baza de pe calculator (variabila are întâietate față de .env.local), doar în această fereastră.
$env:DB_CONEXIUNE = $local
$env:INTERFATA_DIR = Join-Path $radacina 'web\dist'
Write-Host 'Pornesc programul pe calculator: http://localhost:5056 (oprire cu Ctrl+C).'
# Browserul se deschide când programul răspunde.
Start-Process powershell -WindowStyle Hidden -ArgumentList '-NoProfile', '-Command', `
    'for ($i = 0; $i -lt 90; $i++) { try { Invoke-WebRequest -UseBasicParsing http://localhost:5056/stare | Out-Null; break } catch { Start-Sleep 2 } }; Start-Process http://localhost:5056'
dotnet run --project src/Salarii.Api --launch-profile http
