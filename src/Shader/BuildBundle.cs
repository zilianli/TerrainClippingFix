// Editor script. Batch mode: -executeMethod BuildBundle.Run -bundleOut <folder>
using System;
using System.IO;
using UnityEditor;

public static class BuildBundle
{
    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        string output = args[Array.IndexOf(args, "-bundleOut") + 1];
        Directory.CreateDirectory(output);
        var build = new AssetBundleBuild
        {
            assetBundleName = "terrainclippingfix",
            assetNames = new[] { "Assets/RoadClipZFail.shader" }
        };
        var manifest = BuildPipeline.BuildAssetBundles(output, new[] { build },
            BuildAssetBundleOptions.ForceRebuildAssetBundle | BuildAssetBundleOptions.StrictMode,
            BuildTarget.StandaloneWindows64);
        if (!manifest) throw new Exception("Bundle build failed");
    }
}
