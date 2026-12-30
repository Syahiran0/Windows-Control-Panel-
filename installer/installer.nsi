Unicode true
!include MUI2.nsh
!define APP "PC Control Panel"
!define UN "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}"
Name "${APP}"
OutFile "../out/PC Control Panel Setup.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\${APP}"
SetCompressor /SOLID lzma
VIProductVersion 3.0.0.0
VIAddVersionKey ProductName "${APP}"
VIAddVersionKey FileDescription "${APP} Setup"
VIAddVersionKey FileVersion 3.0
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
  File "../out/${APP}.exe"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${APP}.exe"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${APP}.exe"
  WriteRegStr HKCU "${UN}" DisplayName "${APP}"
  WriteRegStr HKCU "${UN}" DisplayVersion "3.0"
  WriteRegStr HKCU "${UN}" DisplayIcon "$INSTDIR\${APP}.exe"
  WriteRegStr HKCU "${UN}" UninstallString '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UN}" NoModify 1
  WriteRegDWORD HKCU "${UN}" NoRepair 1
SectionEnd
Section Uninstall
  ExecWait '"$INSTDIR\${APP}.exe" --quit'
  Delete "$INSTDIR\${APP}.exe"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$DESKTOP\${APP}.lnk"
  Delete "$SMPROGRAMS\${APP}.lnk"
  Delete "$APPDATA\${APP}\settings.json"
  Delete "$APPDATA\${APP}\settings.json.broken"
  RMDir "$APPDATA\${APP}"
  DeleteRegKey HKCU "${UN}"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}"
SectionEnd
