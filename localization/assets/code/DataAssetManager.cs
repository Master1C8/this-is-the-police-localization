using UnityEngine;

public static class DataAssetManager
{
	private const string AssetsPath = "Assets";

	private const string ResourcesPath = "Resources";

	private const string AssetExtension = ".asset";

	public static T LoadOrCreateDataAsset<T>(string assetName) where T : ScriptableObject
	{
		T val = Resources.Load(assetName) as T;
		if (val == null)
		{
			val = ScriptableObject.CreateInstance<T>();
		}
		return val;
	}

	public static void SaveAsset<T>(T instance) where T : ScriptableObject
	{
	}
}
