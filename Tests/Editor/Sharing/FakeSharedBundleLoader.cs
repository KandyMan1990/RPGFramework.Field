using System.Collections.Generic;
using System.Threading.Tasks;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>Loads nothing, and says in order what was loaded and unloaded.</summary>
    internal sealed class FakeSharedBundleLoader : ISharedFieldBundleLoader
    {
        private readonly List<string> m_Said;

        internal FakeSharedBundleLoader()
        {
            m_Said = new List<string>();
        }

        internal string[] Said => m_Said.ToArray();

        internal void Forget() => m_Said.Clear();

        Task<ILoadedSharedBundle> ISharedFieldBundleLoader.LoadAsync(ulong bundle)
        {
            m_Said.Add($"load {bundle}");

            return Task.FromResult<ILoadedSharedBundle>(new Loaded(bundle, m_Said));
        }

        private sealed class Loaded : ILoadedSharedBundle
        {
            private readonly ulong        m_Bundle;
            private readonly List<string> m_Said;

            internal Loaded(ulong bundle, List<string> said)
            {
                m_Bundle = bundle;
                m_Said   = said;
            }

            Task ILoadedSharedBundle.UnloadAsync()
            {
                m_Said.Add($"unload {m_Bundle}");

                return Task.CompletedTask;
            }
        }
    }
}
