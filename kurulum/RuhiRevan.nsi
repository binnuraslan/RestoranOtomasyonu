; Ruh-i Revan – Windows kurulum programı (NSIS 3)
; Oluşturmak için: kurulum/olustur.sh  (macOS/Linux'ta makensis ile, Windows'ta NSIS ile)
;
; Kurulum yönetici izni istemez; uygulama kullanıcının kendi klasörüne kurulur.
; Veritabanı parolası .exe'nin içinde yoktur: kurulum sırasında bu bilgisayarda rastgele üretilir.

Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"

!ifndef SURUM
  !define SURUM "1.0.0"
!endif
!define AD "Ruh-i Revan"
!define UZUN_AD "Ruh-i Revan Restoran Otomasyonu"
!define YAYINCI "Binnur Aslan"
!define KALDIRMA_ANAHTARI "Software\Microsoft\Windows\CurrentVersion\Uninstall\RuhiRevan"

Name "${UZUN_AD}"
OutFile "cikti\RuhiRevan-Kurulum-${SURUM}.exe"
InstallDir "$LOCALAPPDATA\Programs\RuhiRevan"
InstallDirRegKey HKCU "Software\RuhiRevan" "KurulumKlasoru"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText "${UZUN_AD} ${SURUM}"

!define MUI_ICON "..\src\RestoranOtomasyonu.Desktop\Assets\avalonia-logo.ico"
!define MUI_UNICON "..\src\RestoranOtomasyonu.Desktop\Assets\avalonia-logo.ico"
!define MUI_ABORTWARNING

!define MUI_WELCOMEPAGE_TITLE "${UZUN_AD} Kurulumu"
!define MUI_WELCOMEPAGE_TEXT "Bu sihirbaz ${UZUN_AD} ${SURUM} sürümünü bilgisayarınıza kuracak.$\r$\n$\r$\nUygulamanın veritabanı Docker Desktop içinde çalışır. Docker Desktop kurulu değilse kuruluma devam edebilir, onu daha sonra docker.com adresinden kurabilirsiniz.$\r$\n$\r$\nDevam etmek için İleri'ye tıklayın."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES

!define MUI_FINISHPAGE_TITLE "Kurulum tamamlandı"
; Onay kutuları varken metin alanı 5 satırla sınırlı; büyük alan 7 satır verir.
!define MUI_FINISHPAGE_TEXT_LARGE
!define MUI_FINISHPAGE_TEXT "${UZUN_AD} kuruldu.$\r$\n$\r$\nUygulama, veritabanı çalışırken açılmalıdır. Docker Desktop açıksa aşağıdaki kutu veritabanını şimdi başlatır; daha sonra Başlat menüsündeki $\"Ruh-i Revan veritabanını başlat$\" kısayolu kullanılır."
!define MUI_FINISHPAGE_RUN "$INSTDIR\veritabanini-baslat.cmd"
!define MUI_FINISHPAGE_RUN_TEXT "Veritabanını şimdi başlat"
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\RestoranOtomasyonu.Desktop.exe"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Ruh-i Revan'ı aç"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!insertmacro MUI_PAGE_FINISH

!define MUI_UNCONFIRMPAGE_TEXT_TOP "${UZUN_AD} bilgisayarınızdan kaldırılacak. Uygulamanın veritabanı ve içindeki tüm kayıtlar da silinir."
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Turkish"

VIProductVersion "${SURUM}.0"
VIAddVersionKey /LANG=${LANG_TURKISH} "ProductName" "${UZUN_AD}"
VIAddVersionKey /LANG=${LANG_TURKISH} "FileDescription" "${UZUN_AD} kurulumu"
VIAddVersionKey /LANG=${LANG_TURKISH} "FileVersion" "${SURUM}"
VIAddVersionKey /LANG=${LANG_TURKISH} "ProductVersion" "${SURUM}"
VIAddVersionKey /LANG=${LANG_TURKISH} "CompanyName" "${YAYINCI}"
VIAddVersionKey /LANG=${LANG_TURKISH} "LegalCopyright" "${YAYINCI}"

Function .onInit
  ; Docker kurulu değilse bilgi ver; kurulum yine de sürebilir.
  nsExec::ExecToStack 'cmd /c where docker'
  Pop $0
  Pop $1
  ${If} $0 != 0
    MessageBox MB_ICONINFORMATION|MB_OK "Bu bilgisayarda Docker Desktop bulunamadı.$\r$\n$\r$\nRuh-i Revan'ın veritabanı Docker Desktop içinde çalışır. Kurulumdan sonra https://www.docker.com/products/docker-desktop adresinden Docker Desktop'ı kurup açın, ardından Başlat menüsündeki $\"Ruh-i Revan veritabanını başlat$\" kısayolunu çalıştırın."
  ${EndIf}
FunctionEnd

Section "Uygulama" BolumUygulama
  SectionIn RO
  SetOutPath "$INSTDIR"
  File /r /x *.pdb "cikti\uygulama\*.*"
  File "docker-compose.yml"
  File "ayarla.ps1"
  File "cikti\veritabanini-baslat.cmd"

  DetailPrint "Veritabanı parolası üretiliyor ve bağlantı ayarı yazılıyor..."
  nsExec::ExecToLog 'powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$INSTDIR\ayarla.ps1" -Klasor "$INSTDIR" -Kur'
  Pop $0
  ${If} $0 != 0
    MessageBox MB_ICONSTOP|MB_OK "Bağlantı ayarı yazılamadı (hata kodu $0). Kurulum durduruldu."
    Abort
  ${EndIf}

  CreateDirectory "$SMPROGRAMS\${AD}"
  CreateShortcut "$SMPROGRAMS\${AD}\${AD}.lnk" "$INSTDIR\RestoranOtomasyonu.Desktop.exe" "" "$INSTDIR\RestoranOtomasyonu.Desktop.exe" 0 SW_SHOWNORMAL "" "${UZUN_AD}"
  CreateShortcut "$SMPROGRAMS\${AD}\Ruh-i Revan veritabanını başlat.lnk" "$INSTDIR\veritabanini-baslat.cmd" "" "$SYSDIR\shell32.dll" 165
  CreateShortcut "$SMPROGRAMS\${AD}\Ruh-i Revan'ı kaldır.lnk" "$INSTDIR\Kaldir.exe"
  CreateShortcut "$DESKTOP\${AD}.lnk" "$INSTDIR\RestoranOtomasyonu.Desktop.exe" "" "$INSTDIR\RestoranOtomasyonu.Desktop.exe" 0 SW_SHOWNORMAL "" "${UZUN_AD}"

  WriteUninstaller "$INSTDIR\Kaldir.exe"
  WriteRegStr HKCU "Software\RuhiRevan" "KurulumKlasoru" "$INSTDIR"
  WriteRegStr HKCU "${KALDIRMA_ANAHTARI}" "DisplayName" "${UZUN_AD}"
  WriteRegStr HKCU "${KALDIRMA_ANAHTARI}" "DisplayVersion" "${SURUM}"
  WriteRegStr HKCU "${KALDIRMA_ANAHTARI}" "Publisher" "${YAYINCI}"
  WriteRegStr HKCU "${KALDIRMA_ANAHTARI}" "DisplayIcon" "$INSTDIR\RestoranOtomasyonu.Desktop.exe"
  WriteRegStr HKCU "${KALDIRMA_ANAHTARI}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KALDIRMA_ANAHTARI}" "UninstallString" '"$INSTDIR\Kaldir.exe"'
  WriteRegDWORD HKCU "${KALDIRMA_ANAHTARI}" "NoModify" 1
  WriteRegDWORD HKCU "${KALDIRMA_ANAHTARI}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  DetailPrint "Veritabanı kapsayıcısı ve verileri siliniyor..."
  SetOutPath "$INSTDIR"
  nsExec::ExecToLog 'cmd /c cd /d "$INSTDIR" && docker compose down -v'
  Pop $0
  nsExec::ExecToLog 'powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$INSTDIR\ayarla.ps1" -Klasor "$INSTDIR" -Kaldir'
  Pop $0
  SetOutPath "$TEMP"

  Delete "$SMPROGRAMS\${AD}\*.lnk"
  RMDir "$SMPROGRAMS\${AD}"
  Delete "$DESKTOP\${AD}.lnk"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "${KALDIRMA_ANAHTARI}"
  DeleteRegKey HKCU "Software\RuhiRevan"
SectionEnd
