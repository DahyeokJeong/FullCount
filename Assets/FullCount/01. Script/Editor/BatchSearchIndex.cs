using System.IO;
using UnityEditor;
using UnityEngine;

namespace FullCount.EditorTools
{
    internal static class BatchSearchIndex
    {
        // Unity 6000.3 skips first-use index creation when -executeMethod
        // enters Play Mode before the first delayed editor update.
        [InitializeOnLoadMethod]
        static void Prepare()
        {
            if (!Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;

            const string destination = "UserSettings/Search.index";
            const string template = "Assets/Assets.index";
            if (File.Exists(destination) || !File.Exists(template)) return;

            Directory.CreateDirectory("UserSettings");
            File.Copy(template, destination, overwrite: false);
        }
    }
}
