using System;
using System.Reflection;
using UnityEngine;
#if UNITY_6000_5_OR_NEWER
using Unity.Scripting.LifecycleManagement;
using UnityEngine.Assemblies;
#endif

namespace PJDev.DevelopKit.BasicTemplate.Runtime
{
#if UNITY_6000_5_OR_NEWER
    [AutoStaticsCleanup]
#endif
    internal static partial class TimeScaleOutput
    {
        internal const string ActkAssemblyName = "ACTk.Runtime";
        internal const string ActkDetectorTypeName = "CodeStage.AntiCheat.Detectors.SpeedHackDetector";
        internal const string ActkSetTimeScaleName = "SetTimeScale";

        private static Action<float> setProtectedTimeScale;

        // 플레이 시작 시 한 번만 연결해 배율을 바꿀 때마다 메서드를 찾는 비용을 줄입니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BindOptionalBackend()
        {
            MethodInfo method = FindActkSetter();
            setProtectedTimeScale = method == null
                ? null
                : (Action<float>)method.CreateDelegate(typeof(Action<float>));
        }

        internal static MethodInfo FindActkSetter()
        {
            // ACTk가 없는 프로젝트에서도 빌드할 수 있도록 이미 로드된 어셈블리에서 찾습니다.
#if UNITY_6000_5_OR_NEWER
            var assemblies = CurrentAssemblies.GetLoadedAssemblies();
#else
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
#endif
            foreach (Assembly assembly in assemblies)
            {
                if (assembly.GetName().Name != ActkAssemblyName)
                    continue;

                Type detector = assembly.GetType(ActkDetectorTypeName);
                MethodInfo method = detector?.GetMethod(ActkSetTimeScaleName,
                    BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(float) }, null);
                return method != null && method.ReturnType == typeof(void) ? method : null;
            }

            return null;
        }

        internal static void Set(float scale)
        {
            if (setProtectedTimeScale != null)
                setProtectedTimeScale(scale);
            else
                Time.timeScale = scale;
        }
    }
}
