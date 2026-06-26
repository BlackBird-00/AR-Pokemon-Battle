using UnityEngine;
using UnityEngine.UI;

public class UIRaycastCleaner : MonoBehaviour
{
    private void Awake()
    {
        Clean();
    }

    private void OnValidate()
    {
        Clean();
    }

    public void Clean()
    {
        Graphic[] graphics = GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null)
            {
                continue;
            }

            Button button = graphic.GetComponent<Button>();
            graphic.raycastTarget = button != null;
        }

        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null)
            {
                continue;
            }

            Graphic targetGraphic = button.targetGraphic;
            if (targetGraphic == null)
            {
                targetGraphic = button.GetComponent<Graphic>();
                button.targetGraphic = targetGraphic;
            }

            if (targetGraphic != null)
            {
                targetGraphic.raycastTarget = true;
            }
        }
    }
}
