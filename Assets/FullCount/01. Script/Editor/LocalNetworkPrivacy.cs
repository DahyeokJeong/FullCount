#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace FullCount
{
    static class LocalNetworkPrivacy
    {
        [PostProcessBuild(100)]
        static void AddPurpose(BuildTarget target, string output)
        {
            if (target != BuildTarget.iOS) return;
            string path = Path.Combine(output, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            plist.root.SetString("NSLocalNetworkUsageDescription",
                "같은 Wi-Fi에 연결된 친구와 야구 친선 경기를 하려면 로컬 네트워크 접근이 필요합니다.");
            plist.WriteToFile(path);
        }
    }
}
#endif
