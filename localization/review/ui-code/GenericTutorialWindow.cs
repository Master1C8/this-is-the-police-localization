using System;
using TMPro;
using UnityEngine;

public class GenericTutorialWindow : BaseWindow
{
	[SerializeField]
	private GenericTutorialWindow NextWindow;

	[SerializeField]
	private TutorialOverlay[] Overlays;

	[SerializeField]
	private bool CardsOveraly;

	[SerializeField]
	private bool CardsTransparentOveraly;

	[SerializeField]
	private bool AffairsButtonOverlay;

	[SerializeField]
	private bool DeputyButtonOverlay;

	[SerializeField]
	protected TextMeshProUGUI Title;

	[SerializeField]
	protected TextMeshProUGUI Text;

	[SerializeField]
	protected TextMeshProUGUI ButtonText;

	private Action callback;

	public void Show(string title, string text, string button, Action callback)
	{
		Title.text = title;
		Text.text = text;
		ButtonText.text = button;
		Show(callback);
	}

	public void Show(Action callback = null)
	{
		this.callback = callback;
		Open();
		TutorialOverlay[] overlays = Overlays;
		foreach (TutorialOverlay tutorialOverlay in overlays)
		{
			tutorialOverlay.Show();
		}
		if (CardsOveraly)
		{
			GameTutorialManager.Instance.CardsOverlay.Show();
		}
		if (CardsTransparentOveraly)
		{
			GameTutorialManager.Instance.CardsTransparentOverlay.Show();
		}
		if (AffairsButtonOverlay)
		{
			GameTutorialManager.Instance.AffairsButtonOverlay.Show();
		}
		if (DeputyButtonOverlay)
		{
			GameTutorialManager.Instance.DeputyButtonOverlay.Show();
		}
	}

	public override void Close()
	{
		base.Close();
		TutorialOverlay[] overlays = Overlays;
		foreach (TutorialOverlay tutorialOverlay in overlays)
		{
			tutorialOverlay.Hide();
		}
		if (CardsOveraly)
		{
			GameTutorialManager.Instance.CardsOverlay.Hide();
		}
		if (CardsTransparentOveraly)
		{
			GameTutorialManager.Instance.CardsTransparentOverlay.Hide();
		}
		if (AffairsButtonOverlay)
		{
			GameTutorialManager.Instance.AffairsButtonOverlay.Hide();
		}
		if (DeputyButtonOverlay)
		{
			GameTutorialManager.Instance.DeputyButtonOverlay.Hide();
		}
	}

	protected override void OnClose()
	{
		base.OnClose();
		if (NextWindow != null)
		{
			NextWindow.Show(callback);
		}
		else if (callback != null)
		{
			callback();
		}
	}
}
