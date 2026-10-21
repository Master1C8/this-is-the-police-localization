using System.Collections;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;

public class HearingScreen : MonoBehaviour
{
	[SerializeField]
	private SVGImage Background;

	[SerializeField]
	private Animator QuestionPanel;

	[SerializeField]
	private TextMeshProUGUI Question;

	[SerializeField]
	private HearingAnswerButton AnswerButtonTemplate;

	[SerializeField]
	private Transform AnswersRoot;

	[SerializeField]
	private ListHint Hint;

	private SpecialEvent hearing;

	private static HearingScreen instance;

	private static int IsVisibleHash = Animator.StringToHash("IsVisible");

	private int questionIndex;

	private List<HearingAnswerButton> buttons = new List<HearingAnswerButton>();

	public static void OnAnswerSelected(int answerIndex)
	{
		instance.StartCoroutine(instance.AnswerSelectedCoroutine(answerIndex));
	}

	private void Awake()
	{
		instance = this;
		if (GameManager.State.Day >= GameParametersDatabase.Instance.NewProsecutorStartingDay)
		{
			Background.vectorGraphics = Resources.Load<SVGAsset>("Hearing/NewProsecutor");
		}
		else if (GameManager.State.Day >= GameParametersDatabase.Instance.SecondBlackoutEndDay)
		{
			Background.vectorGraphics = Resources.Load<SVGAsset>("Hearing/OldProsecutorOldJack");
		}
		else if (GameManager.State.Day >= GameParametersDatabase.Instance.ComaEndDay)
		{
			Background.vectorGraphics = Resources.Load<SVGAsset>("Hearing/OldProsecutorNewJack");
		}
		else
		{
			Background.vectorGraphics = Resources.Load<SVGAsset>("Hearing/OldProsecutorOldJack");
		}
		hearing = GameManager.State.SpecialEvents.Hearing;
		if (hearing == null)
		{
			Debug.LogWarning("No hearing scheduled for today. Showing a fake hearing for testing.");
			hearing = new SpecialEvent();
			hearing.Initialize(SpecialEventDatabase.Instance["EVENT0001"]);
			hearing.BoughtTotem = TotemTypes.BlameOfficer;
		}
	}

	private IEnumerator Start()
	{
		yield return new WaitForSeconds(1f);
		questionIndex = 0;
		StartCoroutine(ShowNewQuestion());
	}

	private IEnumerator ShowNewQuestion()
	{
		HearingQuestion question = hearing.Questions[questionIndex];
		Question.text = question.Question;
		QuestionPanel.SetBool(IsVisibleHash, value: true);
		yield return new WaitForSeconds(0.75f);
		for (int i = 0; i < question.NumAnswers; i++)
		{
			TotemIcons icon = TotemIcons.None;
			bool active = question.GetAnswerIcon(i, out icon);
			HearingAnswerButton newButton = Object.Instantiate(AnswerButtonTemplate.gameObject).GetComponent<HearingAnswerButton>();
			newButton.transform.SetParent(AnswersRoot);
			newButton.Initialize(i, question.GetShortAnswer(i), question.GetFullAnswer(i), icon);
			newButton.gameObject.SetActive(active);
			buttons.Add(newButton);
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(0.5f);
		AnswersRoot.GetComponent<UIGroupNavigation>().SelectFirstItem();
		AnswersRoot.GetComponent<UIGroupNavigation>().Activate(autoActivate: true);
		Hint.ShowSelectHint();
	}

	private IEnumerator AnswerSelectedCoroutine(int answerIndex)
	{
		Hint.HideHints();
		AnswersRoot.GetComponent<UIGroupNavigation>().Deactivate();
		yield return new WaitForSeconds(1f);
		Hint.ShowContinueHint();
		while (!InputManager.AnyButtonDown)
		{
			yield return 0;
		}
		Hint.HideHints();
		buttons[answerIndex].Exit();
		yield return new WaitForSeconds(0.5f);
		QuestionPanel.SetBool(IsVisibleHash, value: false);
		for (int i = 0; i < buttons.Count; i++)
		{
			buttons[i].gameObject.SetActive(value: false);
			Object.Destroy(buttons[i].gameObject);
		}
		buttons.Clear();
		yield return new WaitForSeconds(0.5f);
		HearingQuestion question = hearing.Questions[questionIndex];
		question.OnAnswerSelected(answerIndex);
		if (question.BlamesJack)
		{
			GameManager.State.Jack.GiveWarningNextDay();
		}
		questionIndex++;
		if (questionIndex < hearing.Questions.Count)
		{
			StartCoroutine(ShowNewQuestion());
		}
		else
		{
			LoadNextLevel();
		}
	}

	private static void LoadNextLevel()
	{
		GameManager.EndTheDay();
		ShiftWindow.DoStorySceneAfterDismiss(delegate
		{
			GameLevelManager.LoadLevel("DayStart", checkpoint: true);
		});
	}
}
