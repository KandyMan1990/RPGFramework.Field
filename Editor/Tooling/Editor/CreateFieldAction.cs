using UnityEditor;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>Assets › Create's field, made once the author has named it in the Project window.</summary>
    internal sealed class CreateFieldAction : AssetCreationEndAction
    {
        [SerializeField]
        private FieldShape m_Shape;

        internal static CreateFieldAction For(FieldShape shape)
        {
            CreateFieldAction action = CreateInstance<CreateFieldAction>();
            action.m_Shape = shape;

            return action;
        }

        public override void Action(EntityId entityId, string pathName, string resourceFile)
        {
            ProjectWindowUtil.ShowCreatedAsset(FieldRootBuilder.CreatePrefab(pathName, m_Shape));
        }
    }
}
