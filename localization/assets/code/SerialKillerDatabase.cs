using SVGImporter;
using UnityEngine;

public class SerialKillerDatabase : BaseDatabase<SerialKillerDatabase, SerialKillerData>
{
	private const string AssetName = "Data/SerialKillerDatabase";

	private const string MenuName = "This is the Police/Data/Serial Killer Database...";

	private static SerialKillerDatabase instance;

	public static SerialKillerDatabase Instance
	{
		get
		{
			if (instance == null)
			{
				instance = DataAssetManager.LoadOrCreateDataAsset<SerialKillerDatabase>("Data/SerialKillerDatabase");
			}
			return instance;
		}
	}

	public SerialKillerData GetItemForDay(int day)
	{
		day -= GameParametersDatabase.Instance.SerialKillerStartDay - 1;
		SerialKillerData[] items = Items;
		foreach (SerialKillerData serialKillerData in items)
		{
			if (serialKillerData.Day == day)
			{
				return serialKillerData;
			}
		}
		return null;
	}

	public static SVGAsset GetMurderImage(string id)
	{
		return Resources.Load<SVGAsset>($"SerialKiller/{id}/Murder");
	}

	public static ResourceRequest GetMurderImageAsync(string id)
	{
		return Resources.LoadAsync<SVGAsset>($"SerialKiller/{id}/Murder");
	}

	public static SVGAsset GetCardImage(string id)
	{
		return Resources.Load<SVGAsset>($"SerialKiller/{id}/Card");
	}

	public static ResourceRequest GetCardImageAsync(string id)
	{
		return Resources.LoadAsync<SVGAsset>($"SerialKiller/{id}/Card");
	}

	public static SVGAsset GetEvidenceImage(string id)
	{
		return Resources.Load<SVGAsset>($"SerialKiller/{id}/Evidence");
	}

	public static ResourceRequest GetEvidenceImageAsync(string id)
	{
		return Resources.LoadAsync<SVGAsset>($"SerialKiller/{id}/Evidence");
	}

	public static SVGAsset GetFrameImage(string id, int index)
	{
		return Resources.Load<SVGAsset>($"SerialKiller/{id}/Frame{index}");
	}

	public static ResourceRequest GetFrameImageAsync(string id, int index)
	{
		return Resources.LoadAsync<SVGAsset>($"SerialKiller/{id}/Frame{index}");
	}
}
