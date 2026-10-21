using System.Collections.Generic;

public class PsychoTestQuestion
{
	private List<int> indeces;

	private PsychoTestData data;

	public List<string> Answers { get; private set; }

	public string Good1 => TextDatabase.GetLocalizedText(data.Id + "_GOOD1");

	public string Good2 => TextDatabase.GetLocalizedText(data.Id + "_GOOD2");

	public string Bad => TextDatabase.GetLocalizedText(data.Id + "_BAD");

	public PsychoTestQuestion(PsychoTestData data)
	{
		this.data = data;
		Answers = new List<string>(3);
		List<string> list = new List<string> { Good1, Good2, Bad };
		indeces = new List<int> { 0, 1, 2 };
		for (int i = 0; i < indeces.Count; i++)
		{
			Answers.Add(list[indeces[i]]);
		}
	}

	public bool IsBadAnswer(int answer)
	{
		return indeces[answer] == 2;
	}
}
