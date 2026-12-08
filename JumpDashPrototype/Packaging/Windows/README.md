# jumpDash Windows 설치본

설치 파일은 `Builds/WindowsApp/JumpDashSetup.exe`다. 설치 후 시작 메뉴에서 **jumpDash**를 열 수 있다. 설치 화면에서 바탕 화면 바로가기를 선택할 수 있다. 기본 설치 위치는 현재 사용자 계정의 `%LOCALAPPDATA%\Programs\jumpDash`다. 제거는 Windows 설정의 **설치된 앱**에서 진행한다. Unity의 기존 제품 식별자를 사용하므로 이전 Windows 실행본의 로컬 기록과 설정을 이어서 읽는다.

## 빌드

Unity에서 Windows x64 플레이어를 `Builds/JumpDashPrototype`에 만든다. 프로젝트 루트에서 [NSIS 공식 ZIP 배포본](https://sourceforge.net/projects/nsis/files/NSIS%203/3.13/)의 `makensis.exe`를 지정해 아래 명령으로 설치본을 만든다.

```powershell
New-Item -ItemType Directory -Force .\Builds\WindowsApp | Out-Null
.\Packaging\Windows\Build-Installer.ps1 -MakeNsis "C:\Tools\NSIS\makensis.exe" -WindowsBuild ".\Builds\JumpDashPrototype" -Output ".\Builds\WindowsApp\JumpDashSetup.exe"
```

`Assets/AppIcon/jumpdash-rider.png`는 Unity 실행 파일 아이콘이다. 설치 파일과 제거 프로그램은 이 그림의 16–256픽셀 버전을 담은 `jumpdash-rider.ico`를 사용한다. 두 파일은 기존 주인공 스프라이트를 `New-RiderIcon.ps1`으로 배치해 생성했다. 설치 파일은 코드 서명 전 상태다.
