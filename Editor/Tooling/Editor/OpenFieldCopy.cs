using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The field whose scripts and encounters are being edited: a loaded copy of its prefab, which only a save writes
    /// back. A script reload forgets every object here but leaves the copy loaded, edits and all, so which it is, its path
    /// and whether it is unsaved are noted in <see cref="SessionState" />, and one of these made afterwards finds it.
    /// </summary>
    internal sealed class OpenFieldCopy
    {
        private const string PATH    = ".Path";
        private const string UNSAVED = ".Unsaved";

        private readonly string m_Key;

        private GameObject    m_Root;
        private FieldEntities m_Entities;
        private string        m_Path;
        private bool          m_HasUnsavedChanges;

        /// <param name="key">What the copy is noted under, so that two of these never take each other's.</param>
        internal OpenFieldCopy(string key)
        {
            m_Key  = key;
            m_Root = Find(SessionState.GetString(key, string.Empty));
            m_Path = string.Empty;

            if (m_Root != null)
            {
                m_Entities          = m_Root.GetComponent<FieldEntities>();
                m_Path              = SessionState.GetString(key + PATH, string.Empty);
                m_HasUnsavedChanges = SessionState.GetBool(key + UNSAVED, false);
            }
        }

        internal bool IsOpen => m_Root != null;

        /// <summary>The copy's root, null while none is open.</summary>
        internal GameObject Root => m_Root;

        /// <summary>Its scripts, null where its root has none.</summary>
        internal FieldEntities Entities => m_Entities;

        /// <summary>The prefab it is a copy of.</summary>
        internal string Path => m_Path;

        internal bool HasUnsavedChanges => m_HasUnsavedChanges;

        internal void Open(string path)
        {
            m_Root     = PrefabUtility.LoadPrefabContents(path);
            m_Entities = m_Root.GetComponent<FieldEntities>();
            m_Path     = path;

            SessionState.SetString(m_Key, EntityId.ToULong(m_Root.GetEntityId()).ToString(CultureInfo.InvariantCulture));
            SessionState.SetString(m_Key + PATH, path);

            SetUnsaved(false);
        }

        internal void MarkChanged()
        {
            if (!m_HasUnsavedChanges)
            {
                SetUnsaved(true);
            }
        }

        /// <summary>Writes the copy back to its prefab. One Unity cannot write, which it logs, stays unsaved.</summary>
        internal void Save()
        {
            PrefabUtility.SaveAsPrefabAsset(m_Root, m_Path, out bool saved);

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
            m_Path              = string.Empty;
            m_HasUnsavedChanges = false;

            SessionState.EraseString(m_Key);
            SessionState.EraseString(m_Key + PATH);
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
