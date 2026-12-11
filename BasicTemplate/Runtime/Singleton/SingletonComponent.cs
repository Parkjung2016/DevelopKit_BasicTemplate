using UnityEngine;

namespace PJDev.DevelopKit.BasicTemplate.Runtime
{
    internal static class SingletonComponent
    {
        internal static T Find<T>() where T : Component =>
            Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        internal static T FindOrCreate<T>() where T : Component
        {
            T existing = Find<T>();
            if (existing != null)
                return existing;

            var host = new GameObject($"[{typeof(T).Name}]");
            return host.AddComponent<T>();
        }
    }
}
