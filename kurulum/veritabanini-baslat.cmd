@echo off
chcp 65001 >nul
cd /d "%~dp0"
title Ruh-i Revan - Veritabanı
echo Ruh-i Revan veritabanı başlatılıyor...
docker info >nul 2>&1
if errorlevel 1 (
  echo.
  echo Docker Desktop çalışmıyor. Önce Başlat menüsünden Docker Desktop uygulamasını açın,
  echo "Engine running" yazısını görünce bu kısayolu yeniden çalıştırın.
  echo.
  pause
  exit /b 1
)
docker compose up -d --wait
if errorlevel 1 (
  echo.
  echo Veritabanı başlatılamadı. Yukarıdaki hata mesajını kontrol edin.
  pause
  exit /b 1
)
echo.
echo Veritabanı hazır. Şimdi Ruh-i Revan uygulamasını açabilirsiniz.
timeout /t 5 >nul
