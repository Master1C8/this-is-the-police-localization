using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GangCard : ListUIItem
{
	[SerializeField]
	private Image Logo;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Leader;

	[SerializeField]
	private TextMeshProUGUI Members;

	[SerializeField]
	private TextMeshProUGUI Informers;

	[NonSerialized]
	private Gang gang;

	public void Initialize(Gang gang)
	{
		this.gang = gang;
		Logo.sprite = gang.Logo;
		Name.text = gang.Name;
		Leader.text = gang.Members[0].Name;
		Members.text = gang.NumAllMembers.ToString();
		Informers.text = gang.NumInformers.ToString();
	}

	protected override void OnClick()
	{
		BaseWindowSingleton<GangScreen>.Instance.Show(gang);
	}
}
