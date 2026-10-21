using System;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TextQuestWindow : BaseWindowSingleton<TextQuestWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private Image QuestImage;

	[SerializeField]
	private SVGImage QuestVector;

	[SerializeField]
	private TextMeshProUGUI[] OptionTexts;

	private Action<TextQuestAnswers> callback;

	private int selectedIndex;

	private TextQuestAnswers[] answers = new TextQuestAnswers[3];

	private bool shownTutorial;

	public void Show(TextQuest quest, Action<TextQuestAnswers> callback)
	{
		if (base.gameObject.activeInHierarchy)
		{
			Action<TextQuestAnswers> tempCallback = this.callback;
			this.callback = delegate(TextQuestAnswers answer)
			{
				if (tempCallback != null)
				{
					tempCallback(answer);
				}
				Show(quest, callback);
			};
		}
		else
		{
			this.callback = callback;
			Initailize(quest);
			Open();
			ShowTutorial();
		}
	}

	public void OnOptionSelected(int index)
	{
		selectedIndex = index;
		Close();
	}

	protected override void OnClose()
	{
		Action<TextQuestAnswers> action = callback;
		if (action != null)
		{
			action(answers[selectedIndex]);
			if (callback == action)
			{
				callback = null;
			}
		}
	}

	protected override void Awake()
	{
		base.Awake();
	}

	private void Initailize(TextQuest quest)
	{
		Title.text = quest.Title + ": " + quest.Location.Name;
		if (Title.text.Length > 30)
		{
			Title.text = quest.Title;
		}
		Description.text = quest.Description;
		if (quest.VectorImage != null)
		{
			QuestVector.enabled = true;
			QuestVector.vectorGraphics = quest.VectorImage;
		}
		else
		{
			QuestVector.enabled = false;
			QuestImage.sprite = quest.Image;
		}
		RandomizeAnswers();
		for (int i = 0; i < answers.Length; i++)
		{
			OptionTexts[i].text = quest.GetAnswerText(answers[i]);
		}
	}

	private void RandomizeAnswers()
	{
		List<TextQuestAnswers> list = new List<TextQuestAnswers>(3);
		list.Add(TextQuestAnswers.Neutral);
		list.Add(TextQuestAnswers.Right);
		list.Add(TextQuestAnswers.Wrong);
		for (int i = 0; i < answers.Length; i++)
		{
			int index = UnityEngine.Random.Range(0, list.Count);
			answers[i] = list[index];
			list.RemoveAt(index);
		}
	}

	private void ShowTutorial()
	{
		if (GameSettings.Current.Tutorial.IsEnabled && GameManager.State.Day == 2 && !shownTutorial && !GameManager.State.IsSandbox)
		{
			shownTutorial = true;
			string localizedText = TextDatabase.GetLocalizedText("TextQuestTutorialTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("TextQuestTutorial");
			string localizedText3 = TextDatabase.GetLocalizedText("Proceed");
			GenericTutorialSingletonWindow.Instance.Show(localizedText, localizedText2, localizedText3, null);
		}
	}
}
