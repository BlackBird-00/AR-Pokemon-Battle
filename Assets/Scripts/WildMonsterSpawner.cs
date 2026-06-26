using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class WildMonsterSpawner : MonoBehaviour
{
    private static readonly List<WildMonsterSpawner> Spawners = new List<WildMonsterSpawner>();

    [Header("Ground Plane")]
    public Transform groundPlaneRoot;

    [Header("Pool")]
    public List<CharacterData> wildPool = new List<CharacterData>();
    public int maxWildMonsters = 3;
    public int minLevel = 1;
    public int maxLevel = 10;
    public int levelBonusOverHighestOwned = 3;

    [Header("Timing")]
    public float refreshSeconds = 45f;
    public float wildLifeSeconds = 60f;

    [Header("Placement")]
    public float spawnRadius = 1.5f;
    public Vector3 spawnLocalOffset = Vector3.zero;
    public float spawnHeight = 0.25f;
    public Vector3 wildLocalScale = new Vector3(0.55f, 0.55f, 0.55f);
    public bool faceCameraOnSpawn = true;
    public bool forceCameraForwardSpawn;
    public bool spawnInFrontOfCameraWhenGroundUnavailable = true;
    public float cameraFallbackDistance = 1.6f;

    [Header("Debug")]
    public bool logSpawnDetails = true;

    private readonly List<WildMonsterController> activeWildMonsters = new List<WildMonsterController>();
    private Transform runtimeFallbackRoot;
    private float refreshTimer;
    private bool visibleInWorld = true;

    private void Awake()
    {
        if (!Spawners.Contains(this))
        {
            Spawners.Add(this);
        }
    }

    private void OnDestroy()
    {
        Spawners.Remove(this);
    }

    private void Start()
    {
        Log("Wild spawner started. groundPlaneRoot=" + (groundPlaneRoot != null ? groundPlaneRoot.name : "NULL") + ", wildPoolCount=" + wildPool.Count + ", maxWildMonsters=" + maxWildMonsters);
        RegisterWildPool();
        TryRefresh();
    }

    private void Update()
    {
        HandlePointerInput();

        refreshTimer += Time.deltaTime;
        if (refreshTimer >= refreshSeconds)
        {
            refreshTimer = 0f;
            TryRefresh();
        }
    }

    public void NotifyWildMonsterRemoved(WildMonsterController monster)
    {
        activeWildMonsters.Remove(monster);
    }

    public void TryRefresh()
    {
        if (!visibleInWorld)
        {
            Log("Wild refresh skipped: wild monsters are hidden during battle.");
            return;
        }

        Transform spawnRoot = GetSpawnRoot();
        if (spawnRoot == null)
        {
            Log("Wild refresh failed: no Ground Plane Root and no camera fallback root.");
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowMessage("\u9700\u8981\u5148\u914d\u7f6e Vuforia Ground Plane \u6216\u6307\u5b9a\u91ce\u602a\u5237\u65b0\u6839\u8282\u70b9\u3002");
            }
            return;
        }

        if (groundPlaneRoot != null && !groundPlaneRoot.gameObject.activeInHierarchy)
        {
            Debug.LogWarning("Wild refresh warning: Ground Plane Root is inactive in hierarchy. Spawned monsters may be hidden. root=" + groundPlaneRoot.name);
        }

        if (maxWildMonsters <= 0)
        {
            Log("Wild refresh skipped: maxWildMonsters <= 0.");
            return;
        }

        if (wildLifeSeconds <= 0f)
        {
            Debug.LogWarning("Wild refresh warning: wildLifeSeconds <= 0, spawned monsters will disappear immediately.");
        }

        if (wildPool.Count == 0)
        {
            Log("Wild refresh skipped: Wild Pool is empty.");
            return;
        }

        CleanupNullEntries();
        Log("Wild refresh started. active=" + activeWildMonsters.Count + "/" + maxWildMonsters + ", pool=" + wildPool.Count + ", root=" + spawnRoot.name);

        int attempts = 0;
        int maxAttempts = Mathf.Max(8, wildPool.Count * 4);
        while (activeWildMonsters.Count < maxWildMonsters && attempts < maxAttempts)
        {
            attempts++;
            SpawnOne(spawnRoot);
        }

        if (activeWildMonsters.Count < maxWildMonsters)
        {
            Debug.LogWarning("Wild monster refresh stopped early. Check that Wild Pool characters have model prefabs.");
        }
        else
        {
            Log("Wild refresh complete. active=" + activeWildMonsters.Count + "/" + maxWildMonsters + ".");
        }
    }

    public static void SetAllWildMonstersVisible(bool visible)
    {
        for (int i = 0; i < Spawners.Count; i++)
        {
            if (Spawners[i] != null)
            {
                Spawners[i].SetWildMonstersVisible(visible);
            }
        }
    }

    private void SpawnOne(Transform spawnRoot)
    {
        CharacterData data = wildPool[Random.Range(0, wildPool.Count)];
        if (data == null || data.modelPrefab == null)
        {
            Debug.LogWarning("Skipped wild monster spawn because character data or model prefab is missing. character=" + (data != null ? data.characterName : "NULL"));
            return;
        }

        int highestOwned = PlayerRoster.Instance != null ? PlayerRoster.Instance.GetHighestOwnedLevel() : 1;
        int dynamicMax = Mathf.Max(maxLevel, highestOwned + levelBonusOverHighestOwned);
        int spawnMinLevel = Mathf.Max(1, Mathf.Min(minLevel, dynamicMax));
        int level = Random.Range(spawnMinLevel, dynamicMax + 1);
        Vector2 circle = Random.insideUnitCircle * spawnRadius;
        Vector3 localPosition = spawnLocalOffset + new Vector3(circle.x, spawnHeight, circle.y);

        GameObject instance = Instantiate(data.modelPrefab, spawnRoot);
        instance.transform.localPosition = localPosition;
        instance.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        instance.transform.localScale = wildLocalScale;
        FaceCameraIfNeeded(instance.transform);

        WildMonsterController controller = instance.GetComponent<WildMonsterController>();
        if (controller == null)
        {
            controller = instance.AddComponent<WildMonsterController>();
        }

        controller.Initialize(this, data, level, wildLifeSeconds);
        EnsureClickableCollider(instance);
        activeWildMonsters.Add(controller);
        Log("Wild monster spawned: " + data.characterName + " Lv." + level + ", localPosition=" + localPosition + ", localScale=" + wildLocalScale + ", worldPosition=" + instance.transform.position + ", " + BuildCameraVisibilityDebug(instance.transform) + ", root=" + spawnRoot.name);
    }

    private Transform GetSpawnRoot()
    {
        if (!forceCameraForwardSpawn && groundPlaneRoot != null && groundPlaneRoot.gameObject.activeInHierarchy)
        {
            return groundPlaneRoot;
        }

        if (!spawnInFrontOfCameraWhenGroundUnavailable && !forceCameraForwardSpawn)
        {
            return groundPlaneRoot;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return groundPlaneRoot;
        }

        if (runtimeFallbackRoot == null)
        {
            GameObject rootObject = new GameObject("WildMonsterCameraFallbackRoot");
            runtimeFallbackRoot = rootObject.transform;
        }

        runtimeFallbackRoot.SetParent(camera.transform, false);
        runtimeFallbackRoot.localPosition = new Vector3(0f, -0.35f, cameraFallbackDistance);
        runtimeFallbackRoot.localRotation = Quaternion.identity;
        runtimeFallbackRoot.localScale = Vector3.one;
        Log(forceCameraForwardSpawn ? "Using forced camera forward root for wild monster spawn." : "Using camera fallback root for wild monster spawn. Configure an active Ground Plane Root for real AR placement.");
        return runtimeFallbackRoot;
    }

    private void SetWildMonstersVisible(bool visible)
    {
        visibleInWorld = visible;
        CleanupNullEntries();
        Log("Set wild monster visibility: " + visible + ", active=" + activeWildMonsters.Count);

        for (int i = 0; i < activeWildMonsters.Count; i++)
        {
            if (activeWildMonsters[i] != null)
            {
                activeWildMonsters[i].gameObject.SetActive(visible);
            }
        }
    }

    private void HandlePointerInput()
    {
        if (!visibleInWorld || BattleManager.Instance != null && BattleManager.Instance.IsBattleActive)
        {
            return;
        }

        if (TryHandleTouchInput())
        {
            return;
        }

        if (Input.GetMouseButtonDown(0) && !IsPointerOverUI(-1))
        {
            TryClickWildMonster(Input.mousePosition);
        }
    }

    private bool TryHandleTouchInput()
    {
        if (Input.touchCount <= 0)
        {
            return false;
        }

        Touch touch = Input.GetTouch(0);
        if (touch.phase != TouchPhase.Began)
        {
            return true;
        }

        if (!IsPointerOverUI(touch.fingerId))
        {
            TryClickWildMonster(touch.position);
        }

        return true;
    }

    private bool IsPointerOverUI(int pointerId)
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointerId);
    }

    private void TryClickWildMonster(Vector2 screenPosition)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Log("Wild click ignored: Camera.main is null.");
            return;
        }

        Ray ray = camera.ScreenPointToRay(screenPosition);
        RaycastHit hit;
        if (!Physics.Raycast(ray, out hit, 100f))
        {
            Log("Wild click raycast missed at screenPosition=" + screenPosition);
            return;
        }

        WildMonsterController monster = hit.collider.GetComponentInParent<WildMonsterController>();
        if (monster != null)
        {
            Log("Wild monster clicked: " + (monster.data != null ? monster.data.characterName : monster.name));
            monster.TryStartBattle();
        }
        else
        {
            Log("Wild click hit non-wild object: " + hit.collider.name);
        }
    }

    private void FaceCameraIfNeeded(Transform target)
    {
        if (!faceCameraOnSpawn || target == null)
        {
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        Vector3 direction = target.position - camera.transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        target.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    private string BuildCameraVisibilityDebug(Transform target)
    {
        Camera camera = Camera.main;
        if (camera == null || target == null)
        {
            return "cameraDebug=Camera.main NULL";
        }

        Vector3 viewport = camera.WorldToViewportPoint(target.position);
        float distance = Vector3.Distance(camera.transform.position, target.position);
        bool inFront = viewport.z > 0f;
        bool inViewport = inFront && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
        return "cameraDistance=" + distance.ToString("F2") + ", viewport=(" + viewport.x.ToString("F2") + "," + viewport.y.ToString("F2") + "," + viewport.z.ToString("F2") + "), visibleInCamera=" + inViewport;
    }

    private void EnsureClickableCollider(GameObject instance)
    {
        Collider collider = instance.GetComponent<Collider>();
        if (collider != null)
        {
            return;
        }

        Bounds bounds;
        if (!TryGetRendererBounds(instance, out bounds))
        {
            BoxCollider fallback = instance.AddComponent<BoxCollider>();
            fallback.center = new Vector3(0f, 0.6f, 0f);
            fallback.size = new Vector3(1.2f, 1.2f, 1.2f);
            return;
        }

        BoxCollider box = instance.AddComponent<BoxCollider>();
        Vector3 localCenter = instance.transform.InverseTransformPoint(bounds.center);
        Vector3 localSize = instance.transform.InverseTransformVector(bounds.size);
        box.center = localCenter;
        box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z)) * 1.35f;
    }

    private bool TryGetRendererBounds(GameObject instance, out Bounds bounds)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        bounds = new Bounds(instance.transform.position + Vector3.up * 0.5f, Vector3.one);
        if (renderers.Length == 0)
        {
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return true;
    }

    private void CleanupNullEntries()
    {
        for (int i = activeWildMonsters.Count - 1; i >= 0; i--)
        {
            if (activeWildMonsters[i] == null)
            {
                activeWildMonsters.RemoveAt(i);
            }
        }
    }

    private void RegisterWildPool()
    {
        if (PlayerRoster.Instance == null)
        {
            Log("Wild pool register skipped: PlayerRoster.Instance is null.");
            return;
        }

        for (int i = 0; i < wildPool.Count; i++)
        {
            PlayerRoster.Instance.RegisterKnownCharacter(wildPool[i]);
            Log("Wild pool registered: " + (wildPool[i] != null ? wildPool[i].characterName : "NULL"));
        }
    }

    private void Log(string message)
    {
        if (logSpawnDetails)
        {
            Debug.Log("[WildMonsterSpawner] " + message);
        }
    }
}
