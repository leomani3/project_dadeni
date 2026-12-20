using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace Deckbuilder.Text
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public class StyledText : MonoBehaviour
    {
        [SerializeField, Required] private TMP_Text _label;
        [SerializeField] private TextCategory _category = TextCategory.Body;

        private void Reset()
        {
            _label = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            if (_label == null && !Application.isPlaying)
                return;

            Apply();
        }

        public void SetCategory(TextCategory _newCategory)
        {
            _category = _newCategory;
            Apply();
        }

        public void Apply()
        {
            TextStyleLibrary.Instance.Apply(_label, _category);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && isActiveAndEnabled)
                    OnEnable();
            };
        }
#endif
    }
}
