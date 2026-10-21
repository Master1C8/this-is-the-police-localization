using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

public class TextDatabase : BaseDatabase<TextDatabase, TextData>
{
	private const string AssetName = "Data/TextDatabase";

	private const string MenuName = "This is the Police/Data/Text Database...";

	public SystemLanguage[] Languages;

	[SerializeField]
	[InspectorButton("Verify Translations", "VerifyTranslations", false, 50f)]
	private SystemLanguage defaultLanguage = SystemLanguage.English;

	private int currentLangugeIndex;

	private static TextDatabase instance;

	private int defaultLanguageIndex;

	private string currentId;

	private int currentLanguageIndex;

	public SystemLanguage DefaultLanguage => defaultLanguage;

	public SystemLanguage CurrentLanguage { get; private set; }

	public bool IsEastAsianLanguage => CurrentLanguage == SystemLanguage.Chinese || CurrentLanguage == SystemLanguage.Korean || CurrentLanguage == SystemLanguage.Japanese;

	public static TextDatabase Instance
	{
		get
		{
			if (instance == null)
			{
				instance = DataAssetManager.LoadOrCreateDataAsset<TextDatabase>("Data/TextDatabase");
			}
			return instance;
		}
	}

	public int GetLanguageIndex(SystemLanguage language)
	{
		for (int i = 0; i < Instance.Languages.Length; i++)
		{
			if (Instance.Languages[i] == language)
			{
				return i;
			}
		}
		return 0;
	}

	public SystemLanguage GetPossibleLanguage(SystemLanguage language)
	{
		if (language == SystemLanguage.ChineseSimplified || language == SystemLanguage.ChineseTraditional)
		{
			language = SystemLanguage.Chinese;
		}
		return Languages[GetLanguageIndex(language)];
	}

	public void ApplyLanguageChange(SystemLanguage language)
	{
		currentLangugeIndex = GetLanguageIndex(language);
		CurrentLanguage = Languages[currentLangugeIndex];
		ChangeCulture(language);
		UITextLocalizer[] array = UnityEngine.Object.FindObjectsOfType<UITextLocalizer>();
		foreach (UITextLocalizer uITextLocalizer in array)
		{
			uITextLocalizer.Localize();
		}
	}

	private void ChangeCulture(SystemLanguage language)
	{
		switch (language)
		{
		case SystemLanguage.English:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
			break;
		case SystemLanguage.Russian:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
			break;
		case SystemLanguage.German:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
			break;
		case SystemLanguage.Spanish:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");
			break;
		case SystemLanguage.French:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
			break;
		case SystemLanguage.Portuguese:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
			break;
		case SystemLanguage.Chinese:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("zh-CN");
			break;
		case SystemLanguage.Japanese:
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");
			break;
		default:
			throw new ApplicationException("Invalid language: " + language);
		}
	}

	public static string GetLocalizedText(string id)
	{
		if (!Instance.TryGetValue(id, out var value))
		{
			return string.Empty;
		}
		string text = value.Texts[Instance.currentLangugeIndex];
		if (string.IsNullOrEmpty(text))
		{
			text = value.Texts[0];
		}
		return text;
	}

	public static string GetLocalizedLanguageName(SystemLanguage language)
	{
		string id = "LocalizedLanguageName";
		if (!Instance.TryGetValue(id, out var value))
		{
			return string.Empty;
		}
		string text = value.Texts[Instance.GetLanguageIndex(language)];
		if (string.IsNullOrEmpty(text))
		{
			text = value.Texts[0];
		}
		return text;
	}

	protected override void DoPostProcess()
	{
		ExportLetters();
	}

	private void ExportLetters()
	{
		HashSet<char> hashSet = new HashSet<char>();
		HashSet<char>[] array = new HashSet<char>[Languages.Length];
		for (int i = 0; i < Languages.Length; i++)
		{
			array[i] = new HashSet<char>();
		}
		TextData[] items = Items;
		foreach (TextData textData in items)
		{
			for (int k = 0; k < textData.Texts.Length; k++)
			{
				string text = textData.Texts[k];
				if (string.IsNullOrEmpty(text))
				{
					continue;
				}
				string text2 = text;
				foreach (char item in text2)
				{
					if (Languages[k] != SystemLanguage.Chinese && Languages[k] != SystemLanguage.Japanese && Languages[k] != SystemLanguage.Korean && !hashSet.Contains(item))
					{
						hashSet.Add(item);
					}
					if (!array[k].Contains(item))
					{
						array[k].Add(item);
					}
				}
			}
		}
		SaveLettersInFile(hashSet, "AllLanguages");
		for (int m = 0; m < array.Length; m++)
		{
			if (Languages[m] == SystemLanguage.Chinese || Languages[m] == SystemLanguage.Japanese || Languages[m] == SystemLanguage.Korean)
			{
				SaveLettersInFile(array[m], Languages[m].ToString());
			}
		}
	}

	private static void SaveLettersInFile(HashSet<char> letters, string fileName)
	{
		string path = Path.Combine(Directory.GetCurrentDirectory(), "Assets/Content/Fonts/" + fileName + ".txt");
		using StreamWriter streamWriter = new StreamWriter(path, append: false, Encoding.UTF8);
		foreach (char letter in letters)
		{
			streamWriter.Write(letter);
		}
	}

	private void UpdateDefaultLanguageIndex()
	{
		defaultLanguageIndex = 0;
		for (int i = 0; i < Languages.Length; i++)
		{
			if (Languages[i] == defaultLanguage)
			{
				defaultLanguageIndex = i;
				break;
			}
		}
	}

	private void VerifyTranslations()
	{
		if (Languages.Length < 2)
		{
			return;
		}
		UpdateDefaultLanguageIndex();
		TextData[] items = Items;
		foreach (TextData textData in items)
		{
			currentId = textData.Id;
			if (HasAllLanguages(textData))
			{
				CheckPairedPunctuations(textData);
				HasSameFormatting(textData);
			}
		}
	}

	private bool HasAllLanguages(TextData item)
	{
		bool flag = !string.IsNullOrEmpty(item.Texts[0]);
		for (int i = 1; i < item.Texts.Length; i++)
		{
			currentLanguageIndex = i;
			bool flag2 = !string.IsNullOrEmpty(item.Texts[i]);
			if (flag2 != flag)
			{
				LogError("Item doesn't have all translations", flag);
				return false;
			}
		}
		return true;
	}

	private void CheckPairedPunctuations(TextData item)
	{
		if (!string.IsNullOrEmpty(item.Texts[defaultLanguageIndex]))
		{
			for (int i = 0; i < item.Texts.Length; i++)
			{
				currentLanguageIndex = i;
				string text = item.Texts[i];
				CheckPairedPunctuations(text);
			}
		}
	}

	private void CheckPairedPunctuations(string text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			if (text.NumOfChar('"') % 2 != 0)
			{
				LogError("Odd number of quatation marks", error: false);
			}
			if (text.NumOfChar('(') != text.NumOfChar(')'))
			{
				LogError("Odd number of parentheses", error: false);
			}
		}
	}

	private void HasSameFormatting(TextData item)
	{
		if (!string.IsNullOrEmpty(item.Texts[defaultLanguageIndex]))
		{
			CheckForFormatting(item, ":", item.Id.Contains("SCENE") && item.Texts[0].Contains(":"));
			CheckForFormatting(item, "<b>", error: false);
			CheckForFormatting(item, "</b>", error: false);
			CheckForFormatting(item, "{0}");
			CheckForFormatting(item, "{1}");
			CheckForFormatting(item, "{2}");
			CheckForFormatting(item, "{3}");
			CheckForFormatting(item, "<RandomSurname>");
			CheckForFormatting(item, "<RandomSurname1>");
			CheckForFormatting(item, "<RandomSurname2>");
			CheckForFormatting(item, "<RandomSurname3>");
			CheckForFormatting(item, "<RandomAsianCop>");
		}
	}

	private void CheckForFormatting(TextData item, string str, bool error = true)
	{
		int num = item.Texts[0].NumOfString(str);
		for (int i = 1; i < item.Texts.Length; i++)
		{
			currentLanguageIndex = i;
			if (item.Texts[i].NumOfString(str) != num)
			{
				LogError("The formatting text '" + str + "' isn't matched", error);
				break;
			}
		}
	}

	private void LogError(string message, bool error = true)
	{
		string message2 = message + " in ID = " + currentId + " Language = " + Languages[currentLanguageIndex];
		if (error)
		{
			Debug.LogError(message2);
		}
		else
		{
			Debug.LogWarning(message2);
		}
	}
}
