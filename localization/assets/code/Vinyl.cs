using System;
using UnityEngine;

public class Vinyl
{
	private VinylData data;

	public string Id => data.Id;

	public string Title => TextDatabase.GetLocalizedText(Id + "_TITLE");

	public string Artist => TextDatabase.GetLocalizedText(Id + "_ARTIST");

	public string Description => TextDatabase.GetLocalizedText(Id + "_DESC");

	public string Review => TextDatabase.GetLocalizedText(Id + "_REVIEW");

	public Sprite CoverImage => VinylDatabase.GetCoverImage(Id);

	public Color VinylColor => data.Color;

	public int FullPrice => data.Price;

	public int PreorderPrice => Mathf.RoundToInt((float)data.Price * ((100f - (float)GameParametersDatabase.Instance.CatalogPreorderDiscount) / 100f));

	public int CurrentPrice => (!IsAvailableForPurchase) ? PreorderPrice : FullPrice;

	public int IssueStart => data.IssueStart;

	public int IssueEnd => data.IssueEnd;

	public AudioClip Music => VinylDatabase.GetMusic(Id);

	public int AvailableDay => VinylCatalogDatabase.Instance.GetIssueDay(data.IssueStart);

	public DateTime AvailableDate => VinylCatalogDatabase.Instance.GetIssueDate(data.IssueStart);

	public bool IsAvailableForPurchase => GameManager.State.Day >= AvailableDay;

	public bool IsUnlocked => GameManager.State.Jack.VinylsIds.Contains(data.Id);

	public bool IsPreset => data.Preset != MusicPreset.None;

	public bool IsPsycho => data.IsPsycho;

	public Vinyl(VinylData data)
	{
		this.data = data;
	}
}
