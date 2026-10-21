using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GangInterrogationMessageWindow : BaseWindowSingleton<GangInterrogationMessageWindow>, IOverlayWindow
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private Image Image;

	private Action callback;

	public ScreenBlurEffect ScreenBlurEffect { get; set; }

	public void Show(string title, string message, string imagePath, Action callback)
	{
		this.callback = callback;
		Title.text = title;
		Message.text = message;
		Image.sprite = Resources.Load<Sprite>(imagePath);
		ScreenBlurEffect.IsBlurred = true;
		base.Open();
	}

	protected override void OnClose()
	{
		callback();
		callback = null;
		ScreenBlurEffect.IsBlurred = false;
		base.OnClose();
	}
}
