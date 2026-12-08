# 러너 게임 참고 조사

조사일: 2026-11-08

## 비슷한 게임에서 반복 플레이를 돕는 요소

- **Canabalt:** 자동으로 달리고 점프 타이밍에 집중하는 단순한 조작으로 즉시 시작할 수 있다. 개발자는 장애물 간격이 플레이어 속도에 맞춰지도록 조정한 과정을 설명했다. [개발자 인터뷰](https://bitmob.com/articles/an-interview-with-the-creator-of-canabalt.html)
- **Alto's Adventure:** 리뷰에서는 한 손으로 익히는 쉬운 조작, 단계적으로 겹쳐지는 도전 과제, 눈에 띄는 산악 분위기가 반복 플레이의 강점으로 꼽힌다. Snowman 공동 창업자는 더 창의적인 트릭 콤보를 위해 wingsuit 요소를 추가했다고 설명했다. [Pocket Gamer 리뷰](https://www.pocketgamer.com/altos-adventure/review/), [Snowman 팀 인터뷰](https://www.pocketgamer.com/layas-horizon/dev-interview/)
- **Subway Surfers:** 하루 점수 목표를 여러 보상 구간으로 나눠 짧은 재도전 목표를 제공한다. [공식 도움말](https://sybo.helpshift.com/hc/en/5-subway-surfers/faq/156-daily-high-score/)

## JumpDash에 적용한 판단

자료에서 보이는 공통점은 간단히 익히는 조작, 속도에 맞는 위험도, 숙련을 드러내는 목표와 즉시 보상이다. 이를 JumpDash에 적용할 때의 디자인 추론으로 **Near Miss Flow 보너스**를 추가한다. 새로운 키 입력이나 기존 생존 기록 규칙은 바꾸지 않는다.

- 플레이어와 장애물의 가로 범위가 겹칠 때, 세로 안전 간격이 0보다 크고 0.28 Unity 단위 이하면 가까운 회피로 본다.
- 같은 장애물은 한 번만 보상한다. 다음 Near Miss가 2.5초 안에 나오면 연속 수를 올린다.
- 보너스는 연속 수당 100점, 최대 x5다. HUD, 잠깐 나타나는 팝업, 게임 오버 결과에 표시한다.
- 아케이드 상위 5개 순위는 기존처럼 생존 시간만 사용한다. Flow 점수는 별도 숙련도 표시다.

## 이번 범위에서 미룬 요소

- 일일 임무와 보상 티어는 콘텐츠와 저장 규칙이 더 필요하므로 현재 프로토타입에는 넣지 않는다.
- 회전이나 트릭 조작은 키와 애니메이션을 추가해야 하므로, 점프·대시 중심의 빠른 조작을 유지한다.


## 겨울 산악 장애물 참고 (2026-11-20)

국립공원 자료는 겨울 산악 코스의 낙석, 쓰러진 나무와 뿌리, 얼음·눈 지형을 안내한다. 스키장 안전 자료는 깊은 눈과 나무 주변의 트리웰 위험을 다룬다. [Parks Canada 산악 오지 안전](https://parks.canada.ca/pn-np/ab/jasper/activ/passez-stay/arrierepays-backcountry/securite-safety), [Parks Canada 겨울 산악 안전](https://parks.canada.ca/pn-np/mtn/securiteenmontagne-mountainsafety/hiver-winter.aspx), [NSAA 트리웰·깊은 눈 안전](https://nsaa.org/NSAA/Safety/Tree_Well_Deep_Snow_Safety.aspx)

**JumpDash 디자인 추론:** 현실 위험을 시뮬레이션하지 않고, 눈덮인 바위(Small), 빙하 기둥(Tall), 쓰러진 침엽수(Wide)처럼 알아보기 쉬운 실루엣으로 바꿨다. 장애물은 빨간 외곽선을 쓰고 코인과 파워업을 위험물에서 떨어뜨린다.

## 폰트 참고

Gowun Dodum은 한글 전체 음절과 둥근 인상, SIL OFL 1.1 라이선스를 제공해 UI에 선택했다. 폰트와 라이선스를 프로젝트에 보관한다. [Gowun Dodum 프로젝트](https://github.com/yangheeryu/Gowun-Dodum), [SIL OFL 라이선스](https://github.com/google/fonts/blob/main/ofl/gowundodum/OFL.txt)
