using TMPro;
using UnityEngine;

namespace MonkeyWalkGame
{
    public class MonkeyProgressUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI progressText;

        public void UpdateProgressText(int collected, int target)
        {
            if (progressText != null)
            {
                progressText.text = $"{collected}/{target} Buah";
            }
        }
    }
}
