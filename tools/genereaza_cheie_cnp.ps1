# Mesajele afișate sunt fără diacritice, ca să apară corect în orice consolă.
# Generează cheia de criptare a CNP-urilor pentru calculatorul de dezvoltare și o adaugă în .env.local
# (linia CHEIE_CNP=...). Cheia NU se afișează. Dacă există deja o cheie, scriptul nu o înlocuiește: cu altă cheie,
# CNP-urile deja criptate în baza de date nu s-ar mai putea citi.
#
# Rulare, din rădăcina proiectului:  powershell -File tools/genereaza_cheie_cnp.ps1
# Pe serverul unui spital cheia se generează la instalare și se copiază pe un suport separat (vezi docs/08-model-date.md).

$ErrorActionPreference = 'Stop'
$radacina = Split-Path -Parent $PSScriptRoot
$env_local = Join-Path $radacina '.env.local'

if ((Test-Path $env_local) -and (Select-String -Path $env_local -Pattern '^\s*CHEIE_CNP\s*=' -Quiet)) {
    Write-Output 'Cheia CNP exista deja in .env.local; nu am schimbat nimic.'
    exit 0
}

$octeti = New-Object byte[] 32
$generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$generator.GetBytes($octeti)
$generator.Dispose()
$cheie = [Convert]::ToBase64String($octeti)

$linii = @(
    '',
    '# Cheia de criptare a CNP-urilor (generată de tools/genereaza_cheie_cnp.ps1). Nu o schimba și nu o șterge:',
    '# fără ea, CNP-urile din baza de date nu se mai pot citi. Nu se urcă pe GitHub.',
    "CHEIE_CNP=$cheie"
)
$text = ($linii -join [Environment]::NewLine) + [Environment]::NewLine
[System.IO.File]::AppendAllText($env_local, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Output 'Am adaugat cheia CNP in .env.local.'
