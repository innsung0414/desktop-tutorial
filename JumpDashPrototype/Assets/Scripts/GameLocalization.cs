using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Stores the user's language choice and translates the game's UI between English and Korean.
/// </summary>
public static class GameLocalization
{
    private const string LanguagePreference = "JumpDash.Language";
    private static readonly Dictionary<string, string> EnglishToKorean = new Dictionary<string, string>();
    private static readonly Dictionary<string, string> KoreanToEnglish = new Dictionary<string, string>();

    static GameLocalization()
    {
        Add("ALPINE SURVIVAL  /  ENDLESS RIDE", "알파인 서바이벌  /  끝없는 라이딩");
        Add("FREE RIDE  /  YOUR RUN IS NEXT", "프리 라이딩  /  곧 도전을 시작합니다");
        Add("START RIDING   >", "라이딩 시작   >");
        Add("PRESS ENTER OR SPACE", "ENTER 또는 SPACE 누르기");
        Add("HOW TO RIDE", "조작 방법");
        Add("SPACE  JUMP     /     ITEM + SPACE  DOUBLE JUMP\nTAB  DASH     /     ESC  PAUSE",
            "SPACE 점프  /  아이템 + SPACE 더블 점프\nTAB 대시  /  ESC 일시정지");
        Add("LOCAL ARCADE TOP 5", "로컬 아케이드 TOP 5");

        Add("GAME PAUSED", "게임 일시정지");
        Add("YOUR RIDE IS SAFELY ON HOLD", "라이딩을 잠시 멈췄습니다");
        Add("RESUME RIDE", "계속 플레이");
        Add("SETTINGS", "설정");
        Add("RETURN TO TITLE", "타이틀로 돌아가기");
        Add("QUIT GAME", "게임 종료");
        Add("ESC  RESUME", "ESC  계속하기");
        Add("RIDE SETTINGS", "게임 설정");
        Add("CHANGES ARE SAVED AUTOMATICALLY", "변경 사항은 자동 저장됩니다");
        Add("MASTER VOLUME", "전체 음량");
        Add("FULLSCREEN", "전체 화면");
        Add("SPACE  JUMP     TAB  DASH     ESC  BACK", "SPACE 점프     TAB 대시     ESC 뒤로");
        Add("BACK TO PAUSE", "일시정지 화면으로");
        Add("LANGUAGE  ENGLISH", "언어  한국어");

        Add("FLOW x0   BONUS 0", "연속 회피 x0   보너스 0");
        Add("NEAR MISS   +100", "아슬아슬 회피   +100");
        Add("COIN +250", "코인 +250");
        Add("TRAIL SPEED", "주행 속도");
        Add("JUMP READY", "점프 준비 완료");
        Add("DOUBLE JUMP READY", "더블 점프 가능");
        Add("WAITING FOR LANDING", "착지 대기");
        Add("WAITING FOR DASH", "대시 종료 대기");
        Add("DASH ACTIVE", "대시 사용 중");
        Add("DASH ENDED", "대시 종료");
        Add("JUMP + DASH", "점프 + 대시");
        Add("DOUBLE JUMP PICKED UP", "더블 점프 획득");
        Add("SHIELD PICKED UP", "보호막 획득");
        Add("BOOST PICKED UP", "부스트 획득");
        Add("BOOST ENDING SOON", "부스트 곧 종료");
        Add("BOOST ENDED", "부스트 종료");
        Add("DASH READY", "대시 준비 완료");
        Add("DASH UNAVAILABLE", "대시 사용 불가");
        Add("SHIELD READY", "보호막 준비");
        Add("SHIELD BROKEN", "보호막 소진");
        Add("RUN OVER", "라이딩 종료");
        Add("TIME SURVIVED   00:00\nFLOW BONUS   0", "생존 시간   00:00\n회피 보너스   0");
        Add("COIN BONUS", "코인 보너스");
        Add("ARCADE BEST   00:00", "최고 기록   00:00");
        Add("NEW ARCADE RECORD!", "최고 기록 달성!");
        Add("ENTER A NICKNAME TO SAVE", "기록을 저장할 닉네임을 입력하세요");
        Add("ONLY THE TOP FIVE RUNS ARE KEPT", "상위 5개 기록만 보관됩니다");
        Add("THIS RUN NO LONGER QUALIFIES FOR TOP 5", "이번 기록은 상위 5위에 들지 못했습니다");
        Add("TYPE A NICKNAME BEFORE SAVING", "저장하기 전에 닉네임을 입력하세요");
        Add("TYPE YOUR NICKNAME", "닉네임을 입력하세요");
        Add("SAVE ARCADE SCORE", "기록 저장");
        Add("SKIP  /  RIDE AGAIN", "건너뛰고 다시 시도");
        Add("RIDE AGAIN   [R]", "다시 시도   [R]");
        Add("ARCADE TOP 5", "아케이드 TOP 5");
        Add("RANK                       RIDER                         TIME", "순위        닉네임        기록");
        Add("RANK                       RIDER                         SCORE", "순위        닉네임        점수");
        Add("ENTER SAVES   /   ESC SKIPS", "ENTER 저장   /   ESC 건너뛰기");
        Add("PRESS R OR CLICK TO RIDE AGAIN", "R 키 또는 클릭하여 다시 시작");
    }

    public static bool IsKorean => PlayerPrefs.GetInt(LanguagePreference, 1) == 1;

    public static void ToggleLanguage()
    {
        PlayerPrefs.SetInt(LanguagePreference, IsKorean ? 0 : 1);
        PlayerPrefs.Save();
        RefreshLoadedText();
    }

    public static string Translate(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        if (IsKorean)
        {
            string translated;
            if (EnglishToKorean.TryGetValue(value, out translated))
                return translated;
            return TranslateDynamic(value, true);
        }

        string english;
        if (KoreanToEnglish.TryGetValue(value, out english))
            return english;
        return TranslateDynamic(value, false);
    }

    private static void Add(string english, string korean)
    {
        EnglishToKorean[english] = korean;
        KoreanToEnglish[korean] = english;
    }

    private static void RefreshLoadedText()
    {
        TMP_Text[] allText = Resources.FindObjectsOfTypeAll<TMP_Text>();
        for (int i = 0; i < allText.Length; i++)
        {
            TMP_Text text = allText[i];
            if (text == null || !text.gameObject.scene.IsValid())
                continue;

            SnowUIFactory.RefreshFontStyle(text);
            if (IsUserEnteredText(text))
                continue;

            string translated = Translate(text.text);
            if (translated != text.text)
                text.text = translated;
        }
    }

    private static bool IsUserEnteredText(TMP_Text text)
    {
        if (text.gameObject.name == "Nickname" ||
            text.gameObject.name.StartsWith("TitleTopFiveName_"))
            return true;

        TMP_InputField input = text.GetComponentInParent<TMP_InputField>();
        return input != null && input.textComponent == text;
    }

    private static string TranslateDynamic(string value, bool toKorean)
    {
        if (toKorean)
        {
            if (value.StartsWith("COIN +"))
                return "코인 +" + value.Substring("COIN +".Length);
            if (value.StartsWith("BOOST ") && value.EndsWith("s"))
                return "부스트 " + value.Substring("BOOST ".Length, value.Length - "BOOST ".Length - 1) + "초";
            if (value.StartsWith("TOTAL SCORE   ") && value.Contains("\nTIME SURVIVED   ") && value.Contains("\nFLOW BONUS   ") && value.Contains("\nCOIN BONUS   "))
            {
                string[] lines = value.Split('\n');
                return "총 점수   " + lines[0].Substring("TOTAL SCORE   ".Length)
                    + "\n생존 시간   " + lines[1].Substring("TIME SURVIVED   ".Length)
                    + "\n회피 보너스   " + lines[2].Substring("FLOW BONUS   ".Length)
                    + "\n코인 보너스   " + lines[3].Substring("COIN BONUS   ".Length);
            }
            if (value.StartsWith("ARCADE BEST SCORE   "))
                return "최고 기록   " + value.Substring("ARCADE BEST SCORE   ".Length);
            if (value.StartsWith("SCORE   "))
                return "점수   " + value.Substring("SCORE   ".Length);
            if (value.StartsWith("BEST SCORE   "))
                return "최고 점수   " + value.Substring("BEST SCORE   ".Length);
            if (value.StartsWith("TIME SURVIVED   ") && value.Contains("\nFLOW BONUS   ") && value.Contains("\nCOIN BONUS   "))
            {
                string[] lines = value.Split('\n');
                return "생존 시간   " + lines[0].Substring("TIME SURVIVED   ".Length)
                    + "\n회피 보너스   " + lines[1].Substring("FLOW BONUS   ".Length)
                    + "\n코인 보너스   " + lines[2].Substring("COIN BONUS   ".Length);
            }
            if (value.StartsWith("ARCADE BEST   "))
                return "최고 기록   " + value.Substring("ARCADE BEST   ".Length);
            if (value.StartsWith("TIME   "))
                return "시간   " + value.Substring("TIME   ".Length);
            if (value.StartsWith("BEST   "))
                return "최고   " + value.Substring("BEST   ".Length);
            if (value.StartsWith("AIR JUMPS  x"))
                return "추가 점프  x" + value.Substring("AIR JUMPS  x".Length);
            if (value.StartsWith("RECHARGING  ") && value.EndsWith("s"))
                return "재충전 중  " + value.Substring("RECHARGING  ".Length, value.Length - "RECHARGING  ".Length - 1) + "초";
            if (value.StartsWith("ENTER A NICKNAME TO SAVE AS #"))
                return "상위 " + value.Substring("ENTER A NICKNAME TO SAVE AS #".Length) + "위 기록에 등록할 닉네임 입력";
            if (value.StartsWith("SAVED TO LOCAL TOP 5  •  RANK #"))
                return "로컬 TOP 5 저장 완료  •  순위 #" + value.Substring("SAVED TO LOCAL TOP 5  •  RANK #".Length);
            if (value.StartsWith("THANKS, "))
                return value.Substring("THANKS, ".Length) + "님, 기록을 저장했습니다!";
            if (value.StartsWith("FLOW x"))
            {
                int bonusIndex = value.IndexOf("   BONUS ");
                int coinsIndex = value.IndexOf("   COIN +");
                if (bonusIndex >= 0 && coinsIndex > bonusIndex)
                    return "연속 회피 x" + value.Substring("FLOW x".Length, bonusIndex - "FLOW x".Length)
                        + "   보너스 " + value.Substring(bonusIndex + 9, coinsIndex - (bonusIndex + 9))
                        + "   코인 +" + value.Substring(coinsIndex + "   COIN +".Length);
                if (bonusIndex >= 0)
                    return "연속 회피 x" + value.Substring("FLOW x".Length, bonusIndex - "FLOW x".Length) + "   보너스 " + value.Substring(bonusIndex + 9);
                int scoreIndex = value.IndexOf("   +");
                if (scoreIndex >= 0)
                    return "연속 회피 x" + value.Substring("FLOW x".Length, scoreIndex - "FLOW x".Length) + value.Substring(scoreIndex);
            }
            if (value.StartsWith("NEAR MISS   +"))
                return "아슬아슬 회피   +" + value.Substring("NEAR MISS   +".Length);
        }
        else
        {
            if (value.StartsWith("코인 +"))
                return "COIN +" + value.Substring("코인 +".Length);
            if (value.StartsWith("부스트 ") && value.EndsWith("초"))
                return "BOOST " + value.Substring("부스트 ".Length, value.Length - "부스트 ".Length - 1) + "s";
            if (value.StartsWith("총 점수   ") && value.Contains("\n생존 시간   ") && value.Contains("\n회피 보너스   ") && value.Contains("\n코인 보너스   "))
            {
                string[] lines = value.Split('\n');
                return "TOTAL SCORE   " + lines[0].Substring("총 점수   ".Length)
                    + "\nTIME SURVIVED   " + lines[1].Substring("생존 시간   ".Length)
                    + "\nFLOW BONUS   " + lines[2].Substring("회피 보너스   ".Length)
                    + "\nCOIN BONUS   " + lines[3].Substring("코인 보너스   ".Length);
            }
            if (value.StartsWith("최고 기록   "))
                return "ARCADE BEST SCORE   " + value.Substring("최고 기록   ".Length);
            if (value.StartsWith("점수   "))
                return "SCORE   " + value.Substring("점수   ".Length);
            if (value.StartsWith("최고 점수   "))
                return "BEST SCORE   " + value.Substring("최고 점수   ".Length);
            if (value.StartsWith("생존 시간   ") && value.Contains("\n회피 보너스   ") && value.Contains("\n코인 보너스   "))
            {
                string[] lines = value.Split('\n');
                return "TIME SURVIVED   " + lines[0].Substring("생존 시간   ".Length)
                    + "\nFLOW BONUS   " + lines[1].Substring("회피 보너스   ".Length)
                    + "\nCOIN BONUS   " + lines[2].Substring("코인 보너스   ".Length);
            }
            if (value.StartsWith("최고 기록   "))
                return "ARCADE BEST   " + value.Substring("최고 기록   ".Length);
            if (value.StartsWith("시간   "))
                return "TIME   " + value.Substring("시간   ".Length);
            if (value.StartsWith("최고   "))
                return "BEST   " + value.Substring("최고   ".Length);
            if (value.StartsWith("추가 점프  x"))
                return "AIR JUMPS  x" + value.Substring("추가 점프  x".Length);
            if (value.StartsWith("재충전 중  ") && value.EndsWith("초"))
                return "RECHARGING  " + value.Substring("재충전 중  ".Length, value.Length - "재충전 중  ".Length - 1) + "s";
            if (value.StartsWith("상위 ") && value.EndsWith("위 기록에 등록할 닉네임 입력"))
            {
                string rank = value.Substring("상위 ".Length, value.IndexOf("위 기록") - "상위 ".Length);
                return "ENTER A NICKNAME TO SAVE AS #" + rank;
            }
            if (value.StartsWith("로컬 TOP 5 저장 완료  •  순위 #"))
                return "SAVED TO LOCAL TOP 5  •  RANK #" + value.Substring("로컬 TOP 5 저장 완료  •  순위 #".Length);
            if (value.EndsWith("님, 기록을 저장했습니다!"))
                return "THANKS, " + value.Substring(0, value.Length - "님, 기록을 저장했습니다!".Length);
            if (value.StartsWith("연속 회피 x"))
            {
                int bonusIndex = value.IndexOf("   보너스 ");
                int coinsIndex = value.IndexOf("   코인 +");
                if (bonusIndex >= 0 && coinsIndex > bonusIndex)
                    return "FLOW x" + value.Substring("연속 회피 x".Length, bonusIndex - "연속 회피 x".Length)
                        + "   BONUS " + value.Substring(bonusIndex + "   보너스 ".Length, coinsIndex - (bonusIndex + "   보너스 ".Length))
                        + "   COIN +" + value.Substring(coinsIndex + "   코인 +".Length);
                if (bonusIndex >= 0)
                    return "FLOW x" + value.Substring("연속 회피 x".Length, bonusIndex - "연속 회피 x".Length) + "   BONUS " + value.Substring(bonusIndex + "   보너스 ".Length);
                int scoreIndex = value.IndexOf("   +");
                if (scoreIndex >= 0)
                    return "FLOW x" + value.Substring("연속 회피 x".Length, scoreIndex - "연속 회피 x".Length) + value.Substring(scoreIndex);
            }
            if (value.StartsWith("아슬아슬 회피   +"))
                return "NEAR MISS   +" + value.Substring("아슬아슬 회피   +".Length);
        }

        return value;
    }
}


