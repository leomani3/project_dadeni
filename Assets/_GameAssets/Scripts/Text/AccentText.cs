using System.Collections.Generic;
using Deckbuilder.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace Deckbuilder.Text
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public class AccentText : MonoBehaviour, ITextPreprocessor
    {
        [SerializeField, Required] private TMP_Text _label;

        private bool _showIcons;

        private void Reset()
        {
            _label = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            if (_label == null && !Application.isPlaying)
                return;

            _label.textPreprocessor = this;
            Refresh();
        }

        private void OnDisable()
        {
            if (_label == null && !Application.isPlaying)
                return;

            _label.textPreprocessor = null;
            Refresh();
        }

        public void SetText(string _text, bool _withIcons)
        {
            _showIcons = _withIcons;
            _label.text = _text;
            Refresh();
        }

        public string PreprocessText(string _text)
        {
            return AccentWordLibrary.Instance.Accentuate(_text, _showIcons);
        }

        public void CollectTooltips(List<TooltipContent> _tooltips)
        {
            AccentWordLibrary.Instance.CollectTooltips(_label.text, _tooltips);
        }

        public void Refresh()
        {
            _label.havePropertiesChanged = true;
            _label.SetAllDirty();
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
