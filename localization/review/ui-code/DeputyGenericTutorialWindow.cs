using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DeputyGenericTutorialWindow : BaseWindowSingleton<DeputyGenericTutorialWindow>
{
	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private Image DarkScreen;

	private Action callback;

	public void Show(string message, bool showDarkScreen, Action callback)
	{
		Message.text = message;
		DarkScreen.enabled = showDarkScreen;
		this.callback = callback;
		Open();
	}

	protected override void OnClose()
	{
		base.OnClose();
		Action action = callback;
		callback = null;
		action?.Invoke();
	}
}
