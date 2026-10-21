using TMPro;
using UnityEngine;

public class GameOverWindow : BaseWindowSingleton<GameOverWindow>
{
	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI Description;

	public void Show(string message, string description)
	{
		Open();
		Message.text = message;
		if (Description != null)
		{
			if (string.IsNullOrEmpty(description))
			{
				Description.gameObject.SetActive(value: false);
				return;
			}
			Description.gameObject.SetActive(value: true);
			Description.text = description;
		}
	}

	protected override void OnOpen()
	{
		ScreenFade.FadeIn();
		base.OnOpen();
	}

	public void GoToMainMenu()
	{
		ScreenFade.FadeOut(delegate
		{
			bool isSandbox = GameManager.State.IsSandbox;
			GameManager.GameOver();
			MusicManager.Instance.StopMusic(0f);
			if (isSandbox)
			{
				GameLevelManager.LoadLevel("SandboxResults", checkpoint: true);
			}
			else
			{
				GameLevelManager.LoadLevel("MainMenu", checkpoint: false);
			}
		});
	}
}
