using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CalendarDayButton : ListUIItem
{
	[SerializeField]
	private TextMeshProUGUI Text1;

	[SerializeField]
	private TextMeshProUGUI Text2;

	private int day;

	private Action<int> selectCallback;

	private Action<int> clickCallback;

	public void Initialize(int day, bool enabled, Action<int> selectCallback, Action<int> clickCallback)
	{
		this.day = day;
		this.selectCallback = selectCallback;
		this.clickCallback = clickCallback;
		TextMeshProUGUI text = Text1;
		string text2 = day.ToString();
		Text2.text = text2;
		text.text = text2;
		GetComponent<Button>().interactable = enabled;
	}

	protected override void OnClick()
	{
		clickCallback?.Invoke(day);
	}

	protected override void OnSelect()
	{
		selectCallback?.Invoke(day);
	}
}
