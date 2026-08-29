using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Memberi offset posisi kecil pada child UI agar layout match game terasa lebih hidup,
/// tanpa mengubah prefab inti atau logika spawn yang sudah ada.
/// </summary>
public class MatchPanelRandomizer : MonoBehaviour
{
    [SerializeField] private RectTransform targetContainer;
    [SerializeField] private Vector2 horizontalOffsetRange = new Vector2(-18f, 18f);
    [SerializeField] private Vector2 verticalOffsetRange = new Vector2(-12f, 12f);
    [SerializeField] private bool preserveTopBottomOrder = true;

    public void ApplyRandomOffsets()
    {
        if (targetContainer == null)
            targetContainer = transform as RectTransform;

        if (targetContainer == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(targetContainer);

        for (int i = 0; i < targetContainer.childCount; i++)
        {
            var child = targetContainer.GetChild(i) as RectTransform;
            if (child == null) continue;

            float x = Random.Range(horizontalOffsetRange.x, horizontalOffsetRange.y);
            float y = Random.Range(verticalOffsetRange.x, verticalOffsetRange.y);

            if (preserveTopBottomOrder)
                y *= 0.45f;

            child.anchoredPosition += new Vector2(x, y);
        }
    }
}
