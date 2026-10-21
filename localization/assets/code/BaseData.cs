using System;
using LitJson;
using UnityEngine;

[Serializable]
public abstract class BaseData
{
	public string Id;

	public void Load(JsonData data)
	{
		try
		{
			Id = (string)data["id"];
			if (!string.IsNullOrEmpty(Id))
			{
				LoadFromJson(data);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError(string.Concat(Id, ": ", GetType(), ":\n", ex.ToString()));
		}
	}

	protected static string CleanupId(string id)
	{
		return id.Split(':')[0].Trim();
	}

	protected static bool TryGetCleanedUpId(JsonData data, string key, out string value)
	{
		if (data.TryGetValue(key, out value))
		{
			value = CleanupId(value);
			return true;
		}
		return false;
	}

	protected static int[] ParseIndices(string text)
	{
		string[] array = text.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		int[] array2 = new int[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = int.Parse(array[i]);
		}
		return array2;
	}

	private static float ParseTime(string timeString)
	{
		if (!DateTime.TryParse(timeString, out var result))
		{
			Debug.LogWarning("Invalid time string: " + timeString);
			return 0f;
		}
		float num = (float)result.Hour + (float)result.Minute / 60f + (float)result.Second / 3600f;
		if (num < (float)GameParametersDatabase.Instance.FullDayStartHour)
		{
			num += 24f;
		}
		return num;
	}

	protected static bool TryParseTime(JsonData data, string id, out float value)
	{
		if (data.TryGetValue(id, out JsonData data2))
		{
			value = ParseTime((string)data2);
			return true;
		}
		value = 0f;
		return false;
	}

	protected static bool TryParseEnum<T>(JsonData data, string id, out T value)
	{
		if (data.TryGetValue(id, out JsonData data2))
		{
			return EnumExtension.TryParse<T>((string)data2, out value);
		}
		value = default(T);
		return false;
	}

	protected static string CleanupText(string text)
	{
		return text.Replace("“", "\"").Replace("”", "\"").Replace("‘", "'")
			.Replace("’", "'")
			.Replace("—", "–")
			.Replace("--", "–")
			.Replace("…", "...")
			.Trim();
	}

	protected abstract void LoadFromJson(JsonData data);
}
