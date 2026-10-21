using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VinylCoverWindowItem : BaseCoverWindowItem
{
	[SerializeField]
	private Image CoverImage;

	[SerializeField]
	private Image VinylImage;

	[SerializeField]
	private Image BackImage;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Artist;

	[SerializeField]
	private TextMeshProUGUI VinylTitle;

	[SerializeField]
	private TextMeshProUGUI VinylArtist;

	[SerializeField]
	private TextMeshProUGUI Description;

	public override void Initialize(Vinyl vinyl, Action clickCallback)
	{
		base.Initialize(vinyl, clickCallback);
		VinylImage.color = vinyl.VinylColor;
		CoverImage.sprite = vinyl.CoverImage;
		BackImage.sprite = vinyl.CoverImage;
		Title.text = vinyl.Title;
		VinylTitle.text = vinyl.Title;
		Artist.text = vinyl.Artist;
		VinylArtist.text = vinyl.Artist;
		Description.text = vinyl.Description;
		if (vinyl.VinylColor.grayscale < 0.5f)
		{
			VinylTitle.color = Color.white;
			VinylArtist.color = Color.white;
		}
		else
		{
			VinylTitle.color = Color.black;
			VinylArtist.color = Color.black;
		}
	}
}
