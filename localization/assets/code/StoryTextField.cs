using TMPro;
using UnityEngine;

public class StoryTextField : BaseStoryElement
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private bool IsNarrating = true;

	private char[] separators = new char[2] { ':', '：' };

	public void Show(string text)
	{
		base.gameObject.SetActive(value: true);
		if (base.IsVisible)
		{
			base.HideContent(delegate
			{
				UpdateText(text);
				ShowContent();
			});
		}
		else
		{
			UpdateText(text);
			Show();
		}
	}

	private void UpdateText(string text)
	{
		if (!IsNarrating)
		{
			string[] array = text.Split(separators, 2);
			if (array.Length < 2)
			{
				Text.text = text;
			}
			text = $"<b>{array[0].ToUpper()}:</b>{array[1]}";
		}
		Text.text = text;
	}

	protected override void Reset()
	{
		Text = GetComponentInChildren<TextMeshProUGUI>();
	}
}
