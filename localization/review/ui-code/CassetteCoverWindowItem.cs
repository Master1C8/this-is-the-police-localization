using System;
using TMPro;
using UnityEngine;

public class CassetteCoverWindowItem : BaseCoverWindowItem
{
	[SerializeField]
	private MeshRenderer CoverMesh;

	[SerializeField]
	private CassetteTape Cassette;

	[SerializeField]
	private TextMeshPro Title;

	[SerializeField]
	private TextMeshPro Artist;

	[SerializeField]
	private TextMeshPro Description;

	public override void Initialize(Vinyl vinyl, Action clickCallback)
	{
		base.Initialize(vinyl, clickCallback);
		CoverMesh.material.mainTexture = vinyl.CoverImage.texture;
		Cassette.Initialize(vinyl);
		Title.text = vinyl.Title;
		Artist.text = vinyl.Artist;
		Description.text = vinyl.Description;
	}
}
