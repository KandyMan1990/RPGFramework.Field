using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The field whose scripts and encounters are being edited: a loaded copy of its prefab, which only a save writes
    /// back. A script reload forgets every object here but leaves the copy loaded, edits and all, so which it is, its
    /// prefab's GUID and whether it is unsaved are noted in <see cref="SessionState" />, and one of these made afterwards
    /// finds it.
    /// </summary>
    internal sealed class OpenFieldCopy
    {
        private const string PREFAB  = ".Prefab";
        private const string UNSAVED = ".Unsaved";

        private readonly string m_Key;

        private GameObject    m_Root;
        private FieldEntities m_Entities;
        private string        m_PrefabGuid;
        private bool          m_HasUnsavedChanges;

        /// <param name="key">What the copy is noted under, so that two of these never take each other's.</param>
        internal OpenFieldCopy(string key)
        {
            m_Key        = key;
            m_Root       = Find(SessionState.GetString(key, string.Empty));
            m_PrefabGuid = string.Empty;

            if (m_Root != null)
            {
                m_Entities          = m_Root.GetComponent<FieldEntities>();
                m_PrefabGuid        = SessionState.GetString(key + PREFAB, string.Empty);
                m_HasUnsavedChanges = SessionState.GetBool(key + UNSAVED, false);
            }
        }

        internal bool IsOpen => m_Root != null;

        /// <summary>The copy's root, null while none is open.</summary>
        internal GameObject Root => m_Root;

        /// <summary>Its scripts, null where its root has none.</summary>
        internal FieldEntities Entities => m_Entities;

        /// <summary>The prefab it is a copy of, null once that is deleted.</summary>
        internal GameObject Prefab => AssetDatabase.LoadAssetAtPath<GameObject>(Path);

        /// <summary>Where the prefab is now, as it can be renamed or moved while its copy is open.</summary>
        internal string Path => AssetDatabase.GUIDToAssetPath(m_PrefabGuid);

        internal bool HasUnsavedChanges => m_HasUnsavedChanges;

        internal void Open(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);

            m_Root       = PrefabUtility.LoadPrefabContents(path);
            m_Entities   = m_Root.GetComponent<FieldEntities>();
            m_PrefabGuid = AssetDatabase.AssetPathToGUID(path);

            SessionState.SetString(m_Key, EntityId.ToULong(m_Root.GetEntityId()).ToString(CultureInfo.InvariantCulture));
            SessionState.SetString(m_Key + PREFAB, m_PrefabGuid);

            SetUnsaved(false);
        }

        internal void MarkChanged()
        {
            if (!m_HasUnsavedChanges)
            {
                SetUnsaved(true);
            }
        }

        /// <summary>
        /// Writes the copy back to its prefab. One Unity cannot write, which it logs, stays unsaved, as does one whose prefab
        /// is deleted.
        /// </summary>
        internal void Save()
        {
            if (Prefab == null)
            {
                return;
            }

            PrefabUtility.SaveAsPrefabAsset(m_Root, Path, out bool saved);

            if (saved)
            {
                SetUnsaved(false);
            }
        }

        /// <summary>Lets go of the copy, and of whatever it has unsaved.</summary>
        internal void Close()
        {
            if (m_Root != null)
            {
                PrefabUtility.UnloadPrefabContents(m_Root);
            }

            m_Root              = null;
            m_Entities          = null;
            m_PrefabGuid        = string.Empty;
            m_HasUnsavedChanges = false;

            SessionState.EraseString(m_Key);
            SessionState.EraseString(m_Key + PREFAB);
            SessionState.EraseBool(m_Key + UNSAVED);
        }

        private void SetUnsaved(bool unsaved)
        {
            m_HasUnsavedChanges = unsaved;

            SessionState.SetBool(m_Key + UNSAVED, unsaved);
        }

        private static GameObject Find(string id)
        {
            return ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out ulong raw)
                       ? EditorUtility.EntityIdToObject(EntityId.FromULong(raw)) as GameObject
                       : null;
        }
    }
}
