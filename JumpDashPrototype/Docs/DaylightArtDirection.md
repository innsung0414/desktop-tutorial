# 낮 설경 아트와 가시성 수정 (2026-11-20)

## 반영 내용

하늘·먼 산·중경·전경 숲을 같은 낮 조명의 그림으로 교체했다. 별·마름모 반짝임을 제거하고 눈은 흰색, 먼 산은 저채도 회청색, 나무는 자연스러운 전나무 녹색을 사용한다.

나무 뒤 그림자처럼 보이던 것은 실제 광원 그림자가 아니라 확대된 DepthOutline 복제였다. 배경의 확대 복제, 중복 색상 오버레이, 수평 안개 판을 제거했다. 배경 스프라이트는 한 번만 그리고 그림자 투사·수신을 끈다. 가지 내부와 눈 아래에 원래 그려진 자연스러운 음영은 유지한다.

장애물에는 원본 푸른 픽셀 색을 섞지 않는 단색 실루엣 재질을 연결했다. 빨간 윤곽선은 1.08배, 짙은 구분선은 1.105배로 보강했다. 지면 정렬·충돌체는 그대로다.

## 최종 에셋

모든 파일은 Assets/Resources/JumpDashUI/ 아래에 있다. 2172×724 PNG, 기존 레이어와 같은 PPU·피벗·배율을 사용한다.

| 파일 | 용도 | 투명 배경 |
| --- | --- | --- |
| background_sky_daylight.png | 별 없는 맑은 낮 하늘 | 아니요 |
| background_mountains_far_daylight.png | 저채도 먼 산과 하단까지 이어지는 산기슭 | 예 |
| background_mountains_mid_daylight.png | 낮은 설원 언덕과 작은 숲 | 예 |
| background_forest_daylight.png | 녹색 전나무와 흰 눈의 전경 | 예 |
| ObstacleSilhouette.shader / obstacle_outline.mat | 장애물의 선명한 빨간 실루엣 외곽 | PNG의 알파만 사용 |

제작 도구는 내장 imagegen이다. 원본 배경 파일은 보존했다. 생성 결과를 프로젝트로 복사하고 새 리소스 이름을 런타임 레이어에 연결했다.

## 최종 프롬프트 세트

- 하늘: 기존 겨울 하늘을 자연스러운 낮 하늘로 편집. 위는 부드러운 푸른색, 아래는 옅은 하늘색과 적은 양의 자연 구름. 별·마름모·눈 알갱이·반짝임·달·노을 없음. 불투명한 3:1 파노라마, 좌우 반복을 고려한 가장자리.
- 먼 산: 부드러운 한낮 조명의 저채도 회청색 눈산. 삼각형 주봉과 낮은 주변 봉우리, 하단까지 불투명하게 이어지는 넓은 설원 산기슭. 능선 위만 투명. 하늘·나무·구름·떠 있는 조각·검은 테두리·드롭 섀도 없음.
- 중경: 기존 낮은 언덕의 배치를 유지하고 흰 눈·옅은 회청색 음영·작은 청록 전나무 군락으로 편집. 상단 약 2/3 투명, 능선 아래는 하단까지 이어지는 지형. 원경에 맞는 차분한 대비, 추가 하늘·외곽선·안개 판 없음.
- 숲: 기존 나무 높이와 배치를 유지하고 과포화 코발트색을 절제된 녹색 전나무·흰 눈·옅은 푸른 음영으로 편집. 위에서 퍼지는 낮빛, 가지 안쪽 명암 유지. 배경에 드리우는 그림자·복제 실루엣·후광 없음. 좌우 끝의 큰 잘린 가지를 작은 나무로 정리해 미러 반복의 큰 V자 모양을 줄임.

## 검증

- 실제 Unity 1920×1080 Play에서 낮 하늘·산·숲의 조화와 나무의 이중 실루엣 제거를 확인했다.
- 별도 Unity 반복 검증 4,160건 통과: 4:3/16:9/21:9/32:9, 정방향·역방향 및 큰 위치 이동.
- 실제 레이어 생성 함수에서 확대 외곽선·중복 틴트·그림자 투사/수신이 없음을 확인했다.
- 산기슭 623,364픽셀의 alpha >= 240 검사와 불투명 낮 하늘 검사를 통과했다.
- 장애물 셰이더 GPU 컴파일·단색 빨강 렌더·Small/Tall/Wide 재질 연결·충돌체 유지 검사를 통과했다. 결과 그림은 Previews/daylight-obstacle-review.png다.
- 장애물 추가 화면 제어는 사용자의 Escape 입력으로 중단했다. 이후에는 열린 게임을 조작하지 않고 별도 Unity 렌더로 검증했다.
- Windows 배포 빌드는 이 작업에서 새로 만들지 않았다.

## 2026-11-25 장애물 변형 추가

기본 내장 ImageGen으로 Small 그루터기, Tall 바위 기둥, Wide 얼음 둔덕의 투명 PNG를 각각 제작했다. Unity 스프라이트 영역을 불투명한 외형에 맞춰 조정하고 기존 장애물 프리팹의 접지와 빨간 윤곽을 적용했다.

### obstacle_frost_stump.png

Use case: stylized-concept. Asset type: a production sprite for JumpDash, a side-view 2D snowboarding runner. One single isolated obstacle, side-on with slight three-quarter depth, polished hand-painted game sprite, crisp silhouette and chunky controlled detail, snow white and cool blue highlights with deep contrasting material shadows. Lighting from upper left. Ground contact points share a horizontal baseline. The artwork should fill the frame with a small safe margin on every side. Genuine transparent PNG RGBA outside the obstacle. No ground plane, no cast shadow, no detached snowflakes or fragments, no text, no frame, no red outline (engine adds it). Small obstacle, compact snow-capped dark spruce tree stump with a flat broken amber wood top and short spreading roots, readable as a stump at tiny sprite scale. Width roughly 1.5 times its height. Only one stump with connected roots.

### obstacle_slate_pinnacle.png

Use case: stylized-concept. Asset type: a production sprite for JumpDash, a side-view 2D snowboarding runner. One single isolated obstacle, side-on with slight three-quarter depth, polished hand-painted game sprite, crisp silhouette and chunky controlled detail, snow white and cool blue highlights with deep contrasting material shadows. Lighting from upper left. Ground contact points share a horizontal baseline. The artwork should fill the frame with a small safe margin on every side. Genuine transparent PNG RGBA outside the obstacle. No ground plane, no cast shadow, no detached snowflakes or fragments, no text, no frame, no red outline (engine adds it). Tall obstacle, a single angular slate rock pinnacle with snowy shoulders and one short connected foot, darker navy slate faces and lit icy fractures. Narrow tall human-height silhouette, width about half the height, stable bottom. No crystals or vegetation.

### obstacle_avalanche_ice.png

Use case: stylized-concept. Asset type: a production sprite for JumpDash, a side-view 2D snowboarding runner. One single isolated obstacle, side-on with slight three-quarter depth, polished hand-painted game sprite, crisp silhouette and chunky controlled detail, snow white and cool blue highlights with deep contrasting material shadows. Lighting from upper left. Ground contact points share a horizontal baseline. The artwork should fill the frame with a small safe margin on every side. Genuine transparent PNG RGBA outside the obstacle. No ground plane, no cast shadow, no detached snowflakes or fragments, no text, no frame, no red outline (engine adds it). Wide obstacle, a low bank of chunky avalanche ice slabs fused together into one contiguous compact silhouette. Slate blue ice with an uneven white snow cap, subtle cracks, and three strong chunky connected shapes. Its width is about 2.35 times its height. Low, broad line with a level contact baseline, no spire or tree.
