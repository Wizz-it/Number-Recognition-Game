using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menampilkan progress penyelesaian level (X / Y Terpasang).
/// </summary>
public class MatchProgressUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI levelNameText;
    [SerializeField] private Slider          progressSlider;

    public void SetLevelName(string levelName)
    {
        if (levelNameText) levelNameText.text = levelName;
    }

    public void SetProgress(int matched, int total)
    {
        if (progressText)
            progressText.text = $"{matched} / {total} Terpasang";

        if (progressSlider)
        {
            progressSlider.maxValue = total;
            progressSlider.value    = matched;
        }
    }
}
