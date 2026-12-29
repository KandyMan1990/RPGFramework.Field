using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RPGFramework.Field
{
    /// <summary>The bundles holding what several fields use, in memory for as long as a field using them is in place.</summary>
    internal interface ISharedFieldBundles
    {
        /// <summary>
        /// Holds these and no others: those held already stay as they are, the rest held are let go of, then those missing
        /// are loaded.
        /// </summary>
        /// <param name="bundles">Each bundle's name, as its hash.</param>
        Task HoldAsync(ulong[] bundles);
    }

    internal sealed class SharedFieldBundles : ISharedFieldBundles
    {
        private readonly ISharedFieldBundleLoader               m_Loader;
        private readonly Dictionary<ulong, ILoadedSharedBundle> m_Held;

        internal SharedFieldBundles(ISharedFieldBundleLoader loader)
        {
            m_Loader = loader;
            m_Held   = new Dictionary<ulong, ILoadedSharedBundle>();
        }

        async Task ISharedFieldBundles.HoldAsync(ulong[] bundles)
        {
            ulong[] held = new ulong[m_Held.Count];

            m_Held.Keys.CopyTo(held, 0);

            for (int i = 0; i < held.Length; i++)
            {
                if (Array.IndexOf(bundles, held[i]) >= 0)
                {
                    continue;
                }

                m_Held.Remove(held[i], out ILoadedSharedBundle left);

                await left.UnloadAsync();
            }

            for (int i = 0; i < bundles.Length; i++)
            {
                if (!m_Held.ContainsKey(bundles[i]))
                {
                    m_Held.Add(bundles[i], await m_Loader.LoadAsync(bundles[i]));
                }
            }
        }
    }
}
