#nullable enable
using Yggdrasil.Catalog;

namespace Yggdrasil.Rules.Tests
{
    /// <summary>The name the ported checks already call. The loader lives in Yggdrasil.Catalog.</summary>
    public static class UnityYamlAssets
    {
        public static string ProjectRoot => CardAssetLoader.ContentRoot;

        public static T? Load<T>(string assetPath) where T : class => CardAssetLoader.Load<T>(assetPath);
    }
}
