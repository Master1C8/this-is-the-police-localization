using System;
using System.Collections;
using UnityEngine;

public class MusicRoomTutorial : MonoBehaviour
{
	[SerializeField]
	private GenericTutorialWindow TutorialWindow;

	[SerializeField]
	private TutorialOverlay CatalogButtonOverlay;

	private bool shownTutorial;

	private IEnumerator Start()
	{
		yield return new WaitForSeconds(0.5f);
		StartTutorial();
	}

	private void StartTutorial()
	{
		ShowTutorial(delegate
		{
			MusicRoom.Instance.OnWindowClosed();
		});
	}

	private void ShowTutorial(Action callback)
	{
		if (!GameSettings.Current.Tutorial.IsEnabled || shownTutorial || GameManager.State.IsSandbox)
		{
			callback();
			return;
		}
		if (GameManager.State.Day == 3)
		{
			shownTutorial = true;
			MusicRoom.Instance.OnWindowOpened();
			string localizedText = TextDatabase.GetLocalizedText("MusicRoomTutorialTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("MusicRoomTutorial");
			string localizedText3 = TextDatabase.GetLocalizedText("Proceed");
			TutorialWindow.Show(localizedText, localizedText2, localizedText3, delegate
			{
				MusicRoom.Instance.OnWindowClosed();
			});
		}
		int currentIssue = VinylCatalogDatabase.Instance.GetCurrentIssue(GameManager.State.Day);
		if (currentIssue != 1 || currentIssue <= GameManager.State.Jack.LastCatalogOpened)
		{
			return;
		}
		shownTutorial = true;
		MusicRoom.Instance.OnWindowOpened();
		ShowCatalogMessage(1, delegate
		{
			MusicRoom.Instance.OnWindowClosed();
			CatalogButtonOverlay.Show(delegate
			{
				bool waitingForCatalog = true;
				CatalogWindow.Instance.OnOpenEvent += delegate
				{
					if (waitingForCatalog)
					{
						waitingForCatalog = false;
						CatalogWindow.Instance.Pages.FlipToNextPage();
						ShowCatalogMessage2();
					}
				};
			});
		});
	}

	private void ShowCatalogMessage(int index, Action callback)
	{
		string localizedText = TextDatabase.GetLocalizedText($"CatalogTutorial{index}Title");
		string localizedText2 = TextDatabase.GetLocalizedText($"CatalogTutorial{index}");
		string localizedText3 = TextDatabase.GetLocalizedText("Proceed");
		TutorialWindow.Show(localizedText, localizedText2, localizedText3, callback);
	}

	private void ShowCatalogMessage2()
	{
		ShowCatalogMessage(2, null);
	}
}
