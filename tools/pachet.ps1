<#
.SYNOPSIS
Face pachetul de instalare pentru serverul unui spital: pachete\Salarii-<versiune>.zip.

.DESCRIPTION
Pachetul conține programul web (cu interfața construită), consola de administrare și scripturile de instalare, cu tot
ce le trebuie ca să ruleze pe un server Windows fără .NET instalat. Nu conține date, setări sau chei.
Se rulează din rădăcina proiectului: powershell -ExecutionPolicy Bypass -File tools\pachet.ps1
#>
[CmdletBinding()]
param(
    # Doar pentru o probă de împachetare: pachetul făcut fără teste are „-netestat” în versiune și nu se trimite la spital.
    [switch]$FaraTeste
)

$ErrorActionPreference = 'Stop'
$radacina = Split-Path -Parent $PSScriptRoot

# Înainte de pachet rulează toate testele, în modul „livrare” (SALARII_LIVRARE=1): un test care s-ar sări pentru că lipsește
# baza de date, copia de date, DUKIntegrator sau browserul pică, deci testul „spital gol” (și prin interfață) chiar rulează
# (auditul, T4). Dacă un test pică, nu se face pachetul.
if (-not $FaraTeste) {
    Write-Host 'Rulez toate testele (modul livrare; durează câteva minute)...'
    $env:SALARII_LIVRARE = '1'
    try {
        dotnet test --solution (Join-Path $radacina 'SalariiNou.slnx') `
            --artifacts-path (Join-Path $radacina 'tests\Salarii.Teste\obj\artefacte_livrare')
        if ($LASTEXITCODE -ne 0) { throw 'Testele nu au trecut (sau unele nu au putut rula pe acest calculator); nu fac pachetul.' }
    }
    finally {
        Remove-Item Env:SALARII_LIVRARE -ErrorAction SilentlyContinue
    }
}
$versiune = '{0}-{1}' -f (Get-Date -Format 'yyyy.MM.dd'), (git -C $radacina rev-parse --short HEAD).Trim()
# Un pachet făcut din fișiere necomise se vede în versiune: nu se trimite la spital.
if (git -C $radacina status --porcelain --untracked-files=no) { $versiune += '-necomis' }
if ($FaraTeste) { $versiune += '-netestat' }
$pachete = Join-Path $radacina 'pachete'
$tinta = Join-Path $pachete "Salarii-$versiune"
$construire = Join-Path $pachete '.construire'
if (Test-Path $tinta) { Remove-Item $tinta -Recurse -Force }

Write-Host 'Construiesc interfața (npm run build)...'
Push-Location (Join-Path $radacina 'web')
try {
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Interfața nu s-a construit.' }
}
finally {
    Pop-Location
}

foreach ($parte in @(@{ Proiect = 'Salarii.Api'; Dosar = 'program' }, @{ Proiect = 'Salarii.Administrare'; Dosar = 'consola' })) {
    Write-Host "Pregătesc $($parte.Proiect)..."
    dotnet publish (Join-Path $radacina "src\$($parte.Proiect)") -c Release -r win-x64 --self-contained `
        --artifacts-path $construire -o (Join-Path $tinta $parte.Dosar) -p:DebugType=none
    if ($LASTEXITCODE -ne 0) { throw "$($parte.Proiect) nu s-a construit." }
}
# Setările de dezvoltare nu pleacă la spital.
Get-ChildItem $tinta -Recurse -Filter 'appsettings.Development.json' | Remove-Item
Copy-Item (Join-Path $radacina 'web\dist') (Join-Path $tinta 'program\wwwroot') -Recurse
Copy-Item (Join-Path $PSScriptRoot 'instalare\*') $tinta -Recurse
Set-Content (Join-Path $tinta 'versiune.txt') $versiune -Encoding Ascii

$zip = "$tinta.zip"
if (Test-Path $zip) { Remove-Item $zip }
Write-Host 'Fac arhiva...'
Compress-Archive -Path (Join-Path $tinta '*') -DestinationPath $zip
Write-Host ''
Write-Host "Pachetul: $zip ($([math]::Round((Get-Item $zip).Length / 1MB)) MB)"
