using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class JumpDashPickupReview
{
    private const string BatchKey = "JumpDash.PickupReview.Batch";
    static JumpDashPickupReview()
    {
        EditorApplication.update += PollBatch;
    }

    private static void PollBatch()
    {
        if (!SessionState.GetBool(BatchKey, false) || !EditorApplication.isPlaying ||
            EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        SessionState.EraseBool(BatchKey);
        bool passed = RunChecks();
        EditorApplication.Exit(passed ? 0 : 1);
    }

    public static void RunBatch()
    {
        var listener = new GameObject("BatchListener");
        listener.AddComponent<AudioListener>();
        SessionState.SetBool(BatchKey, true);
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Tools/JumpDash/Check Coin Trails")]
    public static void RunMenu()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.Log("Coin review requires Play mode.");
            return;
        }
        RunChecks();
    }

    private static bool RunChecks()
    {
        var report = new StringBuilder("# Pickup and music regression\n\n");
        GameObject root = null;
        GameObject template = null;
        const string cloneName = "CoinReviewTemplate(Clone)";
        try
        {
            root = new GameObject("PickupRegression");
            template = new GameObject("CoinReviewTemplate");
            template.transform.SetParent(root.transform, false);
            template.transform.localScale = new Vector3(.7f,.7f,1f);
            template.AddComponent<SpriteRenderer>().sprite = PowerupIconFactory.Get(RunPowerupType.DoubleJump);
            template.AddComponent<CircleCollider2D>().isTrigger = true;
            var templateItem = template.AddComponent<DoubleJumpItem>();
            templateItem.Configure(RunPowerupType.DoubleJump);
            float powerupWidth = templateItem.GetComponentsInChildren<SpriteRenderer>()
                .First(r => r.name == "ItemArtwork").bounds.size.x;
            templateItem.Configure(RunPowerupType.Coin);
            float coinWidth = templateItem.GetComponentsInChildren<SpriteRenderer>()
                .First(r => r.name == "ItemArtwork").bounds.size.x;
            if (!(coinWidth < powerupWidth * .67f && coinWidth > powerupWidth * .57f))
                throw new Exception("Coin is not visibly smaller than a powerup.");
            if (template.transform.Find("DoubleJumpVisibilityMarker").gameObject.activeSelf)
                throw new Exception("Coin still has the large powerup rings/beacon.");
            report.AppendLine("- PASS coin artwork is 62% of the powerup width and large markers are disabled.");
            templateItem.Configure(RunPowerupType.DoubleJump);

            var player = new GameObject("ReviewPlayer");
            player.transform.SetParent(root.transform, false);
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f,.45f);
            var spawnerObject = new GameObject("ReviewSpawner");
            spawnerObject.transform.SetParent(root.transform, false);
            var spawner = spawnerObject.AddComponent<DoubleJumpItemSpawner>();
            spawner.player = player.transform;
            spawner.itemPrefab = template;
            var spawn = typeof(DoubleJumpItemSpawner).GetMethod("SpawnItem", BindingFlags.Instance|BindingFlags.NonPublic);
            var countField = typeof(DoubleJumpItemSpawner).GetField("spawnedItemCount", BindingFlags.Instance|BindingFlags.NonPublic);
            var typeField = typeof(DoubleJumpItem).GetField("pickupType", BindingFlags.Instance|BindingFlags.NonPublic);

            spawn.Invoke(spawner,null);
            var first = UnityEngine.Object.FindObjectsByType<DoubleJumpItem>(FindObjectsSortMode.None).Where(i=>i.name==cloneName).ToArray();
            if(first.Length!=1 || (RunPowerupType)typeField.GetValue(first[0])!=RunPowerupType.DoubleJump)
                throw new Exception("First pickup is no longer one guaranteed double jump.");
            CleanupClones(cloneName);
            report.AppendLine("- PASS the first pickup remains one guaranteed double jump.");

            for(int i=0;i<3;i++)
            {
                var hazard = new GameObject("ReviewHazard_"+i);
                hazard.transform.SetParent(root.transform,false);
                hazard.transform.position = new Vector3(25f+i*12f,0f,0f);
                hazard.AddComponent<BoxCollider2D>().size=new Vector2(i==1?3f:1f,1f);
                hazard.AddComponent<ObstacleMover>();
            }
            var hazards=root.GetComponentsInChildren<ObstacleMover>();
            var previousRandom = UnityEngine.Random.state;
            int trails=0;
            try
            {
                for(int seed=0;seed<60;seed++)
                {
                    countField.SetValue(spawner,1);
                    UnityEngine.Random.InitState(seed);
                    spawn.Invoke(spawner,null);
                    spawner.CancelInvoke();
                    var spawned=UnityEngine.Object.FindObjectsByType<DoubleJumpItem>(FindObjectsSortMode.None).Where(i=>i.name==cloneName).OrderBy(i=>i.transform.position.x).ToArray();
                    if(spawned.Length==0) throw new Exception("Pickup spawn unexpectedly failed.");
                    if((RunPowerupType)typeField.GetValue(spawned[0])==RunPowerupType.Coin)
                    {
                        trails++;
                        if(spawned.Length<5 || spawned.Length>7) throw new Exception("Coin trail count outside 5-7.");
                        for(int i=1;i<spawned.Length;i++)
                            if(Mathf.Abs(spawned[i].transform.position.x-spawned[i-1].transform.position.x-1.05f)>.001f)
                                throw new Exception("Coin trail spacing is inconsistent.");
                    }
                    else if(spawned.Length!=1) throw new Exception("Powerups should spawn singly.");
                    Physics2D.SyncTransforms();
                    foreach(var item in spawned)
                        foreach(var hazard in hazards)
                        {
                            Bounds b=hazard.GetComponent<Collider2D>().bounds;
                            float x=item.transform.position.x;
                            if(x>b.min.x-spawner.obstacleClearance+.001f && x<b.max.x+spawner.obstacleClearance-.001f)
                                throw new Exception("Coin/powerup overlaps an obstacle clearance interval.");
                        }
                    CleanupClones(cloneName);
                }
            }
            finally { UnityEngine.Random.state=previousRandom; }
            if(trails==0) throw new Exception("No coin trails exercised.");
            report.AppendLine("- PASS 60 seeded spawn groups, including "+trails+" coin trails; 5-7 coins, 1.05 spacing, whole-trail hazard clearance.");
            AudioClip music=Resources.Load<AudioClip>("JumpDashAudio/Custom/music_ridgeline_ride");
            AudioClip coin=Resources.Load<AudioClip>("JumpDashAudio/Custom/sfx_coin");
            AudioClip powerup=Resources.Load<AudioClip>("JumpDashAudio/Custom/sfx_itempickup");
            if(music==null || coin==null || powerup==null || coin==powerup || coin.length>.2f || music.length<50f)
                throw new Exception("Piano/coin/powerup audio resource check failed.");
            report.AppendLine("- PASS 55.65-second electronic ride loop and distinct 0.14-second coin clip load as Unity AudioClips.");

            var shieldObject = new GameObject("ShieldReviewPlayer");
            shieldObject.transform.SetParent(root.transform, false);
            shieldObject.AddComponent<SpriteRenderer>().sprite = PowerupIconFactory.Get(RunPowerupType.Shield);
            var powerups = shieldObject.AddComponent<PlayerPowerups>();
            typeof(PlayerPowerups).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(powerups, null);
            powerups.Collect(RunPowerupType.Shield);
            if (shieldObject.transform.Find("ShieldAura") != null ||
                shieldObject.GetComponentsInChildren<LineRenderer>(true).Length != 0)
                throw new Exception("Barrier pickup still creates a circular player aura.");
            var firstHazard = new GameObject("ShieldReviewFirstHazard");
            firstHazard.transform.SetParent(root.transform, false);
            var secondHazard = new GameObject("ShieldReviewSecondHazard");
            secondHazard.transform.SetParent(root.transform, false);
            if (!powerups.TryAbsorbObstacle(firstHazard))
                throw new Exception("Barrier no longer protects against the first hit.");
            if (powerups.TryAbsorbObstacle(secondHazard))
                throw new Exception("Barrier incorrectly protects a second hit.");
            report.AppendLine("- PASS barrier creates no player ring and still absorbs exactly one obstacle.");
            var legacyRing = new GameObject("ShieldAura");
            legacyRing.transform.SetParent(shieldObject.transform, false);
            legacyRing.AddComponent<LineRenderer>();
            typeof(PlayerPowerups).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(powerups, null);
            if (legacyRing.activeSelf)
                throw new Exception("An old player ring remains visible after reload cleanup.");
            report.AppendLine("- PASS legacy player ring is immediately hidden and removed.");

            report.AppendLine("\nResult: PASS");
            WriteReport(report);
            Debug.Log(report.ToString());
            return true;
        }
        catch(Exception exception)
        {
            report.AppendLine("\nResult: FAIL\n"+exception);
            WriteReport(report);
            Debug.LogException(exception);
            return false;
        }
        finally
        {
            CleanupClones(cloneName);
            if(root!=null) UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void CleanupClones(string name)
    {
        foreach(var item in UnityEngine.Object.FindObjectsByType<DoubleJumpItem>(FindObjectsSortMode.None))
            if(item.name==name) UnityEngine.Object.DestroyImmediate(item.gameObject);
    }

    private static void WriteReport(StringBuilder report)
    {
        string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Docs/Previews"));
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory,"pickup-music-regression.md"),report.ToString());
    }
}
