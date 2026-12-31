using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGFramework.Core.Databases;
using UnityEngine;

namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>An equipment database a test finishes loading, or fails to, and whether it was let go.</summary>
    internal sealed class FakeEquipmentDatabase : IEquipmentDatabase, IEquipmentDatabaseLoader
    {
        private readonly TaskCompletionSource<IEquipmentDatabase> m_Loading;

        internal bool IsDisposed { get; private set; }

        internal FakeEquipmentDatabase()
        {
            m_Loading  = new TaskCompletionSource<IEquipmentDatabase>();
            IsDisposed = false;
        }

        internal void FinishLoading()
        {
            m_Loading.SetResult(this);
        }

        internal void FailToLoad()
        {
            m_Loading.SetException(new InvalidOperationException("the file is missing"));
        }

        Task<IEquipmentDatabase> IEquipmentDatabaseLoader.LoadAsync() => m_Loading.Task;

        ulong[] IEquipmentDatabase.Sheets => throw new NotSupportedException();

        IReadOnlyList<EquipSlotDefinition> IEquipmentDatabase.Slots => throw new NotSupportedException();

        bool IEquipmentDatabase.TryGetDefinition(ulong piece, out EquipmentDefinition definition) => throw new NotSupportedException();

        Sprite IEquipmentDatabase.GetKindIcon(ulong kind) => throw new NotSupportedException();

        void IDisposable.Dispose()
        {
            IsDisposed = true;
        }
    }
}
