using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class JumpDashFontReview
{
    private static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly StringBuilder report = new StringBuilder("# Game font review\n\n");
    private static readonly List<string> overflow = new List<string>();
    private static Camera camera;
    private static GameObject root;
    private static RenderTexture target;
    private static string directory;
    private static int checkedTexts;

    public static void RunBatch()
    {
        int exit = 1;
        directory = Path.GetFullPath(Path.Combine(Application.dataPath,"../Docs/Previews/Fonts"));
        Directory.CreateDirectory(directory);
        root = new GameObject("FontReview");
        try
        {
            if (!SnowUIFactory.Font.name.Contains("MapleStory") || !SnowUIFactory.BoldFont.name.Contains("MapleStory"))
                throw new Exception("The new game font family did not load.");
            CheckGlyphs();
            var cameraObject = new GameObject("FontReviewCamera");
            cameraObject.transform.SetParent(root.transform,false);
            camera = cameraObject.AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;
            camera.orthographicSize=5f;
            camera.aspect=16f/9f;
            camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.2f,.3f,.4f,1f);
            target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
            target.Create();
            camera.targetTexture=target;
            BuildBackground();

            PlayerPrefs.SetInt("JumpDash.Language",1);
            var titleObject=new GameObject("TitleFontReview");
            titleObject.transform.SetParent(root.transform,false);
            var title=titleObject.AddComponent<TitleManager>();
            typeof(TitleManager).GetMethod("BuildTitleOverlay",Hidden).Invoke(title,null);
            CaptureBoth("title",titleObject);
            titleObject.SetActive(false);

            var hud=CreateCanvas("HudFontReview");
            var managerObject=new GameObject("ManagerFontReview");
            managerObject.transform.SetParent(root.transform,false);
            var manager=managerObject.AddComponent<GameManager>();
            manager.scoreText=Text(hud.transform,"ScoreText","점수 12,345",36);
            manager.bestScoreText=Text(hud.transform,"BestScore","최고 점수 99,999",20);
            Text(hud.transform,"DoubleJumpText","추가 점프 x2",24);
            var dashObject=new GameObject("DashFontReview");
            dashObject.transform.SetParent(hud.transform,false);
            var dash=dashObject.AddComponent<DashCooldownUI>();
            dash.dashBar=SnowUIFactory.CreateImage(hud.transform,"DashCooldownBar_Fill");
            typeof(GameManager).GetMethod("ConfigureHud",Hidden).Invoke(manager,new object[]{hud});
            manager.SetPowerupStatus("SHIELD READY",SnowUIFactory.Cyan);
            CaptureBoth("hud",hud.gameObject);
            hud.gameObject.SetActive(false);

            var pauseObject=new GameObject("PauseFontReview");
            pauseObject.transform.SetParent(root.transform,false);
            var pause=pauseObject.AddComponent<PauseMenu>();
            typeof(PauseMenu).GetMethod("BuildMenu",Hidden).Invoke(pause,null);
            var pauseCanvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .First(c=>c.name=="PauseMenuCanvas");
            pauseCanvas.transform.SetParent(pauseObject.transform,false);
            var pausePage=(GameObject)typeof(PauseMenu).GetField("pausePage",Hidden).GetValue(pause);
            var settingsPage=(GameObject)typeof(PauseMenu).GetField("settingsPage",Hidden).GetValue(pause);
            var backdrop=(GameObject)typeof(PauseMenu).GetField("overlayBackdrop",Hidden).GetValue(pause);
            backdrop.SetActive(true); pausePage.SetActive(true); settingsPage.SetActive(false);
            CaptureBoth("pause",pauseObject);
            pausePage.SetActive(false); settingsPage.SetActive(true);
            CaptureBoth("settings",pauseObject);
            pauseObject.SetActive(false);

            var result=CreateCanvas("ResultFontReview");
            var panel=SnowUIFactory.CreatePanel(result.transform,"GameOverPanel",Vector2.one*.5f,
                Vector2.one*.5f,new Vector2(1920,1080),Vector2.zero,SnowUIFactory.Navy);
            manager.gameOverPanel=panel.gameObject;
            typeof(GameManager).GetMethod("ConfigureGameOverUI",Hidden).Invoke(manager,new object[]{result});
            var input=panel.GetComponentInChildren<TMP_InputField>(true);
            if(input!=null) input.text="스노보더테스트123";
            CaptureBoth("gameover",result.gameObject);

            report.AppendLine("- PASS all "+checkedTexts+" UI text checks use MapleStory Light/Bold.");
            report.AppendLine("- PASS language switching preserves real Bold/Light roles.");
            if(overflow.Count>0)
            {
                report.AppendLine("\nOverflow to fix:");
                foreach(string line in overflow.Distinct())report.AppendLine("- "+line);
                throw new Exception(overflow.Distinct().Count()+" labels overflow their text rectangles.");
            }
            report.AppendLine("- PASS no clipped text on the five Korean/English screen pairs.");
            report.AppendLine("\nResult: PASS");
            exit=0;
        }
        catch(Exception exception)
        {
            report.AppendLine("\nResult: FAIL\n"+exception);
            Debug.LogException(exception);
        }
        finally
        {
            File.WriteAllText(Path.Combine(directory,"font-regression.md"),report.ToString());
            Debug.Log(report.ToString());
            UnityEngine.Object.DestroyImmediate(root);
            if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            EditorApplication.Exit(exit);
        }
    }

    private static TextMeshProUGUI Text(Transform parent,string name,string value,int size)
    {
        return SnowUIFactory.CreateText(parent,name,value,size,SnowUIFactory.Ice,TextAlignmentOptions.Left,
            Vector2.zero,Vector2.zero,new Vector2(400,60),Vector2.zero);
    }

    private static Canvas CreateCanvas(string name)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        obj.transform.SetParent(root.transform,false);
        var canvas=obj.GetComponent<Canvas>();
        SnowUIFactory.ConfigureCanvas(canvas);
        return canvas;
    }

    private static void CaptureBoth(string name,GameObject scope)
    {
        if(!GameLocalization.IsKorean)GameLocalization.ToggleLanguage();
        Capture(name+"-ko",scope);
        var roles=scope.GetComponentsInChildren<TMP_Text>(true).ToDictionary(t=>t.GetInstanceID(),t=>t.font==SnowUIFactory.BoldFont);
        GameLocalization.ToggleLanguage();
        foreach(var text in scope.GetComponentsInChildren<TMP_Text>(true))
            if((text.font==SnowUIFactory.BoldFont)!=roles[text.GetInstanceID()])
                throw new Exception("Language change lost font weight: "+text.name);
        Capture(name+"-en",scope);
        GameLocalization.ToggleLanguage();
    }

    private static void Capture(string name,GameObject scope)
    {
        foreach(var canvas in scope.GetComponentsInChildren<Canvas>(true))
        {
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=camera;
            canvas.planeDistance=1f;
        }
        Canvas.ForceUpdateCanvases();
        foreach(var text in scope.GetComponentsInChildren<TMP_Text>(true))
        {
            if(text.font!=SnowUIFactory.Font && text.font!=SnowUIFactory.BoldFont)
                throw new Exception("Old font still assigned: "+text.name);
            text.ForceMeshUpdate(true,true);
            checkedTexts++;
            // Ignore hidden pages/feedback; they have no final layout until displayed.
            if(!text.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(text.text))continue;
            if(text.isTextOverflowing)
                overflow.Add(name+" / "+text.name+" / "+text.text.Replace("\n"," | ")+" / "+
                    text.rectTransform.rect.size+" / preferred "+text.preferredWidth+"x"+text.preferredHeight);
        }
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous=RenderTexture.active;
        RenderTexture.active=target;
        var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
        RenderTexture.active=previous;
    }

    private static void CheckGlyphs()
    {
        var dictionary=(IDictionary)typeof(GameLocalization).GetField("EnglishToKorean",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        var corpus=new StringBuilder("JumpDash 0123456789,.:%+-x/()_>");
        foreach(DictionaryEntry item in dictionary)corpus.Append(item.Key).Append(item.Value);
        string characters=new string(corpus.ToString().Where(c=>!char.IsControl(c)).Distinct().ToArray());
        foreach(var font in new[]{SnowUIFactory.Font,SnowUIFactory.BoldFont})
        {
            string missing;
            font.TryAddCharacters(characters,out missing);
            if(!string.IsNullOrEmpty(missing))
                throw new Exception(font.name+" missing glyphs: "+missing);
        }
        report.AppendLine("- PASS both original TTFs import; "+characters.Length+" Korean/Latin/UI glyphs render.");
    }

    private static void BuildBackground()
    {
        var setup=typeof(JumpDashParallaxSetup);
        var layers=(Array)setup.GetField("Layers",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        var create=setup.GetMethod("CreateLayer",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(object spec in layers)
        {
            string resource=(string)spec.GetType().GetField("resourceName").GetValue(spec);
            create.Invoke(null,new object[]{root.transform,camera,spec,Resources.Load<Sprite>("JumpDashUI/"+resource)});
        }
        var obj=new GameObject("GroundReview");
        obj.transform.SetParent(root.transform,false);
        obj.transform.position=new Vector3(0,-3.75f,0);
        var renderer=obj.AddComponent<SpriteRenderer>();
        renderer.sprite=Resources.Load<Sprite>("JumpDashUI/ground_redrawn");
        renderer.drawMode=SpriteDrawMode.Tiled;
        renderer.size=new Vector2(40,2.5f);
    }
}
