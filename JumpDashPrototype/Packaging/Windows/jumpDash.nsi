# -*- coding: utf-8 -*-
Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"
!include "Sections.nsh"

!ifndef GAME_FILES
    !error "GAME_FILES is required."
!endif
!ifndef SETUP_EXE
    !error "SETUP_EXE is required."
!endif
!ifndef REMOVE_LIST
    !error "REMOVE_LIST is required."
!endif

!ifdef VERIFY_INSTALL
    !define APP_RECORD "Software\Microsoft\Windows\CurrentVersion\Uninstall\JumpDashSetupVerification"
    !define START_MENU_DIR "$INSTDIR\VerificationStartMenu"
    !define DESKTOP_DIR "$INSTDIR\VerificationDesktop"
!else
    !define APP_RECORD "Software\Microsoft\Windows\CurrentVersion\Uninstall\JumpDashPrototype"
    !define START_MENU_DIR "$SMPROGRAMS"
    !define DESKTOP_DIR "$DESKTOP"
!endif

Name "jumpDash"
OutFile "${SETUP_EXE}"
InstallDir "$LOCALAPPDATA\Programs\jumpDash"
InstallDirRegKey HKCU "${APP_RECORD}" "InstallLocation"
RequestExecutionLevel user
SetCompressor zlib

VIProductVersion "1.0.0.0"
VIAddVersionKey "ProductName" "jumpDash"
VIAddVersionKey "FileDescription" "jumpDash Windows Installer"
VIAddVersionKey "FileVersion" "1.0.0"
VIAddVersionKey "ProductVersion" "1.0.0"
VIAddVersionKey "LegalCopyright" "jumpDash"

!define MUI_ICON "jumpdash-rider.ico"
!define MUI_UNICON "jumpdash-rider.ico"
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Korean"
!insertmacro MUI_LANGUAGE "English"

LangString DesktopShortcut ${LANG_KOREAN} "바탕 화면 바로가기 만들기"
LangString DesktopShortcut ${LANG_ENGLISH} "Create a desktop shortcut"
LangString WindowsRequired ${LANG_KOREAN} "jumpDash를 설치하려면 64비트 Windows가 필요합니다."
LangString WindowsRequired ${LANG_ENGLISH} "jumpDash requires 64-bit Windows."

Section "jumpDash" GameSection
    SectionIn RO
    SetOutPath "$INSTDIR"
    File /r /x "*DoNotShip*" "${GAME_FILES}\*"
    WriteUninstaller "$INSTDIR\Uninstall.exe"

    CreateDirectory "${START_MENU_DIR}"
    CreateShortCut "${START_MENU_DIR}\jumpDash.lnk" "$INSTDIR\JumpDashPrototype.exe" "" "$INSTDIR\JumpDashPrototype.exe" 0

    WriteRegStr HKCU "${APP_RECORD}" "DisplayName" "jumpDash"
    WriteRegStr HKCU "${APP_RECORD}" "DisplayVersion" "1.0.0"
    WriteRegStr HKCU "${APP_RECORD}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${APP_RECORD}" "DisplayIcon" "$INSTDIR\JumpDashPrototype.exe,0"
    WriteRegStr HKCU "${APP_RECORD}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegStr HKCU "${APP_RECORD}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
    WriteRegDWORD HKCU "${APP_RECORD}" "NoModify" 1
    WriteRegDWORD HKCU "${APP_RECORD}" "NoRepair" 1
    ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
    IntFmt $0 "0x%08X" $0
    WriteRegDWORD HKCU "${APP_RECORD}" "EstimatedSize" $0
SectionEnd

Section /o "$(DesktopShortcut)" DesktopSection
    SetOutPath "$INSTDIR"
    CreateDirectory "${DESKTOP_DIR}"
    CreateShortCut "${DESKTOP_DIR}\jumpDash.lnk" "$INSTDIR\JumpDashPrototype.exe" "" "$INSTDIR\JumpDashPrototype.exe" 0
    WriteRegDWORD HKCU "${APP_RECORD}" "DesktopShortcut" 1
SectionEnd

Function .onInit
    ${IfNot} ${RunningX64}
        MessageBox MB_OK|MB_ICONSTOP "$(WindowsRequired)"
        Abort
    ${EndIf}
    SetShellVarContext current
    !ifdef VERIFY_INSTALL
        !insertmacro SelectSection ${DesktopSection}
    !endif
FunctionEnd

Section "Uninstall"
    SetShellVarContext current
    Delete "${START_MENU_DIR}\jumpDash.lnk"
    ReadRegDWORD $0 HKCU "${APP_RECORD}" "DesktopShortcut"
    ${If} $0 = 1
        Delete "${DESKTOP_DIR}\jumpDash.lnk"
    ${EndIf}
    !ifdef VERIFY_INSTALL
        RMDir "${START_MENU_DIR}"
        RMDir "${DESKTOP_DIR}"
    !endif
    !include "${REMOVE_LIST}"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
    DeleteRegKey HKCU "${APP_RECORD}"
SectionEnd
