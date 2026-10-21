using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RiotTextQuestWindow : BaseWindowSingleton<RiotTextQuestWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private Image QuestImage;

	[SerializeField]
	private TextMeshProUGUI[] OptionTexts;

	private Action<int> callback;

	private int selectedIndex;

	private int[] answers = new int[2];

	public void Show(Riot quest, Action<int> callback)
	{
		if (base.gameObject.activeInHierarchy)
		{
			Action<int> tempCallback = this.callback;
			this.callback = delegate(int answer)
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
		}
	}

	protected override void OnOpen()
	{
		GameManager.TimeScale = 0.5f;
	}

	public void OnOptionSelected(int index)
	{
		selectedIndex = index;
		Close();
	}

	protected override void OnClose()
	{
		GameManager.TimeScale = 1f;
		Action<int> action = callback;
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

	private void Initailize(Riot riot)
	{
		Title.text = riot.Title;
		Description.text = riot.QuestText;
		RandomizeAnswers();
		for (int i = 0; i < answers.Length; i++)
		{
			OptionTexts[i].text = riot.GetAnswerText(answers[i]);
		}
	}

	private void RandomizeAnswers()
	{
		List<int> list = new List<int>(3);
		list.Add(0);
		list.Add(1);
		for (int i = 0; i < answers.Length; i++)
		{
			int index = UnityEngine.Random.Range(0, list.Count);
			answers[i] = list[index];
			list.RemoveAt(index);
		}
	}
}
