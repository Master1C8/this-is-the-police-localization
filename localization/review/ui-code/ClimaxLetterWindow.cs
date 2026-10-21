using System;
using TMPro;
using UnityEngine;

public class ClimaxLetterWindow : BaseWindowSingleton<ClimaxLetterWindow>, IOverlayWindow
{
	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI Sender;

	private Action callback;

	public ScreenBlurEffect ScreenBlurEffect { get; set; }

	public void Show(string message, string sender, Action callback)
	{
		this.callback = callback;
		Message.text = message;
		Sender.text = sender;
		ScreenBlurEffect.IsBlurred = true;
		base.Open();
	}

	protected override void OnClose()
	{
		if (callback != null)
		{
			callback();
		}
	}
}
