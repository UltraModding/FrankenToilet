using System.IO;
using System.Reflection;
using UnityEngine;

namespace FrankenToilet.dolfelive;

public static class BundleLoader
{
    public static AssetBundle bundle;
    
    static BundleLoader()
    {
        var asm = typeof(Plugin).Assembly;
        
        using var resStream = asm.GetManifestResourceStream(name: "FrankenToilet.dolfelive.dolfe.bundle");
        bundle = AssetBundle.LoadFromStream(stream: resStream);
    }
}