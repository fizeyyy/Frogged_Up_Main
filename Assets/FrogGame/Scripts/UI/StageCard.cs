using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>One thing that a new stage makes available.</summary>
    public class StageCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text kindText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image icon;

        public void Setup(string kind, string label, Sprite sprite, Color color)
        {
            kindText.text = kind;
            kindText.color = color;
            nameText.text = label;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
    }
}
