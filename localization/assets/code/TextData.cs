using System;
using LitJson;
using UnityEngine;

[Serializable]
public class TextData : BaseData
{
	public string[] Texts;

	protected override void LoadFromJson(JsonData data)
	{
		SystemLanguage[] languages = TextDatabase.Instance.Languages;
		Texts = new string[languages.Length];
		for (int i = 0; i < languages.Length; i++)
		{
			if (data.TryGetValue(languages[i].ToString(), out string value))
			{
				Texts[i] = BaseData.CleanupText(value);
			}
		}
	}
}
