<#
.SYNOPSIS
Instalează programul de salarizare pe serverul spitalului (Windows), din pachetul dezarhivat.

.DESCRIPTION
Se rulează o singură dată, într-un PowerShell deschis ca administrator, din dosarul pachetului. PostgreSQL trebuie să
fie deja instalat pe server (vezi CITESTE.md). Scriptul:
  1. creează în PostgreSQL utilizatorul „salarii”, cu o parolă generată (nu apare pe ecran);
  2. scrie setările în %ProgramData%\Salarii\setari.env, accesibile doar administratorilor și programului;
  3. face certificatul pentru adresa https a programului (sau îl folosește pe cel dat cu -Certificat);
  4. copiază programul în -Dosar și pregătește baza de date;
  5. creează serviciul Windows „Salarii”, care pornește odată cu serverul, și deschide portul în firewall;
  6. dacă se dă -EmailSuperAdmin, face contul de super-admin (parola se tastează);
  7. face prima copie de siguranță (și cheia copiilor), o reface de probă și programează copia de noapte și proba lunară;
  8. pornește programul și verifică că răspunde.
Nimic nu se șterge: dacă programul e deja instalat, scriptul se oprește (actualizarea se face cu Actualizeaza.ps1).

.EXAMPLE
.\Instaleaza.ps1 -EmailSuperAdmin admin@firma.ro -NumeSuperAdmin "Andrei Popescu"
#>
[CmdletBinding()]
param(
    # Unde se copiază programul.
    [string]$Dosar = (Join-Path $env:ProgramFiles 'Salarii'),
    # Numele serverului în rețeaua spitalului (din adresa https://<nume>/); intră în certificat.
    [string]$NumeServer = $env:COMPUTERNAME,
    [int]$Port = 443,
    # Portul http care trimite la https (0 = niciunul).
    [int]$PortHttp = 80,
    [string]$PostgresServer = 'localhost',
    [int]$PostgresPort = 5432,
    # Utilizatorul de administrare al PostgreSQL (parola lui se tastează și nu se păstrează).
    [string]$PostgresAdmin = 'postgres',
    # Utilizatorul programului în PostgreSQL și începutul numelor bazelor (altele doar pentru o probă pe un calculator
    # care are deja baze ale programului).
    [ValidatePattern('^[a-z][a-z0-9_]*$')][string]$Utilizator = 'salarii',
    [ValidatePattern('^[a-z][a-z0-9_]*$')][string]$PrefixBaze = 'salarii_',
    # Calea lui psql.exe, dacă nu e găsit singur.
    [string]$Psql,
    # Certificatul spitalului (.pfx), dacă au unul; altfel se face unul nou, valabil 5 ani.
    [string]$Certificat,
    [string]$EmailSuperAdmin,
    [string]$NumeSuperAdmin,
    # Dosarul copiilor de siguranță: de preferat pe alt disc sau pe alt calculator din rețeaua spitalului
    # (ex. \\nas\salarii-copii). Implicit, lângă setări (se poate muta după, din setari.env, COPII_DIR).
    [string]$DosarCopii,
    # Ora copiei de noapte.
    [string]$OraCopie = '02:00'
)

$ErrorActionPreference = 'Stop'
$pachet = $PSScriptRoot
$serviciu = 'Salarii'
$contServiciu = "NT SERVICE\$serviciu"
$date = Join-Path $env:ProgramData 'Salarii'
$setari = Join-Path $date 'setari.env'
if (-not $DosarCopii) { $DosarCopii = Join-Path $date 'copii' }
$sarcinaCopie = 'Salarii - copie de siguranta'
$sarcinaProba = 'Salarii - proba de refacere'

function Pas([string]$text) { Write-Host ''; Write-Host "== $text" -ForegroundColor Cyan }
function Opreste([string]$text) { Write-Host ''; Write-Host $text -ForegroundColor Red; exit 1 }

# O parolă lungă, din litere și cifre (fără semne care se încurcă în setări sau în comenzi).
function ParolaNoua([int]$lungime = 32) {
    $litere = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789'.ToCharArray()
    $octeti = New-Object byte[] $lungime
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($octeti)
    -join ($octeti | ForEach-Object { $litere[$_ % $litere.Length] })
}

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

function ScrieFisier([string]$cale, [string[]]$linii) {
    [IO.File]::WriteAllLines($cale, $linii, (New-Object Text.UTF8Encoding($false)))
}

# ---- 0. Verificări înainte de orice schimbare.
Pas 'Verific serverul'
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { Opreste 'Scriptul trebuie rulat într-un PowerShell deschis ca administrator (clic dreapta, „Run as administrator”).' }
foreach ($parte in 'program\Salarii.Api.exe', 'consola\Salarii.Administrare.exe', 'program\wwwroot\index.html') {
    if (-not (Test-Path (Join-Path $pachet $parte))) { Opreste "Pachetul e incomplet: lipsește $parte. Dezarhivați din nou tot fișierul .zip." }
}
if (Test-Path $setari) { Opreste "Programul e deja instalat pe acest server ($setari există). Pentru o versiune nouă folosiți Actualizeaza.ps1." }
if (Get-Service -Name $serviciu -ErrorAction SilentlyContinue) { Opreste "Există deja un serviciu Windows `„$serviciu`”. Programul pare instalat; folosiți Actualizeaza.ps1." }
foreach ($p in @($Port, $PortHttp) | Where-Object { $_ -gt 0 }) {
    if (Get-NetTCPConnection -LocalPort $p -State Listen -ErrorAction SilentlyContinue) {
        Opreste "Portul $p e deja folosit de alt program (de exemplu IIS). Alegeți altul: -Port 8443 -PortHttp 0."
    }
}
if (-not $Psql) {
    $pg = Get-CimInstance Win32_Service | Where-Object { $_.Name -like 'postgresql*' } | Select-Object -First 1
    if ($pg -and $pg.PathName -match '"?([^"]*\\bin)\\pg_ctl\.exe') { $Psql = Join-Path $Matches[1] 'psql.exe' }
}
if (-not $Psql -or -not (Test-Path $Psql)) {
    Opreste 'Nu găsesc PostgreSQL pe acest server. Instalați-l întâi (vezi CITESTE.md) sau dați calea: -Psql "C:\Program Files\PostgreSQL\17\bin\psql.exe".'
}
if ($Certificat -and -not (Test-Path $Certificat)) { Opreste "Nu găsesc certificatul $Certificat." }
if (-not (Test-Path (Join-Path (Split-Path $Psql) 'pg_dump.exe'))) { Opreste "Lângă $Psql lipsește pg_dump.exe (necesar pentru copiile de siguranță)." }
try { [datetime]::ParseExact($OraCopie, 'HH:mm', $null) | Out-Null } catch { Opreste "Ora copiei se scrie ca 02:00 (acum: $OraCopie)." }
Write-Host "PostgreSQL: $Psql"
Write-Host "Programul se instalează în: $Dosar"
Write-Host "Adresa programului va fi: https://$NumeServer$(if ($Port -ne 443) { ":$Port" })/"
Write-Host "Copiile de siguranță: $DosarCopii, în fiecare noapte la $OraCopie"

# ---- 1. Utilizatorul programului în PostgreSQL (poate crea câte o bază pentru fiecare spital, nu e administrator).
Pas 'Pregătesc PostgreSQL'
$parolaPg = Read-Host "Parola utilizatorului `„$PostgresAdmin`” din PostgreSQL (nu apare pe ecran și nu se păstrează)" -AsSecureString
$env:PGPASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($parolaPg))
$parolaSalarii = ParolaNoua
try {
    # Comanda merge prin intrarea lui psql, nu pe linia de comandă, ca parola să nu apară în lista proceselor.
    $sql = @"
DO `$`$ BEGIN
  IF EXISTS (SELECT FROM pg_roles WHERE rolname = '$Utilizator') THEN
    ALTER ROLE $Utilizator LOGIN CREATEDB NOSUPERUSER PASSWORD '$parolaSalarii';
  ELSE
    CREATE ROLE $Utilizator LOGIN CREATEDB NOSUPERUSER PASSWORD '$parolaSalarii';
  END IF;
END `$`$;
"@
    $sql | & $Psql -h $PostgresServer -p $PostgresPort -U $PostgresAdmin -d postgres -v ON_ERROR_STOP=1 -q -X
    if ($LASTEXITCODE -ne 0) { Opreste 'PostgreSQL nu a acceptat comanda: verificați parola și că serviciul PostgreSQL e pornit.' }
}
finally {
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
}
Write-Host "Utilizatorul `„$Utilizator`” e pregătit."

# ---- 2. Dosarul setărilor, al cheilor CNP și al sesiunilor.
Pas 'Pregătesc dosarul cu setări și chei'
foreach ($d in $date, (Join-Path $date 'chei'), (Join-Path $date 'sesiuni')) { New-Item -ItemType Directory -Force -Path $d | Out-Null }

# ---- 3. Certificatul pentru https.
Pas 'Pregătesc certificatul pentru https'
$pfx = Join-Path $date 'certificat.pfx'
if ($Certificat) {
    $parolaCert = Read-Host 'Parola certificatului .pfx' -AsSecureString
    $parolaCertText = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($parolaCert))
    Copy-Item $Certificat $pfx
    Write-Host 'Folosesc certificatul spitalului.'
}
else {
    # Numele scurt, numele complet din rețea (server.spital.local) și localhost, ca adresa să meargă oricum e scrisă.
    $nume = @($NumeServer, 'localhost')
    try { $fqdn = [Net.Dns]::GetHostEntry($NumeServer).HostName } catch { $fqdn = $null }
    if ($fqdn -and $nume -notcontains $fqdn) { $nume += $fqdn }
    $cert = New-SelfSignedCertificate -DnsName $nume -CertStoreLocation 'Cert:\LocalMachine\My' -NotAfter (Get-Date).AddYears(5) `
        -FriendlyName 'Salarii (program de salarizare)' -KeyExportPolicy Exportable -KeyAlgorithm RSA -KeyLength 2048
    $parolaCertText = ParolaNoua
    Export-PfxCertificate -Cert $cert -FilePath $pfx -Password (ConvertTo-SecureString $parolaCertText -AsPlainText -Force) | Out-Null
    $cer = Join-Path $date 'certificat-pentru-calculatoare.cer'
    Export-Certificate -Cert $cert -FilePath $cer | Out-Null
    # Serverul însuși are încredere în certificat; calculatoarele de la salarizare îl primesc de la IT (vezi CITESTE.md).
    $radacina = Import-Certificate -FilePath $cer -CertStoreLocation 'Cert:\LocalMachine\Root'
    $radacina.FriendlyName = 'Salarii (program de salarizare)'
    Remove-Item "Cert:\LocalMachine\My\$($cert.Thumbprint)"
    Write-Host "Certificat nou pentru: $($nume -join ', ') (valabil până la $($cert.NotAfter.ToString('dd.MM.yyyy')))."
}

# ---- 4. Setările programului.
Pas 'Scriu setările'
$linii = @(
    '# Setările programului de salarizare pe acest server. Scrise de Instaleaza.ps1; conțin parole: nu se trimit nimănui.',
    "DB_CONEXIUNE=Host=$PostgresServer;Port=$PostgresPort;Username=$Utilizator;Password=$parolaSalarii",
    "CATALOG_BAZA=${PrefixBaze}catalog",
    "PREFIX_BAZE_SPITALE=$PrefixBaze",
    "CHEI_CNP_DIR=$(Join-Path $date 'chei')",
    "CHEI_SESIUNI_DIR=$(Join-Path $date 'sesiuni')",
    "COPII_DIR=$DosarCopii",
    "PG_BIN=$(Split-Path $Psql)",
    "Kestrel__Endpoints__Https__Url=https://*:$Port",
    "Kestrel__Endpoints__Https__Certificate__Path=$pfx",
    "Kestrel__Endpoints__Https__Certificate__Password=$parolaCertText"
)
if ($PortHttp -gt 0) { $linii += "Kestrel__Endpoints__Http__Url=http://*:$PortHttp" }
ScrieFisier $setari $linii
$parolaSalarii = $null; $parolaCertText = $null

# ---- 5. Programul și baza de date.
Pas 'Copiez programul'
New-Item -ItemType Directory -Force -Path $Dosar | Out-Null
foreach ($parte in 'program', 'consola') {
    robocopy (Join-Path $pachet $parte) (Join-Path $Dosar $parte) /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { Opreste "Copierea în $Dosar\$parte nu a reușit." }
}
Copy-Item (Join-Path $pachet 'versiune.txt') $Dosar -Force
foreach ($script in Get-ChildItem $pachet -Filter '*.ps1') { Copy-Item $script.FullName $Dosar -Force }
if (Test-Path (Join-Path $pachet 'CITESTE.md')) { Copy-Item (Join-Path $pachet 'CITESTE.md') $Dosar -Force }

$consola = Join-Path $Dosar 'consola\Salarii.Administrare.exe'
$env:SALARII_SETARI = $setari
Push-Location (Join-Path $Dosar 'consola')
try {
    Pas 'Pregătesc baza de date'
    & $consola migreaza
    if ($LASTEXITCODE -ne 0) { Opreste 'Baza de date nu s-a putut pregăti (mesajul e mai sus).' }

    if ($EmailSuperAdmin) {
        Pas "Fac contul de super-admin $EmailSuperAdmin"
        if (-not $NumeSuperAdmin) { $NumeSuperAdmin = Read-Host 'Numele complet al super-adminului' }
        & $consola super-admin --email $EmailSuperAdmin --nume $NumeSuperAdmin
        if ($LASTEXITCODE -ne 0) { Write-Host 'Contul nu s-a făcut (mesajul e mai sus); se poate face și după, cu consola.' -ForegroundColor Yellow }
    }
}
finally {
    Pop-Location
}

# ---- 6. Copiile de siguranță: prima copie (face și cheia copiilor), proba de refacere, apoi copia de noapte și proba
# lunară, pornite de Windows (programul de activități), sub contul sistemului. Dacă dosarul copiilor e pe alt
# calculator, contul acestui server în domeniu (NUMESERVER$) trebuie să aibă drept de scriere acolo.
Pas 'Fac prima copie de siguranță și o refac de probă'
if (-not $DosarCopii.StartsWith('\\')) {
    New-Item -ItemType Directory -Force -Path $DosarCopii | Out-Null
    # Doar administratorii și sistemul (copiile sunt criptate, dar nu au ce căuta la alții).
    icacls $DosarCopii /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' | Out-Null
}
Push-Location (Join-Path $Dosar 'consola')
try {
    & $consola copie
    if ($LASTEXITCODE -ne 0) { Opreste "Prima copie de siguranță nu s-a putut face în $DosarCopii (mesajul e mai sus)." }
    & $consola verifica-copie --ultima --complet
    if ($LASTEXITCODE -ne 0) { Opreste 'Proba de refacere din prima copie nu a reușit (mesajul e mai sus).' }
}
finally {
    Pop-Location
}
$sistem = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
$optiuniSarcina = New-ScheduledTaskSettingsSet -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Hours 4)
$actiune = New-ScheduledTaskAction -Execute $consola -Argument 'copie' -WorkingDirectory (Join-Path $Dosar 'consola')
Register-ScheduledTask -TaskName $sarcinaCopie -Action $actiune -Principal $sistem -Settings $optiuniSarcina `
    -Trigger (New-ScheduledTaskTrigger -Daily -At $OraCopie) -Description 'Copia de siguranță a programului de salarizare (toate bazele, criptată). Jurnalul: jurnal-copii.txt, în dosarul copiilor.' -Force | Out-Null
$actiune = New-ScheduledTaskAction -Execute $consola -Argument 'verifica-copie --ultima --complet' -WorkingDirectory (Join-Path $Dosar 'consola')
$oraProba = ([datetime]::ParseExact($OraCopie, 'HH:mm', $null)).AddHours(2).ToString('HH:mm')
Register-ScheduledTask -TaskName $sarcinaProba -Action $actiune -Principal $sistem -Settings $optiuniSarcina `
    -Trigger (New-ScheduledTaskTrigger -Weekly -WeeksInterval 4 -DaysOfWeek Sunday -At $oraProba) `
    -Description 'Proba lunară: reface ultima copie de siguranță în baze separate, o verifică și le șterge.' -Force | Out-Null
Write-Host "Copia de noapte (la $OraCopie) și proba de refacere (la 4 săptămâni, duminica la $oraProba) sunt programate."

# ---- 7. Serviciul Windows, drepturile pe dosare și firewall-ul.
Pas 'Creez serviciul Windows „Salarii”'
New-Service -Name $serviciu -BinaryPathName "`"$(Join-Path $Dosar 'program\Salarii.Api.exe')`"" -DisplayName 'Salarii (program de salarizare)' `
    -Description 'Programul de salarizare: interfața web și calculul. Setările: %ProgramData%\Salarii\setari.env.' -StartupType Automatic | Out-Null
# Rulează sub un cont propriu, fără drepturi de administrator; dacă se oprește singur, repornește după un minut.
sc.exe config $serviciu obj= $contServiciu | Out-Null
sc.exe failure $serviciu reset= 86400 actions= restart/60000/restart/60000/restart/60000 | Out-Null
if (-not [Diagnostics.EventLog]::SourceExists('Salarii.Api')) { New-EventLog -LogName Application -Source 'Salarii.Api' }

# Setările și cheile: doar administratorii, sistemul și programul (care scrie cheia CNP a unui spital nou).
icacls $date /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' "${contServiciu}:(OI)(CI)M" | Out-Null
if ($LASTEXITCODE -ne 0) { Opreste "Nu am putut pune drepturile pe $date." }

$porturi = @($Port) + @($PortHttp | Where-Object { $_ -gt 0 })
New-NetFirewallRule -DisplayName 'Salarii (program de salarizare)' -Direction Inbound -Protocol TCP -LocalPort $porturi `
    -Action Allow -Profile Domain, Private | Out-Null

# ---- 8. Pornirea și verificarea.
Pas 'Pornesc programul'
Start-Service $serviciu
PregatesteVerificarea
$adresa = "https://localhost:$Port/stare"
$raspunde = $false
for ($i = 0; $i -lt 30 -and -not $raspunde; $i++) {
    Start-Sleep -Seconds 2
    try { $raspunde = (Invoke-WebRequest $adresa -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 } catch { }
}
if (-not $raspunde) {
    Opreste "Serviciul a pornit, dar programul nu răspunde la $adresa. Vedeți Event Viewer, Windows Logs, Application, sursa `„Salarii.Api`”."
}

Write-Host ''
Write-Host 'Programul de salarizare e instalat și pornit.' -ForegroundColor Green
Write-Host "  Adresa, din rețeaua spitalului: https://$NumeServer$(if ($Port -ne 443) { ":$Port" })/"
Write-Host "  Setările și cheile: $date (doar administratorii au acces)"
Write-Host "  Copiile de siguranță: $DosarCopii (jurnalul lor: jurnal-copii.txt)"
if ($DosarCopii.StartsWith($date)) {
    Write-Host '  Atenție: copiile sunt pe același disc cu programul. Mutați-le pe alt disc sau alt calculator (CITESTE.md).' -ForegroundColor Yellow
}
if (-not $Certificat) {
    Write-Host "  Certificatul de pus pe calculatoarele de la salarizare: $(Join-Path $date 'certificat-pentru-calculatoare.cer')"
}
Write-Host ''
Write-Host 'Urmează (vezi CITESTE.md): certificatul pe calculatoarele utilizatorilor, spitalul pus în funcțiune din pagina de'
Write-Host "administrare, apoi copia dosarului $(Join-Path $date 'chei') (cheile CNP și cheia copiilor) pe un stick păstrat separat."
