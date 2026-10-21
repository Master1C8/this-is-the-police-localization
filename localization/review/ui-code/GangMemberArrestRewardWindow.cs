using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GangMemberArrestRewardWindow : BaseWindowSingleton<GangMemberArrestRewardWindow>
{
	[SerializeField]
	private Image GangLogo;

	[SerializeField]
	private Image MemberPortrait;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI Sender;

	[SerializeField]
	private TextMeshProUGUI Money;

	[NonSerialized]
	private GangMember member;

	private Action callback;

	public void Show(GangMember member, Action callback)
	{
		this.callback = callback;
		this.member = member;
		Open();
		Initialize();
	}

	protected override void OnClose()
	{
		Action action = callback;
		callback = null;
		action?.Invoke();
	}

	private void Initialize()
	{
		GangLogo.sprite = member.Gang.Logo;
		MemberPortrait.sprite = member.Portrait;
		Message.text = string.Format(TextDatabase.GetLocalizedText("GangMemberArrestRewardMessage"), "<b>" + member.Name + "</b>");
		Sender.text = TextDatabase.GetLocalizedText("SalarySender");
		Money.text = TextFormatter.Money(member.ArrestReward);
	}
}
