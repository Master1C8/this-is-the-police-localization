using System;
using TMPro;
using UnityEngine;

internal class DeputyTutorialStartWindow : BaseWindowSingleton<DeputyTutorialStartWindow>
{
	[SerializeField]
	private TextMeshProUGUI Message;

	private bool answer;

	private Action<bool> callback;

	public void Show(string message, Action<bool> callback)
	{
		Message.text = message;
		this.callback = callback;
		answer = false;
		Open();
	}

	public void OnYes()
	{
		answer = true;
		Close();
	}

	public void OnNo()
	{
		answer = false;
		Close();
	}

	protected override void OnClose()
	{
		base.OnClose();
		callback(answer);
	}
}
