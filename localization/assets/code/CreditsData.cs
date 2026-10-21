using System;
using LitJson;

[Serializable]
public class CreditsData : BaseData
{
	public CreditsFormats Format;

	public string Text;

	protected override void LoadFromJson(JsonData data)
	{
		BaseData.TryParseEnum<CreditsFormats>(data, "type", out Format);
		data.TryGetValue("text", out Text);
		Text = BaseData.CleanupText(Text);
	}
}
