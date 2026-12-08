using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class JumpDashObstacleReview
{
    public static void RunBatch()
    {
        GameObject root = new GameObject("ObstacleVisualReview");
        Texture2D testTexture = null;
        RenderTexture target = null;
        Texture2D result = null;
        int exit = 1;
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/Previews"));
        Directory.CreateDirectory(directory);
        try
        {
            Material material = Resources.Load<Material>("JumpDashUI/obstacle_outline");
            if (material == null || material.shader == null || !material.shader.isSupported)
                throw new Exception("Obstacle silhouette material is not supported.");
            var errors = ShaderUtil.GetShaderMessages(material.shader)
                .Where(message => message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray();
            if (errors.Length > 0) throw new Exception(errors[0].message);
            var cameraObject = new GameObject("ReviewCamera");
            cameraObject.transform.SetParent(root.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.aspect = 16f/9f;
            camera.transform.position = new Vector3(0f,0f,-10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.2f,.3f,.4f,1f);
            target = new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
            target.Create();
            camera.targetTexture = target;

            // A blue input texture must render a uniform red silhouette.
            testTexture = new Texture2D(16,16,TextureFormat.RGBA32,false);
            testTexture.SetPixels(Enumerable.Repeat(new Color(.05f,.2f,1f,1f),256).ToArray());
            testTexture.Apply();
            var testObject = new GameObject("ColorMaskProbe");
            testObject.transform.SetParent(root.transform,false);
            var probe = testObject.AddComponent<SpriteRenderer>();
            probe.sprite = Sprite.Create(testTexture,new Rect(0,0,16,16),Vector2.one*.5f,8);
            probe.sharedMaterial = material;
            probe.color = new Color(1f,.12f,.045f,1f);
            camera.Render();
            result = Read(target);
            Color pixel = result.GetPixel(640,360);
            if(pixel.r < .8f || pixel.r < pixel.g*2f || pixel.r < pixel.b*2f)
                throw new Exception("Solid-red silhouette failed GPU render: "+pixel);
            UnityEngine.Object.DestroyImmediate(testObject);
            UnityEngine.Object.DestroyImmediate(result);
            result=null;

            var setup=typeof(JumpDashParallaxSetup);
            var layers=(Array)setup.GetField("Layers",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var create=setup.GetMethod("CreateLayer",BindingFlags.Static|BindingFlags.NonPublic);
            foreach(object spec in layers)
            {
                string resource=(string)spec.GetType().GetField("resourceName").GetValue(spec);
                create.Invoke(null,new object[]{root.transform,camera,spec,Resources.Load<Sprite>("JumpDashUI/"+resource)});
            }
            var groundObject = new GameObject("GroundReview");
            groundObject.transform.SetParent(root.transform, false);
            groundObject.transform.position = new Vector3(0f,-3.75f,0f);
            var groundRenderer = groundObject.AddComponent<SpriteRenderer>();
            groundRenderer.sprite = Resources.Load<Sprite>("JumpDashUI/ground_redrawn");
            groundRenderer.drawMode = SpriteDrawMode.Tiled;
            groundRenderer.size = new Vector2(40f,2.5f);
            groundRenderer.sortingOrder = 0;
            var align=typeof(ObstacleSpawner).GetMethod("AlignObstacleVisual",BindingFlags.Static|BindingFlags.NonPublic);
            string[] names={"obstacle_snow_rockfall","obstacle_glacier_spires","obstacle_fallen_pine"};
            Vector2[] sizes={new Vector2(1.35f,.9f),new Vector2(1.05f,2f),new Vector2(2f,.85f)};
            for(int i=0;i<names.Length;i++)
            {
                var obstacle=new GameObject(names[i]);
                obstacle.transform.SetParent(root.transform,false);
                obstacle.transform.position=new Vector3(-5f+i*5f,-2.5f+sizes[i].y*.5f,0f);
                var renderer=obstacle.AddComponent<SpriteRenderer>();
                renderer.sprite=Resources.Load<Sprite>("JumpDashUI/ObstacleVariants/"+names[i]);
                renderer.sortingOrder=10;
                var collider=obstacle.AddComponent<BoxCollider2D>();
                collider.size=sizes[i];
                Physics2D.SyncTransforms();
                Bounds before=collider.bounds;
                align.Invoke(null,new object[]{obstacle,collider,i==1?0f:.17f});
                if(collider.bounds!=before) throw new Exception("Outline changed collision bounds.");
                foreach(var child in obstacle.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name=="VisibilityOutline"))
                    if(child.sharedMaterial!=material) throw new Exception("Obstacle outline material not assigned.");
            }
            camera.Render();
            result=Read(target);
            File.WriteAllBytes(Path.Combine(directory,"daylight-obstacle-review.png"),result.EncodeToPNG());
            File.WriteAllText(Path.Combine(directory,"obstacle-visibility-regression.md"),
                "# Obstacle visibility regression\n\n- PASS silhouette shader imports and compiles.\n- PASS blue source sprite produces solid red on GPU.\n- PASS Small/Tall/Wide use the silhouette material.\n- PASS collision bounds remain unchanged.\n- Render: daylight-obstacle-review.png\n\nResult: PASS\n");
            exit=0;
            Debug.Log("Obstacle GPU visibility regression PASS");
        }
        catch(Exception exception)
        {
            File.WriteAllText(Path.Combine(directory,"obstacle-visibility-regression.md"),"Result: FAIL\n"+exception);
            Debug.LogException(exception);
        }
        finally
        {
            if(result!=null)UnityEngine.Object.DestroyImmediate(result);
            if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            if(testTexture!=null)UnityEngine.Object.DestroyImmediate(testTexture);
            UnityEngine.Object.DestroyImmediate(root);
            EditorApplication.Exit(exit);
        }
    }

    private static Texture2D Read(RenderTexture target)
    {
        RenderTexture previous=RenderTexture.active;
        RenderTexture.active=target;
        var texture=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
        texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
        texture.Apply();
        RenderTexture.active=previous;
        return texture;
    }
}
