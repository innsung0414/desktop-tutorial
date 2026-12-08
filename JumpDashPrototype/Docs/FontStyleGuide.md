# JumpDash 게임 글꼴 규칙 (2026-11-23)

전체 게임 UI를 메이플스토리 서체로 통일한다. 둥근 획을 유지하면서 제목과 숫자는 굵게, 설명과 입력 문구는 가볍게 보여 준다.

| 용도 | 글꼴 |
| --- | --- |
| 타이틀, 버튼, 제목, 점수, 키 상태, 순위표 강조 | Maplestory Bold |
| 보조 안내, 최고 점수 설명, 닉네임 입력 | Maplestory Light |
| 작은 보너스/순위표 열 제목 | Bold 16 pt |
| 게임오버 점수 요약 | Bold 19 pt |

## 적용

- 원본 파일: Assets/Resources/Font/Maplestory/Maplestory Light.ttf, Maplestory Bold.ttf.
- 공통 UI 팩토리 SnowUIFactory에서 폰트 두 종류를 생성한다.
- TextMeshPro는 72 pt 샘플링, 9 px 패딩, 1024×1024 동적 SDF 아틀라스와 다중 아틀라스를 사용한다. 새 닉네임 글자는 필요할 때 추가한다.
- 실제 Bold 파일을 사용하며 인위적으로 글자를 두껍게 만들지 않는다.
- 언어를 바꾸어도 일반/강조 글꼴 구분을 유지한다.
- 새 서체에 없는 장식 꺾쇠는 지원되는 > 문자로 교체했다.
- 제목·HUD·일시정지·설정·게임오버와 닉네임 입력까지 모두 공통 글꼴을 따른다.

## 출처와 저작권

공식 배포처: https://maplestory.nexon.com/Media/Font
원본 패키지: https://ssl.nexon.com/s2/Game/Maplestory/Maple2013/image/data/MaplestoryFont_TTF.zip

글꼴의 권리는 (주)넥슨코리아에 있다. 공식 배포 조건에 따라 원본 TTF는 수정하거나 서브셋으로 바꾸지 않았다. 저작권·사용 안내를 Assets/Resources/Font/Maplestory/LICENSE-NEXON.txt에 포함했다.

## 검증과 미리보기

실제 UI 생성 코드를 별도 Unity GPU 렌더로 확인했다. 189개 한글/영문/숫자/기호 글리프와 184개 UI 텍스트 검사를 통과했다. 한글·영문 전환 후 굵기 유지, 다섯 화면의 글자 잘림 없음을 확인했다.

미리보기는 Docs/Previews/Fonts/ 아래의 title, hud, pause, settings, gameover 파일이다. 각각 -ko.png와 -en.png가 있다. 폰트 확인용 UI 렌더이며 실제 플레이 화면 캡처는 아니다. 새 글꼴은 프로젝트에 적용되었고 Windows 배포 빌드는 이 작업에서 갱신하지 않았다.
