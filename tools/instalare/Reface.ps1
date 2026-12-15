<#
.SYNOPSIS
Reface datele programului de salarizare dintr-o copie de siguranță.

.DESCRIPTION
Se rulează într-un PowerShell deschis ca administrator. Fără -Fisier arată copiile existente. Cu -Fisier oprește
programul, reface din copie toate bazele (sau doar a unui spital, cu -Spital), aduce bazele la versiunea programului
și pornește programul din nou. Tot ce s-a lucrat după momentul copiei se pierde; de aceea se confirmă scriind REFAC.
Bazele de acum se înlocuiesc doar dacă refacerea a reușit în întregime; altfel rămân cum erau.

.EXAMPLE
.\Reface.ps1
.\Reface.ps1 -Fisier "D:\CopiiSalarii\salarii-copie-2026-12-12_020000.copie"
.\Reface.ps1 -Fisier "D:\CopiiSalarii\salarii-copie-2026-12-12_020000.copie" -Spital spitalul_judetean
#>
[CmdletBinding()]
param(
    [string]$Fisier,
    [string]$Spital,
    [string]$Dosar = (Join-Path $env:ProgramFiles 'Salarii')
)

$ErrorActionPreference = 'Stop'
$serviciu = 'Salarii'
$setari = Join-Path $env:ProgramData 'Salarii\setari.env'
$consola = Join-Path $Dosar 'consola\Salarii.Administrare.exe'

function Pas([string]$text) { Write-Host ''; Write-Host "== $text" -ForegroundColor Cyan }
function Opreste([string]$text) { Write-Host ''; Write-Host $text -ForegroundColor Red; exit 1 }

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

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { Opreste 'Scriptul trebuie rulat într-un PowerShell deschis ca administrator.' }
if (-not (Test-Path $consola)) { Opreste "Nu găsesc programul în $Dosar." }
if (-not (Test-Path $setari)) { Opreste "Nu găsesc setările programului ($setari)." }
$env:SALARII_SETARI = $setari

if (-not $Fisier) {
    & $consola copii
    Write-Host ''
    Write-Host 'Alegeți o copie și rulați din nou cu -Fisier "<calea copiei>" (și -Spital <cod> pentru un singur spital).'
    exit 0
}
if (-not (Test-Path $Fisier)) { Opreste "Nu găsesc copia $Fisier." }

Pas 'Verific copia (fără să schimb ceva)'
& $consola verifica-copie --fisier $Fisier
if ($LASTEXITCODE -ne 0) { Opreste 'Copia nu se poate folosi (mesajul e mai sus). Nu am schimbat nimic; alegeți altă copie.' }

Write-Host ''
if ($Spital) { Write-Host "Se refac datele spitalului `„$Spital`” cum erau în momentul copiei." -ForegroundColor Yellow }
else { Write-Host 'Se refac TOATE datele programului (conturile, spitalele și datele lor) cum erau în momentul copiei.' -ForegroundColor Yellow }
Write-Host 'Tot ce s-a lucrat după momentul copiei se pierde. Programul se oprește cât durează refacerea.' -ForegroundColor Yellow
if ((Read-Host 'Scrieți REFAC ca să confirmați') -cne 'REFAC') { Opreste 'Nu am schimbat nimic.' }

# Portul programului, pentru verificarea de la sfârșit.
$port = 443
foreach ($linie in Get-Content $setari -Encoding UTF8) {
    if ($linie -match '^Kestrel__Endpoints__Https__Url=.*:(\d+)\s*$') { $port = [int]$Matches[1] }
}

Pas 'Opresc programul'
Stop-Service $serviciu -ErrorAction SilentlyContinue
$refacut = $false
$migrat = $false
Push-Location (Join-Path $Dosar 'consola')
try {
    Pas 'Refac datele din copie'
    $argumente = @('reface', '--fisier', $Fisier, '--da')
    if ($Spital) { $argumente += @('--spital', $Spital) }
    & $consola @argumente
    $refacut = $LASTEXITCODE -eq 0
    if ($refacut) {
        Pas 'Aduc bazele la versiunea programului'
        & $consola migreaza
        $migrat = $LASTEXITCODE -eq 0
    }
}
finally {
    Pop-Location
    Pas 'Pornesc programul'
    Start-Service $serviciu
}

PregatesteVerificarea
$raspunde = $false
for ($i = 0; $i -lt 30 -and -not $raspunde; $i++) {
    Start-Sleep -Seconds 2
    try { $raspunde = (Invoke-WebRequest "https://localhost:$port/stare" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 } catch { }
}
# Mesajul consolei de mai sus spune ce s-a întâmplat cu datele de dinainte (de obicei au rămas cum erau; auditul, R11).
if (-not $refacut) { Opreste 'Refacerea nu a reușit; ce s-a întâmplat cu datele de dinainte scrie în mesajul de mai sus. Programul a fost pornit din nou.' }
if (-not $migrat) {
    Opreste ("Datele au fost refăcute din copie, dar nu s-au putut aduce la versiunea programului (mesajul e mai sus): programul " +
        'poate să nu meargă. Nu lucrați în el și sunați firma care întreține programul.')
}
if (-not $raspunde) { Opreste "Datele au fost refăcute, dar programul nu răspunde. Vedeți Event Viewer, Windows Logs, Application, sursa `„Salarii.Api`”." }
Write-Host ''
Write-Host 'Datele au fost refăcute din copie și programul e pornit.' -ForegroundColor Green
