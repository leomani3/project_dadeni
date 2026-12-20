using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cavitoon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Deckbuilder.EditorTools
{
    public class ArtStyleWindow : EditorWindow
    {
        private const string PaintedToonShaderName = "Dadeni/PaintedToon";
        private const string MaterialSearchFolder = "Assets/_GameAssets";
        private const string InkPaperMaterialPath = "Assets/_GameAssets/S_M_T/Materials/InkPaper.mat";
        private const string RendererDataPath = "Assets/Settings/PC_Renderer.asset";
        private const string VolumeProfilePath = "Assets/Settings/ArtStyle_VolumeProfile.asset";
        private const string UnitLightName = "UnitLight";
        private const string SnapshotPath = "UserSettings/ArtStyleSnapshot.json";
        private const string ObjectKeyPrefix = "Object:";
        private const string TransformKeyPrefix = "Transform:";
        private const string RenderSettingsKeyPrefix = "RenderSettings:";
        private const string MipBiasKeyPrefix = "MipBias:";
        private const string ResetUndoName = "Reset Art Style";

        private static readonly string[] UnitMaterialFolders = { "/Materials/Characters/", "/Materials/Enemies/" };
        private static readonly string[] UnitLightPrefabPaths =
        {
            "Assets/_GameAssets/Prefabs/Entities/Player.prefab",
            "Assets/_GameAssets/Prefabs/Entities/Enemy.prefab",
        };
        private static readonly string[] StyledScenePaths =
        {
            "Assets/_GameAssets/Scenes/CombatScene.unity",
            "Assets/_GameAssets/Scenes/MainScene.unity",
            "Assets/_GameAssets/Scenes/MenuScene.unity",
        };
        private static readonly string[] TabLabels = { "Units", "Environment", "Ink & Paper", "Passes", "Grade", "Lighting" };

        private static readonly PropertyGroup[] ToonGroups =
        {
            new PropertyGroup("Shading ramp", "_LitColor", "_ShadowColor", "_DeepShadowColor", "_RampThreshold", "_RampSmoothness", "_DeepThreshold", "_DeepSmoothness", "_ShadowAttenInfluence", "_AmbientStrength", "_AdditionalLightsStrength"),
            new PropertyGroup("Albedo", "_Desaturate", "_AlbedoTint"),
            new PropertyGroup("Outline", "_OutlineColor", "_OutlineWidth"),
            new PropertyGroup("Rim", "_RimColor", "_RimStrength", "_RimThreshold", "_RimSmoothness"),
            new PropertyGroup("Hatching", "_HatchMap", "_HatchScale", "_HatchStrength", "_HatchColor"),
            new PropertyGroup("Brush", "_BrushMap", "_BrushScale", "_BrushStrength"),
            new PropertyGroup("Painted top light and ground darkening", "_TopLight", "_TopLightColor", "_GroundDarken", "_GroundHeight", "_GroundColor"),
            new PropertyGroup("Ground ink marks", "_MarkMap", "_MarkScale", "_MarkStrength", "_MarkColor"),
        };
        private static readonly PropertyGroup ToonPerMaterialGroup = new PropertyGroup("Per material", "_BaseMap", "_BaseColor", "_PaintMap", "_PaintBlend", "_PaintUV", "_EmissionMap", "_EmissionColor", "_AlphaClip", "_Cutoff", "_Cull");

        private static readonly PropertyGroup[] InkPaperGroups =
        {
            new PropertyGroup("Ink", "_InkColor", "_InkStrength", "_InkKeepsHue"),
            new PropertyGroup("Lines", "_LineWidth", "_LineWidthVariation", "_Wobble", "_WobbleFrequency", "_LineBreakup"),
            new PropertyGroup("Edge detection", "_DepthThreshold", "_NormalThreshold", "_NormalEdgeStrength"),
            new PropertyGroup("Paper", "_PaperMap", "_PaperTiling", "_PaperStrength", "_PaperShadowBoost"),
            new PropertyGroup("Posterize", "_Posterize"),
        };

        [SerializeField] private int m_tab;
        [SerializeField] private Vector2 m_scroll;

        private readonly Dictionary<string, bool> m_foldouts = new Dictionary<string, bool>();
        private readonly Dictionary<Object, Editor> m_editors = new Dictionary<Object, Editor>();
        private Material[] m_unitMaterials;
        private Material[] m_environmentMaterials;
        private MaterialEditor m_sharedUnitEditor;
        private MaterialEditor m_sharedEnvironmentEditor;
        private string m_snapshotSavedAt;

        [MenuItem("Deckbuilder/Art Style")]
        public static void Open()
        {
            ArtStyleWindow _window = GetWindow<ArtStyleWindow>();
            _window.titleContent = new GUIContent("Art Style");
            _window.minSize = new Vector2(420f, 360f);
            _window.Show();
        }

        private void OnEnable()
        {
            CollectToonMaterials();
            Snapshot _snapshot = ReadSnapshot();
            m_snapshotSavedAt = _snapshot == null ? null : _snapshot.savedAt;
        }

        private void OnDisable()
        {
            DestroyEditors();
        }

        private void OnProjectChange()
        {
            CollectToonMaterials();
            Repaint();
        }

        private void OnHierarchyChange()
        {
            Repaint();
        }

        private void CollectToonMaterials()
        {
            DestroyEditors();
            List<Material> _units = new List<Material>();
            List<Material> _environment = new List<Material>();
            foreach (string _guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialSearchFolder }))
            {
                string _path = AssetDatabase.GUIDToAssetPath(_guid);
                Material _material = AssetDatabase.LoadAssetAtPath<Material>(_path);
                if (_material.shader.name != PaintedToonShaderName)
                    continue;
                if (UnitMaterialFolders.Any(_folder => _path.Contains(_folder)))
                    _units.Add(_material);
                else
                    _environment.Add(_material);
            }
            m_unitMaterials = _units.OrderBy(_material => _material.name).ToArray();
            m_environmentMaterials = _environment.OrderBy(_material => _material.name).ToArray();
        }

        private void DestroyEditors()
        {
            foreach (Editor _editor in m_editors.Values)
                DestroyImmediate(_editor);
            m_editors.Clear();
            if (m_sharedUnitEditor != null)
                DestroyImmediate(m_sharedUnitEditor);
            if (m_sharedEnvironmentEditor != null)
                DestroyImmediate(m_sharedEnvironmentEditor);
            m_sharedUnitEditor = null;
            m_sharedEnvironmentEditor = null;
        }

        private void OnGUI()
        {
            if (m_unitMaterials == null)
                CollectToonMaterials();

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                m_tab = GUILayout.Toolbar(m_tab, TabLabels, EditorStyles.toolbarButton);
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                    CollectToonMaterials();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Save", "Writes every value of this window to disk and records it as the point Reset returns to. Scene lighting is recorded per scene; save the scene itself with Ctrl+S.")))
                    SaveSnapshot();
                using (new EditorGUI.DisabledScope(m_snapshotSavedAt == null))
                {
                    if (GUILayout.Button(new GUIContent("Reset to last save", "Puts back every value recorded by the last Save.")))
                        ResetToSnapshot();
                }
            }
            EditorGUILayout.LabelField(m_snapshotSavedAt == null ? "Never saved: Reset has nothing to return to." : "Last save: " + m_snapshotSavedAt, EditorStyles.miniLabel);

            EditorGUILayout.HelpBox("Judge every change from the real game camera at 1080p, not up close. Material, pass, grade and prefab edits are assets: they persist even when made in play mode.", MessageType.None);

            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            EditorGUIUtility.labelWidth = Mathf.Max(180f, position.width * 0.4f);
            switch (m_tab)
            {
                case 0: DrawUnitsTab(); break;
                case 1: DrawEnvironmentTab(); break;
                case 2: DrawInkPaperTab(); break;
                case 3: DrawPassesTab(); break;
                case 4: DrawGradeTab(); break;
                case 5: DrawLightingTab(); break;
            }
            EditorGUIUtility.labelWidth = 0f;
            EditorGUILayout.EndScrollView();
        }

        private void DrawUnitsTab()
        {
            EditorGUILayout.HelpBox("Units are the bright, outlined ones. Keep Point/Spot Light Strength at 0 on every unit so the warm pools never light them.", MessageType.Info);
            DrawSharedToonEditor("units", m_unitMaterials, ref m_sharedUnitEditor);
            DrawUnitMipBias();
            DrawPerMaterialEditors("units", m_unitMaterials);
        }

        private void DrawEnvironmentTab()
        {
            EditorGUILayout.HelpBox("Keep the environment muted and darker than the units so they always read against it.", MessageType.Info);
            DrawSharedToonEditor("environment", m_environmentMaterials, ref m_sharedEnvironmentEditor);
            DrawPerMaterialEditors("environment", m_environmentMaterials);
        }

        private void DrawSharedToonEditor(string _key, Material[] _materials, ref MaterialEditor _editor)
        {
            if (_materials.Length == 0)
            {
                EditorGUILayout.HelpBox("No " + PaintedToonShaderName + " material found.", MessageType.Warning);
                return;
            }
            if (_editor == null)
                _editor = (MaterialEditor)Editor.CreateEditor(_materials, typeof(MaterialEditor));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("All " + _materials.Length + " " + _key + " materials at once", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("A dash means the materials differ; editing it sets them all to one value.", EditorStyles.miniLabel);
            DrawMaterialGroups(_key + "/shared", _editor, ToonGroups, ToonPerMaterialGroup);
        }

        private void DrawPerMaterialEditors(string _key, Material[] _materials)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("One material", EditorStyles.boldLabel);
            foreach (Material _material in _materials)
            {
                string _foldoutKey = _key + "/" + _material.name;
                if (!Foldout(_foldoutKey, _material.name, false))
                    continue;
                using (new EditorGUI.IndentLevelScope())
                {
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.ObjectField(_material, typeof(Material), false);
                    MaterialEditor _editor = (MaterialEditor)GetEditor(_material, typeof(MaterialEditor));
                    DrawMaterialGroups(_foldoutKey, _editor, ToonGroups.Prepend(ToonPerMaterialGroup).ToArray(), null);
                }
            }
        }

        private void DrawUnitMipBias()
        {
            TextureImporter[] _importers = GetUnitBaseTextureImporters();
            if (_importers.Length == 0)
                return;

            if (!Foldout("units/mipbias", "Base texture mip bias", true))
                return;
            using (new EditorGUI.IndentLevelScope())
            {
                float _bias = _importers[0].mipMapBias;
                EditorGUI.showMixedValue = _importers.Any(_importer => !Mathf.Approximately(_importer.mipMapBias, _bias));
                EditorGUI.BeginChangeCheck();
                float _newBias = EditorGUILayout.DelayedFloatField(new GUIContent("Mip map bias", "Higher blurs unit textures at the game camera's distance, which reads cleaner in play."), _bias);
                EditorGUI.showMixedValue = false;
                if (EditorGUI.EndChangeCheck())
                {
                    foreach (TextureImporter _importer in _importers)
                    {
                        _importer.mipMapBias = _newBias;
                        _importer.SaveAndReimport();
                    }
                }
                EditorGUILayout.LabelField("Applies to the " + _importers.Length + " base textures of the unit materials, on Enter.", EditorStyles.miniLabel);
            }
        }

        private void DrawInkPaperTab()
        {
            Material _material = LoadRequired<Material>(InkPaperMaterialPath);
            EditorGUILayout.HelpBox("Full-screen ink edges and paper grain, before post-processing. Depth Threshold 1 and Normal Edge Strength 0 keep ink off the inside of units, which have their own outline.", MessageType.Info);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField(_material, typeof(Material), false);
            MaterialEditor _editor = (MaterialEditor)GetEditor(_material, typeof(MaterialEditor));
            DrawMaterialGroups("inkpaper", _editor, InkPaperGroups, null);
        }

        private void DrawPassesTab()
        {
            ScriptableRendererData _rendererData = LoadRequired<ScriptableRendererData>(RendererDataPath);

            EditorGUILayout.LabelField("Renderer features on " + _rendererData.name, EditorStyles.boldLabel);
            foreach (ScriptableRendererFeature _feature in _rendererData.rendererFeatures)
            {
                SerializedObject _serializedFeature = new SerializedObject(_feature);
                SerializedProperty _active = _serializedFeature.FindProperty("m_Active");
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(_active, new GUIContent(_feature.name));
                if (EditorGUI.EndChangeCheck())
                {
                    _serializedFeature.ApplyModifiedProperties();
                    _rendererData.SetDirty();
                }
            }

            EditorGUILayout.Space();
            CavitoonCavityRendererFeature _cavity = _rendererData.rendererFeatures.OfType<CavitoonCavityRendererFeature>().Single();
            EditorGUILayout.LabelField("Cavitoon cavity", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Darkens crevices and lightens ridges. F2 toggles it in play without touching the asset.", EditorStyles.miniLabel);
            SerializedObject _serializedCavity = new SerializedObject(_cavity);
            SerializedProperty _settings = _serializedCavity.FindProperty("m_Settings");
            EditorGUI.BeginChangeCheck();
            using (new EditorGUI.IndentLevelScope())
            {
                SerializedProperty _child = _settings.Copy();
                SerializedProperty _end = _settings.GetEndProperty();
                bool _enterChildren = true;
                while (_child.NextVisible(_enterChildren) && !SerializedProperty.EqualContents(_child, _end))
                {
                    EditorGUILayout.PropertyField(_child, true);
                    _enterChildren = false;
                }
            }
            if (EditorGUI.EndChangeCheck())
            {
                _serializedCavity.ApplyModifiedProperties();
                _rendererData.SetDirty();
            }
        }

        private void DrawGradeTab()
        {
            VolumeProfile _profile = LoadRequired<VolumeProfile>(VolumeProfilePath);
            EditorGUILayout.HelpBox("The grade on the persistent camera's Volume and on CombatScene's preview camera. Anything it does not override comes from the pipeline's DefaultVolumeProfile.", MessageType.Info);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField(_profile, typeof(VolumeProfile), false);
            GetEditor(_profile, null).OnInspectorGUI();
        }

        private void DrawLightingTab()
        {
            DrawUnitLights();
            EditorGUILayout.Space();
            DrawSceneLighting();
        }

        private void DrawUnitLights()
        {
            EditorGUILayout.LabelField("Unit light pools", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("The warm UnitLight on the base prefabs, inherited by every variant. Units already spawned keep their old light.", EditorStyles.miniLabel);
            foreach (Light _light in LoadUnitLights())
            {
                GameObject _prefab = _light.transform.root.gameObject;
                EditorGUILayout.LabelField(_prefab.name, EditorStyles.miniBoldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    SerializedObject _serializedLight = new SerializedObject(_light);
                    SerializedObject _serializedTransform = new SerializedObject(_light.transform);
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(_serializedLight.FindProperty("m_Color"));
                    EditorGUILayout.PropertyField(_serializedLight.FindProperty("m_Intensity"));
                    EditorGUILayout.PropertyField(_serializedLight.FindProperty("m_Range"));
                    EditorGUILayout.PropertyField(_serializedTransform.FindProperty("m_LocalPosition"), new GUIContent("Local position"));
                    if (EditorGUI.EndChangeCheck())
                    {
                        _serializedLight.ApplyModifiedProperties();
                        _serializedTransform.ApplyModifiedProperties();
                        PrefabUtility.SavePrefabAsset(_prefab);
                    }
                }
            }
        }

        private void DrawSceneLighting()
        {
            Scene _scene = SceneManager.GetActiveScene();
            EditorGUILayout.LabelField("Scene lighting: " + _scene.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Lighting is per scene. This edits the active scene; open another one to edit its own.", EditorStyles.miniLabel);

            bool _isPlaying = EditorApplication.isPlaying;
            if (_isPlaying)
                EditorGUILayout.HelpBox("Scene lighting edits made in play mode are lost when play stops.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(_isPlaying))
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (string _scenePath in StyledScenePaths)
                {
                    string _sceneName = System.IO.Path.GetFileNameWithoutExtension(_scenePath);
                    using (new EditorGUI.DisabledScope(_scene.path == _scenePath))
                    {
                        if (GUILayout.Button("Open " + _sceneName) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                            EditorSceneManager.OpenScene(_scenePath);
                    }
                }
            }

            SerializedObject _serializedSettings = new SerializedObject(GetRenderSettingsObject());
            EditorGUI.BeginChangeCheck();
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(_serializedSettings.FindProperty("m_AmbientMode"), new GUIContent("Ambient mode"));
                EditorGUILayout.PropertyField(_serializedSettings.FindProperty("m_AmbientSkyColor"), new GUIContent("Ambient sky"));
                EditorGUILayout.PropertyField(_serializedSettings.FindProperty("m_AmbientEquatorColor"), new GUIContent("Ambient equator"));
                EditorGUILayout.PropertyField(_serializedSettings.FindProperty("m_AmbientGroundColor"), new GUIContent("Ambient ground"));
            }
            if (EditorGUI.EndChangeCheck())
            {
                _serializedSettings.ApplyModifiedProperties();
                if (!_isPlaying)
                    EditorSceneManager.MarkSceneDirty(_scene);
            }

            Light[] _suns = FindSuns(_scene);
            if (_suns.Length == 0)
                EditorGUILayout.HelpBox("The active scene has no directional light.", MessageType.Warning);

            foreach (Light _sun in _suns)
            {
                EditorGUILayout.Space();
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Sun: " + _sun.name, EditorStyles.miniBoldLabel);
                    if (GUILayout.Button("Select", EditorStyles.miniButton, GUILayout.Width(60f)))
                        Selection.activeObject = _sun.gameObject;
                }
                using (new EditorGUI.IndentLevelScope())
                {
                    SerializedObject _serializedSun = new SerializedObject(_sun);
                    SerializedObject _serializedTransform = new SerializedObject(_sun.transform);
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(_serializedSun.FindProperty("m_Color"));
                    EditorGUILayout.PropertyField(_serializedSun.FindProperty("m_Intensity"));
                    EditorGUILayout.PropertyField(_serializedSun.FindProperty("m_Shadows.m_Strength"), new GUIContent("Shadow strength"));
                    EditorGUILayout.PropertyField(_serializedTransform.FindProperty("m_LocalEulerAnglesHint"), new GUIContent("Rotation"));
                    if (EditorGUI.EndChangeCheck())
                    {
                        SerializedProperty _euler = _serializedTransform.FindProperty("m_LocalEulerAnglesHint");
                        _serializedTransform.FindProperty("m_LocalRotation").quaternionValue = Quaternion.Euler(_euler.vector3Value);
                        _serializedSun.ApplyModifiedProperties();
                        _serializedTransform.ApplyModifiedProperties();
                    }
                }
            }
        }

        private void DrawMaterialGroups(string _key, MaterialEditor _editor, PropertyGroup[] _groups, PropertyGroup _excluded)
        {
            MaterialProperty[] _properties = MaterialEditor.GetMaterialProperties(_editor.targets);
            HashSet<string> _drawn = new HashSet<string>();
            if (_excluded != null)
                _drawn.UnionWith(_excluded.propertyNames);

            using (new EditorGUI.IndentLevelScope())
            {
                foreach (PropertyGroup _group in _groups)
                {
                    MaterialProperty[] _groupProperties = _group.propertyNames
                        .Select(_name => _properties.FirstOrDefault(_property => _property.name == _name))
                        .Where(_property => _property != null)
                        .ToArray();
                    _drawn.UnionWith(_group.propertyNames);
                    if (_groupProperties.Length == 0)
                        continue;
                    if (!Foldout(_key + "/" + _group.title, _group.title, true))
                        continue;
                    using (new EditorGUI.IndentLevelScope())
                    {
                        foreach (MaterialProperty _property in _groupProperties)
                            DrawMaterialProperty(_editor, _property);
                    }
                }

                MaterialProperty[] _others = _properties
                    .Where(_property => !_drawn.Contains(_property.name))
                    .Where(_property => (_property.propertyFlags & ShaderPropertyFlags.HideInInspector) == 0)
                    .ToArray();
                if (_others.Length > 0 && Foldout(_key + "/Other", "Other", false))
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        foreach (MaterialProperty _property in _others)
                            DrawMaterialProperty(_editor, _property);
                    }
                }
            }
        }

        private static void DrawMaterialProperty(MaterialEditor _editor, MaterialProperty _property)
        {
            if (_property.propertyType == ShaderPropertyType.Texture)
            {
                Rect _rect = EditorGUILayout.GetControlRect(true, EditorGUIUtility.singleLineHeight);
                _editor.TexturePropertyMiniThumbnail(_rect, _property, _property.displayName, string.Empty);
                return;
            }
            _editor.ShaderProperty(_property, _property.displayName);
        }

        private void SaveSnapshot()
        {
            bool _includesScene = !EditorApplication.isPlaying;
            Snapshot _snapshot = new Snapshot { savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };

            foreach (Object _target in CollectSnapshotObjects(_includesScene))
                _snapshot.entries.Add(new SnapshotEntry { key = ObjectKeyPrefix + GlobalObjectId.GetGlobalObjectIdSlow(_target), json = EditorJsonUtility.ToJson(_target) });
            foreach (Transform _transform in CollectSnapshotTransforms(_includesScene))
                _snapshot.entries.Add(new SnapshotEntry { key = TransformKeyPrefix + GlobalObjectId.GetGlobalObjectIdSlow(_transform), position = _transform.localPosition, rotation = _transform.localRotation });
            if (_includesScene)
                _snapshot.entries.Add(new SnapshotEntry { key = RenderSettingsKeyPrefix + SceneManager.GetActiveScene().path, json = EditorJsonUtility.ToJson(GetRenderSettingsObject()) });
            foreach (TextureImporter _importer in GetUnitBaseTextureImporters())
                _snapshot.entries.Add(new SnapshotEntry { key = MipBiasKeyPrefix + _importer.assetPath, value = _importer.mipMapBias });

            Snapshot _previous = ReadSnapshot();
            if (_previous != null)
            {
                HashSet<string> _savedKeys = new HashSet<string>(_snapshot.entries.Select(_entry => _entry.key));
                _snapshot.entries.AddRange(_previous.entries.Where(_entry => !_savedKeys.Contains(_entry.key) && !IsEntryReachable(_entry)));
            }

            SaveAssetsOf(CollectSnapshotObjects(false));
            System.IO.File.WriteAllText(SnapshotPath, JsonUtility.ToJson(_snapshot, true));
            m_snapshotSavedAt = _snapshot.savedAt;
            ShowNotification(new GUIContent("Art style saved"));
        }

        private void ResetToSnapshot()
        {
            Snapshot _snapshot = ReadSnapshot();
            if (_snapshot == null)
                throw new InvalidOperationException("Art Style window: no save at " + SnapshotPath);
            if (!EditorUtility.DisplayDialog("Reset art style", "Discard every change made since the save of " + _snapshot.savedAt + "?", "Reset", "Cancel"))
                return;
            ApplySnapshot(_snapshot);
        }

        private void ApplySnapshot(Snapshot _snapshot)
        {
            bool _includesScene = !EditorApplication.isPlaying;
            List<Object> _restoredAssets = new List<Object>();
            bool _isSceneChanged = false;

            foreach (SnapshotEntry _entry in _snapshot.entries)
            {
                if (_entry.key.StartsWith(ObjectKeyPrefix))
                {
                    Object _target = ResolveGlobalObjectId(_entry.key.Substring(ObjectKeyPrefix.Length));
                    if (_target == null || (!EditorUtility.IsPersistent(_target) && !_includesScene))
                        continue;
                    Undo.RecordObject(_target, ResetUndoName);
                    EditorJsonUtility.FromJsonOverwrite(_entry.json, _target);
                    EditorUtility.SetDirty(_target);
                    if (EditorUtility.IsPersistent(_target))
                        _restoredAssets.Add(_target);
                    else
                        _isSceneChanged = true;
                }
                else if (_entry.key.StartsWith(TransformKeyPrefix))
                {
                    Transform _transform = ResolveGlobalObjectId(_entry.key.Substring(TransformKeyPrefix.Length)) as Transform;
                    if (_transform == null || (!EditorUtility.IsPersistent(_transform) && !_includesScene))
                        continue;
                    Undo.RecordObject(_transform, ResetUndoName);
                    _transform.localPosition = _entry.position;
                    _transform.localRotation = _entry.rotation;
                    EditorUtility.SetDirty(_transform);
                    if (EditorUtility.IsPersistent(_transform))
                        _restoredAssets.Add(_transform);
                    else
                        _isSceneChanged = true;
                }
                else if (_entry.key.StartsWith(RenderSettingsKeyPrefix))
                {
                    if (!_includesScene || SceneManager.GetActiveScene().path != _entry.key.Substring(RenderSettingsKeyPrefix.Length))
                        continue;
                    Object _renderSettings = GetRenderSettingsObject();
                    Undo.RecordObject(_renderSettings, ResetUndoName);
                    EditorJsonUtility.FromJsonOverwrite(_entry.json, _renderSettings);
                    _isSceneChanged = true;
                }
                else if (_entry.key.StartsWith(MipBiasKeyPrefix))
                {
                    TextureImporter _importer = AssetImporter.GetAtPath(_entry.key.Substring(MipBiasKeyPrefix.Length)) as TextureImporter;
                    if (_importer == null || Mathf.Approximately(_importer.mipMapBias, _entry.value))
                        continue;
                    _importer.mipMapBias = _entry.value;
                    _importer.SaveAndReimport();
                }
            }

            LoadRequired<ScriptableRendererData>(RendererDataPath).SetDirty();
            SaveAssetsOf(_restoredAssets);
            if (_isSceneChanged)
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            DestroyEditors();
            ShowNotification(new GUIContent("Art style reset to " + _snapshot.savedAt));
            Repaint();
        }

        private IEnumerable<Object> CollectSnapshotObjects(bool _includesScene)
        {
            foreach (Material _material in m_unitMaterials.Concat(m_environmentMaterials))
                yield return _material;
            yield return LoadRequired<Material>(InkPaperMaterialPath);
            foreach (ScriptableRendererFeature _feature in LoadRequired<ScriptableRendererData>(RendererDataPath).rendererFeatures)
                yield return _feature;
            VolumeProfile _profile = LoadRequired<VolumeProfile>(VolumeProfilePath);
            yield return _profile;
            foreach (VolumeComponent _component in _profile.components)
                yield return _component;
            foreach (Light _light in LoadUnitLights())
                yield return _light;
            if (!_includesScene)
                yield break;
            foreach (Light _sun in FindSuns(SceneManager.GetActiveScene()))
                yield return _sun;
        }

        private IEnumerable<Transform> CollectSnapshotTransforms(bool _includesScene)
        {
            IEnumerable<Light> _lights = LoadUnitLights();
            if (_includesScene)
                _lights = _lights.Concat(FindSuns(SceneManager.GetActiveScene()));
            return _lights.Select(_light => _light.transform);
        }

        private static void SaveAssetsOf(IEnumerable<Object> _targets)
        {
            foreach (string _path in _targets.Where(EditorUtility.IsPersistent).Select(AssetDatabase.GetAssetPath).Distinct())
            {
                if (_path.EndsWith(".prefab"))
                    PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(_path));
                else
                    AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(_path));
            }
        }

        private static bool IsEntryReachable(SnapshotEntry _entry)
        {
            if (_entry.key.StartsWith(ObjectKeyPrefix))
                return ResolveGlobalObjectId(_entry.key.Substring(ObjectKeyPrefix.Length)) != null;
            if (_entry.key.StartsWith(TransformKeyPrefix))
                return ResolveGlobalObjectId(_entry.key.Substring(TransformKeyPrefix.Length)) != null;
            if (_entry.key.StartsWith(RenderSettingsKeyPrefix))
                return SceneManager.GetActiveScene().path == _entry.key.Substring(RenderSettingsKeyPrefix.Length);
            return AssetImporter.GetAtPath(_entry.key.Substring(MipBiasKeyPrefix.Length)) != null;
        }

        private static Object ResolveGlobalObjectId(string _id)
        {
            if (!GlobalObjectId.TryParse(_id, out GlobalObjectId _globalId))
                throw new InvalidOperationException("Art Style window: unreadable object id in " + SnapshotPath + ": " + _id);
            return GlobalObjectId.GlobalObjectIdentifierToObjectSlow(_globalId);
        }

        private static Snapshot ReadSnapshot()
        {
            if (!System.IO.File.Exists(SnapshotPath))
                return null;
            return JsonUtility.FromJson<Snapshot>(System.IO.File.ReadAllText(SnapshotPath));
        }

        private TextureImporter[] GetUnitBaseTextureImporters()
        {
            return m_unitMaterials
                .Where(_material => _material.HasProperty("_BaseMap"))
                .Select(_material => _material.GetTexture("_BaseMap") as Texture2D)
                .Where(_texture => _texture != null)
                .Distinct()
                .Select(_texture => (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(_texture)))
                .ToArray();
        }

        private static Light[] LoadUnitLights()
        {
            return UnitLightPrefabPaths
                .Select(_path => LoadRequired<GameObject>(_path).GetComponentsInChildren<Light>(true).Single(_light => _light.name == UnitLightName))
                .ToArray();
        }

        private static Light[] FindSuns(Scene _scene)
        {
            return _scene.GetRootGameObjects()
                .SelectMany(_root => _root.GetComponentsInChildren<Light>(true))
                .Where(_light => _light.type == LightType.Directional)
                .ToArray();
        }

        private static Object GetRenderSettingsObject()
        {
            return (Object)typeof(RenderSettings)
                .GetMethod("GetRenderSettings", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, null);
        }

        private bool Foldout(string _key, string _title, bool _openByDefault)
        {
            if (!m_foldouts.TryGetValue(_key, out bool _open))
                _open = _openByDefault;
            _open = EditorGUILayout.Foldout(_open, _title, true, EditorStyles.foldoutHeader);
            m_foldouts[_key] = _open;
            return _open;
        }

        private Editor GetEditor(Object _target, Type _editorType)
        {
            if (m_editors.TryGetValue(_target, out Editor _editor) && _editor != null)
                return _editor;
            _editor = Editor.CreateEditor(_target, _editorType);
            m_editors[_target] = _editor;
            return _editor;
        }

        private static T LoadRequired<T>(string _path) where T : Object
        {
            T _asset = AssetDatabase.LoadAssetAtPath<T>(_path);
            if (_asset == null)
                throw new InvalidOperationException("Art Style window: no " + typeof(T).Name + " at " + _path);
            return _asset;
        }

        [Serializable]
        private sealed class Snapshot
        {
            public string savedAt;
            public List<SnapshotEntry> entries = new List<SnapshotEntry>();
        }

        [Serializable]
        private sealed class SnapshotEntry
        {
            public string key;
            public string json;
            public float value;
            public Vector3 position;
            public Quaternion rotation;
        }

        private sealed class PropertyGroup
        {
            public readonly string title;
            public readonly string[] propertyNames;

            public PropertyGroup(string _title, params string[] _propertyNames)
            {
                title = _title;
                propertyNames = _propertyNames;
            }
        }
    }
}
