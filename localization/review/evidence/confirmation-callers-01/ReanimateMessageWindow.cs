using System;

public class ReanimateMessageWindow : BaseWindowSingleton<ReanimateMessageWindow>, IOverlayWindow
{
	private Action<bool> callback;

	private bool shouldReanimate;

	public ScreenBlurEffect ScreenBlurEffect { get; set; }

	public void Show(Action<bool> callback)
	{
		this.callback = callback;
		ScreenBlurEffect.IsBlurred = true;
		base.Open();
	}

	public void Reanimate()
	{
		shouldReanimate = true;
		Close();
	}

	public void StopTorture()
	{
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("StopTortureConfirmationMessage"), delegate(bool agree)
		{
			if (agree)
			{
				shouldReanimate = false;
				Close();
			}
		});
	}

	public override void Close()
	{
		ScreenBlurEffect.IsBlurred = false;
		base.Close();
	}

	protected override void OnClose()
	{
		callback(shouldReanimate);
		base.OnClose();
	}
}
