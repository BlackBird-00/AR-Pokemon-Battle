using UnityEngine;
using Vuforia;

public class CardController : MonoBehaviour
{
    [Header("Card")]
    public CharacterData data;
    public bool registeredAsPlayer;

    [Header("AR Model")]
    public GameObject existingModel;
    public Transform modelRoot;
    public bool useExistingChildModel = true;
    public bool destroyGeneratedModelOnLost = true;
    public bool keepExtendedTrackingVisible;
    public float trackingLostHideDelay = 0.15f;

    [Header("Battle Model")]
    public bool createSeparateBattleModel = true;
    public bool hideTrackedModelDuringBattle = true;

    private ObserverBehaviour observer;
    private GameObject modelInstance;
    private GameObject battleModelInstance;
    private Vector3 modelBaseLocalPosition;
    private Vector3 modelBaseLocalEulerAngles;
    private Vector3 modelBaseLocalScale = Vector3.one;
    private Vector3 battleModelBaseLocalPosition;
    private Vector3 battleModelBaseLocalEulerAngles;
    private Vector3 battleModelBaseLocalScale = Vector3.one;
    private bool modelWasGenerated;
    private bool modelBasePoseCaptured;
    private bool battleModelBasePoseCaptured;
    private bool isVisible;
    private bool lockedForBattle;
    private bool lockedBattleAsPlayer;
    private float lostTimer;

    public GameObject ModelInstance
    {
        get { return modelInstance; }
    }

    public bool IsVisible
    {
        get { return isVisible; }
    }

    private void Awake()
    {
        observer = GetComponent<ObserverBehaviour>();
    }

    private void OnEnable()
    {
        if (observer != null)
        {
            observer.OnTargetStatusChanged += OnStatusChanged;
        }
    }

    private void OnDisable()
    {
        if (observer != null)
        {
            observer.OnTargetStatusChanged -= OnStatusChanged;
        }
    }

    private void Start()
    {
        EnsureModel();
        SetModelVisible(false);
    }

    private void Update()
    {
        if (lockedForBattle)
        {
            ApplyBattleModelTransform();
            SetBattleModelVisible(true);
            ForceRenderersEnabled(battleModelInstance);
            return;
        }

        if (modelInstance != null && isVisible)
        {
            ApplyCardModelTransform();
        }

        if (observer == null || !isVisible)
        {
            return;
        }

        if (IsBrowseTracked(observer.TargetStatus.Status))
        {
            lostTimer = 0f;
            return;
        }

        lostTimer += Time.deltaTime;
        if (lostTimer >= trackingLostHideDelay)
        {
            OnTrackingLost();
        }
    }

    private void OnStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
    {
        string cardName = data != null ? data.characterName : gameObject.name;
        Debug.Log("Card target status: " + cardName + " -> " + status.Status + " / " + status.StatusInfo);

        bool tracked = IsBrowseTracked(status.Status);

        if (tracked)
        {
            OnTrackingFound();
        }
        else
        {
            OnTrackingLost();
        }
    }

    private void OnTrackingFound()
    {
        if (isVisible)
        {
            return;
        }

        isVisible = true;
        lostTimer = 0f;
        EnsureModel();

        if (!lockedForBattle)
        {
            AttachModelToCard();
            SetModelVisible(true);
        }

        GameManager.Instance.RegisterCard(this);
    }

    private void OnTrackingLost()
    {
        if (!isVisible)
        {
            return;
        }

        isVisible = false;
        lostTimer = 0f;

        if (!lockedForBattle)
        {
            ClearModelAfterTrackingLost();
            GameManager.Instance.UnregisterCard(this);
        }
    }

    public RuntimeCharacter CreateRuntimeCharacter()
    {
        if (PlayerRoster.Instance != null && PlayerRoster.Instance.IsOwned(data))
        {
            return new RuntimeCharacter(data, PlayerRoster.Instance.GetLevel(data), PlayerRoster.Instance.GetEquippedSkills(data));
        }

        return new RuntimeCharacter(data, data.startLevel, data.GetDefaultEquippedSkills(data.startLevel, 4));
    }

    public void RegisterAsPlayer()
    {
        registeredAsPlayer = true;
        PlayerRoster.Instance.AddOwnedCharacter(data);
        GameManager.Instance.RefreshGameState();
    }

    public bool LockModelForBattle(Transform battleSlot)
    {
        return LockModelForBattle(battleSlot, false);
    }

    public bool LockModelForBattle(Transform battleSlot, bool asPlayer)
    {
        lockedForBattle = true;
        lockedBattleAsPlayer = asPlayer;
        EnsureModel();

        if (battleSlot == null)
        {
            Debug.LogWarning("Battle model lock failed: " + gameObject.name + " has no battle slot.");
            return false;
        }

        if (hideTrackedModelDuringBattle)
        {
            SetModelVisible(false);
        }

        GameObject targetModel = createSeparateBattleModel ? EnsureBattleModel(battleSlot) : modelInstance;
        if (targetModel == null)
        {
            Debug.LogWarning("Battle model lock failed: " + gameObject.name + " has no model prefab or reusable model.");
            return false;
        }

        targetModel.transform.SetParent(battleSlot, false);
        CaptureBattleModelBasePose(targetModel);
        ApplyBattleModelTransform(asPlayer);
        targetModel.SetActive(true);
        ForceRenderersEnabled(targetModel);

        Debug.Log("Battle model locked: " + gameObject.name + " -> " + battleSlot.name + ", role=" + (asPlayer ? "Player" : "Enemy") + ", localPosition=" + targetModel.transform.localPosition + ", localRotation=" + targetModel.transform.localRotation.eulerAngles + ", localScale=" + targetModel.transform.localScale + ", slotWorldPosition=" + battleSlot.position);
        return true;
    }

    public void ReleaseModelFromBattle()
    {
        lockedForBattle = false;
        ClearBattleModel();

        if (isVisible)
        {
            AttachModelToCard();
            SetModelVisible(true);
        }
        else
        {
            SetModelVisible(false);
            GameManager.Instance.UnregisterCard(this);
        }
    }

    private void EnsureModel()
    {
        if (modelInstance != null)
        {
            return;
        }

        Transform modelParent = modelRoot != null ? modelRoot : transform;

        if (existingModel != null)
        {
            modelInstance = existingModel;
            CaptureModelBasePose();
            AttachModelToCard();
            return;
        }

        if (useExistingChildModel)
        {
            for (int i = 0; i < modelParent.childCount; i++)
            {
                Transform child = modelParent.GetChild(i);
                if (child != null && child.GetComponentInChildren<Renderer>() != null)
                {
                    modelInstance = child.gameObject;
                    existingModel = modelInstance;
                    CaptureModelBasePose();
                    AttachModelToCard();
                    return;
                }
            }
        }

        if (data == null || data.modelPrefab == null)
        {
            return;
        }

        modelInstance = Instantiate(data.modelPrefab, modelParent);
        modelWasGenerated = true;
        CaptureModelBasePose();
        AttachModelToCard();
    }

    private void AttachModelToCard()
    {
        if (modelInstance == null)
        {
            return;
        }

        Transform root = modelRoot != null ? modelRoot : transform;
        modelInstance.transform.SetParent(root, false);
        CaptureModelBasePose();
        ApplyCardModelTransform();
    }

    private void SetModelVisible(bool visible)
    {
        if (modelInstance != null)
        {
            modelInstance.SetActive(visible);
        }
    }

    private GameObject EnsureBattleModel(Transform battleSlot)
    {
        if (battleModelInstance != null)
        {
            return battleModelInstance;
        }

        if (data != null && data.modelPrefab != null)
        {
            battleModelInstance = Instantiate(data.modelPrefab, battleSlot);
            battleModelBasePoseCaptured = false;
            return battleModelInstance;
        }

        if (modelInstance != null)
        {
            battleModelInstance = Instantiate(modelInstance, battleSlot);
            battleModelInstance.name = modelInstance.name + "_Battle";
            battleModelBasePoseCaptured = false;
            return battleModelInstance;
        }

        return null;
    }

    private void SetBattleModelVisible(bool visible)
    {
        if (battleModelInstance != null)
        {
            battleModelInstance.SetActive(visible);
        }
    }

    private void ClearBattleModel()
    {
        if (battleModelInstance == null)
        {
            return;
        }

        Destroy(battleModelInstance);
        battleModelInstance = null;
        battleModelBasePoseCaptured = false;
    }

    private void ForceRenderersEnabled(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].enabled = true;
        }
    }

    private Vector3 MultiplyScale(Vector3 a, Vector3 b)
    {
        return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
    }

    private void CaptureModelBasePose()
    {
        if (modelInstance == null || modelBasePoseCaptured)
        {
            return;
        }

        modelBaseLocalPosition = modelInstance.transform.localPosition;
        modelBaseLocalEulerAngles = modelInstance.transform.localRotation.eulerAngles;
        modelBaseLocalScale = modelInstance.transform.localScale;
        modelBasePoseCaptured = true;
    }

    private void CaptureBattleModelBasePose(GameObject targetModel)
    {
        if (targetModel == null || battleModelBasePoseCaptured)
        {
            return;
        }

        battleModelBaseLocalPosition = targetModel.transform.localPosition;
        battleModelBaseLocalEulerAngles = targetModel.transform.localRotation.eulerAngles;
        battleModelBaseLocalScale = targetModel.transform.localScale;
        battleModelBasePoseCaptured = true;
    }

    private void ApplyCardModelTransform()
    {
        if (modelInstance == null)
        {
            return;
        }

        Vector3 offsetPosition = data != null ? data.GetCardModelLocalPosition() : Vector3.zero;
        Vector3 offsetEuler = data != null ? data.GetCardModelLocalEulerAngles() : Vector3.zero;
        Vector3 offsetScale = data != null ? data.GetCardModelLocalScale() : Vector3.one;
        modelInstance.transform.localPosition = modelBaseLocalPosition + offsetPosition;
        modelInstance.transform.localRotation = Quaternion.Euler(modelBaseLocalEulerAngles + offsetEuler);
        modelInstance.transform.localScale = MultiplyScale(modelBaseLocalScale, offsetScale);
    }

    private void ApplyBattleModelTransform()
    {
        ApplyBattleModelTransform(lockedBattleAsPlayer);
    }

    private void ApplyBattleModelTransform(bool asPlayer)
    {
        if (battleModelInstance == null)
        {
            return;
        }

        Vector3 characterPosition = data != null ? data.GetBattleLocalPosition(asPlayer) : Vector3.zero;
        Vector3 characterEuler = data != null ? data.GetBattleLocalEulerAngles(asPlayer) : Vector3.zero;
        Vector3 characterScale = data != null ? data.GetBattleLocalScale(asPlayer) : Vector3.one;
        battleModelInstance.transform.localPosition = battleModelBaseLocalPosition + characterPosition;
        battleModelInstance.transform.localRotation = Quaternion.Euler(battleModelBaseLocalEulerAngles + characterEuler);
        battleModelInstance.transform.localScale = MultiplyScale(battleModelBaseLocalScale, characterScale);
    }

    private void ClearModelAfterTrackingLost()
    {
        if (modelInstance == null)
        {
            return;
        }

        if (modelWasGenerated && destroyGeneratedModelOnLost)
        {
            Destroy(modelInstance);
            modelInstance = null;
            return;
        }

        SetModelVisible(false);
    }

    private bool IsBrowseTracked(Status status)
    {
        if (status == Status.TRACKED)
        {
            return true;
        }

        return keepExtendedTrackingVisible && status == Status.EXTENDED_TRACKED;
    }
}
