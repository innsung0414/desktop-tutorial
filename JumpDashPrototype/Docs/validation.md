# JumpDash 제출물 검증 기록

2026년 12월 8일 · Windows x64 · Unity 6000.3.12f1

## 실행 파일

- 최종 프로젝트의 Assets·Packages·ProjectSettings 입력 파일 398개가 성공한 Windows Release 빌드의 입력과 일치했다.
- 휴대용 ZIP에 실행 파일, Data 폴더, Mono 런타임과 UnityPlayer.dll 등 게임 파일 187개, README, 출처 안내 5개를 포함했다.
- 압축 검사와 새 경로 압축 해제 후 게임 파일 187개의 SHA-256 비교를 통과했다.
- 압축을 푼 JumpDashPrototype.exe를 Unity Editor와 별개로 실행해 타이틀, Enter 시작 전환, 실제 주행·점수·아이템 HUD 표시를 확인했다.
- 독립 실행본의 Esc·종료 메뉴 추가 검증은 물리 Esc 입력으로 컴퓨터 사용이 중단돼 마치지 못했다. 기존 Unity Play 회귀 검사에는 일시정지·재개·재시도 통과 기록이 있다.
- 별도 물리 PC에서의 실행은 아직 확인하지 않았다.

실행 ZIP은 설치 없이 풀어 실행하는 Windows 플레이어다. 검증에 사용한 개발 PC의 실행 확인과 다른 PC의 실기 검증 범위를 함께 기록했다.

## 소개 영상

- 기존 87초 MP4 소개 영상을 대체 제출한다.
- 영상은 별도의 Windows 촬영 빌드인 JumpDashCapture.exe의 플레이 화면으로 제작했다.
- 기존 품질 검사에서 1920×1080, 30fps, H.264 영상과 AAC 스테레오 음성, 전체 디코딩 PASS를 확인했다.
- 소개 영상 제작 뒤의 나무 불투명도·장애물 조합·부스트 종료 안내 변경은 최종 게임 실행본에 반영돼 있다.
- 영상 SHA-256은 `61D04C0096185DDAC5D33CE0649347795BA2649D79542EE1FE620C3E62507515`다.

## 문서

- README에 실행 방법·조작법·게임 목표·생성형 AI 사용·개인 제작 역할을 기록했다.
- 달성도 보고서는 기획서 항목·달성도·변경 사유·근거의 네 칸 표로 구성했다.
- 포스트모템은 docs/postmortem.md에 두었다.
- 별도 개인 제출 항목인 기여서를 individual 폴더에 모았다.

## GitHub 제출 기준

- 저장소는 [innsung0414/desktop-tutorial](https://github.com/innsung0414/desktop-tutorial)이다.
- JumpDash 전용 최종 태그명은 `jumpdash-v1.0`이다.
- 기존 공용 `v1.0`은 Deep Blue Fishing의 최종 커밋을 가리킨다. 사용자가 JumpDash 전용 태그를 선택했다.
- 최종 제출 체크리스트는 [Issue #1](https://github.com/innsung0414/desktop-tutorial/issues/1)에서 확인한다.
- 공개 문서는 제작자 계정명으로 작성한다.
