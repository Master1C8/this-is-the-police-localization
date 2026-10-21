using System;
using SVGImporter;
using TMPro;
using UnityEngine;

public class AssaultUnitDescriptionWindow : BaseWindowSingleton<AssaultUnitDescriptionWindow>, IOverlayWindow
{
	[SerializeField]
	private SVGImage Image;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private Animator ImageAnimator;

	[SerializeField]
	private Animator DescriptionAnimator;

	private Action openCallback;

	private Action closeCallback;

	public ScreenBlurEffect ScreenBlurEffect { get; set; }

	public void Show(SVGAsset image, Color color, string description, Action openCallback = null, Action closeCallback = null)
	{
		this.openCallback = openCallback;
		this.closeCallback = closeCallback;
		Image.vectorGraphics = image;
		color.a = 1f;
		Image.color = color;
		Description.text = description;
		ScreenBlurEffect.IsBlurred = true;
		Open();
		ImageAnimator.speed = 2f;
		DescriptionAnimator.speed = 2f;
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		Action action = openCallback;
		openCallback = null;
		action?.Invoke();
	}

	public override void Close()
	{
		base.Close();
		ScreenBlurEffect.IsBlurred = false;
	}

	protected override void OnClose()
	{
		base.OnClose();
		Action action = closeCallback;
		closeCallback = null;
		action?.Invoke();
	}
}
