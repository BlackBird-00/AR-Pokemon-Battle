using UnityEngine;

public class DetailModelPresenter : MonoBehaviour
{
    public static DetailModelPresenter Instance { get; private set; }

    public Transform detailModelSlot;
    public Vector3 localPosition = Vector3.zero;
    public Vector3 localEulerAngles = Vector3.zero;
    public Vector3 localScale = new Vector3(0.35f, 0.35f, 0.35f);

    private GameObject currentModel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void Show(CharacterData data)
    {
        Clear();

        if (data == null || data.modelPrefab == null || detailModelSlot == null)
        {
            return;
        }

        currentModel = Instantiate(data.modelPrefab, detailModelSlot);
        currentModel.transform.localPosition = localPosition;
        currentModel.transform.localRotation = Quaternion.Euler(localEulerAngles);
        currentModel.transform.localScale = localScale;
    }

    public void Clear()
    {
        if (currentModel != null)
        {
            Destroy(currentModel);
            currentModel = null;
        }
    }
}
