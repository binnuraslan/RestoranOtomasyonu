# Ruh-i Revan kurulum yardımcısı. Kurulum programı tarafından çağrılır.
#   -Kur    : .env yoksa rastgele bir veritabanı parolası üretip .env dosyasına yazar ve uygulamanın
#             bağlantı dizesini kullanıcının user-secrets dosyasına ekler.
#   -Kaldir : bağlantı dizesini user-secrets dosyasından çıkarır.
param(
    [Parameter(Mandatory = $true)][string]$Klasor,
    [switch]$Kur,
    [switch]$Kaldir
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)   # BOM'suz: docker compose BOM'lu .env dosyasını okuyamaz
$anahtar = 'ConnectionStrings:Restoran'
$gizliKlasor = Join-Path $env:APPDATA 'Microsoft\UserSecrets\ruhirevan-restoran-otomasyonu'
$gizliDosya = Join-Path $gizliKlasor 'secrets.json'

function Gizlileri-Oku {
    if (Test-Path $gizliDosya) {
        $metin = [IO.File]::ReadAllText($gizliDosya)
        if ($metin.Trim()) { return $metin | ConvertFrom-Json }
    }
    return New-Object PSObject
}

if ($Kur) {
    $envDosyasi = Join-Path $Klasor '.env'
    if (Test-Path $envDosyasi) {
        # Yeniden kurulum: var olan veritabanı eski parolayla oluşturulduğu için parola korunur.
        $parola = ((Get-Content $envDosyasi) | Where-Object { $_ -like 'POSTGRES_PASSWORD=*' }) -replace '^POSTGRES_PASSWORD=', ''
    } else {
        $baytlar = New-Object byte[] 24
        [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($baytlar)
        $parola = [Convert]::ToBase64String($baytlar) -replace '[+/=]', ''
        $icerik = "POSTGRES_DB=restoran`nPOSTGRES_USER=restoran`nPOSTGRES_PASSWORD=$parola`n"
        [IO.File]::WriteAllText($envDosyasi, $icerik, $utf8)
    }

    $gizliler = Gizlileri-Oku
    $deger = "Host=localhost;Port=5433;Database=restoran;Username=restoran;Password=$parola"
    $gizliler | Add-Member -NotePropertyName $anahtar -NotePropertyValue $deger -Force
    New-Item -ItemType Directory -Force -Path $gizliKlasor | Out-Null
    [IO.File]::WriteAllText($gizliDosya, ($gizliler | ConvertTo-Json), $utf8)
}

if ($Kaldir -and (Test-Path $gizliDosya)) {
    $gizliler = Gizlileri-Oku
    $gizliler.PSObject.Properties.Remove($anahtar)
    [IO.File]::WriteAllText($gizliDosya, ($gizliler | ConvertTo-Json), $utf8)
}
