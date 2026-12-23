using System;
using System.Linq;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace Deckbuilder.Text
{
    public enum TextCategory
    {
        Display = 0,
        H1 = 1,
        H2 = 2,
        H3 = 3,
        Body = 4,
        Button = 5,
        CardTitle = 6,
        CardDescription = 7,
        NumberLarge = 8,
        NumberMedium = 9,
        NumberSmall = 10,
        FloatingCritical = 11,
        FloatingNumber = 12,
        FloatingMessage = 13,
        CardCost = 14
    }

    [CreateAssetMenu(menuName = "Config/TextStyleLibrary")]
    public class TextStyleLibrary : ScriptableObject
    {
        private static TextStyleLibrary _instance;
        public static TextStyleLibrary Instance => _instance ?? Load();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            _instance = null;
        }

        private static TextStyleLibrary Load()
        {
            _instance = Resources.Load<TextStyleLibrary>(nameof(TextStyleLibrary));

            if (_instance == null)
                throw new InvalidOperationException($"No {nameof(TextStyleLibrary)} asset was found in a Resources folder.");

            return _instance;
        }

        [Serializable]
        public class TextStyle
        {
            public TextCategory category;
            [Required] public TMP_FontAsset font;
            [Min(1f)] public float size = 20f;
            public float lineSpacing;
        }

        [SerializeField] private TextStyle[] m_styles = Array.Empty<TextStyle>();

        public void Apply(TMP_Text _label, TextCategory _category)
        {
            TextStyle _style = m_styles.First(_candidate => _candidate.category == _category);
            _label.font = _style.font;
            _label.enableAutoSizing = false;
            _label.fontSize = _style.size;
            _label.lineSpacing = _style.lineSpacing;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                foreach (StyledText _text in Resources.FindObjectsOfTypeAll<StyledText>())
                {
                    if (_text.gameObject.scene.IsValid())
                        _text.Apply();
                }
            };
        }
#endif
    }
}
