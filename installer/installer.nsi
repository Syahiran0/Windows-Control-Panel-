Unicode true
!include MUI2.nsh
!define APP "PC Control Panel"
!define VER "3.3"
!define UN "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}"
Name "${APP}"
OutFile "../out/PC Control Panel Setup ${VER}.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\${APP}"
SetCompressor /SOLID lzma
VIProductVersion 3.3.0.0
VIAddVersionKey ProductName "${APP}"
VIAddVersionKey FileDescription "${APP} Setup"
VIAddVersionKey FileVersion ${VER}
VIAddVersionKey LegalCopyright ""
!define MUI_ICON ../assets/app.ico
!define MUI_UNICON ../assets/app.ico
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TEXT "This installs PC Control Panel for your Windows account and puts it on your Desktop and in the Start menu.$\r$\n$\r$\nIf the earlier version is running, close its black window first."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP}.exe"
!define MUI_FINISHPAGE_TEXT "If Windows Firewall asks, choose Allow so your phone can connect."
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE English
Section
  SetOutPath $INSTDIR
  IfFileExists "$INSTDIR\${APP}.exe" 0 +2
    ExecWait '"$INSTDIR\${APP}.exe" --quit'
  nsExec::Exec 'taskkill /F /IM "${APP}.exe"'
  Pop $0
  Sleep 400
  File "../out/${APP}.exe"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  ; Windows remembers icons by file name, so each version brings its own icon file and asks for a refresh.
  Delete "$INSTDIR\icon-*.ico"
  File "/oname=icon-${VER}.ico" "../assets/app.ico"
  Delete "$DESKTOP\${APP}.lnk"
  Delete "$SMPROGRAMS\${APP}.lnk"
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${APP}.exe" "" "$INSTDIR\icon-${VER}.ico" 0
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${APP}.exe" "" "$INSTDIR\icon-${VER}.ico" 0
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
  WriteRegStr HKCU "${UN}" DisplayName "${APP}"
  WriteRegStr HKCU "${UN}" DisplayVersion "${VER}"
  WriteRegStr HKCU "${UN}" DisplayIcon "$INSTDIR\icon-${VER}.ico"
  WriteRegStr HKCU "${UN}" UninstallString '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UN}" NoModify 1
  WriteRegDWORD HKCU "${UN}" NoRepair 1
SectionEnd
Section Uninstall
  ExecWait '"$INSTDIR\${APP}.exe" --quit'
  Delete "$INSTDIR\${APP}.exe"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$INSTDIR\icon-*.ico"
  RMDir "$INSTDIR"
  Delete "$DESKTOP\${APP}.lnk"
  Delete "$SMPROGRAMS\${APP}.lnk"
  Delete "$APPDATA\${APP}\settings.json"
  Delete "$APPDATA\${APP}\settings.json.broken"
  RMDir "$APPDATA\${APP}"
  DeleteRegKey HKCU "${UN}"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}"
SectionEnd
