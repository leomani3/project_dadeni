using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deckbuilder.ActionResources;
using Deckbuilder.Effects;
using Deckbuilder.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace Deckbuilder.Text
{
    [CreateAssetMenu(menuName = "Config/AccentWordLibrary")]
    public class AccentWordLibrary : ScriptableObject
    {
        private static AccentWordLibrary _instance;
        public static AccentWordLibrary Instance => _instance ?? Load();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            _instance = null;
        }

        private static AccentWordLibrary Load()
        {
            _instance = Resources.Load<AccentWordLibrary>(nameof(AccentWordLibrary));

            if (_instance == null)
                throw new InvalidOperationException($"No {nameof(AccentWordLibrary)} asset was found in a Resources folder.");

            _instance.ForgetWords();
            return _instance;
        }

        public enum ColorSource
        {
            LibraryDefault = 0,
            Custom = 1,
            Shield = 2,
            ActionResource = 3
        }

        [Serializable]
        public class AccentWord
        {
            public List<string> spellings = new List<string>();
            public ColorSource colorSource;
            public Color customColor = Color.white;
            public ActionResourceConfig actionResource;
            public Sprite icon;
            [TextArea] public string tooltip;
            [NonSerialized] public EffectConfig effect;
        }

        [SerializeField] private Color m_defaultColor = new Color(0.94f, 0.78f, 0.32f);
        [SerializeField, Min(0.1f)] private float m_iconScale = 1.15f;
        [SerializeField, Range(-1f, 1f)] private float m_iconVerticalOffset = -0.2f;
        [SerializeField, Min(0f)] private float m_iconSpacing = 0.15f;
        [SerializeField, Required] private TMP_SpriteAsset m_iconSpriteAsset;
        [SerializeField] private List<AccentWord> m_words = new List<AccentWord>();

        private readonly StringBuilder m_builder = new StringBuilder();
        private readonly List<AccentWordMatch> m_matches = new List<AccentWordMatch>();
        private readonly HashSet<int> m_wordsWithTooltip = new HashSet<int>();
        [NonSerialized] private List<AccentWord> m_wordsAndEffects;
        [NonSerialized] private AccentWordMatcher m_matcher;

        private List<AccentWord> WordsAndEffects => m_wordsAndEffects ??= m_words.Concat(EffectConfig.LoadAll().Select(ToAccentWord)).ToList();

        public string Accentuate(string _text, bool _showIcons)
        {
            if (string.IsNullOrEmpty(_text))
                return _text;

            FindMatches(_text);

            if (m_matches.Count == 0)
                return _text;

            m_builder.Clear();
            int _copiedUntil = 0;

            foreach (AccentWordMatch _match in m_matches)
            {
                m_builder.Append(_text, _copiedUntil, _match.Start - _copiedUntil);
                AppendAccentedWord(_text, _match, _showIcons);
                _copiedUntil = _match.Start + _match.Length;
            }

            m_builder.Append(_text, _copiedUntil, _text.Length - _copiedUntil);
            return m_builder.ToString();
        }

        public void CollectTooltips(string _text, List<TooltipContent> _tooltips)
        {
            if (string.IsNullOrEmpty(_text))
                return;

            FindMatches(_text);
            m_wordsWithTooltip.Clear();

            foreach (AccentWordMatch _match in m_matches)
            {
                if (_match.WordIndex == AccentWordMatcher.CARD_NAME_INDEX)
                    continue;

                AccentWord _word = WordsAndEffects[_match.WordIndex];
                string _body = BuildTooltipBody(_word);

                if (!string.IsNullOrEmpty(_body) && m_wordsWithTooltip.Add(_match.WordIndex))
                    _tooltips.Add(new TooltipContent(_word.spellings[0], _body, _word.effect != null && _word.effect.IsDebuff));
            }
        }

        private static string BuildTooltipBody(AccentWord _word)
        {
            if (_word.effect != null)
                return _word.effect.BuildGeneralDescription();

            return _word.actionResource != null ? _word.actionResource.BuildDescription() : _word.tooltip;
        }

        private static AccentWord ToAccentWord(EffectConfig _effect)
        {
            return new AccentWord { spellings = _effect.Spellings, icon = _effect.Icon, effect = _effect };
        }

        private void ForgetWords()
        {
            m_wordsAndEffects = null;
            m_matcher = null;
        }

        private void FindMatches(string _text)
        {
            m_matcher ??= new AccentWordMatcher(WordsAndEffects.Select(_word => _word.spellings).ToList());
            m_matcher.FindMatches(_text, m_matches);
        }

        private void AppendAccentedWord(string _text, AccentWordMatch _match, bool _showIcons)
        {
            string _displayedText = AccentWordMatcher.GetMatchedText(_text, _match);

            if (_match.WordIndex == AccentWordMatcher.CARD_NAME_INDEX)
            {
                AppendColored(_displayedText, m_defaultColor, _match.HasExplicitColor);
                return;
            }

            AccentWord _word = WordsAndEffects[_match.WordIndex];

            if (_match.IsIconOnly)
            {
                m_builder.Append(BuildSpriteTag(_word.icon));
                return;
            }

            bool _displaysIcon = _showIcons && _word.icon != null;

            if (_displaysIcon)
                m_builder.Append("<nobr>");

            AppendColored(_displayedText, ResolveColor(_word), _match.HasExplicitColor);

            if (_displaysIcon)
                m_builder.Append(BuildIconTag(_word.icon)).Append("</nobr>");
        }

        public string BuildIconTag(Sprite _icon)
        {
            return FormattableString.Invariant($"<space={m_iconSpacing}em>") + BuildSpriteTag(_icon);
        }

        private string BuildSpriteTag(Sprite _icon)
        {
            return $"<sprite=\"{m_iconSpriteAsset.name}\" name=\"{_icon.name}\">";
        }

        private void AppendColored(string _text, Color _color, bool _hasExplicitColor)
        {
            if (_hasExplicitColor)
                m_builder.Append(_text);
            else
                m_builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(_color)).Append('>').Append(_text).Append("</color>");
        }

        private Color ResolveColor(AccentWord _word)
        {
            switch (_word.colorSource)
            {
                case ColorSource.LibraryDefault: return m_defaultColor;
                case ColorSource.Custom: return _word.customColor;
                case ColorSource.Shield: return GameConfig.Instance.uiSettings.shieldColor;
                case ColorSource.ActionResource: return _word.actionResource.Color;
                default: throw new ArgumentOutOfRangeException();
            }
        }

#if UNITY_EDITOR
        private const string ICON_SPRITE_ASSET_PATH = "Assets/_GameAssets/Resources/Sprite Assets/AccentWordIcons.asset";
        private const string ICON_ATLAS_PATH = "Assets/_GameAssets/Resources/Sprite Assets/AccentWordIcons.png";
        private const int ICON_SIZE = 128;
        private const int ICON_PADDING = 8;
        private const int CELL_SIZE = ICON_SIZE + ICON_PADDING * 2;

        private void OnValidate()
        {
            ForgetWords();

            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null)
                    RefreshIconsAndLabels();
            };
        }

        public static void RefreshWords()
        {
            AccentWordLibrary _library = Resources.Load<AccentWordLibrary>(nameof(AccentWordLibrary));
            _library.ForgetWords();
            _library.RefreshIconsAndLabels();
        }

        private void RefreshIconsAndLabels()
        {
            if (IsIconSpriteAssetOutdated())
                RebuildIconSpriteAsset();

            RefreshLabels();
        }

        [Button]
        public void RebuildIconSpriteAsset()
        {
            List<Sprite> _icons = CollectIcons();
            ThrowIfIconNamesCollide(_icons);

            int _columns = Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(1, _icons.Count)));
            List<RectInt> _rects = new List<RectInt>(_icons.Count);

            WriteAtlas(_icons, _columns, _rects);
            WriteSpriteAsset(_icons, _rects);
            RefreshLabels();
        }

        private List<Sprite> CollectIcons()
        {
            return WordsAndEffects.Where(_word => _word.icon != null).Select(_word => _word.icon).Distinct().ToList();
        }

        private bool IsIconSpriteAssetOutdated()
        {
            if (m_iconSpriteAsset == null)
                return true;

            HashSet<string> _iconNames = new HashSet<string>(CollectIcons().Select(_icon => _icon.name));
            return !_iconNames.SetEquals(m_iconSpriteAsset.spriteCharacterTable.Select(_character => _character.name));
        }

        private static void ThrowIfIconNamesCollide(List<Sprite> _icons)
        {
            IGrouping<string, Sprite> _collision = _icons.GroupBy(_icon => _icon.name.ToUpperInvariant()).FirstOrDefault(_group => _group.Count() > 1);

            if (_collision != null)
                throw new InvalidOperationException($"Two different accent word icons are named {_collision.First().name}. Rename one of the sprites.");
        }

        private static void WriteAtlas(List<Sprite> _icons, int _columns, List<RectInt> _rects)
        {
            int _atlasSize = _columns * CELL_SIZE;
            Texture2D _atlas = new Texture2D(_atlasSize, _atlasSize, TextureFormat.RGBA32, false);
            _atlas.SetPixels32(new Color32[_atlasSize * _atlasSize]);

            RenderTexture _previous = RenderTexture.active;

            for (int i = 0; i < _icons.Count; i++)
            {
                Sprite _icon = _icons[i];
                Rect _source = _icon.rect;
                float _scale = ICON_SIZE / Mathf.Max(_source.width, _source.height);
                int _width = Mathf.RoundToInt(_source.width * _scale);
                int _height = Mathf.RoundToInt(_source.height * _scale);
                Vector2 _textureSize = new Vector2(_icon.texture.width, _icon.texture.height);

                RenderTexture _target = RenderTexture.GetTemporary(_width, _height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(_icon.texture, _target, _source.size / _textureSize, _source.position / _textureSize);

                RectInt _rect = new RectInt(i % _columns * CELL_SIZE + ICON_PADDING, i / _columns * CELL_SIZE + ICON_PADDING, _width, _height);
                RenderTexture.active = _target;
                _atlas.ReadPixels(new Rect(0, 0, _width, _height), _rect.x, _rect.y);
                RenderTexture.active = _previous;
                RenderTexture.ReleaseTemporary(_target);
                _rects.Add(_rect);
            }

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ICON_ATLAS_PATH));
            System.IO.File.WriteAllBytes(ICON_ATLAS_PATH, _atlas.EncodeToPNG());
            DestroyImmediate(_atlas);

            UnityEditor.AssetDatabase.ImportAsset(ICON_ATLAS_PATH);

            UnityEditor.TextureImporter _importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(ICON_ATLAS_PATH);
            _importer.textureType = UnityEditor.TextureImporterType.Default;
            _importer.alphaIsTransparency = true;
            _importer.mipmapEnabled = true;
            _importer.npotScale = UnityEditor.TextureImporterNPOTScale.None;
            _importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
            _importer.wrapMode = TextureWrapMode.Clamp;
            _importer.SaveAndReimport();
        }

        private void WriteSpriteAsset(List<Sprite> _icons, List<RectInt> _rects)
        {
            TMP_SpriteAsset _spriteAsset = LoadOrCreateSpriteAsset();

            FaceInfo _faceInfo = new FaceInfo();
            _faceInfo.pointSize = ICON_SIZE;
            _faceInfo.scale = 1f;
            _spriteAsset.faceInfo = _faceInfo;

            _spriteAsset.spriteCharacterTable.Clear();
            _spriteAsset.spriteGlyphTable.Clear();

            for (int i = 0; i < _icons.Count; i++)
            {
                RectInt _rect = _rects[i];
                float _bottom = m_iconVerticalOffset * ICON_SIZE / m_iconScale + (ICON_SIZE - _rect.height) * 0.5f;
                GlyphMetrics _metrics = new GlyphMetrics(_rect.width, _rect.height, 0f, _bottom + _rect.height, _rect.width);
                TMP_SpriteGlyph _glyph = new TMP_SpriteGlyph((uint)i, _metrics, new GlyphRect(_rect.x, _rect.y, _rect.width, _rect.height), m_iconScale, 0);

                _spriteAsset.spriteGlyphTable.Add(_glyph);
                _spriteAsset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, _glyph) { name = _icons[i].name, scale = 1f });
            }

            _spriteAsset.UpdateLookupTables();
            UnityEditor.EditorUtility.SetDirty(_spriteAsset);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(_spriteAsset);

            if (m_iconSpriteAsset == _spriteAsset)
                return;

            m_iconSpriteAsset = _spriteAsset;
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
        }

        private static TMP_SpriteAsset LoadOrCreateSpriteAsset()
        {
            TMP_SpriteAsset _spriteAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(ICON_SPRITE_ASSET_PATH);

            if (_spriteAsset != null)
                return _spriteAsset;

            _spriteAsset = CreateInstance<TMP_SpriteAsset>();
            UnityEditor.AssetDatabase.CreateAsset(_spriteAsset, ICON_SPRITE_ASSET_PATH);

            UnityEditor.SerializedObject _serialized = new UnityEditor.SerializedObject(_spriteAsset);
            _serialized.FindProperty("m_Version").stringValue = "1.1.0";
            _serialized.ApplyModifiedPropertiesWithoutUndo();

            Texture2D _atlas = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_ATLAS_PATH);
            Material _material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = _spriteAsset.name + " Material" };
            _material.SetTexture("_MainTex", _atlas);
            UnityEditor.AssetDatabase.AddObjectToAsset(_material, _spriteAsset);

            _spriteAsset.spriteSheet = _atlas;
            _spriteAsset.material = _material;
            return _spriteAsset;
        }

        private static void RefreshLabels()
        {
            foreach (AccentText _label in Resources.FindObjectsOfTypeAll<AccentText>())
            {
                if (_label.isActiveAndEnabled)
                    _label.Refresh();
            }
        }
#endif
    }
}
