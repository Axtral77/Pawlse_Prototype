using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays the post-encounter Rescue Transition cutscene in GameScreen:
/// 1. Keeps player movement paused
/// 2. Spawns RescueSuccessEffect right above the rescued stray animal
/// 3. Drives RescueVan in from off-screen on the nearest side of the camera and stops near the animal
/// 4. Spawns RescueVolunteer at the van, walks to the animal (flipX facing animal), plays Volunteer_Assist,
///    and deactivates the stray animal as rescued for the shelter
/// 5. Walks volunteer back to van, drives van off-screen, cleans up all spawned objects, and resumes player input
///
/// Works with both Animator-driven Prefabs (built via Tools > Pawlse > Build Rescue Transition Assets & Prefabs)
/// and automatic runtime frame playback from Resources/Sprites/Rescue_Transition_Sheet.
/// </summary>
public class RescueCutsceneController : MonoBehaviour
{
    private const string FallbackSheetResourcePath = "Sprites/Rescue_Transition_Sheet";

    [Header("Rescue Transition Prefabs (Optional — Auto-Falls Back to Sliced Sheet)")]
    [SerializeField] private GameObject volunteerPrefab;
    [SerializeField] private GameObject rescueVanPrefab;
    [SerializeField] private GameObject successEffectPrefab;

    [Header("Cutscene Timing & Placement")]
    [SerializeField] private float fallbackPathY = -4.55f;
    [SerializeField] private float vanStopOffsetFromAnimal = 4.2f;
    [SerializeField] private float volunteerAssistOffset = 1.45f;
    [SerializeField] private float vanDriveDuration = 1.5f;
    [SerializeField] private float volunteerWalkSpeed = 3.4f;
    [SerializeField] private float assistAnimationHoldSeconds = 1.0f;
    [SerializeField] private float offScreenMargin = 5.5f;

    [Header("Sorting Orders (Default Layer)")]
    [SerializeField] private int vanSortingOrder = 3;
    [SerializeField] private int volunteerSortingOrder = 6;
    [SerializeField] private int successEffectSortingOrder = 8;

    private bool isPlaying;
    private Coroutine activeCutsceneCoroutine;
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    // Cached sliced frames for zero-setup runtime fallback
    private Sprite[] walkFrames;
    private Sprite[] assistFrames;
    private Sprite[] heartFrames;
    private Sprite[] vanFrames;
    private bool fallbackSpritesLoaded;

    public bool IsPlaying => isPlaying;

    public bool PlayRescueCutscene(GameObject rescuedAnimalGo, PlayerMovement player, Action onComplete)
    {
        if (isPlaying || rescuedAnimalGo == null || !Application.isPlaying)
        {
            onComplete?.Invoke();
            return false;
        }

        if (activeCutsceneCoroutine != null)
        {
            StopCoroutine(activeCutsceneCoroutine);
        }

        activeCutsceneCoroutine = StartCoroutine(RunCutsceneRoutine(rescuedAnimalGo, player, onComplete));
        return true;
    }

    private void OnDisable()
    {
        CleanupSpawnedObjects();
        isPlaying = false;
    }

    private IEnumerator RunCutsceneRoutine(GameObject animalGo, PlayerMovement player, Action onComplete)
    {
        isPlaying = true;
        spawnedObjects.Clear();

        if (player != null)
        {
            player.SetMovementEnabled(false);
        }

        EnsureFallbackSpritesIfNeeded();

        // Compute park cobblestone path Y and nearest camera edge
        ParkBoundsController parkBounds = FindAnyObjectByType<ParkBoundsController>();
        float pathY = parkBounds != null ? parkBounds.WalkingPathSurfaceY : fallbackPathY;

        Vector3 animalPos = animalGo.transform.position;
        float animalX = animalPos.x;
        float animalTopY = GetObjectTopY(animalGo, pathY + 1.6f);

        Camera mainCam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        float camX = mainCam != null ? mainCam.transform.position.x : animalX;
        float camHalfW = mainCam != null
            ? mainCam.orthographicSize * Mathf.Max(1f, mainCam.aspect)
            : 9.8f;

        float camLeftX = camX - camHalfW;
        float camRightX = camX + camHalfW;

        // Pick the nearest off-screen side of the camera relative to the animal
        bool enterFromLeft = Mathf.Abs(animalX - camLeftX) <= Mathf.Abs(animalX - camRightX);
        float offScreenX = enterFromLeft ? (camLeftX - offScreenMargin) : (camRightX + offScreenMargin);
        float vanStopX = enterFromLeft
            ? (animalX - vanStopOffsetFromAnimal)
            : (animalX + vanStopOffsetFromAnimal);

        // Keep van stop inside park bounds if available
        if (parkBounds != null)
        {
            vanStopX = Mathf.Clamp(vanStopX, parkBounds.MinX + 3.5f, parkBounds.MaxX - 3.5f);
        }

        // =====================================================================
        // 1. Spawn RescueSuccessEffect centered right above the rescued animal
        // =====================================================================
        GameObject effectGo = SpawnCutsceneActor(
            successEffectPrefab,
            "RescueSuccessEffect_Instance",
            new Vector3(animalX, animalTopY + 0.65f, 0f),
            new Vector3(0.75f, 0.75f, 1f),
            successEffectSortingOrder,
            heartFrames,
            fps: 10f,
            loop: false);

        if (effectGo != null)
        {
            StartCoroutine(AutoDestroyAfterDelay(effectGo, 1.1f));
        }

        yield return new WaitForSeconds(0.35f);

        // =====================================================================
        // 2. Drive RescueVan in from off-screen and stop on the park path near the animal
        // =====================================================================
        Vector3 vanStartPos = new Vector3(offScreenX, pathY, 0f);
        Vector3 vanStopPos = new Vector3(vanStopX, pathY, 0f);

        GameObject vanGo = SpawnCutsceneActor(
            rescueVanPrefab,
            "RescueVan_Instance",
            vanStartPos,
            new Vector3(1.35f, 1.35f, 1f),
            vanSortingOrder,
            vanFrames,
            fps: 10f,
            loop: true);

        if (vanGo != null)
        {
            SpriteRenderer vanSr = vanGo.GetComponent<SpriteRenderer>();
            if (vanSr != null)
            {
                // Van sprite faces right by default: driving right -> flipX=false, driving left -> flipX=true
                vanSr.flipX = vanStopPos.x < vanStartPos.x;
            }

            SetActorPlaying(vanGo, true);
            yield return MoveSmoothly(vanGo.transform, vanStartPos, vanStopPos, vanDriveDuration);
            SetActorPlaying(vanGo, false); // Park cleanly
        }

        yield return new WaitForSeconds(0.18f);

        // =====================================================================
        // 3. Spawn RescueVolunteer at van, walk to animal, play Volunteer_Assist
        // =====================================================================
        Vector3 volunteerSpawnPos = new Vector3(vanStopX, pathY, 0f);
        float assistX = vanStopX < animalX
            ? (animalX - volunteerAssistOffset)
            : (animalX + volunteerAssistOffset);
        Vector3 assistPos = new Vector3(assistX, pathY, 0f);

        GameObject volunteerGo = SpawnCutsceneActor(
            volunteerPrefab,
            "RescueVolunteer_Instance",
            volunteerSpawnPos,
            Vector3.one,
            volunteerSortingOrder,
            walkFrames,
            fps: 10f,
            loop: true);

        if (volunteerGo != null)
        {
            SpriteRenderer volSr = volunteerGo.GetComponent<SpriteRenderer>();
            if (volSr != null)
            {
                volSr.flipX = assistPos.x < volunteerSpawnPos.x;
            }

            SetVolunteerState(volunteerGo, isAssisting: false);
            float walkDist = Mathf.Abs(assistPos.x - volunteerSpawnPos.x);
            float walkDur = Mathf.Clamp(walkDist / Mathf.Max(0.5f, volunteerWalkSpeed), 0.35f, 2.2f);
            yield return MoveLinear(volunteerGo.transform, volunteerSpawnPos, assistPos, walkDur);

            // Face the animal and play Volunteer_Assist
            if (volSr != null)
            {
                volSr.flipX = animalX < volunteerGo.transform.position.x;
            }

            SetVolunteerState(volunteerGo, isAssisting: true);
            yield return new WaitForSeconds(assistAnimationHoldSeconds);

            // Fade & deactivate the stray animal as safely rescued for the shelter
            if (animalGo != null)
            {
                yield return FadeOutAndDeactivateAnimal(animalGo, 0.35f);
            }

            yield return new WaitForSeconds(0.15f);

            // =====================================================================
            // 4. Walk RescueVolunteer back to the van and board
            // =====================================================================
            if (volSr != null)
            {
                volSr.flipX = volunteerSpawnPos.x < volunteerGo.transform.position.x;
            }

            SetVolunteerState(volunteerGo, isAssisting: false);
            yield return MoveLinear(volunteerGo.transform, assistPos, volunteerSpawnPos, walkDur);

            DestroyCutsceneObject(volunteerGo);
        }
        else if (animalGo != null)
        {
            animalGo.SetActive(false);
        }

        yield return new WaitForSeconds(0.15f);

        // =====================================================================
        // 5. Drive RescueVan off-screen, clean up, and re-enable player movement
        // =====================================================================
        if (vanGo != null)
        {
            float exitOffScreenX = enterFromLeft
                ? (camLeftX - offScreenMargin - 1.0f)
                : (camRightX + offScreenMargin + 1.0f);
            Vector3 vanExitPos = new Vector3(exitOffScreenX, pathY, 0f);

            SpriteRenderer vanSr = vanGo.GetComponent<SpriteRenderer>();
            if (vanSr != null)
            {
                vanSr.flipX = vanExitPos.x < vanStopPos.x;
            }

            SetActorPlaying(vanGo, true);
            yield return MoveSmoothly(vanGo.transform, vanStopPos, vanExitPos, vanDriveDuration);
            DestroyCutsceneObject(vanGo);
        }

        CleanupSpawnedObjects();
        isPlaying = false;
        activeCutsceneCoroutine = null;

        onComplete?.Invoke();
    }

    private GameObject SpawnCutsceneActor(
        GameObject prefab,
        string fallbackName,
        Vector3 position,
        Vector3 fallbackScale,
        int sortingOrder,
        Sprite[] fallbackFrames,
        float fps,
        bool loop)
    {
        GameObject instance;
        if (prefab != null)
        {
            instance = Instantiate(prefab, position, Quaternion.identity);
            SpriteRenderer sr = instance.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = sortingOrder;
            }
        }
        else
        {
            if (fallbackFrames == null || fallbackFrames.Length == 0 || fallbackFrames[0] == null)
            {
                return null;
            }

            instance = new GameObject(fallbackName);
            instance.transform.position = position;
            instance.transform.localScale = fallbackScale;

            SpriteRenderer sr = instance.AddComponent<SpriteRenderer>();
            sr.sprite = fallbackFrames[0];
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;

            RescueSpriteFramePlayer framePlayer = instance.AddComponent<RescueSpriteFramePlayer>();
            framePlayer.Play(fallbackFrames, fps, loop);
        }

        spawnedObjects.Add(instance);
        return instance;
    }

    private void SetVolunteerState(GameObject volunteerGo, bool isAssisting)
    {
        if (volunteerGo == null) return;

        Animator anim = volunteerGo.GetComponent<Animator>();
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.SetBool("IsAssisting", isAssisting);
            return;
        }

        RescueSpriteFramePlayer framePlayer = volunteerGo.GetComponent<RescueSpriteFramePlayer>();
        if (framePlayer != null)
        {
            if (isAssisting && assistFrames != null && assistFrames.Length > 0)
            {
                framePlayer.Play(assistFrames, 8f, shouldLoop: false);
            }
            else if (walkFrames != null && walkFrames.Length > 0)
            {
                framePlayer.Play(walkFrames, 10f, shouldLoop: true);
            }
        }
    }

    private void SetActorPlaying(GameObject actorGo, bool playing)
    {
        if (actorGo == null) return;

        Animator anim = actorGo.GetComponent<Animator>();
        if (anim != null)
        {
            anim.speed = playing ? 1f : 0f;
            return;
        }

        RescueSpriteFramePlayer framePlayer = actorGo.GetComponent<RescueSpriteFramePlayer>();
        if (framePlayer != null)
        {
            framePlayer.SetPaused(!playing);
        }
    }

    private void EnsureFallbackSpritesIfNeeded()
    {
        if (fallbackSpritesLoaded) return;
        if (volunteerPrefab != null && rescueVanPrefab != null && successEffectPrefab != null) return;

        Sprite[] all = Resources.LoadAll<Sprite>(FallbackSheetResourcePath);
        if (all != null && all.Length > 0)
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();
            foreach (Sprite s in all)
            {
                if (s != null) map[s.name] = s;
            }

            walkFrames = ExtractFrames(map, "Volunteer_Walk_", 5);
            assistFrames = ExtractFrames(map, "Volunteer_Assist_", 4);
            heartFrames = ExtractFrames(map, "Success_Heart_", 5);
            vanFrames = ExtractFrames(map, "Rescue_Van_", 4);
        }

        fallbackSpritesLoaded = true;
    }

    private static Sprite[] ExtractFrames(Dictionary<string, Sprite> map, string prefix, int count)
    {
        List<Sprite> list = new List<Sprite>(count);
        for (int i = 0; i < count; i++)
        {
            if (map.TryGetValue(prefix + i, out Sprite s) && s != null)
            {
                list.Add(s);
            }
        }
        return list.ToArray();
    }

    private static float GetObjectTopY(GameObject go, float fallbackY)
    {
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            return sr.bounds.max.y;
        }
        return fallbackY;
    }

    private IEnumerator MoveSmoothly(Transform tf, Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        float dur = Mathf.Max(0.05f, duration);
        while (elapsed < dur && tf != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            tf.position = Vector3.Lerp(from, to, t);
            yield return null;
        }
        if (tf != null) tf.position = to;
    }

    private IEnumerator MoveLinear(Transform tf, Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        float dur = Mathf.Max(0.05f, duration);
        while (elapsed < dur && tf != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            tf.position = Vector3.Lerp(from, to, t);
            yield return null;
        }
        if (tf != null) tf.position = to;
    }

    private IEnumerator FadeOutAndDeactivateAnimal(GameObject animalGo, float duration)
    {
        SpriteRenderer sr = animalGo.GetComponent<SpriteRenderer>();
        Color origColor = sr != null ? sr.color : Color.white;
        float elapsed = 0f;
        float dur = Mathf.Max(0.05f, duration);

        while (elapsed < dur && animalGo != null)
        {
            elapsed += Time.deltaTime;
            if (sr != null)
            {
                float alpha = Mathf.Lerp(origColor.a, 0f, elapsed / dur);
                sr.color = new Color(origColor.r, origColor.g, origColor.b, alpha);
            }
            yield return null;
        }

        if (animalGo != null)
        {
            animalGo.SetActive(false);
            if (sr != null) sr.color = origColor;
        }
    }

    private IEnumerator AutoDestroyAfterDelay(GameObject go, float delay)
    {
        yield return new WaitForSeconds(delay);
        DestroyCutsceneObject(go);
    }

    private void DestroyCutsceneObject(GameObject go)
    {
        if (go == null) return;
        spawnedObjects.Remove(go);
        if (Application.isPlaying)
            Destroy(go);
        else
            DestroyImmediate(go);
    }

    private void CleanupSpawnedObjects()
    {
        for (int i = spawnedObjects.Count - 1; i >= 0; i--)
        {
            if (spawnedObjects[i] != null)
            {
                if (Application.isPlaying)
                    Destroy(spawnedObjects[i]);
                else
                    DestroyImmediate(spawnedObjects[i]);
            }
        }
        spawnedObjects.Clear();
    }
}

/// <summary>
/// Lightweight runtime sprite-sequence player used as an automatic fallback when prefabs have not yet been baked.
/// </summary>
public class RescueSpriteFramePlayer : MonoBehaviour
{
    private SpriteRenderer sr;
    private Sprite[] frames;
    private float frameRate = 10f;
    private bool loop = true;
    private bool paused;
    private float timer;
    private int currentIndex;

    public void Play(Sprite[] spriteFrames, float fps, bool shouldLoop)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        frames = spriteFrames;
        frameRate = Mathf.Max(1f, fps);
        loop = shouldLoop;
        paused = false;
        timer = 0f;
        currentIndex = 0;

        if (sr != null && frames != null && frames.Length > 0)
        {
            sr.sprite = frames[0];
        }
    }

    public void SetPaused(bool isPaused)
    {
        paused = isPaused;
        if (paused && sr != null && frames != null && frames.Length > 0)
        {
            sr.sprite = frames[0];
        }
    }

    private void Update()
    {
        if (paused || sr == null || frames == null || frames.Length <= 1) return;

        timer += Time.deltaTime;
        float frameTime = 1f / frameRate;
        if (timer >= frameTime)
        {
            timer -= frameTime;
            if (currentIndex + 1 < frames.Length)
            {
                currentIndex++;
                sr.sprite = frames[currentIndex];
            }
            else if (loop)
            {
                currentIndex = 0;
                sr.sprite = frames[currentIndex];
            }
        }
    }
}
