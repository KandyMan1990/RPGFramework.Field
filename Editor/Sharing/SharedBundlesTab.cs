using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The Field Designer's view of what fields share: what is copied into several fields' bundles, the largest saving
    /// first, and the shared bundles there are.
    /// </summary>
    internal sealed class SharedBundlesTab
    {
        internal const string TITLE = "Shared Between Fields";

        private const string UNDO          = "Share Between Fields";
        private const string CHOOSE_FOR_ME = "Choose For Me";
        private const string NEW_BUNDLE    = "New Bundle";
        private const string INTO          = "Into ";
        private const int    ROWS_SHOWN    = 50;
        private const float  INDENT        = 15f;
        private const float  FIELDS_WIDTH  = 220f;
        private const float  SAVING_WIDTH  = 90f;

        private readonly VisualElement     m_Root;
        private readonly FieldDesignerData m_Data;
        private readonly HashSet<string>   m_Opened;

        internal SharedBundlesTab(VisualElement root, FieldDesignerData data)
        {
            m_Root   = root;
            m_Data   = data;
            m_Opened = new HashSet<string>();

            m_Root.RegisterCallback<AttachToPanelEvent>(_ => Undo.undoRedoPerformed   += ShowAgain);
            m_Root.RegisterCallback<DetachFromPanelEvent>(_ => Undo.undoRedoPerformed -= ShowAgain);
        }

        private List<SharedBundle> Bundles => m_Data.FieldDatabase.SharedBundles;

        internal void Show()
        {
            FieldSharing sharing = m_Data.FieldDatabase.Sharing(EditorUserBuildSettings.activeBuildTarget);
            CopiedAssets copied  = sharing.Copied(BundledAssetSizes.Read());
            ScrollView   content = new ScrollView();

            m_Root.Clear();
            m_Root.Add(content);

            content.Add(new HelpBox("Each field's bundle holds its own copy of everything it uses, so what several fields use is on " +
                                    "disk several times and is loaded again at every jump between them. Shared, it is there once, and " +
                                    "stays in memory while the next field uses it too. Share what is large, or what fields the player " +
                                    "walks between have in common. Something small that few fields use is not worth a bundle to load.",
                                    HelpBoxMessageType.None));

            ShowCopied(content, copied);
            ShowBundles(content, sharing);
        }

        private void ShowAgain()
        {
            if (m_Root.enabledSelf)
            {
                Show();
            }
        }

        private void ShowCopied(VisualElement content, CopiedAssets copied)
        {
            content.Add(Heading($"Copied: {CopiedAssetsText.Size(copied.Copied)}, before compression"));

            if (!copied.IsMeasured)
            {
                content.Add(new HelpBox("Some of these have not been measured, as no bundle holding them has been built here: press " +
                                        "Export to see what sharing them saves.", HelpBoxMessageType.Info));
            }

            bool   little = copied.IsLittle(copied.Copied);
            Button choose = new Button(() => ChooseForMe(copied))
                            {
                                text    = CHOOSE_FOR_ME,
                                tooltip = "Makes a shared bundle of each row below, from the top, until little is copied. The " +
                                          "bundles there are stay as they are, and one undo takes back what it makes."
                            };

            choose.style.alignSelf = Align.FlexStart;
            choose.SetEnabled(!little);
            content.Add(choose);

            if (little && copied.IsMeasured)
            {
                content.Add(new Label("Too little is copied for sharing more to be worth it."));
            }

            for (int i = 0; i < copied.Rows.Length && i < ROWS_SHOWN; i++)
            {
                content.Add(CopiedRow(copied.Rows[i]));
            }

            if (copied.Rows.Length > ROWS_SHOWN)
            {
                content.Add(new Label($"And {copied.Rows.Length - ROWS_SHOWN} smaller."));
            }
        }

        private VisualElement CopiedRow(CopiedAssetsRow row)
        {
            VisualElement line = Line();

            line.Add(new Label(CopiedAssetsText.Assets(row, CopiedAssetsText.NameOf))
                     {
                         tooltip = PathsOf(row.Assets),
                         style   = { flexGrow = 1, flexShrink = 1, flexBasis = 0, overflow = Overflow.Hidden, textOverflow = TextOverflow.Ellipsis }
                     });
            line.Add(new Label(CopiedAssetsText.Bundles(row)) { style = { width = FIELDS_WIDTH } });
            line.Add(new Label(CopiedAssetsText.Size(row.Saving)) { tooltip = "What sharing it saves, before compression", style = { width = SAVING_WIDTH } });
            line.Add(new Button(() => ShareMenu(row)) { text = "Share…" });

            return line;
        }

        private void ShareMenu(CopiedAssetsRow row)
        {
            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent(NEW_BUNDLE), false, () => Change(() => Bundles.Add(new SharedBundle(SharedBundleChoice.NewName(row, Bundles, Bundles, CopiedAssetsText.NameOf), row.Assets))));

            for (int i = 0; i < Bundles.Count; i++)
            {
                SharedBundle bundle = Bundles[i];

                menu.AddItem(new GUIContent(INTO + bundle.Name), false, () => Change(() => bundle.Assets.AddRange(row.Assets)));
            }

            menu.ShowAsContext();
        }

        private void ChooseForMe(CopiedAssets copied)
        {
            Change(() => Bundles.AddRange(SharedBundleChoice.Choose(copied, Bundles, CopiedAssetsText.NameOf)));
        }

        private void ShowBundles(VisualElement content, FieldSharing sharing)
        {
            content.Add(Heading("Shared bundles"));

            string[] problems = SharedBundleCheck.Problems(Bundles, m_Data.FieldDatabase.FieldAssets());

            for (int i = 0; i < problems.Length; i++)
            {
                content.Add(new HelpBox(problems[i], HelpBoxMessageType.Error));
            }

            for (int i = 0; i < Bundles.Count; i++)
            {
                content.Add(BundleView(Bundles[i], sharing.FieldsUsing(Bundles[i])));
            }

            Button add = new Button(() => Change(() => Bundles.Add(new SharedBundle(UnusedName(), new string[0]))))
                         {
                             text    = NEW_BUNDLE,
                             tooltip = "An empty bundle, for assets of your own choosing"
                         };

            add.style.alignSelf = Align.FlexStart;
            content.Add(add);
        }

        private VisualElement BundleView(SharedBundle bundle, int fields)
        {
            Foldout view = new Foldout { text = $"{bundle.Name}: {BundleUse(bundle, fields)}", value = m_Opened.Contains(bundle.Name) };

            view.RegisterValueChangedCallback(e =>
                                              {
                                                  if (e.target != view)
                                                  {
                                                      return;
                                                  }

                                                  if (e.newValue)
                                                  {
                                                      m_Opened.Add(bundle.Name);
                                                  }
                                                  else
                                                  {
                                                      m_Opened.Remove(bundle.Name);
                                                  }
                                              });

            TextField name = new TextField("Name") { isDelayed = true };

            name.SetValueWithoutNotify(bundle.Name);
            name.RegisterValueChangedCallback(e => Change(() =>
                                                          {
                                                              m_Opened.Add(e.newValue);
                                                              bundle.Name = e.newValue;
                                                          }));
            view.Add(name);

            for (int i = 0; i < bundle.Assets.Count; i++)
            {
                view.Add(AssetLine(bundle, bundle.Assets[i]));
            }

            view.Add(AddAssetField(bundle));

            Button delete = new Button(() => Change(() => Bundles.Remove(bundle)))
                            {
                                text    = "Delete Bundle",
                                tooltip = "Each field using what it holds has its own copy again"
                            };

            delete.style.alignSelf = Align.FlexStart;
            view.Add(delete);

            return view;
        }

        private static string BundleUse(SharedBundle bundle, int fields)
        {
            string assets = bundle.Assets.Count == 1 ? "1 asset" : $"{bundle.Assets.Count} assets";

            switch (fields)
            {
                case 0:
                    return $"{assets}, used by no field, so it is not built";
                case 1:
                    return $"{assets}, used by 1 field, so nothing is shared";
                default:
                    return $"{assets}, used by {CopiedAssetsText.Fields(fields)}";
            }
        }

        private VisualElement AssetLine(SharedBundle bundle, string asset)
        {
            VisualElement line = Line();
            string        path = AssetDatabase.GUIDToAssetPath(asset);

            Button name = new Button(() => EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(path)))
                          {
                              text    = CopiedAssetsText.NameOf(asset),
                              tooltip = path
                          };

            name.style.flexGrow       = 1;
            name.style.unityTextAlign = TextAnchor.MiddleLeft;

            line.Add(name);
            line.Add(new Button(() => Change(() => bundle.Assets.Remove(asset))) { text = "Remove" });

            return line;
        }

        private ObjectField AddAssetField(SharedBundle bundle)
        {
            ObjectField add = new ObjectField("Add an asset") { objectType = typeof(Object), allowSceneObjects = false };

            add.RegisterValueChangedCallback(e =>
                                             {
                                                 if (e.newValue == null)
                                                 {
                                                     return;
                                                 }

                                                 string path        = AssetDatabase.GetAssetPath(e.newValue);
                                                 string asset       = AssetDatabase.AssetPathToGUID(path);
                                                 string unshareable = SharedBundleCheck.Unshareable(path, m_Data.FieldDatabase.FieldAssets());

                                                 add.SetValueWithoutNotify(null);

                                                 if (unshareable.Length > 0)
                                                 {
                                                     EditorUtility.DisplayDialog(TITLE, $"{path} {unshareable}, so it cannot be shared.", "OK");
                                                     return;
                                                 }

                                                 Change(() => Move(asset, bundle));
                                             });

            return add;
        }

        // Out of the bundle it was in, as an asset can be in only one.
        private void Move(string asset, SharedBundle bundle)
        {
            for (int i = 0; i < Bundles.Count; i++)
            {
                Bundles[i].Assets.Remove(asset);
            }

            bundle.Assets.Add(asset);
        }

        private void Change(System.Action change)
        {
            Undo.RecordObject(m_Data, UNDO);
            change();
            EditorUtility.SetDirty(m_Data);

            Show();
        }

        private string UnusedName()
        {
            string name = NEW_BUNDLE;

            for (int i = 2; Bundles.Exists(bundle => bundle.Name == name); i++)
            {
                name = $"{NEW_BUNDLE} {i}";
            }

            return name;
        }

        private static string PathsOf(string[] assets)
        {
            string[] paths = new string[assets.Length];

            for (int i = 0; i < paths.Length; i++)
            {
                paths[i] = AssetDatabase.GUIDToAssetPath(assets[i]);
            }

            return string.Join("\n", paths);
        }

        private static Label Heading(string text)
        {
            return new Label(text) { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8, marginBottom = 4 } };
        }

        private static VisualElement Line()
        {
            return new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginLeft = INDENT } };
        }
    }
}
