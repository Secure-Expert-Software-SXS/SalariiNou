<#
.SYNOPSIS
Scoate programul de salarizare de pe server: serviciul Windows, copiile programate, regula din firewall și dosarul
programului.

.DESCRIPTION
Se rulează într-un PowerShell deschis ca administrator. Implicit datele rămân neatinse: bazele de date din PostgreSQL,
setările și cheile CNP din %ProgramData%\Salarii; o instalare nouă le găsește. Cu -StergeDatele se șterg definitiv și
ele (bazele spitalelor, catalogul, utilizatorul programului din PostgreSQL, setările, cheile, certificatul și copiile de
siguranță din dosarul copiilor): doar după
exportul datelor fiecărui spital, la încetarea contractului, sau după o instalare de probă. Ștergerea se confirmă
scriind STERG.
#>
[CmdletBinding()]
param(
    [string]$Dosar = (Join-Path $env:ProgramFiles 'Salarii'),
    [switch]$StergeDatele,
    [string]$PostgresAdmin = 'postgres',
    [string]$Psql
)

$ErrorActionPreference = 'Stop'
$serviciu = 'Salarii'
$date = Join-Path $env:ProgramData 'Salarii'
$setari = Join-Path $date 'setari.env'

function Pas([string]$text) { Write-Host ''; Write-Host "== $text" -ForegroundColor Cyan }
function Opreste([string]$text) { Write-Host ''; Write-Host $text -ForegroundColor Red; exit 1 }

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { Opreste 'Scriptul trebuie rulat într-un PowerShell deschis ca administrator.' }

# Ce trebuie șters din PostgreSQL se ia din setări, înainte ca ele să dispară.
$bazaSetari = @{}
if (Test-Path $setari) {
    foreach ($linie in Get-Content $setari -Encoding UTF8) {
        if ($linie -match '^\s*([A-Za-z_]+)\s*=(.*)$') { $bazaSetari[$Matches[1]] = $Matches[2].Trim() }
    }
}
if ($StergeDatele) {
    if (-not $bazaSetari['DB_CONEXIUNE']) { Opreste "Nu găsesc setările ($setari): nu știu ce baze să șterg. Nu am schimbat nimic." }
    Write-Host 'Se vor șterge DEFINITIV toate datele programului de pe acest server: bazele de date ale spitalelor,' -ForegroundColor Yellow
    Write-Host 'conturile, setările, cheile CNP și copiile de siguranță. Exportul datelor fiecărui spital trebuie făcut înainte.' -ForegroundColor Yellow
    if ((Read-Host 'Scrieți STERG ca să confirmați') -cne 'STERG') { Opreste 'Nu am schimbat nimic.' }
}

Pas 'Opresc și scot serviciul'
if (Get-Service -Name $serviciu -ErrorAction SilentlyContinue) {
    Stop-Service $serviciu -Force -ErrorAction SilentlyContinue
    sc.exe delete $serviciu | Out-Null
    Write-Host 'Serviciul „Salarii” a fost scos.'
}
foreach ($sarcina in 'Salarii - copie de siguranta', 'Salarii - proba de refacere') {
    if (Get-ScheduledTask -TaskName $sarcina -ErrorAction SilentlyContinue) { Unregister-ScheduledTask -TaskName $sarcina -Confirm:$false }
}
Get-NetFirewallRule -DisplayName 'Salarii (program de salarizare)' -ErrorAction SilentlyContinue | Remove-NetFirewallRule
if (Test-Path $Dosar) { Remove-Item $Dosar -Recurse -Force; Write-Host "Dosarul $Dosar a fost șters." }

if (-not $StergeDatele) {
    Write-Host ''
    Write-Host "Programul a fost scos. Datele au rămas: bazele din PostgreSQL, $date și copiile de siguranță." -ForegroundColor Green
    exit 0
}

Pas 'Șterg bazele de date și utilizatorul programului din PostgreSQL'
$utilizator = if ($bazaSetari['DB_CONEXIUNE'] -match 'Username=([a-z0-9_]+)') { $Matches[1] } else { Opreste 'Setările nu au utilizatorul bazei de date.' }
$prefix = if ($bazaSetari['PREFIX_BAZE_SPITALE']) { $bazaSetari['PREFIX_BAZE_SPITALE'] } else { 'salarii_' }
$catalog = if ($bazaSetari['CATALOG_BAZA']) { $bazaSetari['CATALOG_BAZA'] } else { 'salarii_catalog' }
if (-not $Psql) {
    $pg = Get-CimInstance Win32_Service | Where-Object { $_.Name -like 'postgresql*' } | Select-Object -First 1
    if ($pg -and $pg.PathName -match '"?([^"]*\\bin)\\pg_ctl\.exe') { $Psql = Join-Path $Matches[1] 'psql.exe' }
}
if (-not $Psql -or -not (Test-Path $Psql)) { Opreste 'Nu găsesc psql.exe; dați calea cu -Psql. Setările și cheile nu au fost șterse.' }
$server = if ($bazaSetari['DB_CONEXIUNE'] -match 'Host=([^;]+)') { $Matches[1] } else { 'localhost' }
$port = if ($bazaSetari['DB_CONEXIUNE'] -match 'Port=(\d+)') { $Matches[1] } else { '5432' }
$parolaPg = Read-Host "Parola utilizatorului `„$PostgresAdmin`” din PostgreSQL" -AsSecureString
$env:PGPASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($parolaPg))
try {
    # Doar bazele cu numele programului (catalogul și cele care încep cu prefixul), deținute de utilizatorul lui.
    $interogare = "SELECT d.datname FROM pg_database d JOIN pg_roles r ON r.oid = d.datdba WHERE r.rolname = '$utilizator' " +
        "AND (d.datname = '$catalog' OR left(d.datname, length('$prefix')) = '$prefix')"
    $baze = & $Psql -h $server -p $port -U $PostgresAdmin -d postgres -X -t -A -c $interogare
    if ($LASTEXITCODE -ne 0) { Opreste 'PostgreSQL nu a răspuns: verificați parola. Setările și cheile nu au fost șterse.' }
    foreach ($b in @($baze | Where-Object { $_ })) {
        "DROP DATABASE `"$b`" WITH (FORCE);" | & $Psql -h $server -p $port -U $PostgresAdmin -d postgres -X -q -v ON_ERROR_STOP=1
        if ($LASTEXITCODE -ne 0) { Opreste "Baza $b nu s-a putut șterge. Setările și cheile nu au fost șterse." }
        Write-Host "Baza $b a fost ștearsă."
    }
    "DROP ROLE IF EXISTS $utilizator;" | & $Psql -h $server -p $port -U $PostgresAdmin -d postgres -X -q -v ON_ERROR_STOP=1
    if ($LASTEXITCODE -ne 0) { Opreste "Utilizatorul $utilizator nu s-a putut șterge. Setările și cheile nu au fost șterse." }
}
finally {
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
}

Pas 'Șterg copiile de siguranță, setările, cheile și certificatul'
$copii = $bazaSetari['COPII_DIR']
if ($copii -and (Test-Path $copii)) {
    # Doar fișierele programului (copiile și jurnalul lor); dosarul rămâne dacă mai conține altceva.
    Get-ChildItem $copii -File | Where-Object { $_.Name -like 'salarii-copie-*' -or $_.Name -eq 'jurnal-copii.txt' } | Remove-Item -Force
    if (-not (Get-ChildItem $copii -Force)) { Remove-Item $copii -Force }
    Write-Host "Copiile de siguranță din $copii au fost șterse."
}
Get-ChildItem Cert:\LocalMachine\Root | Where-Object { $_.FriendlyName -eq 'Salarii (program de salarizare)' } | Remove-Item
if (Test-Path $date) { Remove-Item $date -Recurse -Force }
Write-Host ''
Write-Host 'Programul și toate datele lui au fost șterse de pe acest server.' -ForegroundColor Green
