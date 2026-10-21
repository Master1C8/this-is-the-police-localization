using System;
using SVGImporter;
using UnityEngine;

public class TextQuest
{
	private Crime crime;

	private TextQuestData data;

	private TextQuestAnswers answer;

	public string Id => data.Id;

	public string Title => crime.Title;

	public Location Location => crime.Location;

	public string Description => TextDatabase.GetLocalizedText(Id + "_DESC");

	public Sprite Image { get; private set; }

	public SVGAsset VectorImage { get; private set; }

	public TextQuest(Crime crime, TextQuestData data)
	{
		this.crime = crime;
		this.data = data;
		VectorImage = TextQuestDatabase.GetQuestVectorImage(Id);
		Image = TextQuestDatabase.GetQuestImage(Id);
	}

	public string GetAnswerText(TextQuestAnswers option)
	{
		return option switch
		{
			TextQuestAnswers.Right => TextDatabase.GetLocalizedText(Id + "_RIGHT"), 
			TextQuestAnswers.Neutral => TextDatabase.GetLocalizedText(Id + "_NEUTRAL"), 
			TextQuestAnswers.Wrong => TextDatabase.GetLocalizedText(Id + "_WRONG"), 
			_ => throw new ApplicationException("Invalid text quest answer " + option), 
		};
	}

	public void Run(Action callback)
	{
		BaseWindowSingleton<TextQuestWindow>.Instance.Show(this, delegate(TextQuestAnswers result)
		{
			answer = result;
			callback();
		});
	}

	public void ModifySRM(ref float min, ref float max)
	{
		switch (answer)
		{
		case TextQuestAnswers.Right:
			max += GameParametersDatabase.Instance.TextQuestRightChoiceSRMChangePercent;
			break;
		case TextQuestAnswers.Neutral:
			break;
		case TextQuestAnswers.Wrong:
			min -= GameParametersDatabase.Instance.TextQuestWrongChoiceSRMChangePercent;
			break;
		default:
			throw new ApplicationException("Invalid answer: " + answer);
		}
	}
}
