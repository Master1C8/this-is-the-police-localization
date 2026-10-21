using System.Collections.Generic;
using UnityEngine;

public class SubtitlePlayer : MonoBehaviour
{
	[SerializeField]
	private StoryTextField[] TextFields;

	private List<StorySceneData> data;

	private int currentIndex = -1;

	private StorySceneData currentItem;

	public void Initialize(string id)
	{
		data = StorySceneDatabase.Instance.GetSceneData(id);
		currentIndex = -1;
		StoryTextField[] textFields = TextFields;
		foreach (StoryTextField storyTextField in textFields)
		{
			storyTextField.gameObject.SetActive(value: false);
		}
	}

	public void UpdateSubtitles(float time)
	{
		UpdateCurrentItem(time);
		if (currentIndex < data.Count - 1)
		{
			StorySceneData storySceneData = data[currentIndex + 1];
			if (storySceneData.StartTime <= time)
			{
				currentIndex++;
				ShowNewItem(storySceneData);
			}
		}
	}

	private void UpdateCurrentItem(float time)
	{
		if (currentItem != null && currentItem.EndTime > 0f && currentItem.EndTime <= time)
		{
			TextFields[currentItem.BubbleIndex - 1].Hide();
		}
	}

	private void ShowNewItem(StorySceneData item)
	{
		if (currentItem != null)
		{
			TextFields[currentItem.BubbleIndex - 1].Hide();
		}
		TextFields[item.BubbleIndex - 1].Show(TextDatabase.GetLocalizedText(item.Id + "_TEXT"));
		currentItem = item;
	}
}
