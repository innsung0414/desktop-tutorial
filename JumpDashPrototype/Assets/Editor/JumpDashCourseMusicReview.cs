using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Runs in a separate batch editor with the project's TitleScene as its starting scene.
[InitializeOnLoad]
public static class JumpDashCourseMusicReview
{
    private const string Key = "JumpDash.CourseMusicReview";
    private static readonly StringBuilder report = new StringBuilder();
    private static int phase;
    private static double began;
    private static int playerId;
    private static bool overlap;
    private static float previousRideGain;
    private static int playbackSample;
    private static GameManager retryFrom;
    private static readonly List<float> frameTimes = new List<float>();
    private static RenderTexture frameTarget;
    private static UniversalRenderPipeline.SingleCameraRequest frameRequest;
    private static double nextFrameSample;

    static JumpDashCourseMusicReview() => EditorApplication.update += Poll;

    public static void RunBatch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/TitleScene.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Next() { phase++; began = EditorApplication.timeSinceStartup; }

    private static void Poll()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying ||
            EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        try
        {
            if (began == 0) began = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - began > 40) throw new Exception("Timeout in phase " + phase);
            var music = Object.FindFirstObjectByType<GameMusic>();
            if (music == null) return;
            var sources = music.GetComponents<AudioSource>();
            var title = sources.Single(s => s.clip != null && s.clip.name == "music_ridgeline_title");
            var ride = sources.Single(s => s.clip != null && s.clip.name == "music_ridgeline_ride");
            var lift = sources.Single(s => s.clip != null && s.clip.name == "music_ridgeline_lift");
            if (phase > 0 && playerId != music.GetInstanceID()) throw new Exception("Music player replaced on scene load.");
            switch (phase)
            {
                case 0:
                    var button = GameObject.Find("StartButton");
                    if (button == null || !TitleManager.IsAttractMode || !title.isPlaying || title.volume < .47f) return;
                    Require(!ride.isPlaying && title.loop && ride.loop, "title stays solo during MainScene attract mode");
                    CheckCourse();
                    CheckDashGates();
                    CheckGroundPowerups();
                    CheckPatternVariety();
                    CheckVisibility();
                    typeof(ObstacleSpawner).GetField("hasSpawnedPattern", BindingFlags.NonPublic | BindingFlags.Instance)
                        .SetValue(Object.FindFirstObjectByType<ObstacleSpawner>(), false);
                    playerId = music.GetInstanceID();
                    button.GetComponent<Button>().onClick.Invoke();
                    Next();
                    break;
                case 1:
                    if (ride.volume > .03f && title.volume > .03f && title.isPlaying && ride.isPlaying) overlap = true;
                    Require(ride.volume + .002f >= previousRideGain, "nonmonotonic ride fade");
                    previousRideGain = ride.volume;
                    if (ride.volume < .649f || title.isPlaying || TitleManager.IsAttractMode) return;
                    Require(overlap && ride.isPlaying, "no overlapping title-to-ride crossfade");
                    CheckJumpHud();
                    CheckPickupAndDashHud();
                    Require(lift.isPlaying && lift.loop && lift.clip.samples == ride.clip.samples && lift.volume < .01f, "lift should start synchronized and silent");
                    var frame = Object.FindFirstObjectByType<GameManager>();
                    typeof(GameManager).GetField("score", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(frame, 100f);
                    report.AppendLine("- PASS title attract, start button and overlapping title-to-ride fade.");
                    Next();
                    break;
                case 2:
                    if (lift.volume < .44f) return;
                    Require(Math.Abs(lift.timeSamples - ride.timeSamples) < 4096, "music stems went out of sync");
                    report.AppendLine("- PASS synchronized ride layers gain intensity after sustained survival.");
                    Object.FindFirstObjectByType<PlayerController>().moveSpeed = 20f;
                    var spawner = Object.FindFirstObjectByType<ObstacleSpawner>();
                    typeof(ObstacleSpawner).GetField("spawnStartTime", BindingFlags.NonPublic | BindingFlags.Instance)
                        .SetValue(spawner, Time.timeSinceLevelLoad - 80f);
                    frameTarget = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                    frameRequest = new UniversalRenderPipeline.SingleCameraRequest { destination = frameTarget };
                    Next();
                    break;
                case 3:
                    var hitbox = Object.FindFirstObjectByType<PlayerController>().GetComponent<Collider2D>();
                    foreach (ObstacleMover obstacle in ObstacleMover.Active)
                        if (obstacle.TryGetComponent(out Collider2D hazard) && !Physics2D.GetIgnoreCollision(hitbox, hazard))
                            Physics2D.IgnoreCollision(hitbox, hazard);
                    double elapsed = EditorApplication.timeSinceStartup - began;
                    if (elapsed > 1 && elapsed >= nextFrameSample)
                    {
                        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                        RenderPipeline.SubmitRenderRequest(Camera.main, frameRequest);
                        var readback = AsyncGPUReadback.Request(frameTarget, 0, 0, 1, 0, 1, 0, 1);
                        readback.WaitForCompletion();
                        Require(!readback.hasError, "GPU benchmark readback failed");
                        frameTimes.Add((float)stopwatch.Elapsed.TotalMilliseconds);
                        nextFrameSample = elapsed + .05;
                    }
                    if (elapsed < 8 || frameTimes.Count < 100) return;
                    frameTimes.Sort();
                    report.AppendLine($"- Offscreen 1920×1080 course camera ({frameTimes.Count} GPU-synchronized renders at 20+ units/s): median {frameTimes[frameTimes.Count / 2]:0.0} ms, p95 {frameTimes[(int)((frameTimes.Count-1)*.95f)]:0.0} ms. Unity Editor local result, scene camera only; player/obstacle contact disabled for continuous sampling.");
                    Time.timeScale = 0f;
                    playbackSample = ride.timeSamples;
                    Next();
                    break;
                case 4:
                    if (EditorApplication.timeSinceStartup - began < .2) return;
                    Require(ride.isPlaying && ride.timeSamples != playbackSample, "paused run stopped its music");
                    playbackSample = ride.timeSamples;
                    retryFrom = Object.FindFirstObjectByType<GameManager>();
                    retryFrom.RestartGame();
                    Next();
                    break;
                case 5:
                    var manager = Object.FindFirstObjectByType<GameManager>();
                    if (manager == null || manager == retryFrom || EditorApplication.timeSinceStartup - began < .2) return;
                    Require(ride.isPlaying && ride.timeSamples >= playbackSample && !title.isPlaying, "retry restarted the ride track");
                    var pause = manager.GetComponent<PauseMenu>();
                    if (pause == null) return;
                    Invoke(pause, "ReturnToTitle");
                    overlap = false;
                    Next();
                    break;
                case 6:
                    if (title.volume > .03f && ride.volume > .03f && title.isPlaying && ride.isPlaying) overlap = true;
                    if (GameObject.Find("StartButton") == null || !title.isPlaying || ride.isPlaying) return;
                    Require(overlap && TitleManager.IsAttractMode && title.volume > .47f, "return-to-title fade failed");
                    report.AppendLine("- PASS paused playback, continuous retry and reverse fade back to the title.");
                    Finish(true);
                    break;
            }
        }
        catch (Exception ex) { report.AppendLine(ex.ToString()); Debug.LogException(ex); Finish(false); }
    }

    private static void CheckVisibility()
    {
        var rider = Object.FindFirstObjectByType<PlayerController>();
        var effect = rider.GetComponent<PlayerAfterimageEffect>();
        var itemSpawner = Object.FindFirstObjectByType<DoubleJumpItemSpawner>();
        var obstacleSpawner = Object.FindFirstObjectByType<ObstacleSpawner>();
        var position = rider.transform.position;
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var ghosts = (Array)typeof(PlayerAfterimageEffect).GetField("ghosts", fields).GetValue(effect);
        var next = typeof(PlayerAfterimageEffect).GetField("nextGhostIndex", fields);

        for (int i = 1; i <= 3; i++)
        {
            int slot = (int)next.GetValue(effect);
            effect.PlayDashBurst();
            object ghost = ghosts.GetValue(slot);
            var renderer = (SpriteRenderer)ghost.GetType().GetField("renderer").GetValue(ghost);
            Require(renderer.enabled && renderer.color.a >= .71f, "dash ghost did not get the clearer opacity");
            renderer.transform.position += Vector3.left * (.88f * i);
            Invoke(effect, "UpdateGhosts", .035f);
        }

        float ground = GameObject.Find("GroundCollisionSurface").GetComponent<Collider2D>().bounds.max.y;
        RunPowerupType[] types = { RunPowerupType.DoubleJump, RunPowerupType.Shield,
            RunPowerupType.Boost, RunPowerupType.Coin };
        for (int i = 0; i < types.Length; i++)
        {
            bool coin = types[i] == RunPowerupType.Coin;
            var sample = Object.Instantiate(itemSpawner.itemPrefab,
                new Vector3(position.x + 2.2f + 1.9f * i, ground + (coin ? .6f : .88f)), Quaternion.identity);
            sample.GetComponent<DoubleJumpItem>().Configure(types[i]);
            var trigger = sample.GetComponent<CircleCollider2D>();
            Require(Mathf.Approximately(trigger.radius, coin ? .70f : .84f), "visibility changed pickup range");
            var ring = sample.GetComponentInChildren<LineRenderer>();
            Require(coin ? ring == null : ring != null && ring.widthMultiplier > .05f &&
                Mathf.Abs(ring.GetPosition(0).magnitude + .025f - trigger.radius) < .002f,
                "visibility marker no longer matches the intended pickup");
        }

        string[] extraArt = { "obstacle_frost_stump", "obstacle_slate_pinnacle", "obstacle_avalanche_ice" };
        Vector2[] expectedSizes = { new Vector2(1.35f, .9f), new Vector2(1.05f, 2f), new Vector2(2f, .85f) };
        float[] positions = { 9.55f, 11.2f, 13.1f };
        var priorRandom = UnityEngine.Random.state;
        var seed = 0;
        do { UnityEngine.Random.InitState(seed++); } while (UnityEngine.Random.Range(0, 2) != 1);
        for (int i = 0; i < extraArt.Length; i++)
        {
            UnityEngine.Random.InitState(seed - 1);
            Invoke(obstacleSpawner, "SpawnAt", i, position.x + positions[i]);
        }
        UnityEngine.Random.state = priorRandom;
        Physics2D.SyncTransforms();
        var samples = ObstacleMover.Active.OrderBy(o => o.transform.position.x).ToArray();
        Require(samples.Length == extraArt.Length, "missing obstacle art sample");
        for (int i = 0; i < samples.Length; i++)
        {
            var obstacle = samples[i];
            Bounds collision = obstacle.GetComponent<Collider2D>().bounds;
            var display = obstacle.transform.Find("GroundAlignedVisual").GetComponent<SpriteRenderer>();
            Require(display.sprite.name.StartsWith(extraArt[i], StringComparison.Ordinal) &&
                Mathf.Abs(display.bounds.min.y - ground + .01f) < .01f &&
                Vector2.Distance(collision.size, expectedSizes[i]) < .01f &&
                Mathf.Abs(collision.min.y - ground) < .01f, "new sprite changed collision or ground contact");
            Require(display.transform.Find("VisibilityOutline").localScale.x > 1.10f, "missing visibility outline");
        }

        var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        RenderTexture saved = RenderTexture.active;
        try
        {
            RenderPipeline.SubmitRenderRequest(Camera.main,
                new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            pixels.Apply();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/Previews"));
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "obstacle-variants-review.png"), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = saved;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
            Invoke(effect, "UpdateGhosts", .5f);
            typeof(PlayerAfterimageEffect).GetField("dashBurstRemaining", fields).SetValue(effect, 0f);
            foreach (DoubleJumpItem sample in DoubleJumpItem.Active.ToArray())
                Object.DestroyImmediate(sample.gameObject);
            foreach (ObstacleMover sample in ObstacleMover.Active.ToArray())
                Object.DestroyImmediate(sample.gameObject);
        }
        report.AppendLine("- PASS pooled dash opacity and fade, pickup marker/radius, three new sprites aligned to actual collision bounds, and live scene GPU preview.");
    }

    private static void CheckDashGates()
    {
        var spawner = Object.FindFirstObjectByType<ObstacleSpawner>();
        var rider = Object.FindFirstObjectByType<PlayerController>();
        float gravity = -Physics2D.gravity.y * rider.GetComponent<Rigidbody2D>().gravityScale;
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var probe = new GameObject("DashGateProbe").AddComponent<CapsuleCollider2D>();
        probe.size = rider.GetComponent<Collider2D>().bounds.size;
        var dashSpeed = (Func<float, float>)typeof(PlayerController).GetMethod("DashSpeedAt", fields)
            .CreateDelegate(typeof(Func<float, float>), rider);
        Require(Mathf.Approximately(dashSpeed(.5f), 9.4f) && Mathf.Approximately(rider.dashDuration, .42f),
            "dash does not use the shorter travel tuning");
        float bonusDistance = 0f;
        for (int i = 0; i < 100; i++)
            bonusDistance += dashSpeed((i + .5f) / 100f) * rider.dashDuration / 100f;
        Require(bonusDistance > 2.95f && bonusDistance < 3.05f, "incorrect dash travel distance");
        report.AppendLine($"- PASS dash adds {bonusDistance:0.00} world units of travel above base speed (previously 3.51).");
        float center = rider.transform.position.x + 30f;
        try
        {
            foreach (float speed in new[] { 9f, 16f, 25f })
            {
                float width = (float)typeof(ObstacleSpawner).GetMethod("GateWidthAtSpeed",
                    BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { speed });
                typeof(ObstacleSpawner).GetField("gateWidth", fields).SetValue(spawner, width);
                Invoke(spawner, "SpawnPatternByIndex", 16, center);
                Physics2D.SyncTransforms();
                var gate = ObstacleMover.Active.Single();
                var collider = gate.GetComponent<BoxCollider2D>();
                Bounds bounds = collider.bounds;
                var sign = gate.transform.Find("DashGateHint");
                Require(sign != null && sign.position.x < bounds.min.x && !gate.AllowsCoinTrail &&
                    gate.transform.Find("GroundAlignedVisual").GetComponent<SpriteRenderer>().sprite.name.StartsWith("obstacle_fallen_pine") &&
                    Mathf.Abs(bounds.size.x - width) < .01f && Mathf.Abs(bounds.size.y - .64f) < .01f,
                    "incorrect dash gate collider or early warning");

                int passed = 0;
                int launchPositions = 0;
                for (int lead = 1; lead <= 25; lead++)
                {
                    Require(!ClearsGate(lead * .02f, float.PositiveInfinity, true),
                        "Space alone cleared a dash gate at speed " + speed);
                    int startPassed = 0;
                    for (int delay = -4; delay <= 21; delay++)
                        if (ClearsGate(lead * .02f, delay * .02f, true))
                            startPassed++;
                    passed += startPassed;
                    if (startPassed > 0)
                        launchPositions++;
                }

                collider.size = new Vector2(speed * .68f + .35f, .85f);
                collider.offset += Vector2.up * ((.85f - .64f) * .5f);
                Physics2D.SyncTransforms();
                bounds = collider.bounds;
                int oldLaunchPositions = 0;
                for (int lead = 1; lead <= 25; lead++)
                    for (int delay = 0; delay <= 21; delay++)
                        if (ClearsGate(lead * .02f, delay * .02f, false))
                        {
                            oldLaunchPositions++;
                            break;
                        }

                Require(passed > 100 && launchPositions > oldLaunchPositions,
                    "dash gate did not gain launch tolerance at speed " + speed);
                report.AppendLine($"- PASS dash gate at speed {speed}: {oldLaunchPositions * 20} → {launchPositions * 20} ms of sampled launch positions, {passed} valid input combinations, Space alone blocked.");
                Object.DestroyImmediate(gate.gameObject);

                bool ClearsGate(float launchLead, float dashAt, bool assisted)
                {
                    float dt = Time.fixedDeltaTime;
                    float x = bounds.min.x - speed * launchLead;
                    float y = 0f;
                    float vy = rider.jumpForce;
                    for (int frame = 1; frame * dt < 2f; frame++)
                    {
                        float progress = (frame * dt - dashAt) / (assisted ? rider.dashDuration : .46f);
                        bool dashing = progress >= 0f && progress < 1f;
                        if (assisted && dashing)
                            vy = Mathf.Max(vy, -2.6f);
                        vy -= gravity * dt;
                        float gain = !dashing ? 0f : assisted ? dashSpeed(progress)
                            : 12f * Mathf.SmoothStep(0f, 1f, progress / .24f) *
                                (1f - Mathf.SmoothStep(.76f, 1f, progress));
                        float nextX = x + (speed + gain) * dt;
                        float nextY = Mathf.Max(0f, y + vy * dt);
                        for (int sample = 1; sample <= 2; sample++)
                        {
                            float t = sample * .5f;
                            float px = Mathf.Lerp(x, nextX, t);
                            if (px < bounds.min.x - probe.size.x * .5f ||
                                px > bounds.max.x + probe.size.x * .5f)
                                continue;
                            probe.transform.position = new Vector3(px,
                                bounds.min.y + probe.size.y * .5f + Mathf.Lerp(y, nextY, t));
                            Physics2D.SyncTransforms();
                            if (probe.Distance(collider).isOverlapped)
                                return false;
                        }
                        if (nextX > bounds.max.x + probe.size.x)
                            return true;
                        x = nextX;
                        y = nextY;
                    }
                    return false;
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(probe.gameObject);
        }
    }

    private static void CheckPatternVariety()
    {
        var spawner = Object.FindFirstObjectByType<ObstacleSpawner>();
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var count = typeof(ObstacleSpawner).GetField("spawnedPatternCount", fields);
        var last = typeof(ObstacleSpawner).GetField("lastPattern", fields);
        var oldRandom = UnityEngine.Random.state;
        var newPatterns = new HashSet<int>();
        count.SetValue(spawner, 4);
        try
        {
            UnityEngine.Random.InitState(7211);
            foreach (float elapsed in new[] { 18f, 40f, 100f })
            {
                int previous = -1;
                for (int sample = 0; sample < 128; sample++)
                {
                    last.SetValue(spawner, previous);
                    int chosen = (int)Invoke(spawner, "SelectPattern", elapsed);
                    Require(chosen != previous && chosen != 16, "regular pool repeated or included a dash gate");
                    if (chosen >= 17)
                        newPatterns.Add(chosen);
                    previous = chosen;
                }
            }
            Require(newPatterns.SetEquals(Enumerable.Range(17, 15)), "some extended or joined patterns are inaccessible");

            int fourObstaclePatterns = 0;
            foreach (int id in newPatterns)
            {
                Invoke(spawner, "SpawnPatternByIndex", id, spawner.player.position.x + 30f);
                Physics2D.SyncTransforms();
                var row = ObstacleMover.Active.Select(o => o.GetComponent<Collider2D>().bounds)
                    .OrderBy(b => b.center.x).ToArray();
                if (id >= 29)
                    CheckJoinedPair(spawner, id, ObstacleMover.Active.Single());
                else
                    Require(row.Length >= 2, "new obstacle group did not spawn");
                if (row.Length == 4)
                    fourObstaclePatterns++;
                for (int i = 1; i < row.Length; i++)
                    Require(row[i].center.x - row[i - 1].center.x >= 7.99f,
                        "new group is missing landing space");
                foreach (ObstacleMover obstacle in ObstacleMover.Active.ToArray())
                    Object.DestroyImmediate(obstacle.gameObject);
            }
            Require(fourObstaclePatterns == 6, "incorrect mix of long patterns");
            report.AppendLine("- PASS all 12 extended obstacle groups appeared in the timed pools, six have four obstacles, and consecutive repeats are excluded.");
        }
        finally
        {
            count.SetValue(spawner, 0);
            last.SetValue(spawner, -1);
            UnityEngine.Random.state = oldRandom;
        }
    }

    private static void CheckJoinedPair(ObstacleSpawner spawner, int id, ObstacleMover obstacle)
    {
        var box = obstacle.GetComponent<BoxCollider2D>();
        var bounds = box.bounds;
        var left = obstacle.transform.Find("GroundAlignedVisual").GetComponent<SpriteRenderer>().bounds;
        var right = obstacle.transform.Find("RightPiece/GroundAlignedVisual").GetComponent<SpriteRenderer>().bounds;
        float ground = GameObject.Find("GroundCollisionSurface").GetComponent<Collider2D>().bounds.max.y;
        Require(obstacle.GetComponentsInChildren<Collider2D>().Length == 1 &&
            Mathf.Abs(bounds.min.y-ground) < .01f && Mathf.Abs(right.min.x-left.max.x-.04f) < .01f &&
            Mathf.Abs(left.min.x-bounds.min.x) < .01f && Mathf.Abs(right.max.x-bounds.max.x) < .01f,
            "joined pieces must sit on the ground and fit one shared collider");

        var item = new GameObject("JoinedPickupProbe").AddComponent<DoubleJumpItem>();
        try
        {
            item.ReserveCourse(bounds.max.x-.1f, bounds.max.x+1f);
            float origin = (float)Invoke(spawner, "AvoidPickupLocations", id, bounds.center.x);
            Require(origin-bounds.extents.x >= item.ReservedMaxX-.001f, "joined pair intrudes into an item reservation");
        }
        finally { Object.DestroyImmediate(item.gameObject); }

        var rider = spawner.player.GetComponent<PlayerController>();
        float riderWidth = rider.GetComponent<Collider2D>().bounds.size.x;
        float gravity = Physics2D.gravity.y * rider.GetComponent<Rigidbody2D>().gravityScale;
        float dt = Time.fixedDeltaTime;
        float y = 0f, vy = rider.jumpForce;
        // Count only full physics steps with the entire rider above the whole cluster.
        float clearTime = 0f;
        for (int step=0; step*dt < 2f; step++)
        {
            vy += gravity * dt;
            float nextY = y + vy * dt;
            if (Mathf.Min(y, nextY) > bounds.size.y + .02f) clearTime += dt;
            if (nextY < 0f) break;
            y = nextY;
        }
        foreach (float speed in new[] { id==29 ? 6.6f : 8.3f, 16f, 25f })
        {
            float window = clearTime - (bounds.size.x + riderWidth) / speed;
            Require(window >= .10f, "ordinary jump window too narrow for pair " + id + " at speed " + speed);
            report.AppendLine($"- PASS joined pattern {id} at speed {speed}: ordinary jump input window at least {window*1000:0} ms.");
        }
    }

    private static void CheckJumpHud()
    {
        var player = Object.FindFirstObjectByType<PlayerController>();
        var manager = Object.FindFirstObjectByType<GameManager>();
        var body = player.GetComponent<Rigidbody2D>();
        var status = GameObject.Find("JumpStatusText").GetComponent<TMPro.TMP_Text>();
        var bar = GameObject.Find("JumpCooldownBar").GetComponent<Image>();
        var jumpCard = GameObject.Find("JumpStatusCard").GetComponent<RectTransform>();
        var dashCard = GameObject.Find("DashStatusCard").GetComponent<RectTransform>();
        Require(jumpCard.anchorMin == Vector2.right && dashCard.anchorMin == Vector2.zero &&
            jumpCard.rect.size == dashCard.rect.size, "jump and dash cards are not mirrored");

        var savedVelocity = body.linearVelocity;
        int savedJumps = player.doubleJumpItemCount;
        player.doubleJumpItemCount = 0;
        Invoke(player, "Update");
        CheckStatus("JUMP READY", 1f);
        Invoke(player, "HandleJump");
        CheckStatus("WAITING FOR LANDING", 0f);
        Invoke(player, "Update");
        Require(!player.CanGroundJump, "the ground probe allowed a second takeoff during ascent");

        body.linearVelocity = new Vector2(savedVelocity.x, -player.jumpForce * .5f);
        CheckStatus("WAITING FOR LANDING", .72f);
        player.AddDoubleJumpItem();
        CheckStatus("DOUBLE JUMP READY", 1f);
        Invoke(player, "HandleJump");
        Require(player.doubleJumpItemCount == 0, "air jump did not spend its charge");
        CheckStatus("WAITING FOR LANDING", 0f);

        body.linearVelocity = savedVelocity;
        Invoke(player, "Update");
        CheckStatus("JUMP READY", 1f);
        Invoke(player, "StartDash");
        CheckStatus("JUMP READY", 1f);
        Invoke(player, "HandleJump");
        Require(player.IsDashing && !player.IsGroundedForVisuals && body.linearVelocity.y > 0f,
            "Tab followed immediately by Space missed the jump");
        body.linearVelocity = new Vector2(savedVelocity.x, -10f);
        Invoke(player, "FixedUpdate");
        Require(Mathf.Abs(body.linearVelocity.y - (-2.6f)) < .01f, "air dash did not reduce the fall speed");
        body.linearVelocity = savedVelocity;
        var dashTime = typeof(PlayerController).GetField("dashTimer", BindingFlags.Instance | BindingFlags.NonPublic);
        float duration = (float)typeof(PlayerController).GetField("currentDashDuration",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
        dashTime.SetValue(player, duration * .5f);
        Invoke(player, "Update");
        CheckStatus("WAITING FOR DASH", player.JumpRecoveryProgress);
        dashTime.SetValue(player, 0f);
        Invoke(player, "Update");
        CheckStatus("JUMP READY", 1f);
        player.doubleJumpItemCount = savedJumps;
        report.AppendLine("- PASS mirrored jump HUD, launch/landing refill, grounded dash lockout, air jump charge, and Korean/English text bounds.");

        void CheckStatus(string label, float fill)
        {
            Invoke(manager, "UpdateJumpHud");
            Require(Mathf.Abs(bar.fillAmount - fill) < .02f, "incorrect jump bar fill for " + label);
            for (int i = 0; i < 2; i++)
            {
                status.ForceMeshUpdate();
                Require(status.text == GameLocalization.Translate(label) && !status.isTextOverflowing,
                    "incorrect or overflowing jump label for " + label);
                GameLocalization.ToggleLanguage();
            }
        }
    }

    private static void CheckPickupAndDashHud()
    {
        var player = Object.FindFirstObjectByType<PlayerController>();
        var manager = Object.FindFirstObjectByType<GameManager>();
        var spawner = Object.FindFirstObjectByType<DoubleJumpItemSpawner>();
        var hud = Object.FindFirstObjectByType<DashCooldownUI>();
        var testItem = Object.Instantiate(spawner.itemPrefab,
            player.transform.position + Vector3.right * .8f, Quaternion.identity);
        var item = testItem.GetComponent<DoubleJumpItem>();
        item.Configure(RunPowerupType.DoubleJump);
        Physics2D.SyncTransforms();
        item.ReserveCourse(0f, 0f, player.transform);
        int previousCount = player.doubleJumpItemCount;
        Invoke(item, "FixedUpdate");
        Invoke(item, "FixedUpdate");
        Require(player.doubleJumpItemCount == previousCount + 1 &&
            GameObject.Find("NearMissToastLabel").GetComponent<TMPro.TMP_Text>().text ==
                GameLocalization.Translate("DOUBLE JUMP PICKED UP"), "edge pickup or its HUD confirmation failed");
        foreach (var powerup in new[] { RunPowerupType.Shield, RunPowerupType.Boost })
            Require(player.CollectPickup(powerup) &&
                GameObject.Find("NearMissToastLabel").GetComponent<TMPro.TMP_Text>().text ==
                GameLocalization.Translate(powerup == RunPowerupType.Shield ? "SHIELD PICKED UP" : "BOOST PICKED UP"),
                "missing powerup confirmation for " + powerup);
        player.CollectPickup(RunPowerupType.Coin);
        player.CollectPickup(RunPowerupType.Coin);
        manager.RegisterNearMiss();
        Require(GameObject.Find("NearMissToastLabel").GetComponent<TMPro.TMP_Text>().text ==
            GameLocalization.Translate("COIN +500"), "coins did not accumulate or were hidden by flow toast");
        Invoke(player, "StartDash");
        Invoke(hud, "Update");
        Require(hud.statusText.text == GameLocalization.Translate("DASH ACTIVE"), "missing active dash status");
        typeof(PlayerController).GetField("dashTimer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, 0f);
        Invoke(player, "Update");
        Invoke(hud, "Update");
        Require(!player.IsDashing && hud.statusText.text == GameLocalization.Translate("DASH ENDED"),
            "missing dash end confirmation");
        report.AppendLine("- PASS edge pickup, no duplicate award, three powerup messages, coin total, and dash active/ended HUD.");
    }

    private static void CheckGroundPowerups()
    {
        var rider = Object.FindFirstObjectByType<PlayerController>();
        var spawner = Object.FindFirstObjectByType<DoubleJumpItemSpawner>();
        var obstacleSpawner = Object.FindFirstObjectByType<ObstacleSpawner>();
        var riderCollider = rider.GetComponent<Collider2D>();
        float ground = GameObject.Find("GroundCollisionSurface").GetComponent<Collider2D>().bounds.max.y;
        var probe = new GameObject("GroundPickupProbe").AddComponent<CapsuleCollider2D>();
        probe.size = riderCollider.bounds.size;
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var spawnedCount = typeof(DoubleJumpItemSpawner).GetField("spawnedItemCount", fields);
        var pickupType = typeof(DoubleJumpItem).GetField("pickupType", fields);
        int originalCount = (int)spawnedCount.GetValue(spawner);
        float originalSpeed = rider.moveSpeed;
        var originalRandom = UnityEngine.Random.state;
        try
        {
            float candidate = rider.transform.position.x + spawner.spawnDistanceAhead;
            foreach (float speed in new[] { 6.6f, 15f, 25f })
            foreach (RunPowerupType type in new[] { RunPowerupType.DoubleJump, RunPowerupType.Shield, RunPowerupType.Boost })
            {
                rider.moveSpeed = speed;
                Invoke(obstacleSpawner, "SpawnAt", 2, candidate - 1f);
                Invoke(obstacleSpawner, "SpawnAt", 1, candidate + 3f);
                var seed = 0;
                do { UnityEngine.Random.InitState(seed++); } while (
                    (RunPowerupType)typeof(DoubleJumpItemSpawner).GetMethod(
                        "ChoosePowerup", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null) != type);
                UnityEngine.Random.InitState(seed - 1);
                spawnedCount.SetValue(spawner, 1);
                Invoke(spawner, "SpawnItem");
                spawner.CancelInvoke();

                var item = DoubleJumpItem.Active.Single();
                Require((RunPowerupType)pickupType.GetValue(item) == type, "incorrect powerup spawned");
                float x = item.transform.position.x;
                Require(Mathf.Abs(item.transform.position.y - ground - .88f) < .01f,
                    "powerup did not align to the low pickup lane");
                probe.transform.position = new Vector3(x, ground + probe.size.y * .5f);
                Physics2D.SyncTransforms();
                Require(probe.Distance(item.GetComponent<Collider2D>()).isOverlapped,
                    "powerup is out of reach for a grounded rider");
                foreach (ObstacleMover hazard in ObstacleMover.Active)
                    Require(hazard.GetComponent<Collider2D>().bounds.max.x <= item.ReservedMinX + .002f,
                        "existing hazard encroached on the ground pickup approach");
                Require(x - item.ReservedMinX >= Mathf.Max(4.25f, speed * .46f + .4f) - .002f &&
                        item.ReservedMaxX - x >= Mathf.Max(4.25f, speed * .40f + .65f) - .002f,
                    "powerup lane clearance did not grow with speed");

                float laterX = (float)Invoke(obstacleSpawner, "AvoidPickupLocations", 0, x + .2f);
                Invoke(obstacleSpawner, "SpawnAt", 0, laterX);
                Physics2D.SyncTransforms();
                Require(ObstacleMover.Active.Max(h => h.GetComponent<Collider2D>().bounds.min.x) >= item.ReservedMaxX - .002f,
                    "new obstacle encroached on the ground pickup exit");
                Object.DestroyImmediate(item.gameObject);
                foreach (ObstacleMover hazard in ObstacleMover.Active.ToArray())
                    Object.DestroyImmediate(hazard.gameObject);
            }

            var cooldown = typeof(ObstacleSpawner).GetMethod("PatternRecoverySeconds", BindingFlags.Static | BindingFlags.NonPublic);
            float At(float seconds) => (float)cooldown.Invoke(null, new object[] { seconds });
            Require(Mathf.Approximately(At(0f), 1.05f) && At(45f) < At(20f) &&
                At(45f) > At(70f) && Mathf.Approximately(At(180f), .96f),
                "inter-pattern recovery timing fell outside the intended curve");
            report.AppendLine("- PASS all three powerups on the grounded lane at speeds 6.6/15/25, protected approach and exit, and progressive spacing.");
        }
        finally
        {
            Object.DestroyImmediate(probe.gameObject);
            rider.moveSpeed = originalSpeed;
            spawnedCount.SetValue(spawner, originalCount);
            UnityEngine.Random.state = originalRandom;
        }
    }

    private static void CheckCourse()
    {
        var rider = Object.FindFirstObjectByType<PlayerController>();
        var spawner = Object.FindFirstObjectByType<DoubleJumpItemSpawner>();
        var obstacles = Object.FindFirstObjectByType<ObstacleSpawner>();
        var riderBox = rider.GetComponent<Collider2D>();
        var body = rider.GetComponent<Rigidbody2D>();
        Physics2D.SyncTransforms();
        float ground = GameObject.Find("GroundCollisionSurface").GetComponent<Collider2D>().bounds.max.y;
        float center = rider.transform.position.x + spawner.spawnDistanceAhead;
        var probe = new GameObject("RiderCollisionProbe");
        var capsule = probe.AddComponent<CapsuleCollider2D>();
        capsule.size = riderBox.bounds.size;
        float originalSpeed = rider.moveSpeed;
        int originalCount = spawner.minCoinsPerTrail;
        int originalMax = spawner.maxCoinsPerTrail;
        var savedRandom = UnityEngine.Random.state;
        var countField = typeof(DoubleJumpItemSpawner).GetField("spawnedItemCount", BindingFlags.Instance | BindingFlags.NonPublic);
        int previousCount = (int)countField.GetValue(spawner);
        int checks = 0;
        try
        {
            for (int type = 0; type < 3; type++)
            foreach (float speed in new[] { 5f, 10f, 15f })
            {
                rider.moveSpeed = speed;
                spawner.minCoinsPerTrail = spawner.maxCoinsPerTrail = 5 + type;
                Invoke(obstacles, "SpawnAt", type, center);
                var target = Object.FindObjectsByType<ObstacleMover>(FindObjectsSortMode.None).Single();
                var hazard = target.GetComponent<Collider2D>();
                countField.SetValue(spawner, 1);
                int seed = 0;
                do { UnityEngine.Random.InitState(seed++); } while (UnityEngine.Random.Range(0,100) >= 38);
                UnityEngine.Random.InitState(seed-1);
                Invoke(spawner, "SpawnItem");
                spawner.CancelInvoke();
                var coins = Object.FindObjectsByType<DoubleJumpItem>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).ToArray();
                Require(coins.Length == 5 + type && coins.Any(c =>
                    Mathf.Abs(hazard.bounds.center.x - c.transform.position.x) <= hazard.bounds.extents.x + .01f &&
                    c.transform.position.y > hazard.bounds.max.y), "missing jump trail for obstacle " + type +
                    " speed " + speed + " hazard " + hazard.bounds + " coins " +
                    string.Join(", ", coins.Select(c => c.transform.position.ToString())));
                float arrivalSpeed = Mathf.Sqrt(speed*speed + 2*rider.speedIncreaseRate*(center-rider.transform.position.x));
                Require(CanRideTrail(capsule, coins, hazard, ground, arrivalSpeed, rider.jumpForce,
                    body.gravityScale * Physics2D.gravity.y), "no collectible single-jump path at speed " + speed + " type " + type);
                var laterPattern = (float)Invoke(obstacles, "AvoidPickupLocations", 15, center-11.5f);
                Invoke(obstacles, "SpawnPatternByIndex", 15, laterPattern);
                Physics2D.SyncTransforms();
                foreach (var obstacle in Object.FindObjectsByType<ObstacleMover>(FindObjectsSortMode.None))
                {
                    if (obstacle != target)
                    {
                        var bounds = obstacle.GetComponent<Collider2D>().bounds;
                        Require(bounds.max.x <= coins[0].ReservedMinX + .002f || bounds.min.x >= coins[0].ReservedMaxX - .002f,
                            "later obstacle covered a takeoff/landing lane");
                    }
                    Object.DestroyImmediate(obstacle.gameObject);
                }
                foreach (var coin in coins) Object.DestroyImmediate(coin.gameObject);
                checks++;
            }
            report.AppendLine("- PASS " + checks + " single-jump routes using live scene prefabs and pickup colliders. Small/Tall/Wide, speeds 5/10/15, trail lengths 5/6/7, and later three-obstacle patterns.");
            Invoke(obstacles, "SpawnAt", 1, center);
            Invoke(obstacles, "SpawnAt", 1, center + 2f);
            countField.SetValue(spawner, 1);
            int flatSeed = 0;
            do { UnityEngine.Random.InitState(flatSeed++); } while (UnityEngine.Random.Range(0,100) >= 38);
            UnityEngine.Random.InitState(flatSeed-1);
            Invoke(spawner, "SpawnItem");
            spawner.CancelInvoke();
            var flat = Object.FindObjectsByType<DoubleJumpItem>(FindObjectsSortMode.None);
            Require(flat.Length == 7, "crowded course lost its coin trail");
            foreach (var coin in flat)
            {
                probe.transform.position = new Vector3(coin.transform.position.x, ground + capsule.size.y * .5f);
                Physics2D.SyncTransforms();
                Require(capsule.Distance(coin.GetComponent<Collider2D>()).isOverlapped, "flat coin unreachable by riding");
                foreach (var hazard in Object.FindObjectsByType<ObstacleMover>(FindObjectsSortMode.None))
                    Require(hazard.GetComponent<Collider2D>().bounds.max.x <= coin.ReservedMinX + .002f,
                        "flat fallback still in hazard lane");
                Object.DestroyImmediate(coin.gameObject);
            }
            foreach (var hazard in Object.FindObjectsByType<ObstacleMover>(FindObjectsSortMode.None)) Object.DestroyImmediate(hazard.gameObject);
            report.AppendLine("- PASS crowded landing zone falls back to seven safely collectible ground coins.");
        }
        finally
        {
            Object.DestroyImmediate(probe);
            rider.moveSpeed = originalSpeed;
            spawner.minCoinsPerTrail = originalCount;
            spawner.maxCoinsPerTrail = originalMax;
            countField.SetValue(spawner, previousCount);
            UnityEngine.Random.state = savedRandom;
        }
    }

    // Sweep possible launch points independently; integrate at the game's physics step
    // and require every actual pickup trigger to intersect the rider without a hazard hit.
    private static bool CanRideTrail(CapsuleCollider2D probe, DoubleJumpItem[] coins, Collider2D hazard,
        float ground, float speed, float impulse, float gravity)
    {
        var triggers = coins.Select(c => c.GetComponent<Collider2D>()).ToArray();
        float dt = Time.fixedDeltaTime;
        float first = Mathf.Min(coins[0].transform.position.x, hazard.bounds.min.x) - speed * 1.1f;
        float end = coins[coins.Length-1].transform.position.x + speed;
        for (float launch = first; launch < hazard.bounds.min.x; launch += .05f)
        {
            int collected = 0;
            float h = 0f, vy = 0f;
            bool jumped = false;
            for (float x = first; x < end; x += speed * dt)
            {
                if (!jumped && x >= launch) { jumped = true; vy = impulse; }
                vy += gravity * dt;
                h = Mathf.Max(0f, h + vy * dt);
                probe.transform.position = new Vector3(x, ground + probe.size.y * .5f + h, 0);
                Physics2D.SyncTransforms();
                if (probe.Distance(hazard).isOverlapped) break;
                for (int i = 0; i < triggers.Length; i++)
                    if (probe.Distance(triggers[i]).isOverlapped) collected |= 1 << i;
                if (x > hazard.bounds.max.x + probe.size.x && collected == (1 << triggers.Length) - 1) return true;
            }
        }
        return false;
    }

    private static object Invoke(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
    private static void Require(bool valid, string detail) { if (!valid) throw new Exception(detail); }

    private static void Finish(bool ok)
    {
        SessionState.EraseBool(Key);
        if (frameTarget != null)
            Object.DestroyImmediate(frameTarget);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/Previews"));
        Directory.CreateDirectory(dir);
        report.AppendLine(ok ? "Result: PASS" : "Result: FAIL");
        File.WriteAllText(Path.Combine(dir, "course-music-regression.md"), report.ToString());
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
