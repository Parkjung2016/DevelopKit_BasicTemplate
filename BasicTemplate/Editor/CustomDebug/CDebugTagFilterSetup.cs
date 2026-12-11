using PJDev.DevelopKit.BasicTemplate.Runtime;
using UnityEditor;
#if UNITY_6000_5_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace PJDev.DevelopKit.BasicTemplate.Editors
{
#if UNITY_6000_5_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public static partial class CDebugTagFilterSetup
    {
        private static bool initialized;

        [InitializeOnEnterPlayMode]
        private static void OnEnterPlayMode()
        {
            EnsureInitialized();
        }

        [InitializeOnLoadMethod]
        internal static void EnsureInitialized()
        {
            if (initialized)
                return;

            var definitions = CDebugTagDefinitionsProvider.GetOrCreate();
            LoadPersistedTags();
            CDebugTagFilter.ShouldLogFunc = ShouldLogTag;
            CDebugConsoleNavigationGenerator.Generate();
            initialized = true;
        }

        internal static void LoadPersistedTags()
        {
            var definitions = CDebugTagDefinitionsProvider.GetOrCreate();
            CDebugTagFilter.LoadKnownTags(definitions.Tags);
        }

        private static bool ShouldLogTag(string tag)
        {
            if (!CDebugTagFilterWindow.IsFilterEnabled())
                return true;

            return CDebugTagFilterWindow.IsTagEnabled(tag);
        }
    }
}
