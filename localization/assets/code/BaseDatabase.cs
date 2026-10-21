using System.Collections.Generic;
using LitJson;
using UnityEngine;

public class BaseDatabase<TDatabase, TData> : ScriptableObject, ISheetDataLoader where TDatabase : ScriptableObject where TData : BaseData, new()
{
	public TData[] Items;

	private Dictionary<string, TData> dic;

	private List<TData> loadingList = new List<TData>();

	private bool hadError;

	public TData this[string id]
	{
		get
		{
			if (!TryGetValue(id, out var value))
			{
				Debug.LogError("No item with the ID: '" + id + "' of type '" + typeof(TData).Name + "' exists.");
				return (TData)null;
			}
			return value;
		}
	}

	void ISheetDataLoader.Load(JsonData[] data)
	{
		if (loadingList == null)
		{
			loadingList = new List<TData>();
		}
		for (int i = 0; i < data.Length; i++)
		{
			TData val = new TData();
			val.Load(data[i]);
			if (!string.IsNullOrEmpty(val.Id))
			{
				if (TryGetValue(val.Id, out var value))
				{
					val.ShallowCopy(value);
					loadingList.Add(value);
				}
				else
				{
					loadingList.Add(val);
				}
			}
		}
		dic = null;
	}

	void ISheetDataLoader.HadError()
	{
		hadError = true;
	}

	void ISheetDataLoader.FlushData()
	{
		if (hadError)
		{
			hadError = false;
			return;
		}
		if (loadingList != null && loadingList.Count > 0)
		{
			Items = loadingList.ToArray();
		}
		loadingList = null;
	}

	void ISheetDataLoader.DiscardUnflushedData()
	{
		hadError = false;
		if (loadingList != null)
		{
			loadingList.Clear();
		}
		loadingList = null;
	}

	void ISheetDataLoader.PostProcess()
	{
		DoPostProcess();
	}

	void ISheetDataLoader.SaveData()
	{
		DataAssetManager.SaveAsset(this as TDatabase);
	}

	public bool TryGetValue(string id, out TData value)
	{
		if (dic == null)
		{
			dic = new Dictionary<string, TData>();
			if (Items != null)
			{
				TData[] items = Items;
				foreach (TData val in items)
				{
					dic[val.Id] = val;
				}
			}
		}
		if (!dic.TryGetValue(id, out value))
		{
			return false;
		}
		return true;
	}

	protected virtual void DoPostProcess()
	{
	}
}
