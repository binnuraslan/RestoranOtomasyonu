#!/usr/bin/env bash
# Windows kurulum programını (RuhiRevan-Kurulum-<sürüm>.exe) oluşturur.
# Gerekenler: .NET 10 SDK ve NSIS (macOS: brew install makensis).
# Çıktı: kurulum/cikti/RuhiRevan-Kurulum-<sürüm>.exe  (cikti klasörü repoya yüklenmez)
set -euo pipefail

SURUM="${1:-1.0.0}"
cd "$(dirname "$0")/.."

echo "Uygulama Windows (x64) için yayımlanıyor..."
dotnet publish src/RestoranOtomasyonu.Desktop \
  -c Release -r win-x64 --self-contained true \
  -p:Version="$SURUM" \
  -o kurulum/cikti/uygulama

# Windows komut dosyası CRLF satır sonu ister
sed 's/$/\r/' kurulum/veritabanini-baslat.cmd > kurulum/cikti/veritabanini-baslat.cmd

echo "Kurulum programı oluşturuluyor..."
# makensis, betiği UTF-8 okuyabilmek için UTF-8 bir dil ayarı ister
export LC_ALL=en_US.UTF-8
makensis -V2 -INPUTCHARSET UTF8 -DSURUM="$SURUM" kurulum/RuhiRevan.nsi

ls -lh "kurulum/cikti/RuhiRevan-Kurulum-$SURUM.exe"
