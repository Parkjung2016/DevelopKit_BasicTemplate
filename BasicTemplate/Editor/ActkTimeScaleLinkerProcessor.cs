using System.IO;
using PJDev.DevelopKit.BasicTemplate.Runtime;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;

namespace PJDev.Developkit.BasicTemplate.Editors
{
    internal sealed class ActkTimeScaleLinkerProcessor : IUnityLinkerProcessor
    {
        public int callbackOrder => 0;

        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            if (TimeScaleOutput.FindActkSetter() == null)
                return null;

            // Unity는 패키지 안의 link.xml을 읽지 않으므로 빌드할 때 보존 규칙을 전달합니다.
            string path = Path.GetFullPath("Library/DevelopKit.Actk.TimeScale.link.xml");
            File.WriteAllText(path,
                $@"<linker>
  <assembly fullname=""{TimeScaleOutput.ActkAssemblyName}"" ignoreIfMissing=""1"">
    <type fullname=""{TimeScaleOutput.ActkDetectorTypeName}"">
      <method signature=""System.Void {TimeScaleOutput.ActkSetTimeScaleName}(System.Single)"" />
    </type>
  </assembly>
</linker>");
            return path;
        }
    }
}
