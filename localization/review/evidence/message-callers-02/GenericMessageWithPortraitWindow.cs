using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GenericMessageWithPortraitWindow : BaseWindowSingleton<GenericMessageWithPortraitWindow>
{
	[SerializeField]
	private Image Portrait;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI ButtonText;

	private Action callback;

	public void Show(string title, string name, string message, string buttonText, string portraitPath, Action callback)
	{
		this.callback = callback;
		Open();
		Title.text = title;
		Name.text = name;
		Message.text = message;
		ButtonText.text = buttonText;
		Portrait.sprite = Resources.Load<Sprite>(portraitPath);
	}

	public override void Close()
	{
		base.Close();
		if (callback != null)
		{
			callback();
		}
		callback = null;
	}
}
