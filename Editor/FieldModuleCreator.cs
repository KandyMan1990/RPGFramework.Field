using RPGFramework.Core.Editor;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    internal static class FieldModuleCreator
    {
        // What holds Core's dialogue windows, which the field shows.
        private const string LAYOUT = "Packages/com.rpgframework.core/Runtime/Dialogue/UXML/Root.uxml";

        [MenuItem("GameObject/RPG Framework/Field/Field Module", false, 10)]
        private static void Create(MenuCommand command)
        {
            GameObject               module    = new GameObject("Field Module");
            FieldModuleMonoBehaviour behaviour = module.AddComponent<FieldModuleMonoBehaviour>();
            IModuleUIBuilder         uiBuilder = new ModuleUIBuilder();

            uiBuilder.Build(module, LAYOUT);

            // Each field holds the Cinemachine camera it is seen through, which a field loading cuts straight to.
            GameObject cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(module.transform, false);
            cameraObject.AddComponent<Camera>();

            CinemachineBrain brain = cameraObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);

            SerializedObject serializedModule = new SerializedObject(behaviour);
            serializedModule.FindProperty("m_CinemachineBrain").objectReferenceValue = brain;
            serializedModule.FindProperty("m_EncounterConfig").objectReferenceValue  = FieldEncounterConfig.LoadDefault();
            serializedModule.ApplyModifiedPropertiesWithoutUndo();

            GameObjectUtility.SetParentAndAlign(module, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(module, "Create Field Module");
            Selection.activeObject = module;
        }
    }
}
