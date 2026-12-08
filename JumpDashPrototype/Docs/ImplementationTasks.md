# 스펙 완료 기준 구현 작업

## 목표

[게임 스펙](GameSpecification.md)의 완료 기준을 기준으로 기능을 구현하고 검증한다. 완료 기준은 Unity 씬 연결과 실행 동작을 모두 확인해 통과로 표시한다. 친구 기록 비교는 제공 방식이 확정되지 않아 이번 완료 기준에서 제외하고 결정 대기 항목으로 관리한다.

## 완료 기준 추적

| ID | 완료 기준 | 상태 | 확인 내용 |
| --- | --- | --- | --- |
| AC-01 | START 버튼으로 게임 플레이에 진입한다. | 런타임 PASS | 최신 타이틀의 START RIDING 버튼 이벤트로 0.75초 전환 후 실제 플레이를 시작했다. MainScene은 타이틀 진입 시 한 번만 로드하며 START 시 재로드하지 않는다. |
| AC-02 | 자동 전진과 점수가 동작하며, 생존 시간이 길어질수록 속도가 계속 증가한다. | 코드·씬 설정 PASS · 새 점수식 컴파일 확인 | 점수는 생존 1초당 100점에 누적 Flow 보너스를 더한다. 이동 속도는 초당 0.055씩 상한 없이 증가한다. 장시간 생존성은 실제 플레이로 별도 확인한다. |
| AC-03 | 기본 점프와 아이템 획득 후 사용할 수 있는 추가 점프가 동작한다. | 점프·추가 점프 동작 런타임 PASS · 새 JumpDash 합성 효과음 청취 확인 대기 | 기존 점프·아이템 흐름은 런타임에서 확인했다. 효과음 리소스는 전용 합성 WAV로 교체했으며 실행을 하지 않아 청취 acceptance는 보류한다. |
| AC-04 | Tab 대시와 쿨타임 UI가 동작한다. | 런타임 PASS | Tab 입력 후 RECHARGING 0.3s와 소진 막대를 확인했다. 쿨타임 만료 뒤 두 번째 Tab으로 다시 대시해 RECHARGING 1.2s가 시작되는 것을 확인했다. |
| AC-05 | Small, Tall, Wide 장애물이 여러 패턴으로 등장하고 충돌을 감지한다. | 코드 수정 완료 · Unity 런타임 재확인 대기 | 생성 때 각 충돌체의 바닥을 CompositeCollider2D 설면에 맞추고, 장애물 그림을 충돌체의 폭·높이에 맞춘다. 기존 3종 패턴과 게임 오버 동작은 이전 런에서 확인했다. |
| AC-06 | 충돌 후 플레이가 멈추고 기록, 게임 오버 UI, 충돌 효과음, 카메라 흔들림이 표시된다. | 충돌 정지·카메라 흔들림 런타임 확인 완료 · 새 JumpDash 충돌음 청취 대기 | 기존 충돌·UI 동작은 런타임에서 확인했다. sfx_crash는 새로 합성해 연결하고 빌드에 포함했다. 게임을 실행하지 않아 재생 확인은 대기한다. |
| AC-07 | R 키 재도전과 최고 기록 유지가 동작한다. | 런타임 PASS | 최신 UI에서 R 입력 및 RIDE AGAIN 클릭 후 점수가 00:00으로 초기화되고 BEST 01:49가 유지되는 것을 확인했다. |
| AC-08 | 주요 게임 동작·UI에 맞는 효과음과 필요한 시각 효과가 연결돼 있다. | JumpDash 전용 11종 합성 WAV 연결·재빌드 PASS · 실제 재생 확인 대기 | 대시 재생 음량을 0.16으로 낮췄다. 효과음의 실제 청취는 사용자가 직접 플레이하도록 대기한다. |
| AC-09 | 현재 총점·생존 시간·최고 점수, 더블 점프 횟수, 대시 쿨타임을 화면에서 확인할 수 있다. | 코드 수정·컴파일 확인 · 새 HUD 렌더 대기 | HUD는 점수, 경과 시간, 최고 점수와 기존 이동·아이템·대시 상태를 표시한다. Unity Play 화면 확인은 사용자가 직접 할 수 있도록 대기한다. |
| AC-10 | 타이틀 대기 중 실제 활강 장면이 화면 전체를 채우고 그 위에 메뉴와 순위표를 표시한다. | Unity 런타임·화면 PASS | 기존 타이틀 Canvas·EventSystem과 작은 미리보기를 제거했다. 전체 화면 MainScene 위에 메뉴가 표시되고, 추가 30초 대기 중 x=132.973→275.469로 계속 이동하며 점수 0·속도 5·장애물/아이템 0개를 유지했다. |
| AC-11 | Small, Tall, Wide 장애물이 각기 다른 크기의 투명 아트와 맞는 충돌 영역을 사용한다. | Unity Inspector·런타임 PASS | MainScene에서 Small/Tall/Wide 프리팹의 전용 Sprite, Transform 크기, Collider2D 및 생성된 장애물 표시를 확인했다. 타이틀 attract 화면은 직진 전용이라 장애물을 배치하지 않는다. |
| AC-12 | 장애물 패턴이 진행 구간에 따라 점진적으로 늘고 혼합 배치가 반복 등장한다. | 수정 후 Unity 런타임·코드 PASS | 16개 패턴 풀을 유지하고 쉬운 6종은 18초까지, 11종은 42초까지 사용한다. 패턴 안 장애물은 약 11–12 단위 간격으로 나오며, 패턴 묶음 사이 간격은 최소 11단위다. |
| AC-13 | 플레이 HUD에 속도 배수가 보여 난이도 진행을 즉시 확인할 수 있다. | 런타임 PASS | MainScene HUD에서 TRAIL SPEED 배수와 시간·Best·AIR JUMPS·DASH 상태 표시를 확인했다. |
| AC-14 | 로컬 순위표는 총점 내림차순 상위 5개만 유지하고 재실행 후에도 보존한다. | 코드 수정·컴파일 확인 · 저장 데이터 런타임 검증 대기 | 생존 1초당 100점에 Flow 보너스를 합산해 순위를 정한다. V1 초 단위 기록은 100배 점수와 생존 시간 필드로 변환해 보존한다. |
| AC-15 | 게임 오버 기록이 상위 5위에 들면 닉네임을 입력해야 저장되고, 자격 밖 기록은 저장하지 않는다. | Unity 런타임·로직 PASS | 실제 Game Over에서 자격 기록 안내와 포커스된 닉네임 입력창이 열렸다. TESTER 제출 뒤 저장 완료 문구와 순위 #2를 확인했다. 다섯 자리가 찬 경우 기준 밖 기록은 저장 자격이 없음을 확인했다. |
| AC-16 | 타이틀과 게임 오버에서 같은 로컬 상위 5개 순위표를 보여준다. | Unity 런타임 PASS | TitleScene의 LOCAL ARCADE TOP 5와 Game Over의 ARCADE TOP 5 양쪽에 동일한 PLAYER 기록이 표시되고, 제출 시 Game Over 행과 순위가 갱신됐다. |
| AC-17 | 시작 시 0.75초 메뉴/HUD 전환을 거치며 같은 씬·플레이어·카메라의 연속 이동을 유지한다. | 수정 후 Unity 런타임 PASS | 씬·Player·Camera의 인스턴스 ID가 동일하고 x=275.469→277.359→279.406으로 연속 이동했다. 0.400초에 점수 0/메뉴 alpha 0.455/HUD alpha 0.187, 0.850초에 HUD alpha 1/점수 0.096을 확인했다. 실제 플레이 1.897초에 장애물 0개, 2.198초에 첫 패턴 2개가 생성됐다. |
| AC-18 | 초반 난이도와 상승 속도가 회피 가능하고, 이동 속도는 생존 시간에 따라 계속 오르며 장애물 생성 간격은 설정 하한을 지킨다. | 난이도 조정 PASS · 3분 실전 표본 대기 | 속도 증가량을 초당 0.055로 높이고 패턴 간 최소 간격을 11.5에서 11단위로 줄였다. 16개 패턴은 42초부터 모두 사용하며 생성 간격 하한은 유지한다. 계산상 3분에 초속 14.9에 도달한다. 3분 실전 생존성은 실제 플레이 표본으로 확인한다. |
| AC-19 | 플레이어 피격 영역이 캐릭터 중심부에 맞고, 장애물이 설경과 쉽게 구분된다. | Unity Inspector·Game 뷰 PASS | Player CapsuleCollider2D는 0.40×0.45(월드 단위)로 기존 0.45 폭보다 11% 좁다. 장애물 3종에 주황색 외곽 렌더를 추가하고, Game 뷰에서 Small/Tall/Wide 모두 눈·산 배경과 구분됨을 확인했다. |
| AC-20 | 더블 점프 아이템이 눈에 잘 띄고, 기본 점프로 닿을 수 있으며, 획득 연출이 명확하다. | Unity Game 뷰 PASS · 실제 회수성 기존 확인 | 아이콘과 외곽 표시 크기를 직전 가시성 강화 버전보다 약 12% 줄이고, 시각 렌더만 자식 오브젝트로 분리했다. 루트의 1.4배 크기와 CircleCollider2D 반경 0.5는 유지하므로 기존 획득 범위가 바뀌지 않는다. 짙은 키라인, 금빛·청록 링, 세로 신호 빔, 맥동 후광은 유지한다. 1920×1080 Game 뷰 가시성은 앞선 캡처에서 확인했고 실제 회수성은 기존 검증을 유지한다. [가시성 캡처](Previews/item-visibility-review.png) |
| AC-21 | Small, Tall, Wide의 충돌체와 보이는 그림이 같은 바닥선에 맞는다. | Unity 런타임 PASS | Play 모드 측정에서 CompositeCollider2D 설면 상단과 Small/Tall/Wide Collider2D 바닥이 모두 y=-2.5(차이 0)였다. PNG 하단 투명 여백을 보정한 Small/Wide 그림은 화면에서 눈 표면에 닿고, Tall은 기존 위치를 유지했다. [Game 뷰 캡처](Previews/pickup-obstacle-vfx-review.png) |
| AC-22 | 플레이 중 Escape 일시정지·재개, 설정 저장, 타이틀 복귀와 게임 종료가 동작한다. | 기능 구현·Windows 빌드 PASS · 메뉴 입력 런타임 확인 대기 | MainScene의 GameManager가 PauseMenu를 추가한다. 정지 중 시간 배율은 0이고, 음량·전체 화면 설정은 PlayerPrefs에 저장한다. 사용자가 실행 파일을 실행하지 말라고 요청해 빌드 성공만 확인했고 실제 키·버튼 상호작용은 실행하지 않았다. |
| AC-23 | 타이틀 화면에서 주요 조작법을 확인할 수 있다. | 구현·Windows 빌드 PASS · Game 뷰 확인 대기 | 하단 HOW TO RIDE 카드에 Space 점프, 아이템 획득 후 Space 더블 점프, Tab 대시, Escape 일시정지를 두 줄로 표시한다. 게임은 요청에 따라 실행하지 않았다. |
| AC-24 | 충돌하지 않고 장애물을 가까스로 통과하면 Near Miss 보너스를 총점에 더하고, HUD와 결과에서 확인한다. | 코드 수정·컴파일 확인 · Unity 런타임 대기 | 안전 간격 0.28단위, 연속 창 2.5초, 최대 x5, 단계별 100점이다. 누적 보너스는 최종 점수와 상위 5개 순위에 포함한다. |
| AC-25 | 기존 CC0 효과음을 JumpDash 전용 효과음으로 교체하고 주요 입력·UI 이벤트에서 재생한다. | 합성 WAV 에셋·코드 연결·Windows 빌드 포함 PASS · 실제 청취 확인 대기 | 11종의 새 효과음은 외부 샘플 없이 직접 합성했다. 점프, 더블 점프, 대시, 부스트, 아이템, 충돌, Near Miss, UI 클릭·뒤로가기·확인·오류에 연결했다. |
| AC-26 | 스노보드 밑면이 설면에 묻히지 않고 아주 가까이 놓이며, 피격 영역은 변하지 않는다. | MSBuild/Unity 스크립트 임포트 PASS · Play 시각 확인 대기 | 6개 캐릭터 프레임의 실제 불투명 하단을 pivot으로 맞추고 간격을 0.004단위로 줄였다. Rigidbody2D와 CapsuleCollider2D는 고정한다. |
| AC-27 | 지면을 달릴 때 캐릭터 뒤로 자연스러운 눈가루가 흩날리고 공중·정지·게임 오버에서 멈춘다. | MSBuild/Unity 스크립트 임포트 PASS · Play 시각 확인 대기 | 초당 14개, 수명 0.24–0.50초, 크기 0.035–0.105단위로 조정하고 입자별 후방·상향 속도를 다르게 했다. 방출 위치를 보드 밑면 가까이 내렸다. |
| AC-28 | 달릴 때 캐릭터 그림이 흔들리지 않고, 점프·착지 프레임 애니메이션이 보이며 피격체는 고정된다. | 구현 완료 · Unity Play 확인 대기 | 지면에서는 안정된 두 활강 스프라이트를 천천히 교체한다. 이륙·상승·공중·하강·착지 프레임은 PlayerAnimatedVisual 자식에만 적용하고 루트 Rigidbody2D와 CapsuleCollider2D는 고정한다. |
| AC-29 | 지면 장애물의 화면 이동이 지면과 같은 속도로 보인다. | Unity Play·코드 PASS | ObstacleMover는 장애물의 월드 위치를 이동시키지 않고, CameraFollow가 플레이어를 따라간다. 따라서 장애물과 설면이 같은 카메라 이동으로 스크롤되는 코드를 확인했고 Play 화면에서 장애물 바닥이 설면에 맞는 것을 확인했다. |
| AC-30 | 같은 낮 조명 아래 먼 산·중경·근경의 색감과 대비가 자연스럽게 구분된다. | Unity Play 화면 PASS | 저채도 회청색 먼 산, 흰 설원 언덕, 녹색 전나무를 새로 연결했다. 확대 복제·색상 중복 오버레이는 제거했다. |
| AC-31 | 산과 전경 나무 사이에 하늘·구름이 비치지 않고 눈 덮인 산기슭이 이어진다. | Unity Play 화면·이미지 검사 PASS | 먼 산까지 불투명 산기슭 이미지를 연결했다. 16:9 Play 이동 화면에서 틈이 채워짐을 확인했고, 산기슭 623,364픽셀의 alpha >= 240 검사를 통과했다. |
| AC-32 | 대시는 순간이동처럼 보이지 않고 완만한 가속·감속과 캐릭터 잔상으로 표현된다. | MSBuild/Unity 스크립트 임포트 PASS · Play 시각 확인 대기 | 대시 지속시간과 가속 곡선은 유지한다. 현재 캐릭터 프레임을 청록색으로 복제해 0.04초 간격으로 더 선명한 잔상을 남기며, 화면 리본과 TrailRenderer는 제거했다. |
| AC-33 | 부스트가 캐릭터 포즈 잔상으로 표현되고, 종료 때 자연스럽게 사라지며 화면과 피격 판정을 가리지 않는다. | MSBuild/Unity 스크립트 임포트 PASS · Play 시각 확인 대기 | 현재 캐릭터 프레임을 주황빛으로 0.05초마다 더 밝게 복제하고 각 잔상을 0.30초 안에 페이드한다. 별도 부스트 시트, 화면 오버레이, TrailRenderer와 파티클은 사용하지 않는다. |
| AC-34 | 라이더 스프라이트 시트의 프레임 순서와 크기가 자연스럽고, 애니메이션이 물리 피격체를 움직이지 않는다. | 구현 완료 · Unity Play 확인 대기 | 기존 캐릭터 디자인을 유지한 3×2, 6프레임 투명 스프라이트 시트를 사용한다. 걷기·점프 상태에 맞게 SpriteRenderer.sprite만 교체한다. |
| AC-35 | 총점이 생존 시간 1초당 100점과 누적 Near Miss Flow 보너스의 합으로 계산되고 상위 5개가 총점순으로 저장된다. | 코드 수정·MSBuild PASS · Unity 저장 데이터/HUD 확인 대기 | V1 초 단위 기록은 점수로 환산하고 생존 시간을 별도 보존한다. Play 확인은 보류한다. |
| AC-36 | 먼 배경은 부드러운 저채도, 가까운 숲은 선명한 자연색으로 거리를 표현한다. | Unity Play 화면 PASS | 1920×1080 이동 화면에서 네 레이어의 낮빛 조화와 거리감을 확인했다. |
| AC-37 | 점프·대시·아이템·충돌·Near Miss·UI에 구별되는 JumpDash 전용 효과음을 재생한다. | WAV 에셋·코드 연결·빌드 포함 PASS · 실제 청취 대기 | 44.1 kHz·16-bit 스테레오 11종을 직접 합성하고, 부스트에는 대시와 구별되는 전용 소리를 연결한다. |
| AC-38 | 타이틀·인게임 음악이 반복되며 마스터 음량 설정을 따른다. | 루프와 화면별 재생 PASS | 타이틀·라이딩·고조 레이어가 같은 AudioListener 마스터 음량을 따른다. |
| AC-39 | 캐릭터 윤곽은 검정, 장애물 윤곽은 선명한 빨강으로 배경에서 구분된다. | 단색 윤곽 Unity GPU 렌더 PASS | 푸른 원본 RGB에 빨강이 섞여 어두워지던 문제를 알파 전용 실루엣 재질로 해결했다. 빨강 1.08/짙은 구분선 1.105배. 충돌체는 유지한다. |
| AC-40 | 착지 순간 눈 파티클이 보이고 달리기 눈가루와 과도하게 겹치지 않는다. | 코드·에셋 임포트 및 Windows 빌드 PASS · Unity 화면 확인 대기 | 착지 때 짧은 눈 파티클 버스트를 재생한다. |
| AC-41 | 와이드 화면 공백을 낮 하늘로 채우며 배경에 인위적 복제 그림자가 보이지 않는다. | 네 화면비 반복·레이어 검사 PASS · 16:9 Play 확인 | 하늘은 불투명 낮 하늘이며 카메라 크기에 맞춘 채움을 유지한다. 배경 확대 외곽선과 투사·수신 그림자를 끈다. |
| AC-42 | 코인은 250점을 주며 충돌 없이 모을 수 있다. 일반 파워업은 장애물과 떨어져 생성된다. | 점프 경로·평지 대체 배치 PASS | 장애물 위 코인과 뒤이어 생성되는 패턴은 AC-51로 검증했다. |
| AC-43 | 바위·빙하·쓰러진 침엽수 그림이 크기에 맞게 무작위로 나타난다. | Resources 에셋 임포트 및 Windows 빌드 PASS · 화면 확인 대기 | 세 그림을 기존 Small/Tall/Wide 프리팹에 연결하며 충돌체는 유지한다. |
| AC-44 | UI는 메이플스토리 Light/Bold를 쓰고 BGM은 Ridgeline을 사용한다. | 글꼴 렌더와 음악 전환 검사 PASS | 글꼴은 2026-11-23 전체 교체했다. 음악은 AC-52에서 검증했다. |
| AC-45 | 하늘·원거리 산·중경 산·전경 숲이 좌우 반복될 때 화면에 이음새나 빈틈이 보이지 않는다. | Unity 분리 검증 4,160건 PASS · 16:9 Play 화면 확인 | 화면비 4:3/16:9/21:9/32:9, 정·역방향 반복 경계 및 +/-100000 단위 위치 이동에서 실제 컴포넌트의 카메라 폭 덮기와 좌우 반전 일관성을 확인했다. |
| AC-46 | 코인은 파워업의 62% 크기로 5–7개씩 배치한다. | 실제 씬의 묶음 수집 검사 PASS | 가로 간격 1.05단위. 장애물 위 코인과 평지 배치 기준은 AC-51을 따른다. |
| AC-47 | 현재 BGM을 반복하며 코인 획득음은 파워업 획득음과 구별한다. | Unity AudioClip 로드 및 재생 상태 검사 | 55.65초 전자음악 루프와 별도의 0.14초 코인 소리를 사용한다. |
| AC-48 | 별 없는 낮 하늘과 자연색 눈산·전나무가 이어지고 먼 산에 나무 복제 그림자가 겹치지 않는다. | 이미지·레이어 검사·Unity Play PASS | 새 네 레이어를 연결하고 배경은 단일 렌더로 그린다. 내부 음영을 유지하며 실제 플레이에서 이중 실루엣 제거를 확인했다. |
| AC-49 | 보호막 획득 시 캐릭터 둘레 O 표시가 없고 충돌 1회 방어는 유지된다. | 별도 Unity Play 회귀 검사 PASS | 원형 LineRenderer·런타임 재질 생성/갱신 코드를 제거했다. 기존 원형 오브젝트 정리와 첫 충돌 흡수·두 번째 충돌 비흡수를 확인했다. |
| AC-50 | 타이틀·HUD·일시정지·설정·게임오버·닉네임 입력 모두 게임 글꼴을 쓰고 한글/영문 전환 시 굵기와 글자가 유지된다. | Unity GPU 렌더 PASS | 공식 메이플스토리 Light/Bold로 전체 교체했다. 189개 UI 글리프, 184개 텍스트 및 한글/영문 다섯 화면에서 누락·잘림 없이 표시됨을 확인했다. |
| AC-51 | 장애물 위 코인 묶음은 기본 점프 한 번으로 충돌 없이 수집할 수 있다. | Unity Play 경로 검사 PASS | 실제 씬의 세 장애물과 속도 5·10·15에서 9개 경로를 검증했다. 도약·착지 구간에 추가 장애물이 생기지 않으며, 장애물이 밀집하면 평지로 옮긴다. |
| AC-52 | 타이틀 앰비언트가 시작 버튼에서 인게임 전자음악으로 이어지고 생존 시간에 따라 고조된다. | Unity Play PASS | 1.6초 교차 전환, 인게임 레이어 동기화, 일시정지·재도전, 타이틀 역전환을 확인했다. |

## 작업 목록

| ID | 작업 | 상태 | 관련 기준 |
| --- | --- | --- | --- |
| T-01 | 시작 시 더블 점프 횟수를 0으로 두고 아이템 획득으로만 횟수를 추가한다. | 완료 | AC-03 |
| T-02 | 장애물 생성 간격을 프레임 시간 대신 플레이 경과 시간으로 조정한다. | 완료 | AC-02 |
| T-03 | 게임 오버 중에도 카메라 흔들림이 끝까지 재생되고 원래 위치로 돌아오게 한다. | 완료 | AC-06 |
| T-04 | 최고 기록 갱신을 즉시 저장하고 게임 오버 처리를 중복 실행하지 않게 한다. | 완료 | AC-06, AC-07 |
| T-05 | 대시 쿨타임 UI가 누락된 참조나 0초 쿨타임에서도 안전하게 표시되게 한다. | 완료 | AC-04 |
| T-06 | Unity 컴파일과 씬·프리팹 참조 검증을 실행하고 결과에 따라 완료 기준 상태를 갱신한다. | 완료: C# 컴파일과 정적 참조 검증이 완료됐고, Unity GUI에서 AC-01–AC-09 런타임 acceptance를 확인했다. | AC-01–AC-09 |
| T-07 | Unity 에디터에서 플레이 acceptance를 다시 실행한다. | 완료: Unity GUI에서 AC-01–AC-09 플레이 acceptance를 확인했다. Pipeline 씬 조회 timeout은 GUI 수동 검증을 막지 않았다. | AC-01–AC-09 |
| T-08 | 기존 시트형 플레이어 이미지를 투명 단일 스프라이트로 다시 그리고 MainScene Player에 연결한다. | 완료: 새 에셋 및 씬 참조 반영 | 비주얼 에셋 |
| T-09 | 기존 안내 문구가 포함된 배경 시트를 글자 없는 겨울 산악 배경으로 교체하고 반복 배경 3개에 연결한다. | 완료: 새 에셋 및 씬 참조 반영 | 비주얼 에셋 |
| T-10 | Player의 월드 충돌 박스를 시각 크기에 맞춰 장애물 충돌과 지면 접촉을 안정화한다. | 완료: 로컬 0.45 박스가 Transform 0.2로 0.09가 되던 설정을 로컬 2.25로 보정 | AC-03, AC-05, AC-06 |
| T-11 | 캐릭터 SpriteRenderer 참조를 복구하고, Player 씬 시작 위치를 지면에 맞춘다. | 수정 완료: 스프라이트 재할당 및 시작 y=-2.26 | AC-01, AC-03 |
| T-12 | Space 점프와 더블 점프 아이템 획득·공중 사용을 Unity 플레이 모드에서 재검증한다. | 완료: 일반 점프 상승, 자연 생성 아이템 획득 후 x1 반영, 공중 추가 점프 후 x0 감소와 효과 생성을 런타임에서 확인했다. 추가 점프를 확인한 별도 결정적 런에서는 생성 아이템 복제본을 임시 이동했고 Play 종료 후 변경은 폐기됐다. 자연 생성 도달성은 T-19에서 별도 확인했다. | AC-03 |
| T-13 | Unity 에디터의 `Worker0 Import Error Code:(4)` 상태 메시지 원인을 확인하고 AssetDatabase를 복구한다. | 완료: 원인은 MainScene SourceAssetDB와 디스크 mtime 불일치였다. Pipeline 연결 후 AssetDatabase ForceSynchronousImport Refresh 및 MainScene ForceUpdate 재임포트를 실행했고, Unity 상태 `ready`, 씬 정상 로드를 확인했다. 로그의 최근 120줄에 새 Worker0/Import error는 없고 과거 mtime 오류만 남아 있다. | 프로젝트 검증 |
| T-14 | 현재 플레이어와 배경 이미지를 기존 분위기에 맞춰 다시 그리고 프로젝트에 적용한다. | 완료: 파일 교체, 씬 GUID 연결, Unity Play Game 뷰 표시 확인 | 비주얼 에셋 |
| T-15 | 더블 점프 아이템 이미지를 제작하고 아이템 프리팹에 연결한다. | 완료: 투명 얼음 결정 아이콘을 단일 Sprite/PPU 1254로 가져오고 DoubleJumpItem SpriteRenderer에 연결. PC 임포트 형식을 RGBA 32 bit로 지정해 압축 경고 제거 | 비주얼 에셋 |
| T-16 | 설면 전경 이미지를 제작하고 반복 Ground 오브젝트에 적용한다. | 완료: 1254×1254 정사각형 설면 Sprite를 501.6 PPU로 임포트했다. 각 20×1 물리 Ground에 자식 `GroundVisual`을 만들고 SpriteRenderer Tiled size 20×2.5, y=-0.75로 배치해 발판 상단 -2.5를 맞추고 화면 하단까지 덮는다. Ground 세그먼트마다 8회 반복하며 Collider 월드 bounds는 20×1로 유지했다. 이번 저장 씬 재확인에서 이미지 `.meta` GUID와 일치하는 Sprite 참조 3개가 확인됐다. Game 뷰 캡처에서 바닥 공백이나 눈에 띄는 세로 이음선이 보이지 않는다. | 비주얼 에셋 |
| T-17 | 장르 레퍼런스를 반영해 타이틀·플레이 HUD·게임 오버 UI를 설계하고 구현한다. | Unity Play acceptance 통과: 타이틀·HUD·게임 오버 카드 표시, START RIDING 전환, RIDE AGAIN 재시작과 Best 보존 확인 | AC-01, AC-06, AC-07, AC-09 |
| T-18 | UI와 충돌 흐름에서 빠질 수 있는 참조를 안전하게 처리하고 게임 오버 이후 플레이 입력을 막는다. | 완료: Game Over에서 Space/Tab 입력 후 Player 위치가 x=19.34653, y=-2.26으로 유지되고 점수도 TIME 00:03에서 멈춤을 확인했다. | AC-03, AC-04, AC-06 |
| T-19 | 자연 생성 더블 점프 아이템의 높이·거리와 플레이어 점프 궤적이 실제 획득 가능한지 확인하고 필요하면 스폰 밸런스를 조정한다. | 완료: 장애물 생성기를 통제 목적으로 끈 Play에서 기본 스폰 좌표·높이의 자연 생성 아이템을 획득했다. HUD x0→x1과 one-shot audio 재생을 확인했으며 스폰 좌표는 수정하지 않았다. | AC-03 |
| T-20 | 타이틀 대기 화면에 입력과 분리된 반복 플레이 미리보기를 만들고 시작 UI와 함께 배치한다. | 완료: 최신 요청에 따라 T-28–T-31에서 전체 화면의 실제 활강 장면으로 대체 | AC-10 |
| T-21 | Small·Tall·Wide 전용 겨울 장애물 스프라이트를 만들고 프리팹 참조, 원점, 충돌 크기를 각각 맞춘다. | 완료: 세 전용 스프라이트·Inspector 크기·충돌 영역 및 표시 확인 | AC-11 |
| T-22 | 16개 장애물 패턴을 데이터 흐름에 추가하고 플레이 시간에 따라 패턴 풀을 점진 확장한다. | 완료: 샘플 생성 확인, 패턴 표와 시간별 확장 로직 검토 | AC-12 |
| T-23 | 기존 인게임 기록·아이템·대시 패널과 맞는 이동 속도 배수 HUD를 추가한다. | 완료: MainScene 런타임에서 속도 카드와 기존 HUD 표시 확인 | AC-09, AC-13 |
| T-24 | 로컬 아케이드 기록 저장소를 만들고 총점 기준 상위 5개를 보존하며 V1 초 기록을 마이그레이션한다. | 코드 수정·MSBuild 확인 완료 · Unity 저장 데이터 확인 대기 | AC-14, AC-35 |
| T-25 | 게임 오버 시 자격 기록의 닉네임 입력·제출과 등록 건너뛰기를 제공한다. | 완료: 실제 Game Over 입력창·제출 결과를 확인하고 테스트 기록을 복원 | AC-15 |
| T-26 | 타이틀과 게임 오버에 같은 상위 5개 기록을 표시한다. | 완료: 두 화면의 보드와 제출 후 강조 행 확인 | AC-16 |
| T-27 | 타이틀 attract preview에서 장애물 회피를 제외하고 직진·배경 스크롤만 표현한다. | 완료: 최신 전체 화면 어트랙트 모드에서도 장애물 없는 직진을 유지 | AC-10 |
| T-28 | 이전 타이틀의 저장 UI와 작은 미리보기 생성 코드를 삭제한다. | 완료: TitleScene의 Canvas·EventSystem을 Editor API로 삭제·저장하고 이전 미리보기 코드를 제거 | AC-10, AC-16 |
| T-29 | 전체 화면의 실제 활강 장면 위에 제목·시작 버튼·상위 5개 기록을 배치한다. | 완료: 실제 Game 뷰에서 전체 화면 활강·시작 메뉴·상위 5개 기록 표시 확인 | AC-10 |
| T-30 | 어트랙트 대기 중 기록·속도 상승·장애물·아이템과 조작을 대기시키고 시작 뒤 활성화한다. | 완료: 대기 중 속도 5/점수 0/생성 0, 전환 뒤 속도·점수 증가와 아이템 생성, 플레이 2초 뒤 첫 장애물 패턴 확인. 입력 차단은 분기 검토 | AC-10, AC-17 |
| T-31 | 시작 시 메뉴/HUD를 0.75초 동안 전환하고 같은 씬·플레이어·카메라를 유지한다. | 완료: 페이드 중·후 같은 인스턴스 ID, 연속 증가하는 x와 일정한 y=-2.26, 메뉴/HUD alpha 전환 확인 | AC-17 |
| T-32 | 초기 중첩 UI 배치 뒤 시작 버튼 글자의 렌더링을 보정한다. | 완료: 배치 확정 후 TMP 메시를 갱신하며 새 Play 세션의 Game 뷰에서 START RIDING 글자 표시 확인 | AC-10 |
| T-33 | 시작 직전 긴 프레임이 발생해도 페이드가 즉시 끝나지 않게 한다. | 수정 후 PASS: 시작 시점의 실제 경과 시간을 사용해 0.401초에 메뉴 alpha 0.454·HUD alpha 0.189·점수 0, 0.851초에는 HUD alpha 1과 기록 시작을 확인 | AC-17 |
| T-34 | 반복 지면의 측면 접촉 때문에 직진이 멈추는 문제를 수정한다. | 수정 후 PASS: 3개 20×1 지면을 단일 CompositeCollider2D로 합치고 순환 시 갱신한다. path 1/point 4/전체 60×1, 높이 -2.5 유지. 기존 걸림 지점 x=189.758을 지나 x=297.542까지 연속 이동 확인 | AC-10, AC-17 |
| T-35 | 초반 장애물 밀도·패턴 묶음 겹침·속도 상승을 조정한다. | 과거 설정으로 Unity 런타임 PASS; 속도 상한 제거로 대체됨. 생성 시작·하한과 18/42초 패턴 개방 및 11.5단위 간격을 유지한다. 과거 45초 회피 기록은 초속 8 상한이 있는 설정의 결과다. | AC-02, AC-12, AC-18 |
| T-36 | 플레이어와 Tall 장애물의 충돌 영역을 보이는 중심 형태에 맞춘다. | 완료: Player BoxCollider를 월드 0.40×0.45 Vertical Capsule로 교체해 폭을 11% 줄였다. Tall BoxCollider를 1.05×2.0, offsetY=0.5로 줄여 보이는 스프라이트 상단과 맞췄다. 점프 접지 및 상승 확인 | AC-05, AC-19 |
| T-37 | 파란 겨울 배경에 묻히는 장애물 실루엣을 보강한다. | 완료: Small/Tall/Wide 각 프리팹에 기존 스프라이트와 같은 형상의 주황색 확대 외곽을 추가했다. 1280×720 Play 캡처에서 3종의 따뜻한 외곽이 산·설경 위에 보임을 확인 | AC-19 |
| T-38 | 더블 점프 아이템의 크기·대비·획득 가능 높이와 획득 연출을 보강한다. | 기존 절차형 효과를 투명 PNG 에셋 기반 SpriteAssetBurst로 교체했고, 아이콘 팝과 효과 감쇠를 적용했다. Unity 런타임 확인은 AC-08에서 대기한다. | AC-03, AC-08, AC-20 |
| T-39 | 장애물 충돌체와 그림이 설면에 뜨거나 묻히지 않게 정렬한다. | 완료: 실제 CompositeCollider2D 상단과 Small/Tall/Wide Collider2D 바닥이 모두 y=-2.5로 일치한다. Small/Wide PNG의 투명 하단(약 19–20%)은 각 0.17단위 시각 오프셋으로 보정하고 Tall은 기존 정렬을 유지한다. | AC-05, AC-21 |
| T-40 | 플레이 시간이 길수록 속도가 계속 올라가고 대시가 가속 이점을 유지하게 한다. | 완료: 초속 5에서 0.055/초로 계속 증가하고 상한은 없다. MainScene 설정을 업데이트했으며 패턴 묶음 최소 간격은 11단위로 조정했다. 계산상 60/120/180초 속도는 8.3/11.6/14.9다. 대시는 현재 속도보다 초속 20단위 높은 값을 유지한다. | AC-02, AC-18 |
| T-41 | 더블 점프 아이템이 배경과 겹쳐 놓치는 문제를 줄인다. | 완료: 아이콘을 기존 1.2배 설정에서 1.4배로 키우고, 짙은 코발트 실루엣, 금빛·청록 링, 세로 빔과 맥동 후광을 런타임에 생성한다. Unity에서 외부 코드 변경을 명시적으로 재임포트한 뒤 컴파일 실패 없이 1920×1080 Game 뷰 캡처를 확인했다. 테스트용 아이템·플레이어 설정은 Play 종료로 폐기했다. | AC-20 |
| T-43 | 아이템의 보이는 크기만 줄이고 획득 판정 범위는 유지한다. | Windows 빌드 PASS: 루트 Transform과 CircleCollider2D는 그대로 유지하고 SpriteRenderer만 0.88배 자식으로 분리했다. 상시 외곽 링·빔·후광도 같은 0.88배 시각 계수를 적용해 직전 버전보다 약 12% 줄인다. Unity Editor StandaloneWindows64 BuildReport는 0 errors, 1 기존 RuntimePipelineConfig 경고를 보고했다. 게임 실행 없이 컴파일과 빌드만 검증했다. | AC-20 |
| T-44 | 타이틀 화면에 주요 키보드 조작 안내를 표시한다. | Windows 빌드 PASS: 하단 HOW TO RIDE 카드에 점프, 아이템 더블 점프, 대시, Escape 일시정지를 배치했다. 사용자의 이전 요청에 따라 Windows 실행 파일은 실행하지 않아 Game 뷰 확인은 대기한다. | AC-23 |
| T-45 | Near Miss Flow 보너스를 HUD와 결과에 보여주고 총점 및 순위에 합산한다. | 코드 수정·MSBuild 확인 완료 · Unity Play 확인 대기 | AC-24, AC-35 |
| T-46 | 무료 CC0 효과음을 찾고 기존 효과음을 교체해 입력·UI에 연결한다. | Kenney CC0 OGG 10개를 Assets/Resources/JumpDashAudio/에 추가하고 점프·더블 점프·대시·아이템·충돌·Near Miss·UI 버튼·뒤로가기·저장 성공·오류에 연결했다. 기존 WAV/MP3 파일과 참조를 제거했다. Unity 런타임 확인은 AC-08/25에서 대기한다. 배경음은 추가하지 않았다. 출처는 SOURCES.md에 기록했다. | AC-08, AC-25 |
| T-47 | 스노보드 애니메이션 프레임의 보이는 밑면을 설면에 맞추고 플레이어 피격 영역은 유지한다. | MSBuild/Unity 스크립트 임포트 PASS. Unity가 재생성한 PlayerAfterimageEffect meta GUID를 확인했다. Play에서 틈과 착지 자세를 확인한다. Rigidbody2D/CapsuleCollider2D는 루트에 유지한다. | AC-26 |
| T-48 | 지면 달리기 중 보드 뒤에 작은 눈가루를 자연스럽게 흩날린다. | MSBuild/Unity 스크립트 임포트 PASS. Play에서 눈 분사 표시를 확인한다. 초당 14개, 수명 0.24–0.50초, 크기 0.035–0.105단위이며 후방·상향 속도에 차이를 준다. | AC-27 |
| T-49 | 지면 달리기 흔들림을 없애고 활강·점프 스프라이트 프레임을 적용한다. | 구현 완료 · Unity Play 확인 대기: 안정적인 2프레임 활강과 이륙·상승·공중·하강·착지 프레임을 런타임 시트에서 불러온다. 애니메이션은 시각 자식에만 적용한다. | AC-28, AC-34 |
| T-50 | 장애물의 월드 이동을 제거해 화면 속도를 지면 움직임과 맞춘다. | PASS: 장애물은 월드 고정이고 CameraFollow가 플레이어를 추적한다. Play 화면에서 설면 기준선 배치를 확인했다. | AC-29 |
| T-51 | 낮 조명과 거리에 맞게 산·중경·숲의 채도와 대비를 정리한다. | PASS: 새 낮 설경 네 레이어를 Unity Play에서 확인했다. | AC-30, AC-36 |
| T-52 | 산과 전경 숲 사이의 하늘 노출을 없애고 배경 반복 경계를 정리한다. | PASS: 먼 산 하단 확장, Unity Play 화면과 산기슭 투명도 검사 통과. | AC-31, AC-45 |
| T-53 | 대시의 순간적인 압축을 없애고 캐릭터 잔상을 자연스럽게 이어준다. | MSBuild/Unity 스크립트 임포트 PASS. 대시 잔상은 더 선명한 청록색, 0.04초 간격·0.34초 수명으로 조정했다. Play 시각 확인 대기. 화면 효과·TrailRenderer·얼음빛 리본 에셋은 제거했다. | AC-32 |
| T-54 | 부스트 연출을 캐릭터 스프라이트 잔상으로 교체한다. | MSBuild/Unity 스크립트 임포트 PASS. 부스트 잔상은 더 밝은 주황색, 0.05초 간격·0.30초 수명으로 조정했다. Play 시각 확인 대기. 기존 부스트 시트·오버레이·TrailRenderer는 제거했다. | AC-33 |
| T-55 | 기존 캐릭터 디자인을 유지하는 6프레임 스프라이트 시트를 만들고 점프 상태에 연결한다. | 구현 완료 · Unity Play 확인 대기: AI 생성형 프레임 시트를 Resources에 추가했다. 프레임별 PPU를 조정해 기존 크기에 맞추고, 지면·이륙·상승·공중·하강·착지 순으로 SpriteRenderer 프레임을 전환한다. | AC-28, AC-34 |
| T-42 | 게임 중 Escape 일시정지 메뉴와 저장되는 기본 설정을 추가한다. | Windows 빌드 PASS: Resume, Settings, Return to Title, Quit Game; 전체 음량 슬라이더와 전체 화면 전환을 제공한다. 정지는 Time.timeScale 0을 사용하며, Escape는 설정에서 일시정지 화면으로 돌아가고 일시정지 화면에서 재개한다. 사용자의 실행 금지 요청에 따라 입력·버튼 런타임 상호작용은 확인하지 않았다. | AC-22 |

| T-56 | 생존 시간 환산 점수와 Flow 보너스를 합산하고, 구버전 초 단위 순위표를 점수 형식으로 이전한다. | 코드 수정·MSBuild 확인 완료 · Unity HUD/저장 마이그레이션 acceptance 대기 | AC-35 |
| T-57 | 배경을 자연스러운 낮 풍경과 거리별 색감으로 다듬는다. | PASS: 중복 오버레이와 확대 나무 복제를 제거하고 실제 Play 화면을 확인했다. | AC-36, AC-48 |

| T-58 | 기존 효과음을 프로젝트 전용 합성 효과음 11종으로 교체하고 24마디 배경 루프를 연결한다. | 무음 PCM 문제를 확인해 원곡을 재합성하고 타이틀/게임 진입 재생 연결을 보강했다. BGM 0.65, 대시 효과음 0.16으로 조정했다. Windows 빌드 성공 · 실제 청취 확인 대기 | AC-08, AC-25, AC-37, AC-38 |
| T-59 | Windows x64 빌드를 JumpDashPrototype.exe로 만들고 실행하지 않은 채 출력 폴더를 연다. | 2026-11-20 Unity Build Profiles Windows x64 빌드 성공 · 실행하지 않음 · Builds/JumpDashPrototype/JumpDashPrototype.exe 갱신 · 출력 폴더 열기 완료 | 요청 사항 |
| T-60 | Small/Wide의 설면 정렬을 유지하고 장애물 빨간 윤곽선을 선명하게 만든다. | 기존 접지 유지. 새 실루엣 재질·Small/Tall/Wide GPU 렌더·충돌체 유지 검사 PASS. | AC-19, AC-21, AC-39 |
| T-61 | 게임 UI의 일반/강조 글꼴을 통일하고 가독성을 보강한다. | 최신 UI는 메이플스토리 Light/Bold로 교체했다. 다섯 한글/영문 화면의 잘림 검사와 굵기 유지 검사 PASS. | UI 가독성, AC-50 |
| T-62 | 하늘·산·숲 배경 타일을 경계 없이 반복하고 산기슭으로 구름 틈을 막는다. | PASS: 고정 3장/2타일 주기에서 카메라 주변 인덱스 배치·화면비별 풀 확장으로 교체했다. 별도 Unity 4,160개 회귀 검사 통과. | AC-31, AC-45 |
| T-63 | 코인 크기·묶음·획득음을 구분하고 피아노 클래식풍 BGM으로 교체한다. | 별도 Unity Play 60개 생성 구간과 오디오 리소스 검사 PASS. 무음·클리핑·루프 경계 PCM 검사 PASS. 실제 화면·청취는 사용자 확인 대기. | AC-46, AC-47 |
| T-64 | 전체 배경을 낮 설경으로 교체하고 가짜 그림자를 제거하며 장애물 테두리를 마감한다. | 배경 4,160개 반복·그림자 제거·Play 화면 확인 PASS. 장애물 단색 실루엣 GPU 렌더 PASS. | AC-30, AC-36, AC-39, AC-41, AC-48 |
| T-65 | 보호막의 캐릭터 O 표시를 제거하고 기존 표시도 정리한다. | 원형 미생성·기존 표시 숨김/제거·1회 보호 동작 Unity Play 검사 PASS. HUD와 아이템 자체 표시 유지. | AC-49 |
| T-66 | 전체 폰트를 게임다운 서체로 교체하고 언어 전환·표시를 확인한다. | 메이플스토리 Light/Bold 연결, 저작권 안내 포함. 작은 글씨 보강. UI GPU 검증 PASS. | AC-50 |
| T-67 | 코인 묶음을 안전한 점프 경로와 평지에 배치한다. | 첫 검사에서 저속 Tall 경로가 평지로 대체되어 여유 높이와 경계 오차를 점검했다. 재검사에서 9개 경로와 밀집 구간의 평지 대체가 통과했다. | AC-42, AC-46, AC-51 |
| T-68 | 타이틀용 피아노를 편곡하고 시작·복귀에 교차 전환을 연결한다. | 75 BPM 전주곡을 제작했다. 1.6초 교차 전환과 재도전 연속 재생을 실제 씬의 버튼·씬 전환 경로로 검증했다. | AC-38, AC-52 |

## 검증 결과와 후속 작업


- 2026-10-11 Unity GUI 에디터 검증: Unity Hub에서 프로젝트를 Unity 6000.3.12f1로 열었다. TitleScene의 START가 MainScene으로 전환되는 것을 확인했다. MainScene 플레이 화면에서 캐릭터와 HUD, 시간 점수 증가, 장애물 충돌 후 Game Over UI, R 재시작 및 저장된 Best 기록 유지를 확인했다. Tab을 누른 뒤 캐릭터 대시 자세와 쿨타임 UI 변화를 확인했다.
- 런타임 검증 중 MainScene Player의 SpriteRenderer가 `Missing (Sprite)`임을 발견했다. `player_redrawn` 임포트 에셋은 정상 Sprite로 존재했으므로 Unity 에디터에서 해당 Sprite subasset을 Player에 다시 할당하고 씬을 저장했다. 이후 Play 화면에 캐릭터가 표시됨을 확인했다.
- 1254×1254 플레이어 이미지가 기본 압축 설정의 4픽셀 배수 조건을 만족하지 않아 Inspector에 압축 경고가 있었다. Sprite Importer Compression을 None으로 변경해 경고를 제거했다. 적용 후에도 Unity 상태 줄에는 `Worker0 Import Error Code:(4)` 문구가 남아 있어 T-13으로 원인 확인을 남겼다.
- MainScene 플레이 초기에 Player Transform y가 0이고 지면은 y=-3(윗면 -2.5)이어서 첫 프레임에 공중 낙하 상태였다. 첫 Space 입력이 지면 접촉 전 무시될 수 있어 초기 위치를 y=-2.26으로 조정했다. 그 시점에는 Space 점프를 별도 캡처로 확인하지 못해 AC-03을 미검증으로 기록했다. 이후 T-12와 T-19에서 기본 점프, 자연 생성 아이템 획득, 추가 점프를 Unity 런타임으로 확인했다.
- Unity의 GUI 에디터는 정상 실행되었지만 batch/headless 실행은 `LicenseClient-USER` IPC 거부와 headless 컴포넌트 미발견으로 계속 차단됐다. 당시 T-07을 부분 완료로 기록했으나, 이후 Unity GUI에서 AC-01–AC-09를 재검증해 완료 상태로 갱신했다.
- 초기 런타임 점검에서 미확인으로 남긴 항목의 이력이다. 이후 점프·아이템 경로는 T-12/T-19, 속도·생성 빈도 가속은 AC-02, 충돌 흔들림은 AC-06, 오디오·파티클은 AC-08에서 GUI 런타임 PASS 근거를 추가했다.

- 초기 점검에서 AC-06 카메라 흔들림이 실패해 T-03을 추가했고 수정했다. CameraShake는 unscaled 시간을 사용하고 흔들림이 끝나면 기준 위치를 복구한다.
- 초기 점검에서 최고 기록의 즉시 저장이 없어 T-04를 추가했고 PlayerPrefs.Save 호출과 중복 게임 오버 방지를 적용했다.
- T-05에서 대시 UI가 누락 참조와 0초 쿨타임을 안전하게 처리하도록 보완했다.
- MSBuild로 Assembly-CSharp 컴파일이 통과했고, 정적 acceptance audit에서 AC-01부터 AC-09까지 통과했다.
- 기존 플레이어 시트는 여러 포즈와 배경색이 한 이미지에 섞여 있어, 헬멧·청록 바이저·파란 재킷·어두운 바지·청록 보드를 유지한 단일 투명 스프라이트 `Assets/Sprites/player_redrawn.png`를 만들었다. 모서리 알파가 0임을 확인하고 MainScene Player의 SpriteRenderer에 연결했다.
- 기존 배경은 레이어 이름과 안내 문구가 들어간 시트였다. 이를 참고해 푸른 하늘·눈 덮인 산맥·전나무가 있는 배경 `Assets/Sprites/background_redrawn.png`를 만들고, 원래 35 유닛 간격과 맞도록 PPU를 372로 설정해 활성 Far 배경 3개에 연결했다. 씬의 어두운 색 틴트도 제거해 생성된 색을 표시한다.
- ImageGen 프롬프트 요약: 기존 겨울색과 붓 터치를 참조해 흰 헬멧·청록 바이저·파란 재킷·어두운 바지·청록 보드의 단일 투명 라이더를 만들고 72% 크기로 중앙 배치했다. 배경은 문구 없는 푸른 하늘·눈 산맥·전나무의 가로 파노라마로 만들고 좌우 경계를 반복에 맞게 다듬었다.
- 2026-10-11 ImageGen 재작업: 현재 런타임 캐릭터와 파노라마를 각각 참조로 사용해 같은 겨울색·장비·캐릭터 자세의 새 그림을 만들고 `Assets/Sprites/player_redrawn.png` 및 `Assets/Sprites/background_redrawn.png`에 적용했다. 플레이어 PNG는 1254×1254이며 모서리 알파 0, 배경 PNG는 2172×724 불투명 이미지다. 두 `.meta`를 유지해 GUID와 기존 MainScene 스프라이트 연결을 보존했다. `unity` CLI가 설치되어 있지 않고 Editor 로그 접근이 거부되어 CLI와 로그로는 확인하지 못했지만, 아래 GUI Game 뷰 확인으로 에셋 표시를 검증했다.
- 재작업 후 Unity Play Game 뷰에서 새 산악 파노라마와 새 플레이어가 모두 렌더되는 것을 확인해 T-14를 완료했다. 플레이 모드 중 R 재도전은 Time 0 및 Best 109 표시로 확인했다. 이어서 Space를 눌렀으나 다음 캡처가 Time 3/Game Over여서 점프 동작 여부와 아이템 획득·공중 사용은 판별할 수 없었다. 그 시도 시점에는 AC-03/T-12가 미검증이었고 Worker0 상태도 남아 T-13이 미해결이었다. 이후 T-12/T-19 런타임 검증 및 T-13 AssetDatabase 복구 완료 기록을 아래에 추가했다.
- 2026-10-11 ImageGen 아이템 에셋: 플레이어 아트의 청색 손그림풍을 참조해 두 개의 위쪽 셰브론이 있는 투명 얼음 결정 아이콘 `Assets/Sprites/double_jump_item.png`를 만들었다. Unity에서 Single Sprite, PPU 1254로 가져오고 `DoubleJumpItem` 프리팹의 SpriteRenderer에 연결했다. 프리팹 자동 저장과 Scene 뷰 표시를 확인했다. 1254×1254 원본의 DXT5 배수 경고를 없애기 위해 Windows/Mac/Linux 플랫폼 형식을 RGBA 32 bit로 설정했다. 당시 남아 있던 AC-03의 실제 획득·추가 점프 검증은 이후 T-12와 T-19에서 완료했다.
- 2026-10-11 AC-03 재시도: ObstacleSpawner를 Play 동안만 비활성화한 상태에서 GameView에 포커스를 둔 Space 입력 후 Player y가 -2.26에서 -1.50으로 변해 점프를 확인했다. 이어서 생성 아이템 복제본 하나를 런타임에서 플레이어 앞 4 유닛, y=0.15로 임시 이동하고 점프해 트리거 획득(HUD x1, ItemPickupEffect(Clone), One shot audio)을 확인했다. 같은 공중 구간에서 Space를 다시 눌러 HUD x0 및 DoubleJumpEffect(Clone)을 확인했다. 이 임시 이동은 Play 종료 시 사라졌으며 자연 생성 좌표에서의 획득성은 검증하지 않았다. ObstacleSpawner를 재활성화하고 MainScene을 저장했다. 해당 시점에는 기본·추가 점프 경로를 확인했고 자연 아이템 획득성은 T-19에 남겼다. 이후 T-19에서 기본 스폰 위치 아이템 획득도 확인했다.
- 재점검에서 Player Transform 스케일이 0.2인데 BoxCollider2D 크기도 로컬 0.45라 실제 충돌 박스가 0.09 유닛임을 확인했다. 장애물과 지면에 대한 충돌 범위가 캐릭터 그림보다 과도하게 작아 T-10을 추가했고, 로컬 크기를 2.25로 올려 월드 크기를 0.45 유닛으로 맞췄다.
- 2026-10-11 설면 전경 시안: 기존 `background_redrawn.png`의 청색 손그림풍을 참조해 설면 상단, 층진 청록 눈, 짙은 청색 얼음 밑면이 이어지는 타일용 이미지를 만들고 `Assets/Sprites/ground_redrawn.png`에 추가했다. Unity 프로젝트의 활성 에디터 상태를 확인한 뒤 Ground 렌더러 연결, 반복 경계 및 Game 뷰 표시를 검증한다.
- 2026-10-11 T-16 Editor 적용 시도: Pipeline 연결 후 설면 이미지의 Single Sprite/Repeat 임포트를 확인했다. `set_import_settings`는 `spriteMeshType`을 지원하지 않았고 `TextureImporter.spriteMeshType` 직접 설정도 Unity 6000.3.12f1 API에서 컴파일되지 않아 그 시도는 씬 변경 전에 중단됐다. 기존 임포트 메시를 유지하고 SpriteRenderer의 Tiled 모드로 적용하는 경로로 전환한다.
- 2026-10-11 T-16 첫 Game 뷰 acceptance 실패: 새 설면은 보였지만 그래픽 하단과 화면 하단 사이에 단색 공백이 남았다. 사후 geometry audit에서 Ground Transform X 스케일이 3으로 커져 SpriteRenderer와 BoxCollider2D의 월드 폭이 60인 점도 발견했다. 스펙을 갱신해 충돌 상단 높이와 기존 폭 20·높이 1을 보존하고, 시각용 빙층을 별도 자식으로 내려 화면 하단까지 잇도록 재작업한다.
- 2026-10-11 T-16 두 번째 검증: 6:5 설면 아트를 `GroundVisual` 자식 SpriteRenderer로 분리해 화면 하단 공백을 없앴다. Ground 루트 스케일은 1, collider serialized size는 20×1, `Physics2D.SyncTransforms()` 후 월드 bounds도 20×1이며 표면 높이 -2.5는 유지됐다. 좌우 이미지 끝 평균 RGB 차이(15.00)가 끝 인접 픽셀 평균(1.94)보다 커 타일 경계는 아직 합격시키지 않고 아트 에지를 재보정한다.
- 2026-10-11 T-16 반복 폭 점검: 기존 3 유닛 아트 타일은 20 유닛 Ground 구간을 정수 반복 횟수로 채우지 않아 구간 경계의 패턴 위상이 어긋날 수 있다. 다음 타일을 2.5×2.5 유닛으로 맞춰 세그먼트당 8회 반복되게 한다.
- 2026-10-11 T-16 재작업 완료: 1254×1254 정사각 타일을 501.6 PPU로 설정해 Sprite bounds 2.5×2.5 유닛으로 맞췄다. 세 Ground 각각은 8회 반복되는 20×2.5 시각 자식을 갖고, 자식 위치 y=-0.75로 최상단을 -2.5에 맞췄다. `Physics2D.SyncTransforms()` 이후 세 루트의 collider world bounds 20×1, collider top -2.5, GroundLooper 폭 20을 검증했다. 1920×1080 Game 뷰에서 화면 하단까지 설면이 이어지고 반복 줄이 보이지 않아 시각 acceptance 통과. 원본 좌우 픽셀 열은 평균 RGB 차이 7.93이지만, 실제 게임 뷰에서는 눈에 띄는 세로 이음선이 없다.
- 2026-10-11 T-13 복구 완료: Unity CLI가 ready 상태인 동안 `AssetDatabase.Refresh(ForceSynchronousImport)` 및 `ImportAsset("Assets/Scenes/MainScene.unity", ForceUpdate | ForceSynchronousImport)`를 실행했다. 씬 에셋 재임포트가 완료됐고, Editor.log 최근 120줄에서 새 Worker0/Import error는 발견되지 않았다. 기존 mtime mismatch 기록은 과거 로그에만 남았다.
- 2026-10-11 T-07 런타임 검증 재개 지연: Pipeline 서버 포트는 reachable이지만 `list_open_scenes`, `get_component_properties`, `eval return 2`가 Main Thread operation timeout(5–30초)으로 끝났다. Unity 프로세스는 살아 있고 Editor.log에는 해당 timeout만 새로 기록돼 추가 씬 조작을 중지하고 에디터 표시/응답 상태 확인을 요청했다.
- 2026-10-11 그라운드 연결 재확인: `ground_redrawn.png.meta` GUID `c47ce3b99e1d2094899dc4dc6bd79177`가 저장된 MainScene의 `Ground_1`, `Ground_2`, `Ground_3` 각각의 자식 `GroundVisual` SpriteRenderer에 연결되어 있다. 세 렌더러 모두 Tiled 20×2.5 및 `m_WasSpriteAssigned: 1`이고, Importer는 Sprite/Single, 501.6 PPU, mipmaps off다. 기존 [Game 뷰 캡처](../Temp/pipeline-screenshots/ground-applied-v3.png)에서 설면은 캐릭터 발판 높이부터 화면 하단까지 이어진다. 이번 재검증의 Pipeline status는 `ready`/reachable이었으나 `list_open_scenes`가 Main Thread operation timeout(15초)으로 실패해 새 라이브 Inspector 확인은 수행하지 못했다. 씬 파일의 저장 내용은 확인했으며, 런타임 미검증 항목을 통과 처리하지 않는다.
- 2026-10-11 타이틀·HUD 개선: `Alto’s Adventure`의 절제된 산악 표현과 `Ski Safari`의 끝없는 하강·파워업·기록 경쟁을 참고해 기존 배경/캐릭터 중심 타이틀, START RIDING, 최고 기록, Space/Tab 안내, 기록 카드·더블 점프 카드·대시 충전 HUD·결과/재도전 카드를 추가했다. 두 Canvas를 1920×1080 기준 `Scale With Screen Size`로 조정한다. 기존 TitleScene의 START 버튼 연결은 유지하고 Enter/Space 시작도 추가했다. 장르 특성에서 참고한 화면 원칙과 배치는 [GameSpecification](GameSpecification.md)의 화면 구성에 반영했다. 출처: [Alto 공식 프레스 키트](https://altosadventure.com/press/spiritofthemountain/), [Ski Safari 공식 페이지](https://skisafari.sleepyzstudios.com/), [Ski Safari 2 App Store](https://apps.apple.com/us/app/ski-safari-2/id952555810).
- 2026-10-11 UI/안정성 코드 점검: 시간 표시를 초 단위 `mm:ss`로 바꾸고 초가 변경될 때만 HUD 텍스트를 갱신한다. 게임 오버 시 R 입력을 제외한 Player 입력을 중단하고, Rigidbody2D·GroundCheck 대체 판정·AudioSource/AudioClip·CameraShake·GameManager·UI 참조 누락으로 인한 NullReference 가능성을 방어했다. 대시 상태 텍스트는 준비/재충전 시간으로 표시하고, 타이틀 시작/게임 재시작이 같은 입력으로 중복 호출되지 않게 막았다. 새 `SnowUIFactory.cs`와 기존 Assembly-CSharp 스크립트를 Unity 6000.3.12f1 번들 Roslyn으로 컴파일해 exit 0을 확인했다. 에디터 Pipeline의 메인 스레드가 씬 조회에서 10초 시간 초과를 반환하므로 실제 Play/Game 뷰와 클릭 acceptance는 아직 검증하지 않았다.
- 2026-10-11 UI acceptance 재시도 실패: Unity 상태는 `ready`, 프로세스는 OS 응답 중이고 최근 Editor.log는 반복된 `/api/exec` Main thread operation timeout(최대 30초)을 기록한다. 이번 `list_open_scenes` 재시도도 10초 timeout으로 실패했다. Unity Editor 안에서 새 Resources 복사본과 동적 UI의 import 및 Game 뷰 렌더링을 확인할 수 없어 AC-01/06/07/09의 새 UI 적용 PASS는 보류한다. 스크립트 소스는 Unity 번들 Roslyn 컴파일러로 다시 exit 0을 확인했다. 저장되지 않은 Editor 작업을 보존하려면 Unity 사용자가 저장 후 Editor를 재시작해 Pipeline main thread를 복구해야 한다.
- 2026-10-11 Editor 오류 조사: Unity Editor 로그에서 `Assets/Scenes/MainScene.unity`의 SourceAssetDB 시간(16:57:56Z)과 디스크 파일 시간(17:02:48Z)이 불일치해 `Worker0 Import Error Code:(4)`가 반복된다는 직접 원인을 확인했다. Unity CLI 및 `com.unity.pipeline` 패키지는 사용자 승인으로 설치했으나, Editor는 패키지 로드/AssetDatabase 갱신 중이며 Pipeline 서버가 아직 접근 불가다. Editor를 활성화해 Refresh/Reimport한 뒤 T-13 및 런타임 acceptance를 재검증한다.
- 친구 기록 비교는 스펙에 제공 방식이 정의되지 않아 결정 대기이며 이번 완료 기준에 포함하지 않는다.
- 2026-10-11 Unity UI 런타임 acceptance 재개: 사용자가 MainScene의 외부 변경 재로드를 승인했다. 첫 Play 화면은 이전 HUD였고 Project 창에도 `SnowUIFactory`가 없었다. Unity 메뉴 `Assets > Refresh` 후 스크립트가 Project 창에 import되고 컴파일 진행이 끝났다. 새 Play에서 타이틀의 JUMP/DASH 아트·최고 기록·START RIDING·조작 안내, MainScene HUD의 Time/Best·AIR JUMPS·DASH READY·쿨타임 바, 충돌 뒤 RUN OVER 결과 카드가 표시됨을 확인했다. START RIDING 클릭은 MainScene으로 이동했고, R 입력과 RIDE AGAIN 클릭은 00:00으로 재시작하며 BEST 01:49를 유지했다. 이 acceptance 시도 캡처만으로는 Space 점프 상승 여부를 판별하지 못해 당시 AC-03/T-12를 미해결로 기록했다. 오디오·파티클·카메라 흔들림도 이 시점에는 미검증이었으며, 이후 아래 런타임 기록에서 각각 확인했다.

- 2026-10-11 추가 런타임 확인: 장애물 생성기를 통제 목적으로 끈 Play에서 자동 전진과 속도 상승을 관찰했다. Inspector 속도는 시작 5.0, 게임 시간 00:22에서 7.734583, 01:00에서 12.21351이었다. 자연 생성 더블 점프 아이템을 획득해 HUD가 x1이 되고 ItemPickupEffect(Clone) 및 One shot audio 런타임 오브젝트가 나타났다. 이전 통제 런의 공중 Space 입력에서 x0 및 DoubleJumpEffect(Clone)을 확인했으므로 T-12/T-19를 완료했다. Tab은 재충전 중 `RECHARGING 0.3s`를 보였고, 회복 뒤 두 번째 입력으로 다시 `RECHARGING 1.2s`에 진입해 AC-04를 런타임 PASS 처리했다. 테스트 종료 후 ObstacleSpawner GameObject를 다시 활성화하고 MainScene을 저장했으며 Hierarchy/Inspector에서 활성 상태를 확인했다.
- 2026-10-11 AC-02 생성 주기 런타임 확인: 충돌을 피하기 위해 Play 시작 전 Player를 화면 위쪽에 두고 Rigidbody2D 중력만 0으로 설정한 통제 런을 사용했다. 실제 생성된 장애물 복제본을 확인하며 활성 ObstacleSpawner의 Inspector 값을 읽었다. 게임 시간 00:11에 Min/Max Spawn Delay는 1.107545/2.107545였고 00:15에는 0.9423639/1.942364로 감소했다. 이 통제 값은 Play 전 설정이며 씬에 저장하지 않고 종료 시 원래 Player 설정으로 복원한다.
- 2026-10-11 AC-05/06 중간 점검: 장애물 생성기를 켠 MainScene에서 Wide 장애물 복제본과 연속 생성 복제본을 확인했고, Time 00:03에 충돌 후 점수가 고정되며 RUN OVER 결과 카드가 표시됐다. Main Camera에는 CameraShake 컴포넌트가 활성화되어 있고 기본값은 Shake Duration 0.2, Magnitude 0.15였다. 짧은 기본 효과 구간은 이 시점 캡처로 분리 관찰하지 못했으며, 뒤이어 수행한 진단 흔들림 런에서 이를 확인했다(아래 acceptance 마무리 참고).
- 2026-10-11 acceptance 마무리: 통제 런의 Hierarchy와 Game 뷰에서 Small/Tall/Wide 장애물 복제본 및 다중 배치를 확인하고 일반 런의 충돌 Game Over를 확인해 AC-05를 통과 처리했다. CameraShake 효과는 충돌 직후 진단 설정(10초/0.5)으로 관찰했으며 연속 캡처 사이 Main Camera Transform x가 24.51485에서 24.34869로 변했다. GameOver에서 Space/Tab 입력 후 Player 위치가 x=19.34653, y=-2.26 그대로이고 TIME 00:03에 고정되어 T-18을 완료했다. `jump arcade.wav`, `whoosh.wav`, `impact hit.wav`가 각각 jump/dash/hit 필드에 연결되고 Player AudioSource와 Main Camera AudioListener가 활성화됨을 확인했다. 기본 카메라 흔들림 설정 0.2초/0.15, Player 시작 위치 y=-2.26 및 Rigidbody2D Gravity Scale 3.5를 복원하고 MainScene을 저장했다. 아이템 획득/더블 점프 효과 복제본과 item One shot audio 런타임 생성은 이전 런에서 확인했으므로 AC-06/08을 런타임 PASS로 마무리한다.

- 2026-10-11 attract·로컬 순위표 acceptance: 기존 TitleScene의 저장 UI 때문에 새 타이틀 생성 로직이 건너뛰어지는 문제를 발견했다. `TitleManager`가 상위 5명 카드가 없는 구 UI(개인 최고기록 카드/미리보기 장애물 포함)를 감지해 교체하도록 수정했다. Unity Play에서 LOCAL ARCADE TOP 5, 장애물 없는 라이더 직진 미리보기, FREE RIDE 시계, 움직이는 설면을 확인하고 실제 START 버튼 이벤트로 MainScene에 진입했다. 실제 충돌 Game Over에서 닉네임 입력창·ARCADE TOP 5 보드를 확인하고 `TESTER` 제출이 2위로 저장/강조되는 것을 확인했다. 다섯 자리를 모두 채운 테스트 데이터로 낮은 기록의 순위 자격은 -1, 더 높은 기록은 1로 계산됐다. 별도 `RELOAD` 테스트 기록이 TitleScene을 다시 불러온 후에도 1위로 남는 것을 확인했다. 모든 검증용 제출을 마친 뒤 PlayerPrefs를 기존 `PLAYER` 109초 기록과 BestScore 109로 복원했다.

- 2026-10-11 추가 acceptance: TitleScene 대기 중 라이더·장애물·타이머가 반복 재생되고 설면 리소스가 표시됨을 확인한 뒤 START RIDING으로 MainScene에 진입했다. MainScene에서 TRAIL SPEED 1.1x, 시간·Best·AIR JUMPS·DASH HUD와 장애물 충돌 후 RUN OVER를 확인했다. Small/Tall/Wide 프리팹의 개별 SpriteRenderer 참조, 크기, Collider2D를 Inspector에서 확인했다. 새 스폰 테이블의 샘플 패턴 출현은 런타임에서 확인했으며, 16개 개별 패턴 전부의 발생은 수동 세션에서 하나씩 검증하지 않고 테이블 및 12초·32초 확장 로직을 코드 검토했다. Resources 폴더에 Ground 이미지를 복제한 뒤 Unity Assets > Refresh를 실행해 타이틀 preview의 설면 렌더링을 확인했다.

- 2026-10-11 전체 화면 타이틀 요청 반영: TitleScene의 이전 Canvas·EventSystem을 삭제하고 bootstrap 카메라·TitleManager만 남겼다. 실제 MainScene을 한 번 로드한 뒤 전체 화면 활강 위에 제목·START RIDING·상위 5개 기록·조작 안내를 얹는다. START는 씬 재로드 없이 0.75초 메뉴/HUD 페이드로 실제 플레이를 시작한다.
- 첫 화면 검증에서 중첩 버튼의 글자가 보이지 않아 레이아웃 확정 후 TMP 메시를 갱신했다. 새 Play 세션의 Game 뷰에서 글자 표시를 재확인해 T-32를 완료했다.
- 첫 전환 검증에서 시작 직전 긴 프레임의 deltaTime이 페이드에 반영돼 조기 종료되는 문제가 있었다. 시작 시점의 실제 경과 시간을 사용하도록 T-33을 수정했다. 최종 연속 측정에서 0.400초에는 메뉴/HUD alpha가 0.455/0.187이고 점수는 0, 0.850초에는 메뉴가 제거되고 HUD alpha 1 및 점수 0.096이었다.
- 장시간 대기 검증에서 x=189.758의 지면 연결부에 캐릭터가 멈췄다. 접촉 법선 (-1, 0)으로 다음 Ground의 측면에 걸리는 원인을 확인해 T-34를 추가했다. 기존 20×1 Ground 3개를 동일 레이어의 단일 CompositeCollider2D로 합쳐 연결부를 없애고, GroundLooper가 구간을 옮길 때 물리 면을 갱신한다. 전체 충돌 영역은 60×1, path 1/point 4이며 설면 높이는 -2.5다. 재검증에서 대기 중 x=132.973→275.469, 시작 후 x=297.542까지 이동했고 y=-2.26을 유지했다. 추가 접지/점프 검사에서 grounded=True, 점프 속도 14, y=-2.26→0.292 상승을 확인했다.
- 최종 시작 전환 검증: 씬 handle -58308, Player ID 66258, Camera ID 66236이 시작 전·중·후 동일했다. 대기 중 점수 0·속도 5·장애물/아이템 0이며 실제 플레이 시작 뒤 속도와 점수가 증가한다. 플레이 1.897초까지 장애물 0개, 2.198초에 첫 패턴 2개가 생성돼 대기 시간이 난이도나 첫 생성 시점에 포함되지 않았다. [연속 측정 기록](Previews/title-transition.csv)과 [전환 중 화면](Previews/title-transition-mid.png)을 보관한다.
- Unity 6000.3.12f1 최종 컴파일은 오류 없이 완료됐고 현재 Console 오류·경고는 0이다. 로컬 순위표에 새 검증 기록을 제출하지 않았으며 기존 PLAYER 109초 기록을 유지한다. 검증 후 Unity는 [완성된 전체 화면 타이틀](Previews/title-fullscreen.png)의 어트랙트 모드로 복귀시킨다.
- 2026-10-11 장애물 난이도·가시성 조정: 플레이 속도 증가율을 0.045로 낮추고 최대 초속 8을 적용했다. 장애물 간격은 2.4–3.2초에서 0.025초/초씩 감소하며 1.35/1.9초 하한에서 멈춘다. 쉬운 6패턴은 18초, 11패턴은 42초까지 유지한다. 같은 패턴의 개별 장애물 간격은 약 11–12 단위로 늘렸고, 생성 위치는 플레이어+20과 이전 묶음 마지막 장애물+11.5 중 더 먼 지점으로 정해 묶음이 겹치지 않게 했다.
- 2026-10-11 후속 조정: 아이템을 20% 키우고 금빛 맥동 외곽광과 부유 동작을 더했다. 아이템 높이를 설면 위 1.1–1.55단위로 조정해 기본 점프 범위에 넣고, 연결된 `ItemPickupEffect`의 방향·팔레트는 유지하면서 재생 인스턴스의 파티클과 2D 확장 플래시를 보강한다. Small/Tall/Wide는 CompositeCollider2D 설면을 기준으로 충돌체 바닥과 아트 크기를 함께 맞춘다. 이동 속도 상한을 제거해 초속 5에서 0.045/초로 계속 증가시키고, 대시가 현재 속도보다 초속 20단위 빠르게 유지되도록 한다. 이 후속 변경의 Unity Play 화면 acceptance는 아직 확인하지 않아 AC-02/05/08/18/20/21을 재확인 대기로 둔다. 현재 실행 환경에서 `unity` CLI가 경로에 없어 live Editor 명령을 사용하지 못했다.
- 2026-10-11 최종 VFX·접지 acceptance: Unity 6000.3.12f1에서 이펙트 소스를 강제 재임포트하고 컴파일 오류·경고 0건을 확인했다. Game 뷰에서 실제 더블 점프 아이콘을 사용해 43개 렌더 구성이 생성됨을 확인하고, 고대비 코발트 테두리 링·비운 중심 후광·눈꽃 반짝임으로 마무리했다. 캡처 시 구성을 읽기 쉽도록 Play 중에만 연출 수명을 임시 연장했으며 기본 코드 수명 0.9초는 바꾸지 않았다. 장애물 세 종류의 충돌체 바닥은 CompositeCollider2D 상단 y=-2.5와 각각 차이 0으로 측정됐다. Small/Wide 전체 SpriteRenderer bounds는 투명 하단 때문에 y=-2.67이지만, 소스 PNG의 불투명 경계와 0.17 보정을 합친 가시 픽셀 경계는 y=-2.5에 닿는다. [검증 캡처](Previews/pickup-obstacle-vfx-review.png). 임시 검증 물체·캔버스 숨김·이동 정지 값을 폐기하고 TitleManager 어트랙트 모드, timeScale 1, Player/Rigidbody 활성 및 타이틀 UI를 복원했다. 기록 데이터는 변경하지 않았다.
- 플레이어 BoxCollider2D를 세로 CapsuleCollider2D로 교체했다. Transform의 월드 배율 0.2를 반영한 실제 영역은 0.40×0.45 단위로 기존 폭 0.45보다 11% 좁다. 기존 지면 접촉과 점프 상승을 다시 확인했다. Tall의 기존 1.05×2.8/offsetY 0.9 충돌 영역은 아트 높이에 맞춘 1.05×2.0/offsetY 0.5로 조정했다.
- Small/Tall/Wide 각 장애물 프리팹에서 기존 스프라이트를 1.14배 키운 주황색 외곽을 그 뒤에 배치했다. 1280×720 실제 Game 뷰에 세 종류를 함께 표시해 하늘색 산·하얀 설면·짙은 숲 위에서도 모두 구분되는 것을 확인했다: [장애물 대비 화면](Previews/obstacle-types.png).
- 제어 없는 첫 확인에서는 초반 Tall 접근 후 약 5초에 충돌했다. 간격·난이도 조정 뒤 지면 접지 확인과 피격 거리 4.5단위 기준 자동 점프를 적용한 런은 Small/Tall/Wide를 회피하면서 45초까지 생존했고, 이 시점은 전체 16패턴 풀 활성 구간이다. 이는 회피 여유를 확인하기 위한 점프 타이밍 시뮬레이션이며 키보드 입력을 사용하는 사람의 플레이 테스트와는 구분해 기록한다. [초반 회피 기록](Previews/obstacle-balance-early.csv), [중간 회피 기록](Previews/obstacle-balance-mid.csv), [42초 이후 기록](Previews/obstacle-balance-late.csv)를 보관한다.
- 검증 런에서는 닉네임 제출을 수행하지 않았다. 기존 순위표의 PLAYER 109초를 유지했고 Unity 콘솔 컴파일 오류·경고는 0이다.
- 2026-10-12 Escape 일시정지 메뉴: GameManager 시작 시 PauseMenu를 추가해 일시정지 중 점수·물리·장애물의 시간 진행을 멈추고 재개, 설정, 타이틀 복귀, 게임 종료 버튼을 제공한다. 설정은 전체 음량과 창/전체 화면을 조절하고 PlayerPrefs에 보존한다. Unity 6000.3.12f1 StandaloneWindows64 빌드가 성공해 `Builds/Windows/JumpDashPrototype.exe` 및 데이터 폴더를 생성했다. 요청에 따라 실행 파일은 실행하지 않아 메뉴 키·버튼의 실제 플레이 상호작용은 검증하지 않았다. Unity Licensing Client handshake/access-token 오류가 로그에 남았지만 Build Result는 Success이고 CLI 종료 코드는 0이었다.

- 2026-11-08 무료 효과음 교체: Kenney 공식 Digital Audio, Impact Sounds, Interface Sounds의 CC0 라이선스를 확인하고 10개 OGG만 선별했다. 공통 UI 버튼, 키보드 pause/back, 게임 입력, Near Miss와 기록 저장 성공·오류에 연결했다. 기존 WAV/MP3 효과음과 씬·프리팹 참조를 정리했으며 배경음은 제외했다. Resources/JumpDashAudio/SOURCES.md에 출처와 매핑을 남겼다. 정적 참조만 확인했으며 Unity 오디오 import/playback은 런타임에서 재확인한다.
- 2026-11-08 러너 장르 조사와 Near Miss Flow 추가: 단순 입력·점진적인 속도 압박·숙련 보상 사례를 바탕으로, 장애물과 안전 간격 0.28단위 이내로 스치면 2.5초 연속 창에서 x5까지 Flow 보너스를 주도록 구현했다. Flow는 생존 시간 기반 상위 5개 기록과 분리했다. 에디터 런타임은 실행하지 않아 Unity 시각 확인은 대기한다.

- 2026-11-10 Unity acceptance 마무리: Unity 6000.3.12f1 에디터에서 스크립트 컴파일 후 Play 검증을 진행했다. 부스트 ParticleSystem을 비활성 상태에서 완전히 설정한 뒤 켜도록 수정해 duration 경고를 없앴다. 최종 Console은 오류 0, 경고 0이다. AC-26–31과 T-47–52를 PASS 처리했다: 보드 밑면은 설면 상단(-2.5)에서 0.018단위 위에 맞추고 피격체는 그대로 유지한다. 지면 달리기 눈가루는 초당 18개로 표시되고 공중·정지·게임오버에서 멈춘다. 별도 시각 자식에 7.2Hz, 0.035단위 바운스와 1.2도 기울기를 적용한다. 장애물은 월드 고정, 카메라가 플레이어를 따라가 설면과 함께 스크롤된다. 먼 산의 회청색 알파 0.42 오버레이, 능선 아래 푸른 안개, 위쪽 하늘을 Game 뷰에서 확인했다.

- 2026-11-11 부스트 연출 개선: Jetpack Joyride의 자동 발동 파워업과 Jetpack/차량 분사, Sonic Dash의 별도 고속 대시를 참고했다. 캐릭터에 붙은 한 가지 명확한 궤적이 읽기 쉽다는 디자인 해석을 적용해 4×2 AI 생성 시트로 교체하고, 중복 화면 Canvas 불꽃과 별 파티클을 제거했다. 시트는 8프레임 약 15.4fps, 캐릭터 뒤 SpriteRenderer에서 재생되며 0.14초에 종료된다. Visual Studio MSBuild로 Unity 생성 C# 솔루션을 컴파일했고 C# 오류는 없다. MSB3277 System.Memory 등 분석기 참조 버전 경고가 출력됐다. Unity 창 상태를 Computer Use에서 열 수 없어 실제 크기·겹침·종료 페이드의 Play 확인은 대기다. 참고: https://www.halfbrick.com/blog/jetpack-joyride-official-trailer, https://halfbrick.helpshift.com/hc/en/4-jetpack-joyride/faq/706-how-do-i-upgrade-power-ups-1692683521/, https://www.youtube.com/watch?v=7Ba1qSpZaFY

- 2026-11-12 보드 접지·눈가루·속도 잔상 교체: 보드 간격을 0.004단위로 줄이고 애니메이션 포즈별 불투명 하단 픽셀을 pivot으로 설정했다. 눈 분사는 작은 반투명 입자와 무작위 후방·상향 속도로 정리했다. 대시와 부스트의 화면 효과·TrailRenderer·전용 불꽃/리본 PNG 및 DashScreenEffect.cs를 제거하고 캐릭터 프레임 잔상만 사용한다. Unity 6.3.12f1에서 생성한 Assembly-CSharp 프로젝트를 MSBuild해 오류 없이 DLL을 생성했다(exit 0). 기존 분석기 참조 충돌 MSB3277 경고는 남았다. 열린 Unity 창은 확인됐지만 Computer Use가 화면 상태를 제공하지 않아 보드 간격·눈 분사·대시/부스트 잔상의 Play 시각 acceptance는 대기한다.

- 2026-11-12 Unity Safe Mode 복구: Editor.log에서 PlayerAfterimageEffect.cs.meta 파싱 실패와 그에 따른 PlayerController/PlayerPowerups CS0246을 확인했다. 씬·프리팹 참조가 없는 손상 meta를 제거한 뒤 Unity Editor가 정상 TitleScene으로 돌아왔고, Unity가 새 GUID d1823c7ca32b7c643ac9615b93239f0f로 잔상 스크립트를 임포트했다. 최신 Editor.log에는 해당 스크립트 임포트가 있고 CS 컴파일 오류가 없다.

- 2026-11-12 잔상 가시성 조정: 사용자가 현재 잔상 디자인은 선호하지만 플레이 중 더 또렷하게 보이길 요청했다. 대시는 청록색 잔상 불투명도·색 대비를 올리고 간격 0.04초, burst 0.24초, 잔상 수명 0.34초로 조정했다. 부스트는 주황색 대비와 불투명도를 높이고 간격 0.05초, 잔상 수명 0.30초로 조정했다. 페이드 곡선도 조금 더 오래 읽히게 완화했다. Unity Safe Mode 이후 새 스크립트 meta가 재생성된 상태를 확인했다. 컴파일/Play 확인은 이어서 진행한다.

- - 2026-11-13 acceptance compile 수정: 첫 재빌드에서 안개 레이어에만 존재해야 할 renderer 설정이 범위 밖 변수 spec을 참조해 CS0103이 났다. 안개 틴트를 흰색으로 복구하고 레이어 틴트는 각 레이어 renderer에만 적용했다. 마이그레이션 DTO의 CS0649 경고도 초기값을 선언해 제거했다. 최종 Unity C# 전체 재빌드는 오류 0이며, Unity 패키지 분석기 참조 충돌 MSB3277만 남았다. Unity Play는 실행하지 않아 화면·마이그레이션의 런타임 acceptance는 대기한다.
2026-11-13 점수 및 배경 깊이 조정: 생존 시간 1초당 100점에 누적 Near Miss Flow 보너스를 더해 최종 총점을 계산하도록 HUD·게임 오버·로컬 상위 5개 기록을 변경했다. V1 초 단위 기록은 100배 점수와 원래 생존 시간으로 마이그레이션한다. 먼 산은 어두운 회청색·저채도, 중간 산은 중간 톤, 가까운 숲은 선명한 원색으로 구분하고 원거리 안개 밝기도 낮췄다. 사용자가 직접 확인하도록 Unity Play는 실행하지 않는다. 정적 코드 및 MSBuild 확인 후 새 acceptance 상태를 갱신한다.

- 2026-11-12 잔상 가시성 재검증: Unity 6.3.12f1의 PlayerAfterimageEffect 재임포트 및 전체 MSBuild 컴파일이 완료됐다(exit 0). 기존 분석기 참조 충돌 MSB3277 경고는 계속 출력된다. 대시/부스트 색 대비와 잔상 지속 시간을 높였다. 사용자의 기존 요청에 따라 Play 버튼은 누르지 않았으므로 Game 뷰에서 잔상·보드·눈가루는 확인 대기다.





- 2026-11-17 오디오 재검토: music_main.wav가 38.4초지만 PCM 샘플 전체가 0인 무음 파일임을 확인했다. 100 BPM 원곡을 다시 합성하고 PCM RMS가 0보다 큼을 검사했다. GameMusic 기본 음량을 0.30으로 올리고 대시 효과음 호출 음량을 0.78에서 0.42로 내렸다. Unity 빌드는 성공했으며 게임은 실행하지 않아 실제 청취 acceptance는 대기한다.

- 2026-11-20 오디오 수정 및 빌드: 사용자가 타이틀 BGM이 들리지 않고 대시음이 과하다고 알려, RuntimeInitialize에 더해 TitleManager 시작과 GameManager 시작에서 GameMusic.EnsurePlaying()을 호출하도록 했다. 음악 AudioSource의 mute를 해제하고 pause 무시를 설정했으며 기본 음량을 0.65, 대시 재생 음량을 0.16으로 조정했다. Unity Build Profiles의 Windows 빌드 결과는 Succeeded다. 출력은 Builds/JumpDashPrototype/JumpDashPrototype.exe이며 실행하지 않았다. 실제 청취는 사용자가 직접 플레이할 때 확인한다.

- 2026-11-20 장애물·글꼴 Unity Play 재점검: MainScene을 1920×1080 Game 뷰에서 플레이했다. Small PNG는 아래쪽 약 20.2%, Wide PNG는 약 18.8%가 투명하다는 점을 확인해 설정된 0.17단위 보정을 새 변형 스프라이트에도 적용했다. 재확인 화면에서 바위의 보이는 바닥이 설면과 맞고, Tall 장애물도 바닥에 닿았다. 빨간 외곽선·짙은 밑그림은 이전보다 얇게 조정했다. 타이틀·플레이 HUD·게임오버에는 강조 문구 SUIT Bold와 일반 문구 Gowun Dodum을 적용하고 한글 자간을 좁혔다. 닉네임 안내와 입력창은 겹치지 않으며 Unity Console은 오류 0, 경고 0, 로그 0이다. 검증 중 기록 제출은 하지 않았다.

## 2026-11-20 배경 반복 오류 재수정과 피아노·코인 추가

- 실패 원인: 이전 고정 3타일을 두 타일 폭만큼 밀던 방식은 위상에 따라 오른쪽이 비었다. 먼 산 PNG의 하단도 투명해 중경만 보완해도 구름 틈이 남았다.
- 수정: 카메라 주변의 타일 인덱스를 계산해 양쪽으로 재배치하며 전역 인덱스로 반전 방향을 유지한다. 화면 폭에 맞춰 풀을 확장한다. 먼 산 하단에 새 산기슭 아트를 연결했다.
- 검증: 별도 Unity 6.3.12f1에서 실제 반복 컴포넌트와 스프라이트로 4,160개 위치·화면비 검사가 통과했다. 산기슭 alpha 623,364픽셀 검사도 통과했다. 1920×1080 Play 화면에서 산·나무 사이 틈이 채워진 모습과 이동 후 양쪽 배경을 확인했다.
- Visual Studio MSBuild C# 컴파일 통과. 기존 Unity 패키지 분석기 참조 충돌 MSB3277은 남는다. Escape 입력으로 데스크톱 제어가 중단된 뒤에는 편집기를 추가 조작하지 않았다.
- 추가 구현: 코인 55% 크기, 5–7개/1.05단위 간격, 직선 또는 낮은 아치. 묶음 전체의 장애물 안전 거리 4.25단위. 코인 획득음은 전용 sfx_coin(0.14초), 획득 효과도 작고 짧게 표시한다.
- 음악: 샘플 피아노로 연주한 오리지널 150 BPM·32마디·51.2초 D단조 연습곡. 소스 샘플은 Alexander Holm의 Salamander Grand Piano V3(CC BY 3.0). 무음·클리핑·루프 경계 PCM 검사를 통과했다.
- 새 코인 화면·피아노 청취와 Windows 배포 빌드는 별도 확인이 필요하다.

- 코인·피아노 최종 검증: 별도 Unity Play에서 60개 시드(코인 묶음 16개), 코인 55% 크기·표식 축소, 첫 더블 점프 보장, 묶음 안전 거리와 음원 로드가 모두 통과했다. 결과 파일: Docs/Previews/pickup-piano-regression.md. 배치 검증 환경의 모듈 누락과 편집기 지연 콜백 문제는 검증 프로젝트에서 해결했으며 게임 코드 컴파일 오류는 없다.

## 2026-11-20 낮 설경과 장애물 가시성 마감

- 기존 나무 뒤 그림자는 확대된 배경 외곽선 복제에서 생겼다. 실제 광원 투사 그림자가 아니어서 배경 복제·중복 색상 오버레이·수평 안개 판을 제거했다.
- imagegen으로 별 없는 낮 하늘, 저채도 먼 산, 설원 중경, 눈 덮인 녹색 전나무를 제작·연결했다. 실제 1920×1080 Play 화면에서 자연스러운 조화와 이중 나무 실루엣 제거를 확인했다.
- 새 네 레이어로 4화면비·4,160개 이동/반전, 산기슭 623,364픽셀 alpha, 불투명 하늘, 실제 단일 렌더·그림자 비활성 검사를 통과했다.
- 장애물은 원본 RGB를 섞지 않는 단색 실루엣으로 빨강이 탁해지는 문제를 수정했다. 두께는 1.08배, 짙은 구분선은 1.105배로 소폭 보강했다. 별도 GPU 렌더에서 셰이더 컴파일·단색 빨강·3종 연결·충돌체 유지 검사 PASS.
- 장애물 추가 화면 제어는 Escape 입력으로 중단됐다. 이후 열린 편집기는 조작하지 않고 별도 Unity GPU 렌더로 확인했다. Windows 배포 빌드는 아직 갱신하지 않았다.
- 제작 프롬프트 요약·에셋 목록: DaylightArtDirection.md. 검증 그림: Previews/daylight-obstacle-review.png.

- 2026-11-20 보호막 O 표시 제거: PlayerPowerups에서 ShieldAura 원형 렌더와 전용 재질 생성을 제거했다. 이전 표시가 남아 있으면 활성화 시 숨기고 제거한다. 별도 Unity Play에서 원형 표시 미생성, 기존 원형 정리, 첫 충돌 흡수와 소진 후 재방어 불가를 확인했다. 보호막 색 틴트·HUD와 충돌 순간 연출은 유지한다.

## 2026-11-23 전체 게임 글꼴 교체

- Gowun Dodum/SUIT 혼용에서 메이플스토리 Light/Bold로 전체 UI를 교체했다. 제목·점수·버튼은 실제 Bold, 안내·입력은 Light를 사용한다.
- 언어 변경 시 모든 문구가 보통 글꼴로 바뀌던 문제를 수정해 강조 굵기를 보존한다.
- 초기 글리프 검사에서 장식 꺾쇠 ›가 미지원으로 확인되어 >로 교체했다. 보너스·순위표 작은 글자는 16 pt, 결과 요약은 19 pt로 보강했다.
- 별도 Unity GPU에서 실제 타이틀/HUD/일시정지/설정/게임오버 생성 코드를 렌더했다. 189개 한글·영문·숫자·기호와 184개 UI 텍스트 검사 PASS. 한글·영문 10장 모두 글자 잘림 없음.
- 공식 넥슨 TTF 원본과 LICENSE-NEXON.txt를 Resources/Font/Maplestory에 보관했다. 원본 파일의 바이트를 변경하지 않았다.
- 검증 결과·폰트 확인용 렌더: Docs/Previews/Fonts/. 규칙: Docs/FontStyleGuide.md. Windows 배포 빌드는 이번 작업에서 새로 만들지 않았다.

## 2026-11-24 코인 점프 경로와 타이틀 피아노

- 실제 타이틀과 플레이 씬을 사용한 별도 Unity Play 검사 결과는 [검증 기록](Previews/course-music-regression.md)에 있다.
- 타이틀 전주곡은 16마디·75 BPM·51.2초다. WAV의 양 끝 샘플 차이는 0이고 피크는 0.65다. 기존 라이딩 음원 파일은 그대로 사용한다.

## 2026-11-24 조작 피드백, 코스 난이도, 배포 빌드

| 작업 | 확인 기준 |
| --- | --- |
| 아이템과 대시 알림 | 파워업 3종 획득, 코인 점수 합산, 대시 사용 중·종료 문구를 확인한다. |
| 수집 범위 | 보이는 파워업 링 가장자리 수집과 동일 아이템 중복 지급 방지를 확인한다. |
| 장애물 | 기존 코인 경로 9건과 긴 통나무 구간의 일반 점프·공중 대시 거리 차이를 검증한다. |
| 음악 | 타이틀과 인게임 음량 교차 및 인게임 고조 레이어의 재생 동기화를 확인한다. |
| 프레임 | 배치 편집기에서 빠른 코스를 측정하고 Windows x64 Release 빌드를 생성한다. |

피아노 배경음은 Unity 리소스에서 제거했다. 새 곡 Ridgeline은 신스 앰비언트와 138 BPM 라이딩으로 구성했다. 《Alto》의 공간감, 《Jetpack Joyride》의 반복 리듬, 《Sayonara Wild Hearts》의 장면과 음악 강약 결합을 참고했다. 음원 렌더러와 재생 방식은 오디오 출처 문서에 기록했다. [Team Alto](https://thealtocollection.com/press/) · [Halfbrick](https://www.halfbrick.com/blog/qa-cedar-jones-halfbrick-audio-designer) · [Simogo](https://simogo.com/work/sayonara-wild-hearts/)

고속 주행 카메라의 1080p 오프스크린 렌더 137회에서 중앙값 0.7ms, 95번째 백분위 1.1ms를 측정했다. 이 값은 장면 렌더 시간이다. 배치 편집기의 검색 인덱스 예외는 로그에 남았다. 플레이 검증은 독립적으로 완료됐다. [Unity 검증 결과](Previews/course-music-regression.md)

Windows x64 Release 빌드 성공. 패키지 이름은 JumpDashPrototype이다. 배포 실행 파일의 실제 모니터 프레임은 별도 확인 항목이다.

## 2026-11-25 점프 상태 HUD

- 오른쪽 아래에 대시 카드와 같은 크기의 SPACE 카드와 점프 막대를 넣었다. 착지 대기, 더블 점프 가능, 지상 대시 종료 대기, 기본 점프 준비를 표시한다.
- Unity Play 검사에서 막대 동작, 공중 점프 소모, 지상 대시 종료 후 점프 복귀, 한글·영문 문구의 잘림 검사를 통과했다. Windows x64 빌드에 반영했다. [Unity 검증 결과](Previews/course-music-regression.md)

## 2026-11-25 파워업 배치와 난이도 조정

- 더블 점프·보호막·부스트를 설면 위 0.88단위로 통일했다. 속도가 오르면 파워업 직전 착지와 수집 후 도약에 필요한 공간을 넓힌다.
- 장애물 생성 간격 감소량을 0.042에서 0.045로 조정했다. 20초 이후 패턴 간 최소 시간을 서서히 줄여 70초부터 0.96초를 적용한다.
- Unity Play에서 파워업 3종의 지상 수집, 속도 6.2·15·24에서의 앞뒤 장애물 분리, 코인 점프 경로와 기존 HUD를 확인했다. Windows x64 빌드에 반영했다. [Unity 검증 결과](Previews/course-music-regression.md)

## 2026-11-25 통나무 통과 난이도와 장애물 배열

- 대시 감속 보간을 수정해 최대 초속 12단위 가속이 해당 구간에 제대로 적용된다. 공중 대시 하강 완화와 지상에서 Tab 직후 0.12초간 점프 입력 허용을 추가했다.
- SPACE + TAB 안내는 앞쪽으로 이동했다. 긴 통나무 충돌 높이는 0.85에서 0.64단위로 낮추고 폭은 예상 속도에 맞춘다. 속도 9·16·25에서 20ms 간격으로 점프와 대시를 시험해 새 구간의 조합 통과를 확인했다. 같은 조건에서 기본 점프만으로는 통과할 수 없었다.
- 시작 속도를 6.6, 생존 초당 증가를 0.116, 기본 속도 상한을 25로 조정했다. 일반 장애물 배열 8종을 추가해 일반 24종과 통나무 1종을 사용한다. 4개 연속 배열 4종과 연속 반복 방지를 검증했다.
- Unity Play 회귀 검사와 Windows x64 빌드가 통과했다. [Unity 검증 결과](Previews/course-music-regression.md)

## 2026-11-25 대시 거리와 주행 화면 가시성

- 대시 최대 가속을 초속 10.5단위, 지속 시간을 0.44초로 조정했다. 기본 주행 대비 추가 이동 거리는 약 4.20에서 3.51단위로 줄었다. 속도 9·16·25에서 SPACE + TAB 통과 조합을 확인했다.
- 청록 잔상 불투명도와 유지 시간을 보강하고 장애물 빨간 윤곽 및 아이템의 어두운 테두리를 조정했다. Unity 렌더에서 대비를 확인하고 충돌체와 수집 반경을 검증했다. [가시성 미리보기](Previews/dash-visibility-review.png)
- Unity Play 회귀 검사와 Windows x64 빌드가 통과했다. [Unity 검증 결과](Previews/course-music-regression.md)

## 2026-11-25 대시 거리와 장애물 변형 추가

- 대시 지속 시간을 0.42초, 최대 가속을 초속 9.4단위로 조정했다. 기본 주행보다 더 이동하는 거리는 약 3.51에서 3.00단위로 줄었다. 속도 9·16·25에서 SPACE + TAB 조합 통과를 재검증했다.
- 중·후반에 배열 4종을 추가했다. 일반 배열 28종과 통나무 1종 중에서 주행 단계에 맞춰 선택한다.
- 내장 ImageGen으로 그루터기, 바위 기둥, 얼음 둔덕을 추가했다. Unity에서 세 그림의 실제 충돌체 크기, 접지와 빨간 윤곽을 확인했다. [배치 미리보기](Previews/obstacle-variants-review.png) · [그림 생성 프롬프트](DaylightArtDirection.md)
- Unity Play 회귀 검사와 Windows x64 빌드가 통과했다. [Unity 검증 결과](Previews/course-music-regression.md)

## 2026-12-01 재시도 버튼, 부스트 종료와 숲 가독성

- 결과 화면에서 닉네임 입력, 기록 저장 후 재시도, 순위권 밖 재시도를 Unity 플레이 모드로 검증했다. 게임 시간이 멈춰도 금색 테두리가 밝기를 바꾸며, 버튼을 클릭하면 새 주행이 시작된다. [재시도 화면](Previews/retry-feedback.jpg)
- 부스트 재획득과 일시정지, 보호막을 보유한 상태의 만료, 코인 획득 직후에도 남는 종료 문구, 한국어와 영어 전환을 확인했다. 종료 프레임에 속도 배수가 갱신되고 전용 하강음이 로드된다. [부스트 종료 화면](Previews/boost-ended.jpg)
- 전경 숲 텍스처의 플레이어용 최대 너비를 512픽셀로 조정하고 타일 불투명도를 76%로 낮췄다. 월드 좌표 기준 타일 너비와 반복 배치를 플레이 모드에서 확인했다.
- 재검증 때 이전 시험의 상위 5개 점수가 남아 닉네임 입력 조건을 재현하지 못했다. 격리된 시험 순위표를 초기화하고 등록 가능·불가능 경로를 모두 다시 확인했다.

## 2026-12-01 최종 배경과 붙은 장애물

- 전경 나무 불투명도를 60%로 조정하고 먼 산을 0.45단위 올렸다. 같은 카메라 위치의 이전·이후 화면을 비교하고, 4개 화면비에서 타일 반복 4,160건을 검증했다.
- 낮은 장애물 한 쌍과 긴 장애물 앞뒤에 낮은 장애물을 붙인 두 조합을 추가했다. 실제 라이더로 기본 점프와 점프·대시를 확인했다. 보호막 하나가 두 조각을 함께 제거하며 다음 아이템의 예약 구간에 장애물이 겹치지 않는다.
- 물리 간격 20ms와 라이더·장애물 폭을 적용한 보수적인 계산에서 한 번의 기본 점프로 통과 가능한 입력 여유는 낮은 쌍이 속도 6.6에서 164ms, 혼합 쌍이 속도 8.3에서 183ms였다. 세 조합 모두 속도 16과 25에서도 통과 여유가 있었다. [플레이 화면 비교](Previews/release-backdrop-pairs.jpg)
- 근경 전나무 불투명도를 88%로 올렸다. Unity 플레이 모드에서 같은 프레임의 60%, 72%, 88%를 비교하고 배경 타일 반복 검사 4,160건을 통과했다. [전나무 농도 비교](Previews/forest-opacity-comparison.jpg)
