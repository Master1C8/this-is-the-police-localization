using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

public class TextQuestDatabase : BaseDatabase<TextQuestDatabase, TextQuestData>
{
	private const string AssetName = "Data/TextQuestDatabase";

	private const string MenuName = "This is the Police/Data/TextQuest Database...";

	private static TextQuestDatabase instance;

	public static TextQuestDatabase Instance
	{
		get
		{
			if (instance == null)
			{
				instance = DataAssetManager.LoadOrCreateDataAsset<TextQuestDatabase>("Data/TextQuestDatabase");
			}
			return instance;
		}
	}

	public List<TextQuestData> GetTextQuestsForCall(string callId)
	{
		List<TextQuestData> list = new List<TextQuestData>();
		TextQuestData[] items = Items;
		foreach (TextQuestData textQuestData in items)
		{
			if (textQuestData.CallId == callId)
			{
				list.Add(textQuestData);
			}
		}
		return list;
	}

	public bool HasTextQuestForCall(string callId)
	{
		TextQuestData[] items = Items;
		foreach (TextQuestData textQuestData in items)
		{
			if (textQuestData.CallId == callId)
			{
				return true;
			}
		}
		return false;
	}

	public static string GetQuestImagePath(string id)
	{
		string text = "TextQuests/" + id;
		if (BuildInfo.Instance.CensorSexualContent)
		{
			string text2 = text + "_CEN";
			if (MyResourceManager.HasResource(text2))
			{
				return text2;
			}
		}
		return text;
	}

	public static Sprite GetQuestImage(string id)
	{
		return MyResourceManager.LoadSprite(GetQuestImagePath(id));
	}

	public static SVGAsset GetQuestVectorImage(string id)
	{
		return Resources.Load<SVGAsset>(GetQuestImagePath(id));
	}
}
