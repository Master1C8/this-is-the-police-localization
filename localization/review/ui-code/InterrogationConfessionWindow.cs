using System;
using TMPro;
using UnityEngine;

public class InterrogationConfessionWindow : BaseWindowSingleton<InterrogationConfessionWindow>, IOverlayWindow
{
	[SerializeField]
	private TextMeshProUGUI Message;

	private Action callback;

	public ScreenBlurEffect ScreenBlurEffect { get; set; }

	public void Show(string message, Action callback)
	{
		this.callback = callback;
		Message.text = message;
		ScreenBlurEffect.IsBlurred = true;
		base.Open();
	}

	public override void Close()
	{
		ScreenBlurEffect.IsBlurred = false;
		base.Close();
	}

	protected override void OnClose()
	{
		callback();
		base.OnClose();
	}
}
