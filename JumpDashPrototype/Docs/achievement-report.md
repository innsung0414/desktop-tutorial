# JumpDash 기획 대비 달성도 보고서

제출자 innsung0414 · 개인 프로젝트 · 2026년 12월 8일

최초 기획의 자동 러너·생존 기록 도전 구조를 기준으로 최종 실행본을 비교했다. 달성도는 기능 구현과 확인한 검증 범위를 함께 표시한다. 원본 기획과 최신 세부 사양은 저장소의 GameDesignDocument.md와 GameSpecification.md에 보존돼 있다.

| 기획서 항목 | 달성도 | 변경 사유 | 근거 |
| --- | --- | --- | --- |
| Unity 기반 2D 싱글 플레이 자동 러너 / PC | 달성 | Windows x64 실행본으로 배포하며, 제출본은 설치 과정 없이 풀어 실행하도록 구성했다. | Windows 빌드 성공 로그, 실행 ZIP의 exe·Data·MonoBleedingEdge·UnityPlayer.dll. [배포 검증](validation.md) |
| 겨울 산악 지형과 스노보드 | 달성·시각 개선 | 캐릭터·설면·장애물을 같은 설경으로 맞추고, 나무가 안개처럼 보인다는 피드백으로 전경 불투명도를 최종 88%로 조정했다. | JumpDashParallaxSetup.cs, [나무 비교](evidence/forest-opacity-comparison.jpg) |
| 자동 전진·점프 | 달성 | 원안의 간단한 키 조작을 유지하고, 지면 이음새에서 멈추는 현상을 연결된 충돌면으로 수정했다. | PlayerController.cs, GroundLooper.cs, ImplementationTasks.md의 접지·장시간 주행 검증 |
| 아이템 획득 후 더블 점프 | 달성 | 획득 범위와 그림 크기를 조정하고, 설면 가까운 수집 경로를 확보했다. | DoubleJumpItem.cs, DoubleJumpItemSpawner.cs, PlayerController.cs, [경로 검사](evidence/course-music-regression.md) |
| Tab 대시와 쿨타임 | 달성·연계 조작 확장 | 통나무 구간에서 점프와 조합할 수 있도록 가속·감속, 공중 낙하 완화와 대시 직후 점프 허용 시간을 조정했다. | 지속 0.42초·쿨타임 1.2초. 속도 9·16·25에서 조합 통과 검증. [검사 기록](evidence/course-music-regression.md) |
| Small·Tall·Wide와 다양한 배치 | 달성·확장 | 같은 느낌의 반복을 줄이기 위해 아트 변형, 연속 배열과 Small+Small·Wide+Small·Small+Wide를 추가했다. | ObstacleSpawner.cs의 일반 31종과 통나무 1종, [붙은 조합](evidence/release-backdrop-pairs.jpg) |
| 시간이 지날수록 속도·생성 빈도 증가 | 달성·튜닝 | 3분 생존이 긴 도전으로 느껴지도록 속도 증가와 생성 간격을 조정했다. 체감 난이도는 추가 사용자 테스트 대상으로 남겼다. | MainScene의 시작 속도 6.6·증가율 0.116·상한 25, ObstacleSpawner.cs의 시간·속도 기반 간격 계산 |
| 더블 점프 아이템 | 달성·아이템 확장 | 수집 판단과 보상을 늘리기 위해 보호막·부스트·코인을 추가했다. | PlayerPowerups.cs, DoubleJumpItem.cs, [아이템·코인 검사](evidence/course-music-regression.md) |
| 점수와 최고 기록 저장·표시 | 변경 달성 | 생존 시간 외에도 회피와 수집을 보상하도록 총점에 Flow·코인 보너스를 합산했다. 총점 기준 상위 5개와 닉네임을 로컬에 저장한다. | GameManager.cs, ArcadeLeaderboard.cs, 생존 초당 100점·코인당 250점·Flow 최대 x5 |
| 친구들과 기록 비교·경쟁 | 부분 달성 | 같은 PC의 상위 5개 기록을 비교하는 아케이드 방식으로 구체화했다. 다른 PC 간 자동 동기화 방식은 정하지 않았다. | ArcadeLeaderboard.cs의 로컬 PlayerPrefs 저장, 타이틀·게임 오버 순위표 |
| 충돌 시 종료·효과음·카메라 흔들림 | 달성 | 그림 가장자리가 스치기만 해도 충돌하는 느낌을 줄이도록 중심부 Capsule 피격 영역을 적용했다. | PlayerController.cs, CameraShake.cs, GameManager.cs, 피격 영역 0.40×0.45 Unity 단위 |
| 점프·대시·충돌·획득 사운드와 이펙트 | 달성·개선 | 획득·점프·부스트를 구분하고, 부스트 종료를 알기 어렵다는 피드백에 남은 시간·종료 문구·전용 소리를 추가했다. | GameSfx.cs, PlayerPowerups.cs, [부스트 종료](evidence/boost-ended.jpg), Assets/Resources/JumpDashAudio/SOURCES.md |
| 타이틀·플레이·게임 오버 화면 | 달성·구조 변경 | 정지된 타이틀을 전체 화면 직진 어트랙트 모드로 바꾸고, 같은 씬과 라이더에서 약 0.75초 페이드로 플레이를 시작한다. | TitleManager.cs, [전환 검사](evidence/title-transition.csv), [타이틀 화면](evidence/title-fullscreen.png) |
| 재도전으로 기록 갱신 | 달성·피드백 강화 | 결과 화면에서 다음 행동을 찾기 쉽도록 재시도 버튼에 맥동하는 금빛 강조를 추가했다. | GameManager.cs, [재시도 화면](evidence/retry-feedback.jpg) |
| 조작 안내와 인게임 상태 표시 | 확장 달성 | 처음 플레이하는 사람을 위해 타이틀 조작법, 점프·대시 상태 막대와 아이템 안내를 보강했다. | DashCooldownUI.cs, GameManager.cs, [HUD·문구 검사](evidence/course-music-regression.md) |
| Esc 일시정지와 설정 | 추가 요구 달성 | 플레이 중 쉬거나 음량·화면·언어를 조정하고 종료할 수 있도록 추가했다. | PauseMenu.cs, GameLocalization.cs, 새 경로 실행 검증은 [배포 검증](validation.md)에 기록 |
| Windows ZIP과 1~2분 시연 자료 | 구성 완료·실행 검증 결과 별도 기록 | 기존 설치형 배포에 휴대용 실행 ZIP을 추가하고, 허용된 기존 87초 소개 영상을 사용했다. | [제출 README](../README.md), [실행·영상 검증](validation.md) |

근거에 적은 .cs 파일과 씬은 [최종 태그의 Unity 프로젝트](https://github.com/innsung0414/desktop-tutorial/tree/jumpdash-v1.0/JumpDashPrototype)에서 확인할 수 있다. 비교 이미지의 이전 수치는 변경 경과를 보여 주며, 최종 숲 불투명도는 88%다.
