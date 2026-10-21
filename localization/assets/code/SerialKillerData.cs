using System;
using System.Collections.Generic;
using LitJson;

[Serializable]
public class SerialKillerData : BaseData
{
	public string LocationId;

	public int Day;

	public float Time;

	public int RightFrameIndex;

	public int FrameOrder;

	public List<string> EvidenceLocationIds = new List<string>();

	public int RightLocationIndex;

	protected override void LoadFromJson(JsonData data)
	{
		BaseData.TryGetCleanedUpId(data, "location", out LocationId);
		data.TryGetValue("day", out Day);
		BaseData.TryParseTime(data, "time", out Time);
		data.TryGetValue("right_frame", out RightFrameIndex);
		data.TryGetValue("frame_order", out FrameOrder);
		for (int i = 1; i <= 7; i++)
		{
			string key = "location" + i;
			if (BaseData.TryGetCleanedUpId(data, key, out var value))
			{
				EvidenceLocationIds.Add(value);
				continue;
			}
			break;
		}
		data.TryGetValue("right_location", out RightLocationIndex);
	}
}
