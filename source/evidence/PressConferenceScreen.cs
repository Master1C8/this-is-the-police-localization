using System.Collections;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PressConferenceScreen : MonoBehaviour
{
	[SerializeField]
	private Animator QuestionPanel;

	[SerializeField]
	private TextMeshProUGUI Question;

	[SerializeField]
	private PCAnswerButton AnswerButtonTemplate;

	[SerializeField]
	private Transform AnswersRoot;

	[SerializeField]
	private SVGImage Background;

	[SerializeField]
	private ListHint Hint;

	private static PressConferenceScreen instance;

	private static int IsVisibleHash = Animator.StringToHash("IsVisible");

	private int questionIndex;

	private List<PCAnswerButton> buttons = new List<PCAnswerButton>();

	public static void OnAnswerSelected(int answerIndex)
	{
		instance.StartCoroutine(instance.AnswerSelectedCoroutine(answerIndex));
	}

	private void Awake()
	{
		instance = this;
		if (GameManager.State.Day >= GameParametersDatabase.Instance.SecondBlackoutEndDay)
		{
			Background.vectorGraphics = Resources.Load<SVGAsset>("PressConference/New Jack Bald");
		}
		else if (GameManager.State.Day >= GameParametersDatabase.Instance.ComaEndDay)
		{
			Background.vectorGraphics = Resources.Load<SVGAsset>("PressConference/New Jack");
		}
		else
		{
			Background.vectorGraphics = Resources.Load<SVGAsset>("PressConference/Normal");
		}
	}

	private IEnumerator Start()
	{
		yield return new WaitForSeconds(1f);
		questionIndex = 0;
		StartCoroutine(ShowQuestion());
	}

	private IEnumerator ShowQuestion()
	{
		ConferenceQuestion question = GameManager.State.PressConference.Questions[questionIndex];
		Question.text = question.Question;
		QuestionPanel.SetBool(IsVisibleHash, value: true);
		yield return new WaitForSeconds(0.75f);
		for (int i = 0; i < question.NumAnswers; i++)
		{
			PCAnswerButton newButton = Object.Instantiate(AnswerButtonTemplate.gameObject).GetComponent<PCAnswerButton>();
			newButton.transform.SetParent(AnswersRoot);
			newButton.Initialize(i, question.GetShortAnswer(i), question.GetFullAnswer(i));
			buttons.Add(newButton);
			yield return new WaitForSeconds(0.1f);
		}
		if (question.NumAnswers == 0)
		{
			Hint.ShowContinueHint();
			while (!InputManager.AnyButtonDown)
			{
				yield return 0;
			}
			Hint.HideHints();
			QuestionPanel.SetBool(IsVisibleHash, value: false);
			yield return new WaitForSeconds(0.5f);
			GoToNextQuestion();
		}
		else
		{
			Hint.ShowSelectHint();
			yield return new WaitForSeconds(0.5f);
			AnswersRoot.GetComponent<UIGroupNavigation>().SelectFirstItem();
			AnswersRoot.GetComponent<UIGroupNavigation>().Activate(autoActivate: true);
		}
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
		ConferenceQuestion question = GameManager.State.PressConference.Questions[questionIndex];
		question.OnAnswerSelected(answerIndex);
		GoToNextQuestion();
	}

	private void GoToNextQuestion()
	{
		questionIndex++;
		if (questionIndex < GameManager.State.PressConference.Questions.Count)
		{
			StartCoroutine(ShowQuestion());
		}
		else if (GameManager.State.Day == 1)
		{
			ScreenFade.FadeOut(delegate
			{
				base.gameObject.SetActive(value: false);
			});
			StoryScenePlayer.PlayScene("S02", delegate
			{
				LoadNextLevel();
			});
		}
		else if (GameManager.State.PressConference.Duration == PressConferenceDurations.WholeDay)
		{
			ShiftWindow.DoStorySceneAfterDismiss(delegate
			{
				LoadNextLevel();
			});
		}
		else
		{
			ScreenFade.FadeOut(delegate
			{
				SceneManager.LoadScene("ShiftStart");
			});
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
