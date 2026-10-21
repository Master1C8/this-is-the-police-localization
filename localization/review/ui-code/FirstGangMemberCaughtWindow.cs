using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FirstGangMemberCaughtWindow : BaseWindowSingleton<FirstGangMemberCaughtWindow>
{
	[SerializeField]
	private Image GangLogo;

	[SerializeField]
	private Image GangMemberPortrait;

	[SerializeField]
	private TextMeshProUGUI Message;

	private bool accepted;

	private Action finishCallback;

	[NonSerialized]
	private Gang gang;

	public void Show(Gang gang, Action finishCallback)
	{
		Open();
		this.finishCallback = finishCallback;
		accepted = false;
		this.gang = gang;
		GangLogo.sprite = gang.Logo;
		GangMember gangMember = gang.Members[gang.Members.Count - 1];
		GangMemberPortrait.sprite = gangMember.Portrait;
		Message.text = string.Format(TextDatabase.GetLocalizedText("GangMemberFirstArrestMessage"), "<b>" + gangMember.Name + "</b>", "<b>" + gang.Name + "</b>");
	}

	public void Accept()
	{
		accepted = true;
		GameManager.State.Gangs.StartInvestigation(gang);
		Close();
		Action call = finishCallback;
		finishCallback = null;
		BaseWindowSingleton<GangScreen>.Instance.OnCloseEvent += delegate
		{
			if (call != null)
			{
				call();
				call = null;
			}
		};
	}

	public void Refuse()
	{
		accepted = false;
		Close();
	}

	protected override void OnClose()
	{
		base.OnClose();
		if (accepted)
		{
			BaseWindowSingleton<GangScreen>.Instance.Show(gang);
		}
		else
		{
			Action action = finishCallback;
			finishCallback = null;
			action();
		}
		gang = null;
	}
}
