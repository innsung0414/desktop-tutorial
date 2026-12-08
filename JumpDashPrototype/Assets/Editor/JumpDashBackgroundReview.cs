using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Regression checks for background coverage, wrap parity, and foothill opacity.</summary>
public static class JumpDashBackgroundReview
{
    [MenuItem("Tools/JumpDash/Check Background Loop")]
    public static void Run()
    {
        var report = new StringBuilder("# Background loop regression\n\n");
        int checks = 0;
        var root = new GameObject("BackgroundRegression") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cameraObject = new GameObject("ReviewCamera");
            cameraObject.transform.SetParent(root.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            var update = typeof(ParallaxStripLooper).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            string[] assets = { "background_sky_daylight", "background_mountains_far_daylight", "background_mountains_mid_daylight", "background_forest_daylight" };
            float[] scales = { 6f, 6f, 6f, 4.2f };
            float[] rates = { 0.04f, 0.13f, 0.29f, 0.52f };
            float[] aspects = { 4f / 3f, 16f / 9f, 21f / 9f, 32f / 9f };
            for (int layer = 0; layer < assets.Length; layer++)
            {
                Sprite sprite = Resources.Load<Sprite>("JumpDashUI/" + assets[layer]);
                if (sprite == null) throw new Exception("Missing background sprite: " + assets[layer]);
                var holder = new GameObject(assets[layer]);
                holder.transform.SetParent(root.transform, false);
                var pool = new Transform[3];
                for (int i = 0; i < pool.Length; i++)
                {
                    var tile = new GameObject("Tile_" + i);
                    tile.transform.SetParent(holder.transform, false);
                    tile.transform.localScale = Vector3.one * scales[layer];
                    tile.AddComponent<SpriteRenderer>().sprite = sprite;
                    pool[i] = tile.transform;
                }
                camera.transform.position = Vector3.zero;
                float width = sprite.bounds.size.x * scales[layer];
                var looper = holder.AddComponent<ParallaxStripLooper>();
                looper.Initialize(camera, pool, width, rates[layer], 0f, 5f, true);
                foreach (float aspect in aspects)
                {
                    camera.aspect = aspect;
                    for (int step = 0; step <= 256; step++)
                    {
                        // Cross every eighth of a tile, plus large jumps and reverse travel.
                        float travel = (step <= 128 ? step : 256 - step) * 0.125f;
                        camera.transform.position = new Vector3(travel * width / rates[layer], 0f, -10f);
                        update.Invoke(looper, null);
                        AssertCoverage(camera, holder, assets[layer]);
                        checks++;
                    }
                    foreach (float position in new[] { 100000f, -100000f, 0f })
                    {
                        camera.transform.position = new Vector3(position, 0f, -10f);
                        update.Invoke(looper, null);
                        AssertCoverage(camera, holder, assets[layer]);
                        checks++;
                    }
                }
                report.AppendLine("- PASS " + assets[layer] + ": 4 aspect ratios, forward/reverse wrap boundaries, +/-100000 world units.");
                UnityEngine.Object.DestroyImmediate(holder);
            }
            CheckDaylightRendering(camera, root.transform, report);
            CheckFoothillAlpha(report);
            report.AppendLine("\nCoverage cases: " + checks + ". Expected: 4160.\nResult: PASS\n");
            WriteReport(report);
            Debug.Log("Background regression PASS: " + checks + " coverage/parity cases, foothill opacity PASS. See Docs/Previews/background-regression.md");
        }
        catch (Exception exception)
        {
            report.AppendLine("\nResult: FAIL\n" + exception);
            WriteReport(report);
            Debug.LogException(exception);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void AssertCoverage(Camera camera, GameObject holder, string layer)
    {
        var renderers = holder.GetComponentsInChildren<SpriteRenderer>()
            .OrderBy(renderer => renderer.bounds.min.x).ToArray();
        float halfWidth = camera.orthographicSize * camera.aspect;
        float left = camera.transform.position.x - halfWidth;
        float right = camera.transform.position.x + halfWidth;
        const float tolerance = 0.02f;
        if (renderers.Length == 0 || renderers[0].bounds.min.x > left + tolerance ||
            renderers[renderers.Length - 1].bounds.max.x < right - tolerance)
            throw new Exception(layer + ": viewport is uncovered at camera X=" + camera.transform.position.x);
        for (int i = 1; i < renderers.Length; i++)
        {
            if (Mathf.Abs(renderers[i].bounds.min.x - renderers[i - 1].bounds.max.x) > tolerance)
                throw new Exception(layer + ": gap/overlap between adjacent tiles.");
            if (Mathf.Sign(renderers[i].transform.localScale.x) == Mathf.Sign(renderers[i - 1].transform.localScale.x))
                throw new Exception(layer + ": mirrored edge parity changed.");
        }
    }

    private static void CheckFoothillAlpha(StringBuilder report)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            string path = Path.Combine(Application.dataPath, "Resources/JumpDashUI/background_mountains_far_daylight.png");
            if (!texture.LoadImage(File.ReadAllBytes(path)))
                throw new Exception("Unable to read filled mountain texture.");
            Color32[] pixels = texture.GetPixels32();
            int count = 0;
            // All columns from 60% of the image height down to its lower inner edge
            // must be opaque landscape. The upper skyline remains transparent.
            for (int y = 3; y < texture.height * 0.4f; y++)
                for (int x = 0; x < texture.width; x++)
                {
                    if (pixels[y * texture.width + x].a < 240)
                        throw new Exception("Transparent hole in mountain foothills at " + x + "," + y);
                    count++;
                }
            report.AppendLine("- PASS mountain foothill alpha >= 240 across " + count + " pixels below the ridge.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }


    private static void CheckDaylightRendering(Camera camera, Transform root, StringBuilder report)
    {
        Type setup = typeof(JumpDashParallaxSetup);
        var specs = (Array)setup.GetField("Layers", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var create = setup.GetMethod("CreateLayer", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (object spec in specs)
        {
            string resource = (string)spec.GetType().GetField("resourceName").GetValue(spec);
            Sprite sprite = Resources.Load<Sprite>("JumpDashUI/" + resource);
            if (sprite == null) throw new Exception("Missing daylight asset: " + resource);
            create.Invoke(null, new object[] { root, camera, spec, sprite });
        }
        foreach (Transform child in root.GetComponentsInChildren<Transform>())
            if (child.name.Contains("DepthOutline") || child.name.Contains("DesaturationVeil") ||
                child.name.Contains("DistantMountainHaze"))
                throw new Exception("Duplicate background silhouette/overlay found.");
        foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>())
            if (renderer.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off || renderer.receiveShadows)
                throw new Exception("Background renderer can cast/receive a projected shadow.");
        report.AppendLine("- PASS actual daylight layer factory: no enlarged outline, duplicate tint veil or projected shadows.");

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            texture.LoadImage(File.ReadAllBytes(Path.Combine(Application.dataPath,
                "Resources/JumpDashUI/background_sky_daylight.png")));
            foreach (Color32 pixel in texture.GetPixels32())
                if (pixel.a != 255) throw new Exception("Daytime sky is not fully opaque.");
            report.AppendLine("- PASS daytime sky is fully opaque; sky/forest visual content reviewed separately.");
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }

    private static void WriteReport(StringBuilder report)
    {
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/Previews"));
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "background-regression.md"), report.ToString());
    }
}
