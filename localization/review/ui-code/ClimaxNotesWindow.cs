using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ClimaxNotesWindow : BaseWindowSingleton<ClimaxNotesWindow>, IOverlayWindow
{
	[SerializeField]
	private Image Portrait;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private TextMeshProUGUI Info;

	[SerializeField]
	private Button PreviousButton;

	[SerializeField]
	private Button NextButton;

	[SerializeField]
	private Animator WindowAnimator;

	private Action<int> showCallback;

	private static int GoToLeftHash = Animator.StringToHash("GoToLeft");

	private static int GoToRightHash = Animator.StringToHash("GoToRight");

	private float timeSinceLastChange;

	private static int ComeFromRightHash = Animator.StringToHash("ComeFromRight");

	private static int ComeFromLeftHash = Animator.StringToHash("ComeFromLeft");

	private int currentIndex;

	public ScreenBlurEffect ScreenBlurEffect { get; set; }

	public void Show(ClimaxNote note, Action<int> showCallback)
	{
		this.showCallback = showCallback;
		ScreenBlurEffect.IsBlurred = true;
		UpdateIndex(note);
		Initialize(note);
		UpdateButtons();
		Open();
	}

	public void ShowNext()
	{
		if (!(timeSinceLastChange < 0.5f))
		{
			timeSinceLastChange = 0f;
			WindowAnimator.SetTrigger(GoToLeftHash);
			Invoke("ShowNextItem", 0.5f);
		}
	}

	public void ShowPrevious()
	{
		if (!(timeSinceLastChange < 0.5f))
		{
			timeSinceLastChange = 0f;
			WindowAnimator.SetTrigger(GoToRightHash);
			Invoke("ShowPreviousItem", 0.5f);
		}
	}

	public override void Close()
	{
		base.Close();
		ScreenBlurEffect.IsBlurred = false;
	}

	protected override void Update()
	{
		base.Update();
		timeSinceLastChange += Time.deltaTime;
	}

	private void Initialize(ClimaxNote note)
	{
		timeSinceLastChange = 0f;
		Portrait.sprite = note.Portrait;
		Name.text = note.Name;
		Description.text = note.Description;
		Info.text = note.Info;
		showCallback(currentIndex);
	}

	private void ShowNextItem()
	{
		currentIndex++;
		ClimaxNote note = GameManager.State.Climax.Notes[currentIndex];
		Initialize(note);
		WindowAnimator.SetTrigger(ComeFromRightHash);
		UpdateButtons();
	}

	private void ShowPreviousItem()
	{
		currentIndex--;
		ClimaxNote note = GameManager.State.Climax.Notes[currentIndex];
		Initialize(note);
		WindowAnimator.SetTrigger(ComeFromLeftHash);
		UpdateButtons();
	}

	private void UpdateIndex(ClimaxNote note)
	{
		for (int i = 0; i < GameManager.State.Climax.Notes.Count; i++)
		{
			if (GameManager.State.Climax.Notes[i] == note)
			{
				currentIndex = i;
				break;
			}
		}
	}

	private void UpdateButtons()
	{
		PreviousButton.interactable = currentIndex > 0;
		NextButton.interactable = currentIndex < GameManager.State.Climax.Notes.Count - 1;
	}
}
