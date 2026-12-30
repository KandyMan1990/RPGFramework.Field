using System;
using System.Collections.Generic;
using System.IO;
using RPGFramework.Core.Editor;
using RPGFramework.Localisation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The Field Designer, the Game Data window's Fields tab: the fields, and each one's prefab, text, scripts and
    /// encounters.
    /// </summary>
    [GameDataFillsTab]
    internal sealed class FieldsSection : IGameDataSection, IGameDataSectionChanges
    {
        private const string TITLE = "Field Designer";

        internal const string DATA_TITLE = "Field Designer Data";

        private const string LAYOUT_GUID = "95b3f62bda78b477db608dfdee5e4302";

        /// <summary>A new script returns at once, so it compiles before anything has been written in it.</summary>
        private const string NEW_SCRIPT_TEXT = FieldEntityBodyBuilder.NEW_SCRIPT_TEXT;

        private const string NO_BODY = "(none)";

        private const string NO_LOCATION_NAME = "(none)";

        private FieldDesignerData            m_FieldDesignerData;
        private FieldDefinitionAuthoring     m_CurrentFieldAsset;
        private List<LocalisationSheetAsset> m_LocalisationSheetAssets;

        private DropdownField m_NewFieldShapeField;
        private ListView      m_FieldsContainerListView;
        private VisualElement m_PrefabViewer;
        private VisualElement m_TextViewer;
        private VisualElement m_ScriptsViewer;
        private VisualElement m_EncountersViewer;
        private VisualElement m_SharedViewer;
        private ObjectField   m_PrefabObjectField;
        private Label         m_CurrentFieldLabel;
        private ListView      m_TextViewerListView;
        private DropdownField m_LocationNameField;
        private DropdownField m_ExitTransitionField;
        private DropdownField m_EntryTransitionField;
        private ListView      m_EntityListView;
        private ListView      m_EntityScriptListView;
        private Button        m_AddEntityButton;
        private Button        m_AddScriptButton;
        private Button        m_DeleteEntityButton;
        private Button        m_DeleteScriptButton;
        private Button        m_AddBlockerButton;
        private VisualElement m_ScriptBlockContainer;

        private FieldEntityRecord  m_SelectedEntity;
        private FieldScriptRecord  m_SelectedScript;
        private HelpBox            m_ScriptStatus;
        private FieldEncountersTab m_EncountersTab;
        private SharedBundlesTab   m_SharedBundlesTab;

        private GameObject    m_CurrentlyOpenPrefab;
        private string        m_CurrentlyOpenPrefabPath;
        private FieldEntities m_OpenFieldEntities;
        private VisualElement m_Root;
        private HelpBox       m_SortingNotice;
        private bool          m_HasUnsavedChanges;

        string IGameDataSection.Tab => GameDataTabs.FIELDS;

        int IGameDataSection.Order => GameDataTabs.FIELDS_ORDER;

        string IGameDataSection.Title => TITLE;

        bool IGameDataSectionChanges.HasUnsavedChanges => m_HasUnsavedChanges;

        VisualElement IGameDataSection.Create()
        {
            m_FieldDesignerData = FieldDesignerDataUtility.FindData();
            m_Root              = new VisualElement();

            if (m_FieldDesignerData == null)
            {
                m_Root.Add(new HelpBox($"The project has no {DATA_TITLE}.", HelpBoxMessageType.Info));
                m_Root.Add(new Button(CreateData) { text = "Create " + DATA_TITLE });
            }
            else
            {
                ShowDesigner();
            }

            return m_Root;
        }

        private void CreateData()
        {
            IProjectAssetFactory assets = new ProjectAssetFactory();

            assets.Create(typeof(FieldDesignerData), DATA_TITLE);

            m_FieldDesignerData = FieldDesignerDataUtility.FindData();

            m_Root.Clear();
            ShowDesigner();
        }

        private void ShowDesigner()
        {
            VisualTreeAsset layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(AssetDatabase.GUIDToAssetPath(LAYOUT_GUID));

            layout.CloneTree(m_Root);
            InitWindow();

            m_SortingNotice = new HelpBox(string.Empty, HelpBoxMessageType.Warning) { buttonText = "Sort By Height" };
            m_SortingNotice.onButtonClicked += SortByHeight;

            m_Root.Insert(0, m_SortingNotice);
            RefreshSortingNotice();
        }

        private void SortByHeight()
        {
            HeightSorting.Sort(HeightSorting.FindUnsorted());

            RefreshSortingNotice();
        }

        /// <summary>Shown while the project has a 2D field and a renderer that does not sort by height.</summary>
        private void RefreshSortingNotice()
        {
            bool unsorted = FieldDrawingCheck.TryDescribeUnsorted(HeightSorting.FindUnsorted(), out string description) && FieldDrawingCheck.Has2DField(m_FieldDesignerData.Fields);

            m_SortingNotice.text = description;
            SetElementVisible(m_SortingNotice, unsorted);
        }

        void IGameDataSectionChanges.SaveChanges()
        {
            SaveOpenPrefab();
        }

        void IGameDataSectionChanges.DiscardChanges()
        {
            m_HasUnsavedChanges = false;

            CloseOpenPrefab();
        }

        /// <summary>
        /// The field's prefab is edited as a loaded copy, which is only written back by saving — so closing it with
        /// changes asks first rather than dropping them.
        /// </summary>
        private void CloseOpenPrefab()
        {
            if (m_CurrentlyOpenPrefab == null)
            {
                return;
            }

            if (m_HasUnsavedChanges && EditorUtility.DisplayDialog("Unsaved changes", $"Save the changes to {m_CurrentlyOpenPrefab.name}?", "Save", "Discard"))
            {
                SaveOpenPrefab();
            }

            PrefabUtility.UnloadPrefabContents(m_CurrentlyOpenPrefab);

            m_CurrentlyOpenPrefab = null;
            m_OpenFieldEntities   = null;
            m_HasUnsavedChanges   = false;
        }

        /// <summary>A save the prefab view refuses leaves the changes unsaved, so the Game Data window stays open.</summary>
        private void SaveOpenPrefab()
        {
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();

            // Both would write the same asset, and whichever saved last would silently undo the other.
            if (stage != null && stage.assetPath == m_CurrentlyOpenPrefabPath)
            {
                EditorUtility.DisplayDialog("Field is open in the prefab view", $"{m_CurrentlyOpenPrefab.name} is also open in the prefab view. Save or close it there first, then save here.", "OK");
                return;
            }

            PrefabUtility.SaveAsPrefabAsset(m_CurrentlyOpenPrefab, m_CurrentlyOpenPrefabPath);

            m_HasUnsavedChanges = false;
        }

        private void InitWindow()
        {
            Button saveButton = m_Root.Q<Button>("SaveButton");
            saveButton.RegisterCallback<ClickEvent>(_ => m_FieldDesignerData.Save());

            // In the order of FieldShape, which the index is cast to.
            m_NewFieldShapeField         = m_Root.Q<DropdownField>("NewFieldShape");
            m_NewFieldShapeField.choices = new List<string> { "2D", "2D tiles", "3D" };
            m_NewFieldShapeField.index   = (int)(EditorSettings.defaultBehaviorMode == EditorBehaviorMode.Mode2D ? FieldShape.TwoD : FieldShape.ThreeD);

            Button newFieldButton = m_Root.Q<Button>("NewFieldButton");
            newFieldButton.RegisterCallback<ClickEvent>(NewFieldButtonCallback);

            Button addFieldButton = m_Root.Q<Button>("AddFieldButton");
            addFieldButton.RegisterCallback<ClickEvent>(AddFieldButtonCallback);

            Button deleteFieldButton = m_Root.Q<Button>("DeleteFieldButton");
            deleteFieldButton.RegisterCallback<ClickEvent>(DeleteFieldButtonCallback);

            Button prefabButton = m_Root.Q<Button>("PrefabButton");
            prefabButton.RegisterCallback<ClickEvent>(OnPrefabButtonPressed);

            Button textButton = m_Root.Q<Button>("TextButton");
            textButton.RegisterCallback<ClickEvent>(OnTextButtonPressed);

            Button scriptsButton = m_Root.Q<Button>("ScriptsButton");
            scriptsButton.RegisterCallback<ClickEvent>(OnScriptsButtonPressed);

            Button encountersButton = m_Root.Q<Button>("EncountersButton");
            encountersButton.RegisterCallback<ClickEvent>(OnEncountersButtonPressed);

            Button sharedButton = m_Root.Q<Button>("SharedButton");
            sharedButton.RegisterCallback<ClickEvent>(OnSharedButtonPressed);

            m_CurrentFieldLabel      = m_Root.Q<Label>("CurrentFieldLabel");
            m_CurrentFieldLabel.text = string.Empty;

            m_FieldsContainerListView = m_Root.Q<ListView>("FieldsContainer");

            m_FieldsContainerListView.itemsSource = m_FieldDesignerData.Fields;
            m_FieldsContainerListView.makeItem    = () => new Label();
            m_FieldsContainerListView.bindItem = (element, index) =>
                                                 {
                                                     GameObject prefab = m_FieldDesignerData.Fields[index].Prefab;
                                                     string     text   = prefab != null ? prefab.name : "Unknown";

                                                     ShowInRow(element, text);
                                                 };

            m_FieldsContainerListView.selectedIndicesChanged += OnFieldSelected;
            m_FieldsContainerListView.Rebuild();

            InitPrefabTab();
            InitTextTab();
            InitScriptsTab();
            InitEncountersTab();
            InitSharedTab();
        }

        private void InitSharedTab()
        {
            m_SharedViewer = m_Root.Q<VisualElement>("SharedViewer");
            SetElementVisible(m_SharedViewer, false);

            m_SharedBundlesTab = new SharedBundlesTab(m_SharedViewer, m_FieldDesignerData);
        }

        private void AddFieldButtonCallback(ClickEvent e)
        {
            m_FieldDesignerData.Fields.Add(new FieldDefinitionAuthoring());
            m_FieldsContainerListView.RefreshItems();
        }

        private void NewFieldButtonCallback(ClickEvent e)
        {
            string path = EditorUtility.SaveFilePanelInProject("New Field", NewFieldName(), "prefab", "Name the new field: scripts, saves and its bundle know it by this name.", NewFieldFolder());

            if (path.Length == 0)
            {
                return;
            }

            AddNewField(path, (FieldShape)m_NewFieldShapeField.index);
        }

        /// <summary>
        /// The new field's prefab, listed and selected, with the list saved at once: the prefab is on disk already, and
        /// an entry lost with the editor would leave it unlisted.
        /// </summary>
        private void AddNewField(string path, FieldShape shape)
        {
            string name = Path.GetFileNameWithoutExtension(path);

            if (AssetDatabase.AssetPathExists(path))
            {
                EditorUtility.DisplayDialog("New Field", $"{path} exists already. Pick another name, or list that prefab with Add New Field Entry.", "OK");
                return;
            }

            if (m_FieldDesignerData.FieldDatabase.HasFieldNamed(name))
            {
                EditorUtility.DisplayDialog("New Field", $"A field named {name} is listed already, once case is ignored as it is in a bundle's name. Pick another name.", "OK");
                return;
            }

            FieldDefinitionAuthoring field = new FieldDefinitionAuthoring();
            field.Prefab = FieldRootBuilder.CreatePrefab(path, shape);

            m_FieldDesignerData.Fields.Add(field);
            m_FieldDesignerData.Save();

            m_FieldsContainerListView.RefreshItems();
            m_FieldsContainerListView.SetSelection(m_FieldDesignerData.Fields.Count - 1);

            RefreshSortingNotice();
        }

        private string NewFieldName()
        {
            string name = FieldRootBuilder.DEFAULT_NAME;

            for (int i = 2; m_FieldDesignerData.FieldDatabase.HasFieldNamed(name); i++)
            {
                name = $"{FieldRootBuilder.DEFAULT_NAME}{i}";
            }

            return name;
        }

        /// <summary>The selected field's folder, else the last listed one's: a project's fields need not share one.</summary>
        private string NewFieldFolder()
        {
            List<FieldDefinitionAuthoring> fields   = m_FieldDesignerData.Fields;
            int                            selected = m_FieldsContainerListView.selectedIndex;
            GameObject                     prefab   = selected >= 0 ? fields[selected].Prefab : null;

            for (int i = fields.Count - 1; prefab == null && i >= 0; i--)
            {
                prefab = fields[i].Prefab;
            }

            return prefab != null ? Path.GetDirectoryName(AssetDatabase.GetAssetPath(prefab)) : "Assets";
        }

        private void DeleteFieldButtonCallback(ClickEvent e)
        {
            if (m_FieldsContainerListView.selectedIndex == -1)
            {
                return;
            }

            if (EditorUtility.DisplayDialog("Delete Field", "Are you sure you want to delete this field?", "Ok", "Cancel"))
            {
                m_FieldDesignerData.Fields.RemoveAt(m_FieldsContainerListView.selectedIndex);
                m_FieldsContainerListView.ClearSelection();
                m_FieldsContainerListView.RefreshItems();
            }
        }

        private void OnPrefabButtonPressed(ClickEvent e)
        {
            if (m_FieldsContainerListView.selectedIndex == -1)
            {
                return;
            }

            RefreshTransitionFields();

            SetElementVisible(m_PrefabViewer,     true);
            SetElementVisible(m_TextViewer,       false);
            SetElementVisible(m_ScriptsViewer,    false);
            SetElementVisible(m_EncountersViewer, false);
            SetElementVisible(m_SharedViewer,     false);
        }

        private void OnTextButtonPressed(ClickEvent e)
        {
            if (m_FieldsContainerListView.selectedIndex == -1)
            {
                return;
            }

            m_TextViewerListView.itemsSource = m_LocalisationSheetAssets;
            m_TextViewerListView.Rebuild();

            RefreshLocationNameField();

            SetElementVisible(m_PrefabViewer,     false);
            SetElementVisible(m_TextViewer,       true);
            SetElementVisible(m_ScriptsViewer,    false);
            SetElementVisible(m_EncountersViewer, false);
            SetElementVisible(m_SharedViewer,     false);
        }

        private void OnScriptsButtonPressed(ClickEvent e)
        {
            if (m_FieldsContainerListView.selectedIndex == -1)
            {
                return;
            }

            CloseOpenPrefab();
            OpenCurrentPrefab();

            m_EntityListView.ClearSelection();
            m_EntityScriptListView.ClearSelection();
            m_EntityScriptListView.itemsSource = new List<FieldScriptRecord>();
            m_EntityScriptListView.Rebuild();

            m_ScriptBlockContainer.Clear();
            m_SelectedEntity = null;
            m_SelectedScript = null;

            m_EntityListView.itemsSource = m_OpenFieldEntities != null ? m_OpenFieldEntities.Entities : new List<FieldEntityRecord>();
            m_EntityListView.Rebuild();

            string hint = m_OpenFieldEntities != null
                              ? "Select an entity, then one of its scripts."
                              : $"This field has no {nameof(FieldEntities)} on its root. Add one to the prefab's root, then press Scripts again.";

            m_ScriptBlockContainer.Add(new HelpBox(hint, m_OpenFieldEntities != null ? HelpBoxMessageType.None : HelpBoxMessageType.Warning));

            SetEditingEnabled(m_OpenFieldEntities != null, false, false);

            SetElementVisible(m_PrefabViewer,     false);
            SetElementVisible(m_TextViewer,       false);
            SetElementVisible(m_ScriptsViewer,    true);
            SetElementVisible(m_EncountersViewer, false);
            SetElementVisible(m_SharedViewer,     false);
        }

        /// <summary>The Scripts and Encounters tabs both edit this copy, so moving between them keeps what is unsaved.</summary>
        private void OpenCurrentPrefab()
        {
            m_CurrentlyOpenPrefabPath = AssetDatabase.GetAssetPath(m_CurrentFieldAsset.Prefab);
            m_CurrentlyOpenPrefab     = PrefabUtility.LoadPrefabContents(m_CurrentlyOpenPrefabPath);
            m_OpenFieldEntities       = m_CurrentlyOpenPrefab.GetComponent<FieldEntities>();
        }

        private void OnEncountersButtonPressed(ClickEvent e)
        {
            if (m_FieldsContainerListView.selectedIndex == -1 || m_CurrentFieldAsset.Prefab == null)
            {
                return;
            }

            if (m_CurrentlyOpenPrefab == null)
            {
                OpenCurrentPrefab();
            }

            m_EncountersTab.Show(m_CurrentlyOpenPrefab);

            SetElementVisible(m_PrefabViewer,     false);
            SetElementVisible(m_TextViewer,       false);
            SetElementVisible(m_ScriptsViewer,    false);
            SetElementVisible(m_EncountersViewer, true);
            SetElementVisible(m_SharedViewer,     false);
        }

        // Of every field rather than of one, so none is left selected.
        private void OnSharedButtonPressed(ClickEvent e)
        {
            m_FieldsContainerListView.ClearSelection();

            m_CurrentFieldLabel.text = SharedBundlesTab.TITLE;

            SetElementVisible(m_PrefabViewer,     false);
            SetElementVisible(m_TextViewer,       false);
            SetElementVisible(m_ScriptsViewer,    false);
            SetElementVisible(m_EncountersViewer, false);
            SetElementVisible(m_SharedViewer,     true);

            m_SharedBundlesTab.Show();
        }

        private void OnFieldSelected(IEnumerable<int> obj)
        {
            CloseOpenPrefab();

            // The lists still hold the field being left, and its prefab has just been unloaded.
            if (m_AddEntityButton != null)
            {
                m_SelectedEntity = null;
                m_SelectedScript = null;

                m_EntityListView.ClearSelection();
                m_EntityScriptListView.ClearSelection();

                m_EntityListView.itemsSource       = new List<FieldEntityRecord>();
                m_EntityScriptListView.itemsSource = new List<FieldScriptRecord>();

                m_EntityListView.Rebuild();
                m_EntityScriptListView.Rebuild();

                m_ScriptBlockContainer?.Clear();

                SetEditingEnabled(false, false, false);
            }

            int index = m_FieldsContainerListView.selectedIndex;
            if (index < 0)
            {
                return;
            }

            m_CurrentFieldAsset = m_FieldDesignerData.Fields[index];

            GameObject prefab = m_CurrentFieldAsset.Prefab;
            string     text   = prefab != null ? prefab.name : "Unknown";

            m_PrefabObjectField.value = m_CurrentFieldAsset.Prefab;

            m_CurrentFieldLabel.text = text;

            m_LocalisationSheetAssets = new List<LocalisationSheetAsset>();
            if (m_CurrentFieldAsset.LocalisationSheets != null)
            {
                m_LocalisationSheetAssets.AddRange(m_CurrentFieldAsset.LocalisationSheets);
            }

            SetElementVisible(m_PrefabViewer,     false);
            SetElementVisible(m_TextViewer,       false);
            SetElementVisible(m_ScriptsViewer,    false);
            SetElementVisible(m_EncountersViewer, false);
            SetElementVisible(m_SharedViewer,     false);
        }

        private void InitPrefabTab()
        {
            m_PrefabViewer = m_Root.Q<VisualElement>("PrefabViewer");
            SetElementVisible(m_PrefabViewer, false);

            m_PrefabObjectField = m_Root.Q<ObjectField>("PrefabObjectField");
            m_PrefabObjectField.RegisterValueChangedCallback(OnPrefabObjectFieldChanged);

            m_ExitTransitionField  = CreateTransitionField("Exit transition",  "Covers the screen as the player leaves for another field, unless a script has turned the exit fade off; a script's fade out that names none uses it too");
            m_EntryTransitionField = CreateTransitionField("Entry transition", "Reveals this field as the player arrives from another; a script's fade in that names none uses it too");

            m_ExitTransitionField.RegisterValueChangedCallback(e => m_CurrentFieldAsset.ExitTransition = e.newValue);
            m_EntryTransitionField.RegisterValueChangedCallback(e => m_CurrentFieldAsset.EntryTransition = e.newValue);

            m_PrefabViewer.Add(m_ExitTransitionField);
            m_PrefabViewer.Add(m_EntryTransitionField);
        }

        private static DropdownField CreateTransitionField(string label, string tooltip)
        {
            DropdownField field = new DropdownField(label)
                                  {
                                      tooltip                     = tooltip,
                                      formatSelectedValueCallback = FieldScriptBlockEditor.DescribeTransition,
                                      formatListItemCallback      = FieldScriptBlockEditor.DescribeTransition
                                  };

            return field;
        }

        private void RefreshTransitionFields()
        {
            List<string> names = FieldScriptBlockEditor.GatherTransitionNames();

            m_ExitTransitionField.choices  = names;
            m_EntryTransitionField.choices = names;

            m_ExitTransitionField.SetValueWithoutNotify(m_CurrentFieldAsset.ExitTransition ?? string.Empty);
            m_EntryTransitionField.SetValueWithoutNotify(m_CurrentFieldAsset.EntryTransition ?? string.Empty);
        }

        private void InitTextTab()
        {
            m_TextViewer = m_Root.Q<VisualElement>("TextViewer");
            SetElementVisible(m_TextViewer, false);

            m_LocationNameField = new DropdownField("Location name")
                                  {
                                      tooltip = "What the menu and save slots call this place. Any sheet's key; the menus must load the sheet it is in"
                                  };
            m_LocationNameField.RegisterValueChangedCallback(OnLocationNameChanged);

            m_TextViewer.Insert(0, m_LocationNameField);

            m_TextViewerListView = m_Root.Q<ListView>("TextViewerListView");
            m_TextViewerListView.makeItem = () =>
                                            {
                                                ObjectField objectField = new ObjectField
                                                                          {
                                                                              objectType = typeof(LocalisationSheetAsset)
                                                                          };

                                                objectField.RegisterValueChangedCallback(OnTextViewerObjectFieldChanged);

                                                return objectField;
                                            };
            m_TextViewerListView.bindItem = (element, index) =>
                                            {
                                                ObjectField objectField = (ObjectField)element;
                                                objectField.userData = index;
                                                objectField.SetValueWithoutNotify(m_LocalisationSheetAssets[index]);
                                            };
        }

        private void InitScriptsTab()
        {
            m_ScriptsViewer = m_Root.Q<VisualElement>("ScriptsViewer");
            SetElementVisible(m_ScriptsViewer, false);

            m_EntityListView       = m_Root.Q<ListView>("EntityListView");
            m_EntityScriptListView = m_Root.Q<ListView>("EntityScriptListView");
            m_AddEntityButton      = m_Root.Q<Button>("AddEntityButton");
            m_AddScriptButton      = m_Root.Q<Button>("AddScriptButton");
            m_DeleteEntityButton   = m_Root.Q<Button>("DeleteEntityButton");
            m_DeleteScriptButton   = m_Root.Q<Button>("DeleteScriptButton");
            m_AddBlockerButton     = m_Root.Q<Button>("AddBlockerButton");

            m_AddEntityButton.RegisterCallback<ClickEvent>(OnAddEntityPressed);
            m_AddScriptButton.RegisterCallback<ClickEvent>(OnAddScriptPressed);
            m_DeleteEntityButton.RegisterCallback<ClickEvent>(OnDeleteEntityPressed);
            m_DeleteScriptButton.RegisterCallback<ClickEvent>(OnDeleteScriptPressed);
            m_AddBlockerButton.RegisterCallback<ClickEvent>(OnAddBlockerPressed);

            SetEditingEnabled(false, false, false);

            m_EntityListView.makeItem = () => new Label();
            m_EntityListView.bindItem = (element, index) =>
                                        {
                                            FieldEntityRecord entity = m_OpenFieldEntities.Entities[index];

                                            string text = entity.Body != null ? $"{entity.EntityId}  {entity.Name}" : $"{entity.EntityId}  {entity.Name}  (no body)";

                                            ShowInRow(element, text);
                                        };
            m_EntityListView.selectedIndicesChanged += OnEntitySelected;

            m_ScriptBlockContainer = m_Root.Q<VisualElement>("ScriptBlockContainer");

            m_EntityScriptListView.makeItem = () => new Label();
            m_EntityScriptListView.bindItem = (element, index) =>
                                              {
                                                  FieldScriptRecord script = m_SelectedEntity.Scripts[index];

                                                  string text = string.IsNullOrEmpty(script.Name) ? $"{index}  {script.Type}" : $"{index}  {script.Type}  {script.Name}";

                                                  ShowInRow(element, text);
                                              };
            m_EntityScriptListView.selectedIndicesChanged += OnEntityScriptSelected;
        }

        /// <summary>A row's text, whole in its tooltip too, as a long one is cut at the list's edge.</summary>
        private static void ShowInRow(VisualElement row, string text)
        {
            Label label = (Label)row;
            label.text    = text;
            label.tooltip = text;
        }

        private void InitEncountersTab()
        {
            m_EncountersViewer = m_Root.Q<VisualElement>("EncountersViewer");
            SetElementVisible(m_EncountersViewer, false);

            m_EncountersTab = new FieldEncountersTab(m_EncountersViewer, () => m_HasUnsavedChanges = true, SaveOpenPrefab);
        }

        /// <summary>
        /// Also called with nothing selected — clearing the list reports that as a change — and while the list still
        /// holds the field being left, so the index is checked against what is in the list now.
        /// </summary>
        private void OnEntitySelected(IEnumerable<int> obj)
        {
            int index = m_EntityListView.selectedIndex;

            m_ScriptBlockContainer.Clear();
            m_SelectedScript = null;

            m_EntityScriptListView.ClearSelection();

            if (m_OpenFieldEntities == null || index < 0 || index >= m_OpenFieldEntities.Entities.Count)
            {
                m_SelectedEntity                   = null;
                m_EntityScriptListView.itemsSource = new List<FieldScriptRecord>();
                m_EntityScriptListView.Rebuild();

                SetEditingEnabled(m_OpenFieldEntities != null, false, false);
                return;
            }

            m_SelectedEntity = m_OpenFieldEntities.Entities[index];

            m_EntityScriptListView.itemsSource = m_SelectedEntity.Scripts;
            m_EntityScriptListView.Rebuild();

            SetEditingEnabled(true, true, false);

            m_ScriptBlockContainer.Add(BuildEntityHeader());
            m_ScriptBlockContainer.Add(new HelpBox("Select one of this entity's scripts to edit it.", HelpBoxMessageType.None));
        }

        private void OnEntityScriptSelected(IEnumerable<int> obj)
        {
            m_ScriptBlockContainer.Clear();
            m_SelectedScript = null;

            int index = m_EntityScriptListView.selectedIndex;

            if (index < 0 || m_SelectedEntity == null || index >= m_SelectedEntity.Scripts.Count)
            {
                return;
            }

            m_SelectedScript = m_SelectedEntity.Scripts[index];

            SetEditingEnabled(true, true, true);

            m_ScriptBlockContainer.Add(BuildEntityHeader());
            m_ScriptBlockContainer.Add(BuildScriptHeader(index, m_SelectedScript));
            m_ScriptBlockContainer.Add(new FieldScriptBlockEditor(m_SelectedScript.Text, m_OpenFieldEntities, m_SelectedEntity, m_LocalisationSheetAssets, OnScriptTextChanged));
        }

        /// <summary>
        /// The entity the selected script belongs to: what it is called, and which object in the field is its body —
        /// an entity that only runs scripts needs none.
        /// </summary>
        private VisualElement BuildEntityHeader()
        {
            VisualElement header = new VisualElement();
            header.style.marginBottom = 8;

            Label entityTitle = new Label($"Entity {m_SelectedEntity.EntityId}");
            entityTitle.style.unityFontStyleAndWeight = FontStyle.Bold;

            TextField entityName = new TextField("Name") { value = m_SelectedEntity.Name };
            entityName.RegisterValueChangedCallback(e =>
                                                    {
                                                        m_SelectedEntity.SetName(e.newValue);
                                                        m_HasUnsavedChanges = true;
                                                        m_EntityListView.RefreshItems();
                                                    });

            header.Add(entityTitle);
            header.Add(entityName);
            header.Add(BuildBodyField());

            if (m_SelectedEntity.Body == null)
            {
                header.Add(BuildAddBodySection());
            }

            return header;
        }

        /// <summary>
        /// A body is chosen as what the entity is for — a gateway, a character — rather than as a list of components,
        /// and its visuals stay a prefab of the game's own. An entity that only runs scripts needs none of this.
        /// </summary>
        private VisualElement BuildAddBodySection()
        {
            Foldout foldout = new Foldout { text = "Add a body", value = false };

            EnumField   preset      = new EnumField("Is a", FieldBodyPreset.Character);
            HelpBox     description = new HelpBox(FieldEntityBodyBuilder.Describe(FieldBodyPreset.Character), HelpBoxMessageType.None);
            TextField   name        = new TextField("Object name") { value           = m_SelectedEntity.Name };
            ObjectField visuals     = new ObjectField("Visuals prefab") { objectType = typeof(GameObject), allowSceneObjects = false };
            visuals.tooltip = "Instantiated as the body's visible object, which VISIBILITY shows and hides. Leave empty for something unseen, such as a gateway";

            preset.RegisterValueChangedCallback(e =>
                                                {
                                                    FieldBodyPreset chosen    = (FieldBodyPreset)e.newValue;
                                                    FieldDimension  dimension = m_OpenFieldEntities.Dimension;

                                                    description.text = FieldEntityBodyBuilder.Describe(chosen);

                                                    // Offer the kind's own visuals in place of an empty field or the previous kind's, never over the author's choice.
                                                    GameObject previousDefault = FieldEntityBodyBuilder.DefaultVisuals((FieldBodyPreset)e.previousValue, dimension);

                                                    if (visuals.value == null || visuals.value == previousDefault)
                                                    {
                                                        visuals.value = FieldEntityBodyBuilder.DefaultVisuals(chosen, dimension);
                                                    }
                                                });

            foldout.Add(preset);
            foldout.Add(description);
            foldout.Add(name);
            foldout.Add(visuals);
            foldout.Add(new Button(() => AddBody((FieldBodyPreset)preset.value, name.value, (GameObject)visuals.value)) { text = "Build body" });

            ObjectField existing = new ObjectField("Or a body prefab") { objectType = typeof(GameObject), allowSceneObjects = false };
            existing.tooltip = "A prefab that is already a body — the same kind of character used in several fields. It is added as it is";

            foldout.Add(existing);
            foldout.Add(new Button(() => UseBodyPrefab((GameObject)existing.value)) { text = "Use prefab as body" });

            return foldout;
        }

        private void AddBody(FieldBodyPreset preset, string name, GameObject visuals)
        {
            FieldEntity body = FieldEntityBodyBuilder.Build(m_CurrentlyOpenPrefab, m_OpenFieldEntities.Dimension, preset, name, visuals);

            m_SelectedEntity.SetBody(body);

            FieldEntityBodyBuilder.WritePresetScripts(m_SelectedEntity, preset, visuals != null, m_CurrentlyOpenPrefab.transform);

            OnBodyChanged();
        }

        private void UseBodyPrefab(GameObject bodyPrefab)
        {
            if (bodyPrefab == null)
            {
                return;
            }

            GameObject  instance = (GameObject)PrefabUtility.InstantiatePrefab(bodyPrefab, m_CurrentlyOpenPrefab.transform);
            FieldEntity body     = instance.GetComponent<FieldEntity>();

            if (body == null)
            {
                body = instance.AddComponent<FieldEntity>();
            }

            m_SelectedEntity.SetBody(body);

            OnBodyChanged();
        }

        private void OnBodyChanged()
        {
            m_HasUnsavedChanges = true;

            m_EntityListView.RefreshItems();
            m_EntityScriptListView.Rebuild();

            m_ScriptBlockContainer.Clear();
            m_ScriptBlockContainer.Add(BuildEntityHeader());
            m_ScriptBlockContainer.Add(new HelpBox("Select one of this entity's scripts to edit it.", HelpBoxMessageType.None));
        }

        /// <summary>
        /// Offered as a list of the field's bodies rather than an object field, because the field is open as a loaded
        /// copy and an object picker cannot see into it.
        /// </summary>
        private VisualElement BuildBodyField()
        {
            List<FieldEntity> bodies  = new List<FieldEntity>(m_CurrentlyOpenPrefab.GetComponentsInChildren<FieldEntity>(true));
            List<string>      choices = new List<string> { NO_BODY };

            for (int i = 0; i < bodies.Count; i++)
            {
                FieldEntity body = bodies[i];

                choices.Add(body.gameObject.name);
            }

            int chosen = m_SelectedEntity.Body == null ? 0 : bodies.IndexOf(m_SelectedEntity.Body) + 1;

            DropdownField field = new DropdownField("Body", choices, Mathf.Max(0, chosen));
            field.RegisterValueChangedCallback(e =>
                                               {
                                                   int index = choices.IndexOf(e.newValue);

                                                   m_SelectedEntity.SetBody(index <= 0 ? null : bodies[index - 1]);
                                                   m_HasUnsavedChanges = true;
                                                   m_EntityListView.RefreshItems();
                                               });

            return field;
        }

        private VisualElement BuildScriptHeader(int eventId, FieldScriptRecord script)
        {
            VisualElement header = new VisualElement();
            header.style.marginBottom = 6;

            Label scriptTitle = new Label($"Event {eventId}");
            scriptTitle.style.unityFontStyleAndWeight = FontStyle.Bold;

            DropdownField slot = BuildSlotChoice(script);

            EnumField scriptType = new EnumField("Type", script.Type);
            scriptType.RegisterValueChangedCallback(e =>
                                                    {
                                                        script.SetType((FieldScriptType)e.newValue);
                                                        slot.style.display = script.Type == FieldScriptType.Requested ? DisplayStyle.Flex : DisplayStyle.None;
                                                        m_HasUnsavedChanges = true;
                                                        m_EntityScriptListView.RefreshItems();
                                                    });

            TextField scriptName = new TextField("Name") { value = script.Name };
            scriptName.tooltip = "What this script is for. Authoring only — it is not exported";
            scriptName.RegisterValueChangedCallback(e =>
                                                    {
                                                        script.SetName(e.newValue);
                                                        m_HasUnsavedChanges = true;
                                                        m_EntityScriptListView.RefreshItems();
                                                    });

            VisualElement buttons = new VisualElement { style  = { flexDirection = FlexDirection.Row } };
            buttons.Add(new Button(CheckSelectedScript) { text = "Check script" });
            buttons.Add(new Button(SaveOpenPrefab) { text      = "Save field" });

            m_ScriptStatus               = new HelpBox(string.Empty, HelpBoxMessageType.Info);
            m_ScriptStatus.style.display = DisplayStyle.None;

            header.Add(scriptTitle);
            header.Add(scriptType);
            header.Add(slot);
            header.Add(scriptName);
            header.Add(buttons);
            header.Add(m_ScriptStatus);

            return header;
        }

        /// <summary>
        /// Only a requested script chooses its slot; every other type runs in its event's. The slot is what may
        /// interrupt it — anything more urgent — so a script that must not be cut short by the player walking into a
        /// trigger sits above that trigger's slot. Main is not offered: a request into it is refused whenever a Default
        /// script runs.
        /// </summary>
        private DropdownField BuildSlotChoice(FieldScriptRecord script)
        {
            List<string> labels = new List<string>();

            for (int slot = (int)FieldScriptPriority.Unassigned; slot < FieldEntityRuntime.PRIORITY_COUNT; slot++)
            {
                labels.Add($"{slot}: {(FieldScriptPriority)slot}");
            }

            byte current = FieldScriptSlots.For(FieldScriptType.Requested, script.Slot);

            DropdownField field = new DropdownField("Runs in slot", labels, current - (int)FieldScriptPriority.Unassigned);
            field.tooltip       = "What may interrupt this script: anything in a more urgent slot. Slot 1 is interrupted by every event; slot 7 by none, but shares it with talking to this entity";
            field.style.display = script.Type == FieldScriptType.Requested ? DisplayStyle.Flex : DisplayStyle.None;

            field.RegisterValueChangedCallback(e =>
                                               {
                                                   script.SetSlot((FieldScriptPriority)(labels.IndexOf(e.newValue) + (int)FieldScriptPriority.Unassigned));
                                                   m_HasUnsavedChanges = true;
                                               });

            return field;
        }

        /// <summary>
        /// A new entity has no body: one that only runs scripts needs none, and one that does gets its body chosen in
        /// the header. Its id is the next free one, since ids are how scripts name each other.
        /// </summary>
        private void OnAddEntityPressed(ClickEvent e)
        {
            if (m_OpenFieldEntities == null)
            {
                return;
            }

            FieldEntityBodyBuilder.CreateEntityRecord(m_OpenFieldEntities, "Entity");
            m_HasUnsavedChanges = true;

            m_EntityListView.Rebuild();
            m_EntityListView.SetSelection(m_OpenFieldEntities.Entities.Count - 1);
        }

        /// <summary>
        /// Built here so a designer opens the prefab only to place it. A blocker is not an entity: nothing on it runs a
        /// script, and other entities' scripts switch it by id.
        /// </summary>
        private void OnAddBlockerPressed(ClickEvent e)
        {
            if (m_OpenFieldEntities == null)
            {
                return;
            }

            FieldBlocker blocker = FieldEntityBodyBuilder.BuildBlocker(m_CurrentlyOpenPrefab, m_OpenFieldEntities.Dimension);
            m_HasUnsavedChanges = true;

            Debug.Log($"{nameof(FieldsSection)} added blocker '{blocker.name}' ({blocker.Id}) to {m_CurrentlyOpenPrefab.name} at its origin, closed, with a box to block with. Save the field, then place and size it in the prefab. In a tilemap field, replace the box with a {nameof(UnityEngine.Tilemaps.Tilemap)} of the cells it closes");
        }

        private void SetEditingEnabled(bool hasField, bool hasEntity, bool hasScript)
        {
            m_AddEntityButton.SetEnabled(hasField);
            m_AddBlockerButton.SetEnabled(hasField);
            m_DeleteEntityButton.SetEnabled(hasEntity);
            m_AddScriptButton.SetEnabled(hasEntity);
            m_DeleteScriptButton.SetEnabled(hasScript);
        }

        /// <summary>
        /// An entity's body is its own, so it goes with it unless the author wants to keep the object. Scripts on
        /// other entities that request this one by id are left naming an entity that is no longer there, which export
        /// refuses.
        /// </summary>
        private void OnDeleteEntityPressed(ClickEvent e)
        {
            if (m_SelectedEntity == null)
            {
                return;
            }

            string question = $"Delete entity {m_SelectedEntity.EntityId} '{m_SelectedEntity.Name}' and its {m_SelectedEntity.Scripts.Count} script(s)?";

            if (m_SelectedEntity.Body != null)
            {
                int choice = EditorUtility.DisplayDialogComplex("Delete entity", question, "Delete it and its body", "Cancel", "Delete it, keep the body");

                if (choice == 1)
                {
                    return;
                }

                if (choice == 0)
                {
                    Object.DestroyImmediate(m_SelectedEntity.Body.gameObject);
                }
            }
            else if (!EditorUtility.DisplayDialog("Delete entity", question, "Delete", "Cancel"))
            {
                return;
            }

            m_OpenFieldEntities.Entities.Remove(m_SelectedEntity);

            m_SelectedEntity = null;
            m_SelectedScript = null;

            ClearSelectionAfterDelete();
        }

        /// <summary>
        /// A script's place in the list is its event id, so deleting one moves every script after it up: a request
        /// that named one of those by number now names its neighbour.
        /// </summary>
        private void OnDeleteScriptPressed(ClickEvent e)
        {
            if (m_SelectedEntity == null || m_SelectedScript == null)
            {
                return;
            }

            int index = m_SelectedEntity.Scripts.IndexOf(m_SelectedScript);

            string question = $"Delete script [{index}] ({m_SelectedScript.Type}) from '{m_SelectedEntity.Name}'?";

            if (index < m_SelectedEntity.Scripts.Count - 1)
            {
                question += " The scripts after it move up one place, so anything that requests them by event id will name a different script.";
            }

            if (!EditorUtility.DisplayDialog("Delete script", question, "Delete", "Cancel"))
            {
                return;
            }

            m_SelectedEntity.Scripts.Remove(m_SelectedScript);
            m_SelectedScript = null;

            ClearSelectionAfterDelete();
        }

        private void ClearSelectionAfterDelete()
        {
            m_HasUnsavedChanges = true;

            m_EntityListView.ClearSelection();
            m_EntityScriptListView.ClearSelection();
            m_EntityScriptListView.itemsSource = m_SelectedEntity != null ? m_SelectedEntity.Scripts : new List<FieldScriptRecord>();

            m_EntityListView.Rebuild();
            m_EntityScriptListView.Rebuild();

            m_ScriptBlockContainer.Clear();
            m_ScriptBlockContainer.Add(new HelpBox("Select an entity, then one of its scripts.", HelpBoxMessageType.None));

            SetEditingEnabled(true, m_SelectedEntity != null, false);
        }

        private void OnAddScriptPressed(ClickEvent e)
        {
            if (m_SelectedEntity == null)
            {
                return;
            }

            // An entity's first script is its init script; anything later is only run when something asks for it.
            FieldScriptType scriptType = m_SelectedEntity.Scripts.Count == 0 ? FieldScriptType.Init : FieldScriptType.Requested;

            m_SelectedEntity.Scripts.Add(new FieldScriptRecord(scriptType, string.Empty, NEW_SCRIPT_TEXT));
            m_HasUnsavedChanges = true;

            m_EntityScriptListView.Rebuild();
            m_EntityScriptListView.SetSelection(m_SelectedEntity.Scripts.Count - 1);
        }

        private void OnScriptTextChanged(string scriptText)
        {
            if (m_SelectedScript == null)
            {
                return;
            }

            m_SelectedScript.SetText(scriptText);

            m_HasUnsavedChanges = true;
        }

        /// <summary>
        /// Compile only to find mistakes: bytecode is made at export, from whatever the text is then.
        /// </summary>
        private void CheckSelectedScript()
        {
            if (m_SelectedScript == null)
            {
                return;
            }

            try
            {
                byte[] bytecode = FieldScriptCompiler.Compile(m_SelectedScript.Text);

                m_ScriptStatus.text        = $"Compiles to {bytecode.Length} bytes.";
                m_ScriptStatus.messageType = HelpBoxMessageType.Info;
            }
            catch (Exception e)
            {
                m_ScriptStatus.text        = e.Message;
                m_ScriptStatus.messageType = HelpBoxMessageType.Error;
            }

            m_ScriptStatus.style.display = DisplayStyle.Flex;
        }

        private void OnPrefabObjectFieldChanged(ChangeEvent<Object> evt)
        {
            GameObject prefab = (GameObject)evt.newValue;
            m_CurrentFieldAsset.Prefab = prefab;

            m_FieldsContainerListView.RefreshItems();
        }

        private void RefreshLocationNameField()
        {
            List<string> choices = new List<string> { NO_LOCATION_NAME };
            choices.AddRange(FieldDatabase.AllLocalisationKeys());

            m_LocationNameField.choices = choices;
            m_LocationNameField.SetValueWithoutNotify(string.IsNullOrEmpty(m_CurrentFieldAsset.LocationName) ? NO_LOCATION_NAME : m_CurrentFieldAsset.LocationName);
        }

        private void OnLocationNameChanged(ChangeEvent<string> evt)
        {
            m_CurrentFieldAsset.LocationName = evt.newValue == NO_LOCATION_NAME ? string.Empty : evt.newValue;
        }

        private void OnTextViewerObjectFieldChanged(ChangeEvent<Object> evt)
        {
            ObjectField objectField = (ObjectField)evt.target;
            int         index       = (int)objectField.userData;

            m_LocalisationSheetAssets[index]       = (LocalisationSheetAsset)evt.newValue;
            m_CurrentFieldAsset.LocalisationSheets = m_LocalisationSheetAssets.ToArray();
        }

        private static void SetElementVisible(VisualElement element, bool visible)
        {
            element.SetEnabled(visible);
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
