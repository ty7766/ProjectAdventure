using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEditor.Build;

/// <summary>
/// Android 빌드 시 생성된 launcher 모듈의 app_name을 "Land Linker"로 설정한다.
/// PlayerSettings.productName을 바꾸지 않는 이유는 Windows(STOVE 출시 빌드)에서 저장 폴더와
/// PlayerPrefs 경로가 productName으로 결정되기 때문이다.
/// </summary>
public class AndroidAppNamePostprocessor : IPostGenerateGradleAndroidProject
{
    private const string AppName = "Land Linker";

    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string trimmedPath = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string parentDir = Path.GetDirectoryName(trimmedPath);
        string launcherResDir = string.IsNullOrEmpty(parentDir)
            ? null
            : Path.Combine(parentDir, "launcher", "src", "main", "res");

        if (string.IsNullOrEmpty(launcherResDir) || !Directory.Exists(launcherResDir))
        {
            throw new BuildFailedException($"[AndroidAppNamePostprocessor] launcher 리소스 폴더를 찾을 수 없습니다: {launcherResDir}");
        }

        int updatedCount = 0;
        foreach (string valuesDir in Directory.GetDirectories(launcherResDir, "values*"))
        {
            string stringsPath = Path.Combine(valuesDir, "strings.xml");
            if (!File.Exists(stringsPath))
            {
                continue;
            }

            var document = new XmlDocument { PreserveWhitespace = true };
            document.Load(stringsPath);
            XmlNodeList nodes = document.SelectNodes("//resources/string[@name='app_name']");
            if (nodes == null || nodes.Count == 0)
            {
                continue;
            }

            foreach (XmlNode node in nodes)
            {
                if (node is XmlElement element)
                {
                    element.InnerText = AppName;
                    updatedCount++;
                }
            }
            document.Save(stringsPath);
        }

        if (updatedCount == 0)
        {
            throw new BuildFailedException($"[AndroidAppNamePostprocessor] launcher 모듈에서 app_name 문자열 리소스를 찾을 수 없습니다: {launcherResDir}");
        }
    }
}
