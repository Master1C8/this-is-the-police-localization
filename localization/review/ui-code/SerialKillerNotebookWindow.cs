using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SerialKillerNotebookWindow : BaseWindowSingleton<SerialKillerNotebookWindow>
{
	[SerializeField]
	private SerialKillerNotebook Notebook;

	[SerializeField]
	private Button PreviousButton;

	[SerializeField]
	private Button NextButton;

	[SerializeField]
	private Button OpenSequenceButton;

	[SerializeField]
	private GameObject FrameSelectionHint;

	[SerializeField]
	private TextMeshProUGUI FrameSelectionHintText;

	private int lastNumSelected = -1;

	[ContextMenu("Open")]
	public override void Open()
	{
		base.Open();
		Initialize();
		if (GameManager.State.SerialKiller.NewItemFound)
		{
			StartCoroutine(FlipToage(Notebook.NumPages - 1));
		}
		else
		{
			StartCoroutine(FlipToage(1));
		}
		GameManager.State.SerialKiller.NewItemFound = false;
	}

	public void ShowFirstPage()
	{
		base.Open();
		Initialize();
		StartCoroutine(FlipToage(1));
	}

	private IEnumerator FlipToage(int page)
	{
		while (Notebook.CurrentPageIndex < page)
		{
			bool fast = Notebook.CurrentPageIndex < page - 1;
			Notebook.FlipToNextPage(fast);
			yield return new WaitWhile(() => Notebook.TurningPage);
			UpdateButtons();
		}
		if (GameManager.State.SerialKiller.CollectedAllFrames)
		{
			ShowSelectionTutorial();
		}
	}

	public void Next()
	{
		Notebook.FlipToNextPage();
		UpdateButtons();
	}

	public void Previous()
	{
		Notebook.FlipToPreviousPage();
		UpdateButtons();
	}

	public void OpenSequence()
	{
		BaseWindowSingleton<SerialKillerSelectedFramesWindow>.Instance.Show(delegate(bool showSequence)
		{
			if (showSequence)
			{
				Close();
				GameManager.State.SerialKiller.SequenceStarted = true;
				BaseWindowSingleton<SerialKillerInvestigationScreen>.Instance.Open();
			}
		});
	}

	protected override void Update()
	{
		base.Update();
		OpenSequenceButton.gameObject.SetActive(GameManager.State.SerialKiller.SelectedAllFrames);
		if (GameManager.State.SerialKiller.SelectedAllFrames)
		{
			ShowSequenceTutorial();
		}
		if (GameManager.State.SerialKiller.CollectedAllFrames && lastNumSelected != GameManager.State.SerialKiller.NumSelectedFrames)
		{
			lastNumSelected = GameManager.State.SerialKiller.NumSelectedFrames;
			FrameSelectionHintText.text = string.Format(TextDatabase.GetLocalizedText("SerialKillerFrameSelectionHint"), lastNumSelected);
		}
	}

	private void Initialize()
	{
		FrameSelectionHint.SetActive(GameManager.State.SerialKiller.CollectedAllFrames);
		Notebook.ClearPages();
		Notebook.Initialize();
		Invoke("UpdateButtons", 0.5f);
	}

	private void UpdateButtons()
	{
		NextButton.interactable = Notebook.CurrentPageIndex < Notebook.NumPages - 1;
		PreviousButton.interactable = Notebook.CurrentPageIndex > 1;
	}

	private void ShowSelectionTutorial()
	{
		if (GameSettings.Current.Tutorial.SerialKillerEnabled && !GameSettings.Current.Tutorial.SerialKillerNotebookShown)
		{
			GameSettings.Current.Tutorial.SerialKillerNotebookShown = true;
			GameSettings.Current.Save();
			TutorialOverlay overlay = GameTutorialManager.Instance.GenericButtonOverlay;
			overlay.GetComponent<RectTransformDisconnectedChild>().SetTarget(Notebook.GetSelectButtonOnFrame());
			overlay.Show();
			BaseWindowSingleton<DeputyGenericTutorialWindow>.Instance.Show(TextDatabase.GetLocalizedText("SerialKillerTutorial3Message"), showDarkScreen: false, delegate
			{
				overlay.Hide();
			});
		}
	}

	private void ShowSequenceTutorial()
	{
		if (GameSettings.Current.Tutorial.SerialKillerEnabled && !GameSettings.Current.Tutorial.SerialKillerSequenceShown)
		{
			GameSettings.Current.Tutorial.SerialKillerSequenceShown = true;
			GameSettings.Current.Save();
			TutorialOverlay overlay = GameTutorialManager.Instance.GenericButtonOverlay;
			overlay.GetComponent<RectTransformDisconnectedChild>().SetTarget(OpenSequenceButton.GetComponent<RectTransform>());
			overlay.Show();
			BaseWindowSingleton<DeputyGenericTutorialWindow>.Instance.Show(TextDatabase.GetLocalizedText("SerialKillerTutorial4Message"), showDarkScreen: false, delegate
			{
				overlay.Hide();
			});
		}
	}
}
