using System;
using LitJson;

[Serializable]
public class EmployeeData : BaseData
{
	public ResourceTypes Type;

	public int Professionalism;

	public int Badges;

	public int Energy;

	public int Alcoholism;

	public int AlcoholismTendency;

	public PoliticalViewTypes PoliticalViews;

	public GenderTypes Gender;

	public RaceGroups Race;

	public AgeGroups Age;

	public bool IsPreset;

	public Shifts PresetShift;

	public int Laziness;

	protected override void LoadFromJson(JsonData data)
	{
		Type = EnumExtension.Parse<ResourceTypes>(data["title"].ToString());
		data.TryGetValue("professionalism", out Professionalism);
		data.TryGetValue("badges", out Badges);
		data.TryGetValue("energy", out Energy);
		data.TryGetValue("alcoholism", out Alcoholism);
		data.TryGetValue("alcoholism_tendency", out AlcoholismTendency);
		PoliticalViews = EnumExtension.Parse<PoliticalViewTypes>(data["political_views"].ToString());
		Gender = EnumExtension.Parse<GenderTypes>(data["gender"].ToString());
		Race = EnumExtension.Parse<RaceGroups>(data["race"].ToString());
		Age = EnumExtension.Parse<AgeGroups>(data["age"].ToString());
		data.TryGetValue("laziness", out Laziness);
		if (data.TryGetValue("preset", out string value) && !string.IsNullOrEmpty(value))
		{
			IsPreset = true;
			PresetShift = EnumExtension.Parse<Shifts>(value);
		}
	}
}
