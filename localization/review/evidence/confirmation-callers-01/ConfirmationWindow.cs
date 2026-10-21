using System;
using TMPro;
using UnityEngine;

public class ConfirmationWindow : BaseWindowSingleton<ConfirmationWindow>
{
	[SerializeField]
	private TextMeshProUGUI Message;

	private Action<bool> callback;

	private bool accepted;

	public void Show(string message, Action<bool> callback)
	{
		this.callback = callback;
		Message.text = message;
		accepted = false;
		Open();
	}

	public void OnYes()
	{
		accepted = true;
		Close();
	}

	protected override void OnClose()
	{
		Action<bool> action = callback;
		if (action != null)
		{
			callback = null;
			action(accepted);
		}
	}
}
