public class GangInterrogationQuestion
{
	private GangInterrogationData data;

	public bool IsRight => data.IsRight;

	public string Question => TextDatabase.GetLocalizedText(data.Id + "_QUESTION");

	public string Answer => TextDatabase.GetLocalizedText(data.Id + "_ANSWER");

	public bool IsUsed { get; set; }

	public GangInterrogationQuestion(GangInterrogationData data)
	{
		this.data = data;
	}
}
