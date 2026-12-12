<#
.SYNOPSIS
Instalează o versiune nouă a programului de salarizare peste cea de pe server, din pachetul nou dezarhivat.

.DESCRIPTION
Se rulează într-un PowerShell deschis ca administrator, din dosarul pachetului nou. Scriptul:
  1. verifică pachetul și programul instalat (o versiune mai veche nu se pune peste una mai nouă);
  2. oprește programul (utilizatorii trebuie să-și fi salvat lucrul; durează câteva minute);
  3. face o copie de siguranță a tuturor datelor, cu programul de acum, și o verifică;
  4. păstrează programul de acum în <Dosar>\anterior;
  5. copiază programul nou și aduce bazele de date la versiunea lui;
  6. pornește programul și verifică că răspunde, cu versiunea nouă.
Dacă un pas de la 5 sau 6 nu reușește, se întoarce singur la versiunea de dinainte: pune la loc programul vechi, reface
datele din copia de la pasul 3 (dacă bazele apucaseră să fie schimbate) și îl pornește. Nimic din ce s-a lucrat nu se
pierde, pentru că programul a fost oprit de la copie până la sfârșit. Fiecare actualizare se trece în
%ProgramData%\Salarii\jurnal-actualizari.txt.

.EXAMPLE
.\Actualizeaza.ps1
.\Actualizeaza.ps1 -ProbaIntoarcere
#>
[CmdletBinding()]
param(
    # Unde e instalat programul.
    [string]$Dosar = (Join-Path $env:ProgramFiles 'Salarii'),
    # Pentru probă (la instalarea de probă sau după o schimbare a scriptului): face toată actualizarea, apoi se întoarce
    # la versiunea de dinainte ca după o greșeală, ca să se vadă că întoarcerea merge.
    [switch]$ProbaIntoarcere
)

$ErrorActionPreference = 'Stop'
$pachet = $PSScriptRoot
$serviciu = 'Salarii'
$date = Join-Path $env:ProgramData 'Salarii'
$setari = Join-Path $date 'setari.env'
$jurnal = Join-Path $date 'jurnal-actualizari.txt'
$anterior = Join-Path $Dosar 'anterior'
$consola = Join-Path $Dosar 'consola\Salarii.Administrare.exe'
# Ce se înlocuiește la o actualizare (setările, cheile și datele nu sunt în dosarul programului).
$dosare = 'program', 'consola'
$fisiere = 'versiune.txt', 'CITESTE.md', 'Instaleaza.ps1', 'Actualizeaza.ps1', 'Reface.ps1', 'Dezinstaleaza.ps1'

$sarcini = 'Salarii - copie de siguranta', 'Salarii - proba de refacere'
$sarciniOprite = @()

function Pas([string]$text) { Write-Host ''; Write-Host "== $text" -ForegroundColor Cyan }
# Ieșirea din script: copia de noapte și proba de refacere, oprite cât durează actualizarea, pornesc din nou.
function Iesire([int]$cod) {
    foreach ($s in $script:sarciniOprite) { try { Enable-ScheduledTask -TaskName $s | Out-Null } catch { Write-Host "Sarcina `„$s`” nu a putut fi pornită din nou: porniți-o din Task Scheduler." -ForegroundColor Yellow } }
    exit $cod
}
function Opreste([string]$text) { Write-Host ''; Write-Host $text -ForegroundColor Red; Iesire 1 }
# Verificarea de la sfârșit cere https://localhost/stare. Certificatul programului poate să nu cuprindă numele
# „localhost” (certificatul spitalului), deci pentru adresa locală se acceptă oricum. Trebuie compilat: un bloc de
# script ({ $true }) nu merge în PowerShell 5.1 (rulează pe alt fir de execuție).
function PregatesteVerificarea {
    if (-not ('SalariiVerificareLocala' -as [type])) {
        Add-Type -TypeDefinition @'
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
public static class SalariiVerificareLocala {
    static bool Accepta(object cerere, X509Certificate certificat, X509Chain lant, SslPolicyErrors erori) {
        var w = cerere as HttpWebRequest;
        return erori == SslPolicyErrors.None || (w != null && w.RequestUri.IsLoopback);
    }
    public static void Porneste() {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        ServicePointManager.ServerCertificateValidationCallback = Accepta;
    }
}
'@
    }
    [SalariiVerificareLocala]::Porneste()
}

function Jurnal([string]$text) {
    try { Add-Content -Path $jurnal -Value "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  $text" -Encoding UTF8 } catch { }
}
function Versiune([string]$dosarul) {
    $f = Join-Path $dosarul 'versiune.txt'
    if (Test-Path $f) { (Get-Content $f -Raw).Trim() } else { 'necunoscută' }
}

# Copiază programul (dosarele și fișierele de mai sus) dintr-un loc în altul; robocopy /MIR lasă ținta identică cu sursa.
function CopiazaProgram([string]$din, [string]$in) {
    foreach ($d in $dosare) {
        robocopy (Join-Path $din $d) (Join-Path $in $d) /MIR /R:3 /W:5 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Copierea dosarului $d în $in nu a reușit (robocopy, codul $LASTEXITCODE)." }
    }
    foreach ($f in $fisiere) {
        $sursa = Join-Path $din $f
        if (Test-Path $sursa) { Copy-Item $sursa $in -Force }
    }
}

# Așteaptă cel mult un minut ca programul să răspundă la /stare cu „ok” (și cu versiunea dată, dacă se cere una).
function Raspunde([string]$versiune) {
    PregatesteVerificarea
    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep -Seconds 2
        try {
            $r = Invoke-WebRequest "https://localhost:$port/stare" -UseBasicParsing -TimeoutSec 5
            if ($r.StatusCode -eq 200) {
                if (-not $versiune) { return $true }
                $stare = $r.Content | ConvertFrom-Json
                if ($stare.versiune -eq $versiune) { return $true }
                $script:versiuneRaspunsa = $stare.versiune
            }
        }
        catch { }
    }
    return $false
}

function Porneste {
    Start-Service $serviciu
    (Get-Service $serviciu).WaitForStatus('Running', [TimeSpan]::FromMinutes(1))
}

function OpresteServiciul {
    $s = Get-Service $serviciu
    if ($s.Status -ne 'Stopped') {
        Stop-Service $serviciu -Force
        $s.WaitForStatus('Stopped', [TimeSpan]::FromMinutes(2))
    }
}

# ---- 1. Verificări înainte de orice schimbare.
Pas 'Verific pachetul și programul instalat'
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { Opreste 'Scriptul trebuie rulat într-un PowerShell deschis ca administrator (clic dreapta, „Run as administrator”).' }
foreach ($parte in 'program\Salarii.Api.exe', 'consola\Salarii.Administrare.exe', 'program\wwwroot\index.html', 'versiune.txt') {
    if (-not (Test-Path (Join-Path $pachet $parte))) { Opreste "Pachetul e incomplet: lipsește $parte. Dezarhivați din nou tot fișierul .zip." }
}
if ((Resolve-Path $pachet).Path.TrimEnd('\') -ieq [IO.Path]::GetFullPath($Dosar).TrimEnd('\')) {
    Opreste "Scriptul se rulează din dosarul pachetului nou dezarhivat, nu din $Dosar."
}
if (-not (Test-Path $setari)) { Opreste "Programul nu e instalat pe acest server ($setari lipsește). Pentru o instalare nouă folosiți Instaleaza.ps1." }
if (-not (Get-Service -Name $serviciu -ErrorAction SilentlyContinue)) { Opreste "Nu găsesc serviciul Windows `„$serviciu`”. Programul nu pare instalat; folosiți Instaleaza.ps1." }
if (-not (Test-Path $consola)) { Opreste "Nu găsesc programul instalat în $Dosar (dați alt dosar cu -Dosar)." }
if (Get-Process -Name 'Salarii.Administrare' -ErrorAction SilentlyContinue) {
    Opreste 'Chiar acum rulează consola programului (de exemplu copia de siguranță de noapte). Încercați din nou peste câteva minute.'
}

$vecheVersiune = Versiune $Dosar
$nouaVersiune = Versiune $pachet
Write-Host "Versiunea instalată: $vecheVersiune"
Write-Host "Versiunea nouă:      $nouaVersiune"
if ($vecheVersiune -eq $nouaVersiune -and -not $ProbaIntoarcere) { Opreste 'Versiunea aceasta e deja instalată. Nu am schimbat nimic.' }
# Versiunea începe cu data pachetului (2026.12.12-...). Bazele aduse la o versiune nouă nu se pot folosi cu una veche.
$vechiData = if ($vecheVersiune -match '^(\d{4}\.\d{2}\.\d{2})') { $Matches[1] }
$nouaData = if ($nouaVersiune -match '^(\d{4}\.\d{2}\.\d{2})') { $Matches[1] }
if ($vechiData -and $nouaData -and $nouaData -lt $vechiData) {
    Opreste 'Pachetul e mai vechi decât programul instalat. O versiune veche nu se pune peste una nouă. Nu am schimbat nimic.'
}

# Setările de care e nevoie: dosarul copiilor și portul programului.
$valori = @{}
foreach ($linie in Get-Content $setari -Encoding UTF8) {
    if ($linie -match '^\s*([A-Za-z_]+)\s*=(.*)$') { $valori[$Matches[1]] = $Matches[2].Trim() }
}
$dosarCopii = $valori['COPII_DIR']
if (-not $dosarCopii) { Opreste "În $setari lipsește COPII_DIR (dosarul copiilor de siguranță). Nu am schimbat nimic." }
$port = 443
if ($valori['Kestrel__Endpoints__Https__Url'] -match ':(\d+)\s*$') { $port = [int]$Matches[1] }

Write-Host ''
if ($ProbaIntoarcere) { Write-Host 'PROBĂ: după actualizare programul se întoarce la versiunea de acum, ca după o greșeală.' -ForegroundColor Yellow }
Write-Host 'Programul se oprește cât durează actualizarea (câteva minute). Utilizatorii trebuie să-și fi salvat lucrul.' -ForegroundColor Yellow
if ((Read-Host 'Scrieți DA ca să începem') -ne 'DA') { Opreste 'Nu am schimbat nimic.' }

$env:SALARII_SETARI = $setari
$start = Get-Date

# Copia de noapte și proba nu pornesc în timpul actualizării (ar folosi consola cât se înlocuiește).
foreach ($s in $sarcini) {
    $t = Get-ScheduledTask -TaskName $s -ErrorAction SilentlyContinue
    if ($t -and $t.State -ne 'Disabled') { Disable-ScheduledTask -TaskName $s | Out-Null; $sarciniOprite += $s }
}

# ---- 2. Oprirea programului.
Pas 'Opresc programul'
try { OpresteServiciul } catch { Opreste "Programul nu s-a putut opri: $($_.Exception.Message) Nu am schimbat nimic." }

# ---- 3. Copia de siguranță, cu programul de acum (formatul copiei e al lui, deci o poate reface oricând).
Pas 'Fac copia de siguranță dinainte de actualizare'
Push-Location (Join-Path $Dosar 'consola')
try { & $consola copie; $copieBuna = $LASTEXITCODE -eq 0 } finally { Pop-Location }
$copie = $null
if ($copieBuna) {
    $copie = Get-ChildItem $dosarCopii -Filter 'salarii-copie-*.copie' -File -ErrorAction SilentlyContinue |
        Where-Object { $_.LastWriteTime -ge $start.AddSeconds(-5) } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
}
if (-not $copie) {
    try { Porneste } catch { Write-Host "Programul nu a pornit din nou: $($_.Exception.Message)" -ForegroundColor Red }
    Jurnal "actualizare $vecheVersiune -> ${nouaVersiune}: NU S-A FĂCUT, copia de siguranță nu a reușit"
    Opreste 'Copia de siguranță nu s-a putut face (mesajul e mai sus). Nu am schimbat nimic; programul a fost pornit din nou.'
}
$copie = $copie.FullName
Write-Host "Copia: $copie"

# ---- 4. Programul de acum se păstrează, pentru întoarcere.
Pas "Păstrez programul de acum în $anterior"
try {
    if (Test-Path $anterior) { Remove-Item $anterior -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $anterior | Out-Null
    CopiazaProgram $Dosar $anterior
}
catch {
    $motiv = $_.Exception.Message
    try { Porneste } catch { Write-Host "Programul nu a pornit din nou: $($_.Exception.Message)" -ForegroundColor Red }
    Jurnal "actualizare $vecheVersiune -> ${nouaVersiune}: NU S-A FĂCUT, programul de acum nu s-a putut păstra ($motiv)"
    Opreste "Nu am putut păstra programul de acum: $motiv Nu am schimbat nimic; programul a fost pornit din nou."
}

# ---- 5 și 6. Programul nou, bazele aduse la versiunea lui, pornirea și verificarea.
$bazeAtinse = $false
$greseala = $null
try {
    Pas 'Copiez programul nou'
    CopiazaProgram $pachet $Dosar

    Pas 'Aduc bazele de date la versiunea nouă'
    $bazeAtinse = $true
    Push-Location (Join-Path $Dosar 'consola')
    try { & $consola migreaza; $migrat = $LASTEXITCODE -eq 0 } finally { Pop-Location }
    if (-not $migrat) { throw 'Bazele de date nu s-au putut aduce la versiunea nouă (mesajul e mai sus).' }

    Pas 'Pornesc programul nou'
    Porneste
    $script:versiuneRaspunsa = $null
    if (-not (Raspunde $nouaVersiune)) {
        if ($script:versiuneRaspunsa) { throw "Programul răspunde, dar cu versiunea $($script:versiuneRaspunsa), nu $nouaVersiune." }
        throw "Programul nou nu răspunde la https://localhost:$port/stare. Vedeți Event Viewer, Windows Logs, Application, sursa `„Salarii.Api`”."
    }
    if ($ProbaIntoarcere) { throw 'Proba de întoarcere (cerută cu -ProbaIntoarcere): actualizarea a mers, acum mă întorc la versiunea de dinainte.' }
}
catch {
    $greseala = $_.Exception.Message
}

if (-not $greseala) {
    Jurnal "actualizare $vecheVersiune -> ${nouaVersiune}: reușită (copia dinainte: $(Split-Path $copie -Leaf))"
    Write-Host ''
    Write-Host "Programul a fost actualizat la versiunea $nouaVersiune și e pornit." -ForegroundColor Green
    Write-Host "  Copia de dinainte de actualizare: $copie"
    Write-Host "  Versiunea de dinainte ($vecheVersiune) a rămas în $anterior."
    Iesire 0
}

# ---- Întoarcerea la versiunea de dinainte.
Write-Host ''
Write-Host $greseala -ForegroundColor Red
Pas "Mă întorc la versiunea de dinainte ($vecheVersiune)"
$intoarcere = $null
try {
    OpresteServiciul
    CopiazaProgram $anterior $Dosar
    if ($bazeAtinse) {
        Pas 'Refac datele din copia de dinainte de actualizare'
        Push-Location (Join-Path $Dosar 'consola')
        try { & $consola reface --fisier $copie --da; $refacut = $LASTEXITCODE -eq 0 } finally { Pop-Location }
        if (-not $refacut) { throw 'Datele nu s-au putut reface din copie (mesajul e mai sus).' }
    }
    Pas 'Pornesc programul de dinainte'
    Porneste
    if (-not (Raspunde $null)) { throw "Programul de dinainte nu răspunde la https://localhost:$port/stare." }
}
catch {
    $intoarcere = $_.Exception.Message
}

if (-not $intoarcere) {
    $despreDate = if ($bazeAtinse) { ", datele refăcute din $(Split-Path $copie -Leaf)" } else { ', bazele nu fuseseră atinse' }
    if ($ProbaIntoarcere) { Jurnal "probă de întoarcere $vecheVersiune -> $nouaVersiune -> ${vecheVersiune}: reușită$despreDate" }
    else { Jurnal "actualizare $vecheVersiune -> ${nouaVersiune}: NU A REUȘIT ($greseala); întors la $vecheVersiune$despreDate" }
    Write-Host ''
    if ($ProbaIntoarcere) {
        Write-Host "Proba a reușit: actualizarea a mers, apoi programul s-a întors la versiunea $vecheVersiune, cu datele de dinainte." -ForegroundColor Green
        Iesire 0
    }
    Write-Host "Actualizarea nu a reușit, dar programul s-a întors la versiunea $vecheVersiune, cu datele de dinainte, și e pornit." -ForegroundColor Yellow
    Write-Host "Motivul: $greseala" -ForegroundColor Yellow
    Write-Host 'Trimiteți acest mesaj firmei care întreține programul.' -ForegroundColor Yellow
    Iesire 1
}

Jurnal "ACTUALIZAREA ȘI ÎNTOARCEREA NU AU REUȘIT: $greseala / $intoarcere"
Write-Host ''
Write-Host 'ATENȚIE: actualizarea nu a reușit și nici întoarcerea la versiunea de dinainte.' -ForegroundColor Red
Write-Host "  Actualizarea: $greseala" -ForegroundColor Red
Write-Host "  Întoarcerea: $intoarcere" -ForegroundColor Red
Write-Host "  Copia datelor de dinainte: $copie" -ForegroundColor Red
Write-Host "  Programul de dinainte: $anterior" -ForegroundColor Red
Write-Host 'Nu schimbați nimic și sunați firma care întreține programul.' -ForegroundColor Red
Iesire 2
