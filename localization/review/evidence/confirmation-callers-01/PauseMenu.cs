using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : BaseWindowSingleton<PauseMenu>
{
	[SerializeField]
	private ConfirmationWindowNonSingleton ConfirmationWindow;

	private bool asking;

	public override void Open()
	{
		if (!base.gameObject.activeSelf)
		{
			base.Open();
			GetComponentInChildren<MainMenuGroupManager>().ShowInitialGroup();
			if (WildCorruptionist.Instance != null)
			{
				WildCorruptionist.Instance.Pause();
			}
			if (DrBoyd.Instance != null)
			{
				DrBoyd.Instance.Pause();
			}
			CustomCursor.FadeIn();
		}
	}

	public override void Close()
	{
		if (WildCorruptionist.Instance != null)
		{
			WildCorruptionist.Instance.Resume();
		}
		if (DrBoyd.Instance != null)
		{
			DrBoyd.Instance.Resume();
		}
		base.Close();
	}

	public void GoToMainMenu()
	{
		if (asking || !base.CompletelyOpen)
		{
			return;
		}
		asking = true;
		ConfirmationWindow.Show(TextDatabase.GetLocalizedText("ExitToMainMenuWarning"), delegate(bool accepted)
		{
			asking = false;
			if (accepted)
			{
				base.Close();
				ScreenFade.FadeOut(delegate
				{
					GameManager.GameOver();
					MusicManager.Instance.StopMusic(0f);
					GameLevelManager.LoadLevel("MainMenu", checkpoint: false);
					Time.timeScale = 1f;
				});
			}
		});
	}

	public void QuitGame()
	{
		if (asking || !base.CompletelyOpen)
		{
			return;
		}
		asking = true;
		ConfirmationWindow.Show(TextDatabase.GetLocalizedText("ExitGameWarning"), delegate(bool accepted)
		{
			asking = false;
			if (accepted)
			{
				Application.Quit();
			}
		});
	}

	[ContextMenu("Set update mode to unscaled.")]
	private void SetUpdateModeToUnscaled()
	{
		Animator[] componentsInChildren = GetComponentsInChildren<Animator>();
		foreach (Animator animator in componentsInChildren)
		{
			animator.updateMode = AnimatorUpdateMode.UnscaledTime;
		}
	}

	protected override void Awake()
	{
		base.Awake();
		SceneManager.sceneLoaded += SceneLoaded;
	}

	private void OnDestroy()
	{
		SceneManager.sceneLoaded -= SceneLoaded;
	}

	private void SceneLoaded(Scene scene, LoadSceneMode mode)
	{
	}
}
