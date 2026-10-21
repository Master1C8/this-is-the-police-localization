using System;
using SVGImporter;
using TMPro;
using UnityEngine;

public class ShoppingItemMessageWindow : BaseWindow
{
	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private SVGImage Image;

	private Action callback;

	public void Show(SVGAsset image, string message, Action callback)
	{
		Message.text = message;
		Image.vectorGraphics = image;
		this.callback = callback;
		Open();
	}

	public void Proceed()
	{
		Close();
	}

	protected override void OnClose()
	{
		base.OnClose();
		Action action = callback;
		callback = null;
		action?.Invoke();
	}
}
