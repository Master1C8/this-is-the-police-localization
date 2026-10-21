using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GangEliminatedWindow : BaseWindowSingleton<GangEliminatedWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private Image GangLogo;

	private Action callback;

	public void Show(Gang gang, Action callback)
	{
		this.callback = callback;
		Open();
		Title.text = gang.Name;
		GangLogo.sprite = gang.Logo;
	}

	protected override void OnClose()
	{
		Action action = callback;
		if (action != null)
		{
			callback = null;
			action();
		}
	}
}
