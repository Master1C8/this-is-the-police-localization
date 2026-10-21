using System.Collections.Generic;
using UnityEngine;

public class InvestigationDatabase : BaseDatabase<InvestigationDatabase, InvestigationData>
{
	private const string AssetName = "Data/InvestigationDatabase";

	private const string MenuName = "This is the Police/Data/Investigation Database...";

	private static InvestigationDatabase instance;

	public static InvestigationDatabase Instance
	{
		get
		{
			if (instance == null)
			{
				instance = DataAssetManager.LoadOrCreateDataAsset<InvestigationDatabase>("Data/InvestigationDatabase");
			}
			return instance;
		}
	}

	public List<InvestigationData> GetItemsForDay(int day, float startingHour)
	{
		List<InvestigationData> list = new List<InvestigationData>();
		InvestigationData[] items = Items;
		foreach (InvestigationData investigationData in items)
		{
			if (investigationData.Day == day && investigationData.Time >= startingHour && CheckForLanguageExclusivity(investigationData))
			{
				list.Add(investigationData);
			}
		}
		return list;
	}

	public static bool CheckForLanguageExclusivity(InvestigationData item)
	{
		if (string.IsNullOrEmpty(item.GangId))
		{
			return true;
		}
		SystemLanguage language = GameSettings.Current.Language;
		return item.GangId switch
		{
			"GANG0009" => language == SystemLanguage.English || language == SystemLanguage.Russian || language == SystemLanguage.German, 
			"GANG0010" => language == SystemLanguage.French, 
			"GANG0011" => language == SystemLanguage.Portuguese, 
			"GANG0012" => language == SystemLanguage.Spanish, 
			"GANG0013" => language == SystemLanguage.Chinese, 
			_ => true, 
		};
	}

	public static string GetInvestigationImagePath(string id)
	{
		return "Investigations/" + id + "/Main";
	}

	public static Sprite GetInvestigationImage(string id)
	{
		return MyResourceManager.LoadSprite(GetInvestigationImagePath(id));
	}

	public static string GetInvestigationBeginFramePath(string id)
	{
		return "Investigations/" + id + "/Begin";
	}

	public static Sprite GetInvestigationBeginFrame(string id)
	{
		return MyResourceManager.LoadSprite(GetInvestigationBeginFramePath(id));
	}

	public static string GetInvestigationEndFramePath(string id)
	{
		return "Investigations/" + id + "/End";
	}

	public static Sprite GetInvestigationEndFrame(string id)
	{
		return MyResourceManager.LoadSprite(GetInvestigationEndFramePath(id));
	}

	public static string GetInvestigationFramePath(string id, int frame)
	{
		return $"Investigations/{id}/Frame{frame:00}";
	}

	public static Sprite GetInvestigationFrame(string id, int frame)
	{
		return MyResourceManager.LoadSprite(GetInvestigationFramePath(id, frame));
	}

	protected override void DoPostProcess()
	{
		InvestigationData[] items = Items;
		foreach (InvestigationData investigationData in items)
		{
			GangData investigationGang = GangDatabase.GetInvestigationGang(investigationData.Id);
			if (investigationGang != null)
			{
				investigationData.GangId = investigationGang.Id;
			}
		}
	}
}
