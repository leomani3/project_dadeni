using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Cards.Conditions;
using Deckbuilder.Effects;
using Deckbuilder.Grid;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Deckbuilder.EditorTools
{
    public class CardEditorWindow : EditorWindow
    {
        private const string CARD_FOLDER = "Assets/_GameAssets/Objects/Cards";
        private const string CARD_PREFAB_PATH = "Assets/_GameAssets/Prefabs/Cards/Card.prefab";
        private const string STYLE_PATH = "Assets/_GameAssets/Scripts/Editor/CardEditorWindow.uss";
        private const long LIBRARY_REFRESH_DELAY = 250;
        private const string DEFAULT_RESOURCE = "ActionPoints";
        private const string UPGRADED_SUFFIX = "Upgraded";
        private const string CHANGED_CLASS = "changed";
        private const string ACTIONS_PROPERTY = "m_actions";
        private const string CONDITION_PROPERTY = "m_condition";

        private static readonly HashSet<string> OptionFields = new HashSet<string> { "m_delayInTurns", "m_maxActivations", "m_staysOnTargetCell", "m_lookedAtCount", "m_typeFilter" };
        private static readonly string[] VariantProperties = { "m_cost", "m_costResource", "m_exhausts", "m_requiresLineOfSight", "m_targetZone", "m_effectZone" };

        private readonly List<Action> m_refreshers = new List<Action>();
        private readonly HashSet<string> m_openOptions = new HashSet<string>();
        private readonly Dictionary<Type, Dictionary<string, string>> m_visibilityConditions = new Dictionary<Type, Dictionary<string, string>>();

        [SerializeField] private CardConfig m_card;
        [SerializeField] private string m_search = string.Empty;
        [SerializeField] private int m_typeFilter = -1;

        private SerializedObject m_serialized;
        private string m_structure;
        private CardRenderer m_renderer;
        private ScrollView m_library;
        private IVisualElementScheduledItem m_libraryRefresh;
        private ScrollView m_editor;
        private VisualElement m_previews;
        private VisualElement m_creation;

        [MenuItem("Deckbuilder/Card Editor")]
        public static void Open()
        {
            CardEditorWindow _window = GetWindow<CardEditorWindow>();
            _window.titleContent = new GUIContent("Card Editor");
            _window.minSize = new Vector2(1100f, 600f);
            _window.Show();
        }

        public static void Open(CardConfig _card)
        {
            Open();
            GetWindow<CardEditorWindow>().Select(_card);
        }

        [OnOpenAsset]
        private static bool OpenCardAsset(EntityId _entityId, int _line)
        {
            if (!(EditorUtility.EntityIdToObject(_entityId) is CardConfig _card))
                return false;

            Open(_card);
            return true;
        }

        [InitializeOnLoadMethod]
        private static void AddInspectorButton()
        {
            UnityEditor.Editor.finishedDefaultHeaderGUI += _inspector =>
            {
                if (_inspector.target is CardConfig _card && _inspector.targets.Length == 1 && GUILayout.Button("Open in Card Editor", GUILayout.Height(24f)))
                    Open(_card);
            };
        }

        [MenuItem("Deckbuilder/Cards/Validate")]
        public static void ValidateMenu()
        {
            List<string> _problems = Validate();
            Debug.Log(_problems.Count == 0 ? "Cards: no problems." : $"Cards: {_problems.Count} problem(s).\n  " + string.Join("\n  ", _problems));
        }

        public static List<string> Validate()
        {
            List<CardConfig> _cards = LoadAssets<CardConfig>();
            return _cards.SelectMany(_card => FindProblems(_card, _cards).Select(_problem => $"{_card.name}: {_problem}")).ToList();
        }

        private void OnDisable()
        {
            m_renderer?.Dispose();
            m_renderer = null;
        }

        private void CreateGUI()
        {
            m_renderer = new CardRenderer();
            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLE_PATH));
            rootVisualElement.AddToClassList("root");
            rootVisualElement.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            TwoPaneSplitView _outer = new TwoPaneSplitView(0, 230f, TwoPaneSplitViewOrientation.Horizontal) { viewDataKey = "card-editor-library" };
            TwoPaneSplitView _inner = new TwoPaneSplitView(1, 480f, TwoPaneSplitViewOrientation.Horizontal) { viewDataKey = "card-editor-preview-pane" };
            rootVisualElement.Add(_outer);

            _outer.Add(BuildLibraryPane());
            _outer.Add(_inner);

            m_editor = new ScrollView(ScrollViewMode.Vertical);
            m_editor.AddToClassList("editor");
            _inner.Add(m_editor);

            ScrollView _previewPane = new ScrollView(ScrollViewMode.Vertical);
            _previewPane.AddToClassList("previews");
            m_previews = _previewPane.contentContainer;
            _inner.Add(_previewPane);

            Select(m_card != null ? m_card : LoadAssets<CardConfig>().FirstOrDefault());
        }

        private void OnProjectChange()
        {
            if (m_library == null)
                return;

            if (m_card == null)
                Select(LoadAssets<CardConfig>().FirstOrDefault());
            else
                RefreshLibrary();
        }

        private void OnSelectionChange()
        {
            if (m_library != null && Selection.activeObject is CardConfig _card && _card != m_card)
                Select(_card);
        }

        private void OnKeyDown(KeyDownEvent _event)
        {
            if (_event.keyCode != KeyCode.S || !_event.actionKey || m_card == null)
                return;

            Save();
            _event.StopPropagation();
        }

        private void Save()
        {
            m_serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(m_card);
            ShowNotification(new GUIContent($"Saved {m_card.Title}"), 0.8f);
            OnCardChanged();
        }

        public void Select(CardConfig _card)
        {
            m_card = _card;
            m_openOptions.Clear();
            RebuildEditor();
            RefreshLibrary();
            m_editor.scrollOffset = Vector2.zero;
        }

        private VisualElement BuildLibraryPane()
        {
            VisualElement _pane = new VisualElement();
            _pane.AddToClassList("library");

            TextField _searchField = new TextField { value = m_search };
            _searchField.textEdition.placeholder = "Search name, id or text";
            _searchField.RegisterValueChangedCallback(_event =>
            {
                m_search = _event.newValue;
                RefreshLibrary();
            });
            _pane.Add(_searchField);

            VisualElement _filters = AddRow(_pane, "segments");
            List<Button> _buttons = new List<Button>();
            AddFilter("All", -1);

            foreach (CardType _type in Enum.GetValues(typeof(CardType)))
                AddFilter(_type.ToString(), (int)_type);

            m_library = new ScrollView(ScrollViewMode.Vertical);
            m_library.AddToClassList("library-list");
            _pane.Add(m_library);
            m_libraryRefresh = m_library.schedule.Execute(RefreshLibrary);
            m_libraryRefresh.Pause();

            m_creation = AddRow(_pane, "creation");
            ShowCreationButton();
            return _pane;

            void AddFilter(string _label, int _value)
            {
                Button _button = new Button { text = _label };
                _button.EnableInClassList("selected", m_typeFilter == _value);
                _button.clicked += () =>
                {
                    m_typeFilter = _value;
                    _buttons.ForEach(_other => _other.EnableInClassList("selected", _other == _button));
                    RefreshLibrary();
                };
                _buttons.Add(_button);
                _filters.Add(_button);
            }
        }

        private void RefreshLibrary()
        {
            Vector2 _scroll = m_library.scrollOffset;
            m_library.Clear();
            List<CardConfig> _cards = LoadAssets<CardConfig>();

            foreach (IGrouping<CardType, CardConfig> _group in _cards.Where(IsShown).OrderBy(_card => _card.Type).ThenBy(_card => _card.Title, StringComparer.OrdinalIgnoreCase).GroupBy(_card => _card.Type))
            {
                AddLabel(m_library, $"{_group.Key} ({_group.Count()})", "library-group");

                foreach (CardConfig _card in _group)
                    m_library.Add(BuildLibraryRow(_card, _cards));
            }

            if (m_library.childCount == 0)
                AddLabel(m_library, "No card matches.", "muted");

            m_library.scrollOffset = _scroll;
        }

        private bool IsShown(CardConfig _card)
        {
            if (m_typeFilter >= 0 && (int)_card.Type != m_typeFilter)
                return false;

            return string.IsNullOrWhiteSpace(m_search)
                || new[] { _card.Title, _card.Id, _card.name, DescribeVariant(_card, false), DescribeVariant(_card, true) }.Any(_text => _text != null && _text.IndexOf(m_search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private VisualElement BuildLibraryRow(CardConfig _card, List<CardConfig> _cards)
        {
            VisualElement _row = new VisualElement();
            _row.AddToClassList("library-row");
            _row.AddToClassList(_card.Type.ToString().ToLowerInvariant());
            _row.EnableInClassList("selected", _card == m_card);
            _row.Add(new Image { sprite = _card.Illustration, scaleMode = ScaleMode.ScaleToFit });

            VisualElement _texts = new VisualElement();
            _texts.AddToClassList("library-texts");
            AddLabel(_texts, (EditorUtility.IsDirty(_card) ? "* " : string.Empty) + (string.IsNullOrEmpty(_card.Title) ? _card.name : _card.Title), "library-title");
            AddLabel(_texts, $"{DescribeCost(_card, false)}  ›  {DescribeCost(_card, true)}", "muted");
            _row.Add(_texts);

            List<string> _problems = FindProblems(_card, _cards);

            if (_problems.Count > 0)
                AddLabel(_row, "!", "badge").tooltip = string.Join("\n", _problems);

            _row.tooltip = DescribeVariant(_card, false);
            _row.RegisterCallback<ClickEvent>(_event => Select(_card));
            return _row;
        }

        private void ShowCreationButton()
        {
            m_creation.Clear();
            AddButton(m_creation, "+ New card", () => ShowCreationField(string.Empty, CreateCard)).AddToClassList("new-card");
        }

        private void ShowCreationField(string _initialName, Action<string> _create)
        {
            m_creation.Clear();
            TextField _field = new TextField { value = _initialName };
            _field.textEdition.placeholder = "Card name, then Enter";
            m_creation.Add(_field);
            AddButton(m_creation, "Create", Confirm);
            AddButton(m_creation, "✕", ShowCreationButton);
            _field.schedule.Execute(() => _field.Focus());
            _field.RegisterCallback<KeyDownEvent>(_event =>
            {
                if (_event.keyCode == KeyCode.Return || _event.keyCode == KeyCode.KeypadEnter)
                    Confirm();
                else if (_event.keyCode == KeyCode.Escape)
                    ShowCreationButton();
            }, TrickleDown.TrickleDown);

            void Confirm()
            {
                string _name = _field.value.Trim();

                if (BuildAssetName(_name) == "Card")
                    return;

                ShowCreationButton();
                _create(_name);
            }
        }

        private void CreateCard(string _title)
        {
            CardConfig _card = CreateInstance<CardConfig>();
            ActionResourceConfig _resource = LoadAssets<ActionResourceConfig>().First(_asset => _asset.name == DEFAULT_RESOURCE);
            SerializedObject _serialized = new SerializedObject(_card);

            foreach (string _suffix in new[] { string.Empty, UPGRADED_SUFFIX })
            {
                _serialized.FindProperty("m_cost" + _suffix).intValue = 1;
                _serialized.FindProperty("m_costResource" + _suffix).objectReferenceValue = _resource;
            }

            AddAsset(_card, _serialized, _title);
        }

        private void DuplicateCard(string _title)
        {
            CardConfig _card = Instantiate(m_card);
            AddAsset(_card, new SerializedObject(_card), _title);
        }

        private void AddAsset(CardConfig _card, SerializedObject _serialized, string _title)
        {
            _serialized.FindProperty("m_title").stringValue = _title;
            _serialized.FindProperty("m_id").stringValue = BuildId(_title);
            _serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(_card, AssetDatabase.GenerateUniqueAssetPath($"{CARD_FOLDER}/{BuildAssetName(_title)}.asset"));
            AssetDatabase.SaveAssetIfDirty(_card);
            Select(_card);
        }

        private void DeleteCard()
        {
            List<string> _decks = FindDecks(m_card);
            string _usage = _decks.Count == 0 ? "No starting deck uses it." : "Used in: " + string.Join(", ", _decks);

            if (!EditorUtility.DisplayDialog("Delete card", $"Move '{m_card.Title}' to the trash?\n\n{_usage}\nCards and effects that create it are not checked.", "Move to trash", "Cancel"))
                return;

            AssetDatabase.MoveAssetToTrash(AssetDatabase.GetAssetPath(m_card));
            Select(LoadAssets<CardConfig>().FirstOrDefault());
        }

        private void RebuildEditor()
        {
            m_refreshers.Clear();
            m_editor.Clear();
            m_previews.Clear();

            if (m_card == null)
            {
                AddLabel(m_editor, "Create a card to start.", "muted");
                return;
            }

            m_serialized = new SerializedObject(m_card);
            m_structure = ReadStructure();

            VisualElement _content = new VisualElement();
            m_editor.Add(_content);
            BuildToolbar(_content);
            BuildIdentity(_content);
            BuildProblems(_content);
            BuildRules(_content);
            BuildActions(_content);
            BuildPreviews();

            _content.Bind(m_serialized);
            _content.TrackSerializedObjectValue(m_serialized, _ => OnCardChanged());
            RunRefreshers();
        }

        private void OnCardChanged()
        {
            m_serialized.Update();

            if (m_structure != ReadStructure())
            {
                Vector2 _scroll = m_editor.scrollOffset;
                RebuildEditor();
                m_editor.schedule.Execute(() => m_editor.scrollOffset = _scroll);
            }
            else
            {
                RunRefreshers();
            }

            m_libraryRefresh.ExecuteLater(LIBRARY_REFRESH_DELAY);
        }

        private void RunRefreshers()
        {
            foreach (Action _refresher in m_refreshers)
                _refresher();
        }

        private void Edit(Action _change)
        {
            m_serialized.Update();
            _change();
            m_serialized.ApplyModifiedProperties();
            OnCardChanged();
        }

        private string ReadStructure()
        {
            StringBuilder _builder = new StringBuilder(m_card.Type.ToString());
            SerializedProperty _property = m_serialized.GetIterator();

            while (_property.NextVisible(true))
            {
                if (_property.propertyType == SerializedPropertyType.ManagedReference)
                    _builder.Append(_property.propertyPath).Append(_property.managedReferenceFullTypename);
                else if (_property.propertyType == SerializedPropertyType.ArraySize)
                    _builder.Append(_property.intValue);
            }

            return _builder.ToString();
        }

        private void BuildToolbar(VisualElement _parent)
        {
            VisualElement _toolbar = AddRow(_parent, "toolbar");
            Label _file = AddLabel(_toolbar, string.Empty, "muted");
            _file.AddToClassList("grow");
            m_refreshers.Add(() => _file.text = m_card.name + (EditorUtility.IsDirty(m_card) ? "   unsaved changes" : string.Empty));
            AddButton(_toolbar, "Show in Project", () => EditorGUIUtility.PingObject(m_card));
            AddButton(_toolbar, "Duplicate", () => ShowCreationField(m_card.Title + " Copy", DuplicateCard));
            AddButton(_toolbar, "Delete", DeleteCard);
            AddButton(_toolbar, "Save", Save).AddToClassList("primary");
        }

        private void BuildIdentity(VisualElement _parent)
        {
            VisualElement _section = AddRow(_parent, "identity");
            VisualElement _art = new VisualElement();
            _art.AddToClassList("art");
            _section.Add(_art);
            Image _image = new Image { scaleMode = ScaleMode.ScaleToFit };
            _art.Add(_image);
            PropertyField _illustration = new PropertyField(m_serialized.FindProperty("m_illustration"), string.Empty);
            _illustration.RegisterValueChangeCallback(_ => AssignIllustrationOutline());
            _art.Add(_illustration);
            m_refreshers.Add(() => _image.sprite = m_card.Illustration);

            VisualElement _fields = new VisualElement();
            _fields.AddToClassList("grow");
            _section.Add(_fields);

            TextField _title = new TextField { isDelayed = true };
            _title.AddToClassList("title-field");
            _title.BindProperty(m_serialized.FindProperty("m_title"));
            _fields.Add(_title);

            VisualElement _idRow = AddRow(_fields, "line");
            AddLabel(_idRow, "Id", "line-label");
            TextField _id = new TextField { isDelayed = true };
            _id.AddToClassList("grow");
            _id.BindProperty(m_serialized.FindProperty("m_id"));
            _idRow.Add(_id);
            AddButton(_idRow, "From title", () => Edit(() => m_serialized.FindProperty("m_id").stringValue = BuildId(m_card.Title)));

            VisualElement _typeRow = AddRow(_fields, "line");
            AddLabel(_typeRow, "Type", "line-label");
            VisualElement _segments = AddRow(_typeRow, "segments");

            foreach (CardType _type in Enum.GetValues(typeof(CardType)))
            {
                Button _button = AddButton(_segments, _type.ToString(), () => Edit(() => m_serialized.FindProperty("m_type").intValue = (int)_type));
                _button.AddToClassList(_type.ToString().ToLowerInvariant());
                m_refreshers.Add(() => _button.EnableInClassList("selected", m_card.Type == _type));
            }

            VisualElement _rarityRow = AddRow(_fields, "line");
            AddLabel(_rarityRow, "Rarity", "line-label");
            VisualElement _raritySegments = AddRow(_rarityRow, "segments");

            foreach (CardRarity _rarity in Enum.GetValues(typeof(CardRarity)))
            {
                Button _button = AddButton(_raritySegments, _rarity.ToString(), () => Edit(() => m_serialized.FindProperty("m_rarity").intValue = (int)_rarity));
                m_refreshers.Add(() => _button.EnableInClassList("selected", m_card.Rarity == _rarity));
            }

            VisualElement _castRow = AddRow(_fields, "line");
            AddLabel(_castRow, "Animation", "line-label");
            PropertyField _cast = new PropertyField(m_serialized.FindProperty("m_castStyle"), string.Empty);
            _cast.AddToClassList("grow");
            _castRow.Add(_cast);

            AddIllustrationRow(_fields, "Position", "m_illustrationPosition");
            AddIllustrationRow(_fields, "Height", "m_illustrationHeight");
            AddIllustrationRow(_fields, "Over frame", "m_illustrationCoversLowerFrame");
        }

        private void AssignIllustrationOutline()
        {
            string _path = AssetDatabase.GetAssetPath(m_card.Illustration).Replace("_subject.png", CardOutlineImporter.FILE_SUFFIX);
            Texture2D _outline = AssetDatabase.LoadAssetAtPath<Texture2D>(_path);

            if (_outline != m_card.IllustrationOutline)
                Edit(() => m_serialized.FindProperty("m_illustrationOutline").objectReferenceValue = _outline);
        }

        private void AddIllustrationRow(VisualElement _parent, string _label, string _propertyName)
        {
            VisualElement _row = AddRow(_parent, "line");
            AddLabel(_row, _label, "line-label");
            PropertyField _field = new PropertyField(m_serialized.FindProperty(_propertyName), string.Empty);
            _field.AddToClassList("grow");
            _row.Add(_field);
        }

        private void BuildProblems(VisualElement _parent)
        {
            VisualElement _list = new VisualElement();
            _list.AddToClassList("problems");
            _parent.Add(_list);

            m_refreshers.Add(() =>
            {
                _list.Clear();
                List<string> _problems = FindProblems(m_card, LoadAssets<CardConfig>());
                _list.style.display = _problems.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

                foreach (string _problem in _problems)
                    AddLabel(_list, "!  " + _problem, "problem");
            });
        }

        private void BuildRules(VisualElement _parent)
        {
            VisualElement _header = AddRow(_parent, "columns-header");
            AddLabel(_header, "Rules", "row-label");
            AddLabel(_header, "BASE", "column-title");
            VisualElement _upgraded = AddRow(_header, "column-title");
            AddLabel(_upgraded, "UPGRADED", "upgraded-title");
            Button _copy = AddButton(_upgraded, "Reset to base", () => Edit(CopyBaseToUpgraded));
            _copy.tooltip = "Copies every rule and action of the base card over the upgraded one.";

            AddRuleRow(_parent, "Cost", "m_cost", "m_costResource", BuildCostCell);

            if (!m_card.IsPower)
            {
                AddRuleRow(_parent, "Exhausts", "m_exhausts", null, BuildToggleCell);
                AddRuleRow(_parent, "Line of sight", "m_requiresLineOfSight", null, BuildToggleCell);
                AddRuleRow(_parent, "Can target", "m_targetZone", null, (_cell, _suffix) => BuildZoneCell(_cell, "m_targetZone" + _suffix, "The caster's cell"));
            }
            else
            {
                AddLabel(_parent, "A power always targets its caster, exhausts and ignores line of sight.", "note");
            }

            AddRuleRow(_parent, "Effect zone", "m_effectZone", null, (_cell, _suffix) => BuildZoneCell(_cell, "m_effectZone" + _suffix, "The targeted cell"));

            void BuildToggleCell(VisualElement _cell, string _suffix)
            {
                string _path = _cell.userData + _suffix;
                Toggle _toggle = new Toggle();
                _toggle.BindProperty(m_serialized.FindProperty(_path));
                _cell.Add(_toggle);
                Label _text = AddLabel(_cell, string.Empty, "muted");
                m_refreshers.Add(() => _text.text = m_serialized.FindProperty(_path).boolValue ? "Yes" : "No");
            }
        }

        private void AddRuleRow(VisualElement _parent, string _label, string _property, string _secondProperty, Action<VisualElement, string> _build)
        {
            VisualElement _row = AddRow(_parent, "rule-row");
            AddLabel(_row, _label, "row-label");

            foreach (string _suffix in new[] { string.Empty, UPGRADED_SUFFIX })
            {
                VisualElement _cell = AddRow(_row, "cell");
                _cell.userData = _property;
                _build(_cell, _suffix);

                if (_suffix.Length > 0)
                    m_refreshers.Add(() => _cell.EnableInClassList(CHANGED_CLASS, IsUpgradeChanging(_property) || (_secondProperty != null && IsUpgradeChanging(_secondProperty))));
            }
        }

        private bool IsUpgradeChanging(string _property)
        {
            return !SerializedProperty.DataEquals(m_serialized.FindProperty(_property), m_serialized.FindProperty(_property + UPGRADED_SUFFIX));
        }

        private void BuildCostCell(VisualElement _cell, string _suffix)
        {
            PropertyField _cost = new PropertyField(m_serialized.FindProperty("m_cost" + _suffix), string.Empty);
            _cost.AddToClassList("number");
            _cell.Add(_cost);
            _cell.Add(BuildAssetPicker("m_costResource" + _suffix, typeof(ActionResourceConfig)));
        }

        private void BuildZoneCell(VisualElement _cell, string _path, string _singleText)
        {
            string _shapePath = _path + ".m_shape";
            string _rangePath = _path + ".m_range";

            EnumField _shape = new EnumField(GridShape.Single);
            _shape.AddToClassList("shape");
            _cell.Add(_shape);
            Label _single = AddLabel(_cell, _singleText, "muted");
            VisualElement _distances = AddRow(_cell, "distances");
            AddLabel(_distances, "from", "muted");
            IntegerField _min = new IntegerField { isDelayed = true, tooltip = "Distance in cells of the nearest cell, counted without diagonals. 0 includes the centre." };
            _min.AddToClassList("number");
            _distances.Add(_min);
            AddLabel(_distances, "to", "muted");
            IntegerField _max = new IntegerField { isDelayed = true, tooltip = "Distance in cells of the farthest cell. A square counts diagonals as one." };
            _max.AddToClassList("number");
            _distances.Add(_max);

            _shape.RegisterValueChangedCallback(_event => Edit(() =>
            {
                m_serialized.FindProperty(_shapePath).intValue = (int)(GridShape)_event.newValue;

                if ((GridShape)_event.newValue == GridShape.Single)
                    m_serialized.FindProperty(_rangePath).vector2IntValue = new Vector2Int(0, 1);
            }));
            _min.RegisterValueChangedCallback(_event => SetDistances(_event.newValue, Mathf.Max(_event.newValue, _max.value)));
            _max.RegisterValueChangedCallback(_event => SetDistances(Mathf.Min(_min.value, _event.newValue), _event.newValue));

            m_refreshers.Add(() =>
            {
                GridShape _value = (GridShape)m_serialized.FindProperty(_shapePath).intValue;
                Vector2Int _range = m_serialized.FindProperty(_rangePath).vector2IntValue;
                int _reach = Mathf.Max(_range.y, 1) - 1;
                _shape.SetValueWithoutNotify(_value);
                _min.SetValueWithoutNotify(Mathf.Clamp(_range.x, 0, _reach));
                _max.SetValueWithoutNotify(_reach);
                _distances.style.display = _value == GridShape.Single ? DisplayStyle.None : DisplayStyle.Flex;
                _single.style.display = _value == GridShape.Single ? DisplayStyle.Flex : DisplayStyle.None;
            });

            void SetDistances(int _from, int _to)
            {
                Edit(() => m_serialized.FindProperty(_rangePath).vector2IntValue = new Vector2Int(Mathf.Max(0, _from), Mathf.Max(0, _to) + 1));
            }
        }

        private void BuildActions(VisualElement _parent)
        {
            AddLabel(_parent, "Actions, applied from top to bottom", "section-title");
            int _rowCount = Mathf.Max(m_card.GetActions(false).Count, m_card.GetActions(true).Count);

            for (int i = 0; i < _rowCount; i++)
            {
                VisualElement _row = AddRow(_parent, "action-row");
                AddLabel(_row, (i + 1).ToString(), "action-index");
                BuildActionSlot(_row, false, i);
                BuildActionSlot(_row, true, i);
            }

            VisualElement _footer = AddRow(_parent, "action-row");
            AddLabel(_footer, string.Empty, "action-index");

            foreach (string _path in new[] { ACTIONS_PROPERTY, ACTIONS_PROPERTY + UPGRADED_SUFFIX })
            {
                VisualElement _slot = new VisualElement();
                _slot.AddToClassList("action-slot");
                _footer.Add(_slot);
                AddAddButton(_slot, _path, "+ Add action");
            }
        }

        private void BuildActionSlot(VisualElement _row, bool _upgraded, int _index)
        {
            VisualElement _slot = new VisualElement();
            _slot.AddToClassList("action-slot");
            _row.Add(_slot);

            string _listPath = ACTIONS_PROPERTY + (_upgraded ? UPGRADED_SUFFIX : string.Empty);
            string _otherListPath = ACTIONS_PROPERTY + (_upgraded ? string.Empty : UPGRADED_SUFFIX);

            if (_index < m_card.GetActions(_upgraded).Count)
            {
                bool _hasCounterpart = _index < m_card.GetActions(!_upgraded).Count;
                BuildActionBlock(_slot, _listPath, _index, _upgraded && _hasCounterpart ? ElementPath(_otherListPath, _index) : null, _upgraded && !_hasCounterpart);
                return;
            }

            VisualElement _empty = AddRow(_slot, "empty-slot");
            AddLabel(_empty, _upgraded ? "Removed by the upgrade" : "Added by the upgrade", "muted");
            AddButton(_empty, _upgraded ? "Copy from base" : "Copy from upgraded", () => Edit(() => Insert(_listPath, GetList(_listPath).arraySize, Clone(GetAction(ElementPath(_otherListPath, _index))))));
        }

        private void BuildActionBlock(VisualElement _parent, string _listPath, int _index, string _comparedPathOrNull, bool _isAdded)
        {
            string _path = ElementPath(_listPath, _index);
            CardAction _action = GetAction(_path);

            VisualElement _block = new VisualElement();
            _block.AddToClassList("action-block");
            _parent.Add(_block);

            if (_action == null)
            {
                AddLabel(_block, "Missing action type", "problem");
                AddButton(_block, "Remove", () => Edit(() => GetList(_listPath).DeleteArrayElementAtIndex(_index)));
                return;
            }

            _block.AddToClassList(GetCategory(_action.GetType()).ToLowerInvariant());
            _block.EnableInClassList("added", _isAdded);

            VisualElement _header = AddRow(_block, "action-header");
            Label _sentence = AddLabel(_header, string.Empty, "sentence");
            AddIconButton(_header, "↑", "Move up", () => Move(_index - 1)).SetEnabled(_index > 0);
            AddIconButton(_header, "↓", "Move down", () => Move(_index + 1)).SetEnabled(_index < GetList(_listPath).arraySize - 1);
            AddIconButton(_header, "…", "More", ShowMenu);
            AddIconButton(_header, "✕", "Remove", () => Edit(() => GetList(_listPath).DeleteArrayElementAtIndex(_index)));

            m_refreshers.Add(() =>
            {
                bool _isComplete = TryDescribe(m_serialized.FindProperty(_path), out string _text);
                _sentence.text = _text;
                _sentence.EnableInClassList("incomplete", !_isComplete);
            });

            CardAction _compared = _comparedPathOrNull != null ? GetAction(_comparedPathOrNull) : null;
            string _comparedPath = _compared != null && _compared.GetType() == _action.GetType() ? _comparedPathOrNull : null;
            _block.EnableInClassList(CHANGED_CLASS, _comparedPathOrNull != null && _comparedPath == null);
            BuildFields(_block, _path, _comparedPath, _action is ConditionalCardAction ? "Only if" : GetNicifiedName(_action.GetType()));

            void Move(int _newIndex)
            {
                Edit(() => GetList(_listPath).MoveArrayElement(_index, _newIndex));
            }

            void ShowMenu()
            {
                GenericMenu _menu = new GenericMenu();
                _menu.AddItem(new GUIContent("Duplicate"), false, () => Edit(() => Insert(_listPath, _index + 1, Clone(GetAction(_path)))));
                bool _isTopLevel = _listPath == ACTIONS_PROPERTY || _listPath == ACTIONS_PROPERTY + UPGRADED_SUFFIX;

                if (_isTopLevel)
                {
                    string _otherPath = _listPath == ACTIONS_PROPERTY ? ACTIONS_PROPERTY + UPGRADED_SUFFIX : ACTIONS_PROPERTY;
                    string _otherName = _listPath == ACTIONS_PROPERTY ? "upgraded" : "base";
                    _menu.AddItem(new GUIContent($"Add a copy to {_otherName}"), false, () => Edit(() => Insert(_otherPath, GetList(_otherPath).arraySize, Clone(GetAction(_path)))));

                    if (_index < GetList(_otherPath).arraySize)
                        _menu.AddItem(new GUIContent($"Replace action {_index + 1} of {_otherName}"), false, () => Edit(() => m_serialized.FindProperty(ElementPath(_otherPath, _index)).managedReferenceValue = Clone(GetAction(_path))));
                }

                foreach (Type _type in GetConcreteTypes<CardCondition>())
                    _menu.AddItem(new GUIContent("Only if.../" + GetNicifiedName(_type)), false, () => Edit(() => WrapInCondition(_path, _type)));

                _menu.ShowAsContext();
            }
        }

        private void BuildFields(VisualElement _block, string _path, string _comparedPathOrNull, string _typeName)
        {
            VisualElement _fields = AddRow(_block, "fields");
            AddLabel(_fields, _typeName, "type-name");
            List<(VisualElement element, string name)> _options = new List<(VisualElement, string)>();

            foreach (string _name in ReadChildNames(_path))
            {
                string _childPath = $"{_path}.{_name}";
                string _comparedChildPath = _comparedPathOrNull != null ? $"{_comparedPathOrNull}.{_name}" : null;
                SerializedProperty _child = m_serialized.FindProperty(_childPath);

                if (_child.propertyType == SerializedPropertyType.ManagedReference)
                {
                    BuildCondition(_block, _childPath, _comparedChildPath);
                    continue;
                }

                if (_child.isArray && _child.propertyType == SerializedPropertyType.Generic)
                {
                    BuildNestedActions(_block, _childPath, _comparedChildPath);
                    continue;
                }

                VisualElement _field = BuildField(_child);
                _fields.Add(_field);
                bool _isOption = OptionFields.Contains(_name);

                if (_isOption)
                    _options.Add((_field, _name));

                m_refreshers.Add(() =>
                {
                    bool _isShown = IsFieldUsed(_path, _name) && (!_isOption || m_openOptions.Contains(_path) || !IsDefault(_path, _name));
                    _field.style.display = _isShown ? DisplayStyle.Flex : DisplayStyle.None;
                    _field.EnableInClassList(CHANGED_CLASS, _comparedChildPath != null && !SerializedProperty.DataEquals(m_serialized.FindProperty(_childPath), m_serialized.FindProperty(_comparedChildPath)));
                });
            }

            if (_options.Count == 0)
                return;

            Button _toggle = AddButton(_fields, string.Empty, () =>
            {
                if (!m_openOptions.Remove(_path))
                    m_openOptions.Add(_path);

                RunRefreshers();
            });
            _toggle.AddToClassList("options-toggle");

            m_refreshers.Add(() =>
            {
                bool _isOpen = m_openOptions.Contains(_path);
                _toggle.text = _isOpen ? "Fewer options" : "More options";
                _toggle.style.display = _options.Any(_option => IsFieldUsed(_path, _option.name) && IsDefault(_path, _option.name)) ? DisplayStyle.Flex : DisplayStyle.None;
            });
        }

        private void BuildCondition(VisualElement _block, string _path, string _comparedPathOrNull)
        {
            VisualElement _condition = new VisualElement();
            _condition.AddToClassList("condition");
            _block.Add(_condition);

            Button _picker = AddButton(_condition, string.Empty, null);
            _picker.AddToClassList("picker");
            _picker.text = "If: " + GetNicifiedName(m_serialized.FindProperty(_path).managedReferenceValue?.GetType());
            _picker.clicked += () =>
            {
                IEnumerable<MenuEntry> _entries = GetConcreteTypes<CardCondition>().Select(_type => new MenuEntry(GetNicifiedName(_type), null, () => Edit(() => m_serialized.FindProperty(_path).managedReferenceValue = Activator.CreateInstance(_type))));
                new SearchMenu("Condition", _entries).OpenBelow(_picker.worldBound);
            };

            object _value = m_serialized.FindProperty(_path).managedReferenceValue;

            if (_value == null)
                return;

            object _compared = _comparedPathOrNull != null ? m_serialized.FindProperty(_comparedPathOrNull).managedReferenceValue : null;
            BuildFields(_condition, _path, _compared != null && _compared.GetType() == _value.GetType() ? _comparedPathOrNull : null, string.Empty);
        }

        private void BuildNestedActions(VisualElement _block, string _listPath, string _comparedListPathOrNull)
        {
            VisualElement _nested = new VisualElement();
            _nested.AddToClassList("nested");
            _block.Add(_nested);
            int _comparedCount = _comparedListPathOrNull != null ? GetList(_comparedListPathOrNull).arraySize : 0;

            for (int i = 0; i < GetList(_listPath).arraySize; i++)
                BuildActionBlock(_nested, _listPath, i, i < _comparedCount ? ElementPath(_comparedListPathOrNull, i) : null, _comparedListPathOrNull != null && i >= _comparedCount);

            AddAddButton(_nested, _listPath, GetAction(_listPath.Substring(0, _listPath.LastIndexOf('.'))) is PlaceTrapCardAction ? "+ Add action to this trap" : "+ Add action to this condition");
        }

        private VisualElement BuildField(SerializedProperty _property)
        {
            VisualElement _container = new VisualElement();
            _container.AddToClassList("field");
            Type _pickedType = GetPickedAssetType(_property);

            if (_pickedType != null)
            {
                _container.AddToClassList("wide");
                AddLabel(_container, _property.displayName, "field-label");
                _container.Add(BuildAssetPicker(_property.propertyPath, _pickedType));
            }
            else if (FindFieldType(_property) == typeof(Team))
            {
                AddLabel(_container, _property.displayName, "field-label");
                _container.Add(BuildTeamToggles(_property.propertyPath));
            }
            else
            {
                if (_property.propertyType == SerializedPropertyType.ObjectReference || _property.propertyType == SerializedPropertyType.Boolean)
                    _container.AddToClassList("wide");

                _container.Add(new PropertyField(_property));
            }

            _container.tooltip = _property.tooltip;
            return _container;
        }

        private VisualElement BuildTeamToggles(string _path)
        {
            VisualElement _segments = new VisualElement();
            _segments.AddToClassList("segments");

            foreach (Team _team in Enum.GetValues(typeof(Team)))
            {
                Button _button = AddButton(_segments, _team.ToString(), () => Edit(() => m_serialized.FindProperty(_path).intValue ^= (int)_team));
                m_refreshers.Add(() => _button.EnableInClassList("selected", (m_serialized.FindProperty(_path).intValue & (int)_team) != 0));
            }

            return _segments;
        }

        private VisualElement BuildAssetPicker(string _path, Type _type)
        {
            Button _button = new Button();
            _button.AddToClassList("picker");
            Image _icon = new Image();
            _button.Add(_icon);
            Label _label = AddLabel(_button, string.Empty, "picker-label");

            _button.clicked += () =>
            {
                IEnumerable<MenuEntry> _entries = LoadAssets(_type).Select(_asset => new MenuEntry(GetAssetName(_asset), GetIcon(_asset), () => Edit(() => m_serialized.FindProperty(_path).objectReferenceValue = _asset)));
                new SearchMenu(ObjectNames.NicifyVariableName(_type.Name.Replace("Config", string.Empty)), _entries).OpenBelow(_button.worldBound);
            };

            m_refreshers.Add(() =>
            {
                Object _asset = m_serialized.FindProperty(_path).objectReferenceValue;
                _label.text = _asset != null ? GetAssetName(_asset) : "Choose...";
                _button.EnableInClassList("missing", _asset == null);
                _icon.image = _asset != null ? GetIcon(_asset) : null;
                _icon.style.display = _icon.image != null ? DisplayStyle.Flex : DisplayStyle.None;

                if (_asset is ActionResourceConfig _resource)
                    _label.style.color = Color.Lerp(_resource.Color, Color.white, 0.35f);
            });

            return _button;
        }

        private void AddAddButton(VisualElement _parent, string _listPath, string _text)
        {
            Button _button = AddButton(_parent, _text, null);
            _button.AddToClassList("add-action");
            _button.clicked += () => new SearchMenu("Add action", BuildActionEntries(_listPath)).OpenBelow(_button.worldBound);
        }

        private IEnumerable<MenuEntry> BuildActionEntries(string _listPath)
        {
            foreach (Type _type in GetConcreteTypes<CardAction>())
            {
                string _name = GetNicifiedName(_type);
                string _category = GetCategory(_type);

                if (_type == typeof(ApplyEffectCardAction))
                {
                    foreach (EffectConfig _effect in LoadAssets<EffectConfig>())
                        yield return new MenuEntry($"Apply effect/{_effect.DisplayName}", GetIcon(_effect), () => AddNew(_type, "m_effect", _effect));
                }
                else if (_type == typeof(GainActionResourceCardAction))
                {
                    foreach (ActionResourceConfig _resource in LoadAssets<ActionResourceConfig>())
                        yield return new MenuEntry($"Gain resource/{_resource.DisplayName}", null, () => AddNew(_type, "m_resource", _resource));
                }
                else if (_type == typeof(ConditionalCardAction))
                {
                    foreach (Type _condition in GetConcreteTypes<CardCondition>())
                        yield return new MenuEntry($"Only if.../{GetNicifiedName(_condition)}", null, () => AddNewConditional(_condition));
                }
                else
                {
                    yield return new MenuEntry($"{_category}/{_name}", null, () => AddNew(_type, null, null));
                }
            }

            void AddNew(Type _type, string _referenceOrNull, Object _value)
            {
                Edit(() =>
                {
                    SerializedProperty _element = Insert(_listPath, GetList(_listPath).arraySize, (CardAction)Activator.CreateInstance(_type));

                    if (_referenceOrNull != null)
                        _element.FindPropertyRelative(_referenceOrNull).objectReferenceValue = _value;
                });
            }

            void AddNewConditional(Type _condition)
            {
                Edit(() =>
                {
                    SerializedProperty _element = Insert(_listPath, GetList(_listPath).arraySize, new ConditionalCardAction());
                    _element.FindPropertyRelative(CONDITION_PROPERTY).managedReferenceValue = Activator.CreateInstance(_condition);
                });
            }
        }

        private void WrapInCondition(string _path, Type _condition)
        {
            CardAction _wrapped = Clone(GetAction(_path));
            SerializedProperty _element = m_serialized.FindProperty(_path);
            _element.managedReferenceValue = new ConditionalCardAction();
            _element.FindPropertyRelative(CONDITION_PROPERTY).managedReferenceValue = Activator.CreateInstance(_condition);
            Insert($"{_path}.{ACTIONS_PROPERTY}", 0, _wrapped);
        }

        private void CopyBaseToUpgraded()
        {
            foreach (string _property in VariantProperties)
                CopyValue(m_serialized.FindProperty(_property), m_serialized.FindProperty(_property + UPGRADED_SUFFIX));

            string _upgradedPath = ACTIONS_PROPERTY + UPGRADED_SUFFIX;
            List<CardAction> _copies = m_card.GetActions(false).Where(_action => _action != null).Select(Clone).ToList();
            GetList(_upgradedPath).ClearArray();

            foreach (CardAction _copy in _copies)
                Insert(_upgradedPath, GetList(_upgradedPath).arraySize, _copy);
        }

        private static void CopyValue(SerializedProperty _source, SerializedProperty _destination)
        {
            if (_source.propertyType == SerializedPropertyType.Generic)
            {
                _destination.FindPropertyRelative("m_shape").intValue = _source.FindPropertyRelative("m_shape").intValue;
                _destination.FindPropertyRelative("m_range").vector2IntValue = _source.FindPropertyRelative("m_range").vector2IntValue;
            }
            else
            {
                _destination.boxedValue = _source.boxedValue;
            }
        }

        private SerializedProperty Insert(string _listPath, int _index, CardAction _action)
        {
            SerializedProperty _list = GetList(_listPath);
            _list.InsertArrayElementAtIndex(_index);
            SerializedProperty _element = _list.GetArrayElementAtIndex(_index);
            _element.managedReferenceValue = _action;
            return _element;
        }

        private static CardAction Clone(CardAction _action)
        {
            CardAction _copy = (CardAction)Activator.CreateInstance(_action.GetType());
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(_action), _copy);
            return _copy;
        }

        private SerializedProperty GetList(string _path)
        {
            return m_serialized.FindProperty(_path);
        }

        private CardAction GetAction(string _path)
        {
            return (CardAction)m_serialized.FindProperty(_path).managedReferenceValue;
        }

        private static string ElementPath(string _listPath, int _index)
        {
            return $"{_listPath}.Array.data[{_index}]";
        }

        private List<string> ReadChildNames(string _path)
        {
            List<string> _names = new List<string>();
            SerializedProperty _property = m_serialized.FindProperty(_path);
            SerializedProperty _end = _property.GetEndProperty();
            bool _entersChildren = true;

            while (_property.NextVisible(_entersChildren) && !SerializedProperty.EqualContents(_property, _end))
            {
                _names.Add(_property.name);
                _entersChildren = false;
            }

            return _names;
        }

        private bool IsFieldUsed(string _ownerPath, string _field)
        {
            object _owner = m_serialized.FindProperty(_ownerPath).managedReferenceValue;
            Type _type = _owner.GetType();

            if (!m_visibilityConditions.TryGetValue(_type, out Dictionary<string, string> _conditions))
            {
                _conditions = new Dictionary<string, string>();

                using (PropertyTree _tree = PropertyTree.Create(Activator.CreateInstance(_type)))
                {
                    foreach (InspectorProperty _property in _tree.EnumerateTree(false))
                    {
                        ShowIfAttribute _showIf = _property.GetAttribute<ShowIfAttribute>();

                        if (_showIf != null)
                            _conditions[_property.Name] = _showIf.Condition;
                    }
                }

                m_visibilityConditions.Add(_type, _conditions);
            }

            return !_conditions.TryGetValue(_field, out string _condition) || (bool)_type.GetProperty(_condition).GetValue(_owner);
        }

        private bool IsDefault(string _ownerPath, string _field)
        {
            object _owner = m_serialized.FindProperty(_ownerPath).managedReferenceValue;
            FieldInfo _info = FindField(_owner.GetType(), _field);
            return Equals(_info.GetValue(_owner), _info.GetValue(Activator.CreateInstance(_owner.GetType())));
        }

        private static FieldInfo FindField(Type _type, string _name)
        {
            FieldInfo _field = _type.GetField(_name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return _field ?? (_type.BaseType != null ? FindField(_type.BaseType, _name) : null);
        }

        private Type FindFieldType(SerializedProperty _property)
        {
            string _ownerPath = _property.propertyPath.Substring(0, _property.propertyPath.LastIndexOf('.'));
            return FindField(m_serialized.FindProperty(_ownerPath).managedReferenceValue.GetType(), _property.name).FieldType;
        }

        private Type GetPickedAssetType(SerializedProperty _property)
        {
            Type _type = FindFieldType(_property);
            return typeof(ScriptableObject).IsAssignableFrom(_type) ? _type : null;
        }

        private void BuildPreviews()
        {
            VisualElement _columns = AddRow(m_previews, "preview-columns");

            foreach (bool _upgraded in new[] { false, true })
            {
                VisualElement _column = new VisualElement();
                _column.AddToClassList("preview-column");
                _columns.Add(_column);
                AddLabel(_column, _upgraded ? "UPGRADED" : "BASE", _upgraded ? "upgraded-title" : "base-title");
                Image _image = new Image { scaleMode = ScaleMode.ScaleToFit };
                _image.AddToClassList("card-image");
                _column.Add(_image);
                Label _error = AddLabel(_column, string.Empty, "preview-error");
                ZoneDiagram _diagram = new ZoneDiagram();
                _column.Add(_diagram);

                m_refreshers.Add(() =>
                {
                    string _problem = FindRenderProblem(_upgraded);
                    _error.text = _problem;
                    _error.style.display = _problem.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    _image.style.display = _problem.Length > 0 ? DisplayStyle.None : DisplayStyle.Flex;

                    if (_problem.Length == 0)
                        _image.image = m_renderer.Render(m_card, _upgraded);

                    _image.MarkDirtyRepaint();
                    _diagram.Show(m_card.GetTargetZone(_upgraded), m_card.GetEffectZone(_upgraded));
                });
            }

            VisualElement _legend = AddRow(m_previews, "legend");
            AddLegendItem("caster", "Caster");
            AddLegendItem("target", "Can be targeted");
            AddLegendItem("effect", "Affected");
            AddLabel(m_previews, "Point at a cell to move the target. Line of sight and obstacles are not shown.", "note");

            AddLabel(m_previews, "Starting decks", "section-title");
            List<string> _decks = FindDecks(m_card);
            AddLabel(m_previews, _decks.Count == 0 ? "In no starting deck." : string.Join("\n", _decks), "note");

            void AddLegendItem(string _class, string _text)
            {
                VisualElement _swatch = new VisualElement();
                _swatch.AddToClassList("swatch");
                _swatch.AddToClassList(_class);
                _legend.Add(_swatch);
                AddLabel(_legend, _text, "muted");
            }
        }

        private string FindRenderProblem(bool _upgraded)
        {
            if (m_card.GetCostResource(false) == null || m_card.GetCostResource(_upgraded) == null)
                return "Choose a cost resource to see the card.";

            foreach (string _path in new[] { ACTIONS_PROPERTY, ACTIONS_PROPERTY + UPGRADED_SUFFIX }.Take(_upgraded ? 2 : 1))
            {
                SerializedProperty _list = GetList(_path);

                for (int i = 0; i < _list.arraySize; i++)
                {
                    if (!TryDescribe(_list.GetArrayElementAtIndex(i), out string _text))
                        return $"Action {i + 1}: {_text}";
                }
            }

            return string.Empty;
        }

        private static CharacterConfig FindCharacter(CardConfig _card)
        {
            return LoadAssets<CharacterConfig>()
                .OrderByDescending(_character => _character.StartingDeck.Any(_entry => _entry.card == _card))
                .First();
        }

        private static List<string> FindDecks(CardConfig _card)
        {
            List<string> _decks = new List<string>();

            foreach (CharacterConfig _character in LoadAssets<CharacterConfig>())
            {
                foreach (CharacterConfig.StartingDeckEntry _entry in _character.StartingDeck.Where(_entry => _entry.card == _card))
                    _decks.Add($"{_character.DisplayName}: {_entry.copies} × {_card.Title}{(_entry.upgraded ? "+" : string.Empty)}");
            }

            return _decks;
        }

        private static List<string> FindProblems(CardConfig _card, List<CardConfig> _cards)
        {
            List<string> _problems = new List<string>();

            if (string.IsNullOrWhiteSpace(_card.Title))
                _problems.Add("It has no title.");

            if (string.IsNullOrWhiteSpace(_card.Id))
                _problems.Add("It has no id.");
            else if (_cards.Any(_other => _other != _card && _other.Id == _card.Id))
                _problems.Add($"Another card has the id '{_card.Id}'.");

            if (_card.Illustration == null)
                _problems.Add("It has no illustration.");

            if (_card.Illustration != null && _card.IllustrationOutline == null)
                _problems.Add("Its illustration has no outline map, run card_art.py outline.");

            SerializedObject _serialized = new SerializedObject(_card);

            foreach (bool _upgraded in new[] { false, true })
            {
                string _name = _upgraded ? "Upgraded" : "Base";

                if (_card.GetCostResource(_upgraded) == null)
                    _problems.Add($"{_name}: choose a cost resource.");

                if (_card.GetActions(_upgraded).Count == 0)
                    _problems.Add($"{_name}: it does nothing, add an action.");

                CheckZone(_card.GetTargetZone(_upgraded), $"{_name}: the target zone");
                CheckZone(_card.GetEffectZone(_upgraded), $"{_name}: the effect zone");

                SerializedProperty _list = _serialized.FindProperty(ACTIONS_PROPERTY + (_upgraded ? UPGRADED_SUFFIX : string.Empty));

                for (int i = 0; i < _list.arraySize; i++)
                {
                    if (!TryDescribe(_list.GetArrayElementAtIndex(i), out string _text))
                        _problems.Add($"{_name}, action {i + 1}: {_text}");
                }

                CheckTeams(_card.GetActions(_upgraded), _name);
                bool _dealsDamage = ContainsDamage(_card.GetActions(_upgraded));

                if (_card.Type == CardType.Attack && !_dealsDamage)
                    _problems.Add($"{_name}: it is an Attack but deals no damage.");
                else if (_card.Type == CardType.Skill && _dealsDamage)
                    _problems.Add($"{_name}: it deals damage but is a Skill.");
            }

            return _problems;

            void CheckZone(ZoneDefinition _zone, string _name)
            {
                if (!GridShapeUtility.GetCoordinates(Vector2Int.zero, _zone.Shape, _zone.MaxRange, _zone.MinRange).Any())
                    _problems.Add($"{_name} contains no cell.");
            }

            void CheckTeams(IReadOnlyList<CardAction> _actions, string _name)
            {
                foreach (CardAction _action in _actions)
                {
                    if (_action is EntityCardAction _entityAction && _entityAction.UsesTargetTeams && _entityAction.TargetTeams == 0)
                        _problems.Add($"{_name}: {GetNicifiedName(_action.GetType())} targets no team.");
                    else if (_action != null)
                        CheckTeams(_action.NestedActions, _name);
                }
            }
        }

        private static bool ContainsDamage(IReadOnlyList<CardAction> _actions)
        {
            return _actions.Any(_action => (_action is DealDamageCardAction _damage && !_damage.TargetsCaster) || (_action is ConditionalCardAction _conditional && ContainsDamage(_conditional.NestedActions)));
        }

        private static bool TryDescribe(SerializedProperty _actionProperty, out string _text)
        {
            CardAction _action = (CardAction)_actionProperty.managedReferenceValue;

            if (_action == null)
            {
                _text = "The action type is missing.";
                return false;
            }

            if (TryFindMissing(_actionProperty, out _text))
                return false;

            try
            {
                _text = Describe(new[] { _action });
                return true;
            }
            catch (Exception _exception)
            {
                _text = $"Its text cannot be written: {_exception.Message}";
                return false;
            }
        }

        private static bool TryFindMissing(SerializedProperty _actionProperty, out string _text)
        {
            SerializedProperty _property = _actionProperty.Copy();
            SerializedProperty _end = _actionProperty.GetEndProperty();

            while (_property.NextVisible(true) && !SerializedProperty.EqualContents(_property, _end))
            {
                bool _isMissingAsset = _property.propertyType == SerializedPropertyType.ObjectReference && _property.objectReferenceValue == null;
                bool _isMissingObject = _property.propertyType == SerializedPropertyType.ManagedReference && _property.managedReferenceValue == null;
                bool _isEmptyList = _property.propertyType == SerializedPropertyType.ArraySize && _property.intValue == 0;

                if (!_isMissingAsset && !_isMissingObject && !_isEmptyList)
                    continue;

                _text = _isEmptyList ? "Add an action to it." : $"Choose: {_property.displayName}.";
                return true;
            }

            _text = string.Empty;
            return false;
        }

        private static string Describe(IReadOnlyList<CardAction> _actions)
        {
            List<string> _lines = CardText.BuildLines(_actions, Array.Empty<CardAction>(), false, (_action, _, _isClause) => CardText.FormatAction(_action, _action.DescriptionValues, _isClause), (_prefix, _) => _prefix);
            string _text = Regex.Replace(string.Join("\n", _lines), "</?card>", string.Empty);
            _text = Regex.Replace(_text, @"(\d+|no) <icon>(.*?)</icon>", "$1 $2");
            return Regex.Replace(_text, "(<icon>(.*?)</icon>)( \\1)*", _match => $"{_match.Groups[3].Captures.Count + 1} {_match.Groups[2].Value}");
        }

        private static string DescribeVariant(CardConfig _card, bool _upgraded)
        {
            SerializedProperty _list = new SerializedObject(_card).FindProperty(ACTIONS_PROPERTY + (_upgraded ? UPGRADED_SUFFIX : string.Empty));
            List<string> _lines = new List<string>();

            for (int i = 0; i < _list.arraySize; i++)
            {
                if (TryDescribe(_list.GetArrayElementAtIndex(i), out string _text))
                    _lines.Add(_text);
            }

            return string.Join("\n", _lines);
        }

        private static string DescribeCost(CardConfig _card, bool _upgraded)
        {
            ActionResourceConfig _resource = _card.GetCostResource(_upgraded);
            return _resource != null ? $"{_card.GetCost(_upgraded)} {_resource.ShortName}" : "no cost";
        }

        private static string BuildId(string _title)
        {
            return "card." + Regex.Replace(_title.Trim().ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
        }

        private static string BuildAssetName(string _title)
        {
            return "Card" + string.Concat(Regex.Matches(_title, "[A-Za-z0-9]+").Select(_match => char.ToUpperInvariant(_match.Value[0]) + _match.Value.Substring(1)));
        }

        private static string GetCategory(Type _type)
        {
            if (_type == typeof(ConditionalCardAction))
                return "Condition";

            if (_type == typeof(ApplyEffectCardAction))
                return "Effects";

            if (typeof(EntityCardAction).IsAssignableFrom(_type))
                return "Units";

            if (typeof(SelectCardsCardAction).IsAssignableFrom(_type) || _type == typeof(DrawCardsCardAction) || _type == typeof(AddCardsCardAction))
                return "Cards";

            return "Board";
        }

        private static string GetNicifiedName(Type _typeOrNull)
        {
            return _typeOrNull == null ? "Choose..." : ObjectNames.NicifyVariableName(_typeOrNull.Name.Replace("CardAction", string.Empty).Replace("Condition", string.Empty));
        }

        private static string GetAssetName(Object _asset)
        {
            switch (_asset)
            {
                case EffectConfig _effect:
                    return _effect.DisplayName;

                case ActionResourceConfig _resource:
                    return _resource.DisplayName;

                case CardConfig _card:
                    return _card.Title;

                default:
                    return _asset.name;
            }
        }

        private static Texture2D GetIcon(Object _asset)
        {
            return _asset is EffectConfig _effect && _effect.Icon != null ? _effect.Icon.texture : null;
        }

        private static IEnumerable<Type> GetConcreteTypes<T>()
        {
            return TypeCache.GetTypesDerivedFrom<T>().Where(_type => !_type.IsAbstract).OrderBy(_type => _type.Name);
        }

        private static List<T> LoadAssets<T>() where T : Object
        {
            return LoadAssets(typeof(T)).Cast<T>().ToList();
        }

        private static List<Object> LoadAssets(Type _type)
        {
            return AssetDatabase.FindAssets("t:" + _type.Name)
                .Select(_guid => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(_guid), _type))
                .Where(_asset => _asset != null)
                .OrderBy(_asset => _asset.name)
                .ToList();
        }

        private static VisualElement AddRow(VisualElement _parent, string _class)
        {
            VisualElement _row = new VisualElement();
            _row.AddToClassList("row");
            _row.AddToClassList(_class);
            _parent.Add(_row);
            return _row;
        }

        private static Label AddLabel(VisualElement _parent, string _text, string _class)
        {
            Label _label = new Label(_text);
            _label.AddToClassList(_class);
            _parent.Add(_label);
            return _label;
        }

        private static Button AddButton(VisualElement _parent, string _text, Action _onClick)
        {
            Button _button = new Button(_onClick) { text = _text };
            _parent.Add(_button);
            return _button;
        }

        private static Button AddIconButton(VisualElement _parent, string _text, string _tooltip, Action _onClick)
        {
            Button _button = AddButton(_parent, _text, _onClick);
            _button.AddToClassList("icon-button");
            _button.tooltip = _tooltip;
            return _button;
        }

        private readonly struct MenuEntry
        {
            public readonly string Path;
            public readonly Texture2D Icon;
            public readonly Action OnSelected;

            public MenuEntry(string _path, Texture2D _icon, Action _onSelected)
            {
                Path = _path;
                Icon = _icon;
                OnSelected = _onSelected;
            }
        }

        private sealed class SearchMenu : AdvancedDropdown
        {
            private readonly string m_title;
            private readonly List<MenuEntry> m_entries;
            private readonly Dictionary<AdvancedDropdownItem, Action> m_actions = new Dictionary<AdvancedDropdownItem, Action>();

            public SearchMenu(string _title, IEnumerable<MenuEntry> _entries) : base(new AdvancedDropdownState())
            {
                m_title = _title;
                m_entries = _entries.ToList();
                minimumSize = new Vector2(240f, 320f);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                AdvancedDropdownItem _root = new AdvancedDropdownItem(m_title);
                Dictionary<string, AdvancedDropdownItem> _groups = new Dictionary<string, AdvancedDropdownItem>();

                foreach (MenuEntry _entry in m_entries)
                {
                    int _separator = _entry.Path.IndexOf('/');
                    AdvancedDropdownItem _parent = _root;

                    if (_separator >= 0)
                    {
                        string _groupName = _entry.Path.Substring(0, _separator);

                        if (!_groups.TryGetValue(_groupName, out _parent))
                        {
                            _parent = new AdvancedDropdownItem(_groupName);
                            _groups.Add(_groupName, _parent);
                            _root.AddChild(_parent);
                        }
                    }

                    AdvancedDropdownItem _item = new AdvancedDropdownItem(_entry.Path.Substring(_separator + 1)) { icon = _entry.Icon, id = m_actions.Count + 1000 };
                    m_actions.Add(_item, _entry.OnSelected);
                    _parent.AddChild(_item);
                }

                return _root;
            }

            protected override void ItemSelected(AdvancedDropdownItem _item)
            {
                m_actions[_item]();
            }

            public void OpenBelow(Rect _rect)
            {
                Show(new Rect(_rect.x, _rect.y, Mathf.Max(_rect.width, 240f), _rect.height));
            }
        }

        private sealed class CardRenderer : IDisposable
        {
            private const int WIDTH = 600;
            private const int HEIGHT = 744;
            private const float HALF_HEIGHT = 220f;
            private const float CENTER_HEIGHT = 21f;

            private static readonly Color Background = new Color32(42, 43, 46, 255);

            private readonly Dictionary<bool, RenderTexture> m_textures = new Dictionary<bool, RenderTexture>();
            private Scene m_scene;
            private Camera m_camera;
            private Card m_card;

            public Texture Render(CardConfig _config, bool _upgraded)
            {
                if (m_card == null)
                    CreateScene();

                if (!m_textures.TryGetValue(_upgraded, out RenderTexture _texture))
                {
                    _texture = new RenderTexture(WIDTH, HEIGHT, 24) { hideFlags = HideFlags.HideAndDontSave, antiAliasing = 4 };
                    m_textures.Add(_upgraded, _texture);
                }

                m_card.Initialize(new CardInstance(_config, _upgraded), true);
                m_card.SetCharacterLook(FindCharacter(_config));
                m_card.SetPlayable(false);
                Canvas.ForceUpdateCanvases();
                m_camera.targetTexture = _texture;
                m_camera.Render();
                m_camera.targetTexture = null;
                return _texture;
            }

            private void CreateScene()
            {
                Dispose();
                m_scene = EditorSceneManager.NewPreviewScene();

                GameObject _cameraObject = new GameObject("Camera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(_cameraObject, m_scene);
                m_camera = _cameraObject.GetComponent<Camera>();
                m_camera.enabled = false;
                m_camera.scene = m_scene;
                m_camera.orthographic = true;
                m_camera.orthographicSize = HALF_HEIGHT;
                m_camera.nearClipPlane = 1f;
                m_camera.farClipPlane = 500f;
                m_camera.clearFlags = CameraClearFlags.SolidColor;
                m_camera.backgroundColor = Background;
                m_camera.transform.position = new Vector3(0f, CENTER_HEIGHT, -100f);

                GameObject _canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                SceneManager.MoveGameObjectToScene(_canvasObject, m_scene);
                Canvas _canvas = _canvasObject.GetComponent<Canvas>();
                _canvas.renderMode = RenderMode.WorldSpace;
                _canvas.worldCamera = m_camera;

                m_card = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CARD_PREFAB_PATH), _canvasObject.transform, false).GetComponent<Card>();
                m_card.RectTransform.anchorMin = m_card.RectTransform.anchorMax = Vector2.one * 0.5f;
                m_card.RectTransform.anchoredPosition = Vector2.zero;
            }

            public void Dispose()
            {
                if (m_scene.IsValid())
                    EditorSceneManager.ClosePreviewScene(m_scene);

                foreach (RenderTexture _texture in m_textures.Values)
                    DestroyImmediate(_texture);

                m_textures.Clear();
            }
        }

        private sealed class ZoneDiagram : VisualElement
        {
            private const int MAX_EXTENT = 14;
            private const int MIN_EXTENT = 3;
            private const float HEIGHT_RATIO = 0.82f;

            private static readonly Color CellColor = new Color(1f, 1f, 1f, 0.05f);
            private static readonly Color TargetColor = new Color(0.3f, 0.58f, 1f, 0.6f);
            private static readonly Color EffectColor = new Color(1f, 0.6f, 0.2f, 0.9f);
            private static readonly Color CasterColor = Color.white;

            private readonly HashSet<Vector2Int> m_targets = new HashSet<Vector2Int>();
            private ZoneDefinition m_effectZone;
            private Vector2Int m_defaultTarget;
            private Vector2Int? m_hovered;
            private int m_extent;

            private float CellWidth => contentRect.width / (m_extent + 1);

            public ZoneDiagram()
            {
                AddToClassList("diagram");
                generateVisualContent += Draw;
                RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
                RegisterCallback<PointerMoveEvent>(_event => SetHovered(ToCoordinate(_event.localPosition)));
                RegisterCallback<PointerLeaveEvent>(_ => SetHovered(null));
            }

            public void Show(ZoneDefinition _targetZone, ZoneDefinition _effectZone)
            {
                m_extent = (int)Math.Clamp(1L + GetExtent(_targetZone) + GetExtent(_effectZone), MIN_EXTENT, MAX_EXTENT);
                m_effectZone = _effectZone;
                m_targets.Clear();

                foreach (Vector2Int _coordinate in ReadCells(_targetZone, Vector2Int.zero))
                    m_targets.Add(_coordinate);

                m_defaultTarget = m_targets.OrderBy(_coordinate => (_coordinate - new Vector2Int(Mathf.Max(1, _targetZone.MinRange), 0)).sqrMagnitude).FirstOrDefault();
                MarkDirtyRepaint();
            }

            private IEnumerable<Vector2Int> ReadCells(ZoneDefinition _zone, Vector2Int _origin)
            {
                int _size = Mathf.Min(_zone.MaxRange, 2 * MAX_EXTENT + 1);
                return GridShapeUtility.GetCoordinates(_origin, _zone.Shape, _size, _zone.MinRange).Where(IsShown);
            }

            private static long GetExtent(ZoneDefinition _zone)
            {
                if (_zone.Shape == GridShape.Single)
                    return 0L;

                long _reach = _zone.MaxRange - 1L;
                return _zone.Shape == GridShape.Square ? _reach * 2L : _reach;
            }

            private bool IsShown(Vector2Int _coordinate)
            {
                return Mathf.Abs(_coordinate.x - _coordinate.y) <= m_extent && Mathf.Abs(_coordinate.x + _coordinate.y) <= m_extent;
            }

            private void SetHovered(Vector2Int? _coordinate)
            {
                if (m_hovered == _coordinate)
                    return;

                m_hovered = _coordinate;
                MarkDirtyRepaint();
            }

            private Vector2 ToPosition(Vector2Int _coordinate)
            {
                Vector2 _halfCell = new Vector2(CellWidth, CellWidth * HEIGHT_RATIO) * 0.5f;
                return contentRect.size * 0.5f + new Vector2((_coordinate.x - _coordinate.y) * _halfCell.x, -(_coordinate.x + _coordinate.y) * _halfCell.y);
            }

            private Vector2Int ToCoordinate(Vector2 _position)
            {
                Vector2 _offset = _position - contentRect.size * 0.5f;
                float _difference = _offset.x / (CellWidth * 0.5f);
                float _sum = -_offset.y / (CellWidth * HEIGHT_RATIO * 0.5f);
                return new Vector2Int(Mathf.RoundToInt((_sum + _difference) * 0.5f), Mathf.RoundToInt((_sum - _difference) * 0.5f));
            }

            private void Draw(MeshGenerationContext _context)
            {
                if (m_effectZone == null || contentRect.width < 1f)
                    return;

                HashSet<Vector2Int> _affected = new HashSet<Vector2Int>();

                if (m_targets.Count > 0)
                {
                    Vector2Int _target = m_hovered.HasValue && m_targets.Contains(m_hovered.Value) ? m_hovered.Value : m_defaultTarget;
                    _affected.UnionWith(ReadCells(m_effectZone, _target));
                }

                for (int _x = -m_extent; _x <= m_extent; _x++)
                {
                    for (int _y = -m_extent; _y <= m_extent; _y++)
                    {
                        Vector2Int _coordinate = new Vector2Int(_x, _y);

                        if (!IsShown(_coordinate))
                            continue;

                        Color _color = _affected.Contains(_coordinate) ? EffectColor : m_targets.Contains(_coordinate) ? TargetColor : CellColor;
                        DrawRhombus(_context.painter2D, ToPosition(_coordinate), CellWidth * 0.46f, _color);
                    }
                }

                DrawRhombus(_context.painter2D, ToPosition(Vector2Int.zero), CellWidth * 0.2f, CasterColor);
            }

            private static void DrawRhombus(Painter2D _painter, Vector2 _center, float _halfWidth, Color _color)
            {
                float _halfHeight = _halfWidth * HEIGHT_RATIO;
                _painter.fillColor = _color;
                _painter.BeginPath();
                _painter.MoveTo(_center + new Vector2(0f, -_halfHeight));
                _painter.LineTo(_center + new Vector2(_halfWidth, 0f));
                _painter.LineTo(_center + new Vector2(0f, _halfHeight));
                _painter.LineTo(_center + new Vector2(-_halfWidth, 0f));
                _painter.ClosePath();
                _painter.Fill();
            }
        }
    }

    public class CardOutlineImporter : AssetPostprocessor
    {
        public const string FILE_SUFFIX = "_outline.png";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_GameAssets/Sprites/CardIllustrations/") || !assetPath.EndsWith(FILE_SUFFIX))
                return;

            TextureImporter _importer = (TextureImporter)assetImporter;
            TextureImporterSettings _settings = new TextureImporterSettings();
            _importer.ReadTextureSettings(_settings);
            _settings.ApplyTextureType(TextureImporterType.SingleChannel);
            _settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            _settings.sRGBTexture = false;
            _settings.mipmapEnabled = false;
            _settings.npotScale = TextureImporterNPOTScale.None;
            _settings.wrapMode = TextureWrapMode.Clamp;
            _settings.filterMode = FilterMode.Bilinear;
            _importer.SetTextureSettings(_settings);
            _importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
