using System;
using LitJson;

[Serializable]
public class TextQuestData : BaseData
{
	public string CallId;

	protected override void LoadFromJson(JsonData data)
	{
		CallId = (string)data["call"];
	}
}
