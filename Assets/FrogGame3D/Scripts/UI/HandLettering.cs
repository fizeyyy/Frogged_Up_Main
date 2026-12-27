using TMPro;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Sets every letter of a heading a little askew, as if painted by hand. The same text always looks the same.</summary>
    [ExecuteAlways, RequireComponent(typeof(TMP_Text))]
    public class HandLettering : MonoBehaviour
    {
        [Tooltip("Largest turn of a letter in degrees.")]
        [SerializeField, Range(0, 15)] private float turn = 4;
        [Tooltip("Largest step up or down, as part of the letter height.")]
        [SerializeField, Range(0, 0.3f)] private float step = 0.05f;
        [Tooltip("Largest change in size.")]
        [SerializeField, Range(0, 0.3f)] private float size = 0.06f;

        private TMP_Text text;

        private void OnEnable()
        {
            text = GetComponent<TMP_Text>();
            text.OnPreRenderText += Shift;
            text.SetVerticesDirty();
        }

        private void OnDisable()
        {
            text.OnPreRenderText -= Shift;
            text.SetVerticesDirty();
        }

        private void Shift(TMP_TextInfo info)
        {
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                if (!letter.isVisible) continue;
                Vector3[] corners = info.meshInfo[letter.materialReferenceIndex].vertices;
                int first = letter.vertexIndex;
                Vector3 middle = (corners[first] + corners[first + 2]) / 2;
                float height = corners[first + 1].y - corners[first].y;
                // Neighbours lean in opposite directions, by different amounts.
                float side = i % 2 == 0 ? 1 : -1;
                Quaternion rotation = Quaternion.Euler(0, 0, side * turn * Mathf.Lerp(0.3f, 1, Roll(i, letter.character, 1)));
                float scale = 1 + size * (Roll(i, letter.character, 2) * 2 - 1);
                Vector3 offset = Vector3.up * (height * step * (Roll(i, letter.character, 3) * 2 - 1));
                for (int corner = first; corner < first + 4; corner++)
                    corners[corner] = middle + offset + rotation * (corners[corner] - middle) * scale;
            }
        }

        private static float Roll(int index, char letter, int salt) => Mathf.Repeat(Mathf.Sin(index * 12.99f + letter * 78.23f + salt * 37.72f) * 437.58f, 1);
    }
}
