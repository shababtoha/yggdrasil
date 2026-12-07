namespace UnityEditor
{
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string assetPath) where T : class
        {
            return Yggdrasil.Rules.Tests.UnityYamlAssets.Load<T>(assetPath);
        }
    }
}
