using System.Collections;
using SVGImporter;
using UnityEngine;

public class GangInterrogationScreen : BaseWindowSingleton<GangInterrogationScreen>
{
	[SerializeField]
	private SVGImage InterrogationImage;

	[SerializeField]
	private GangInterrogationAnswerItem Answer;

	[SerializeField]
	private InterrogationOptions Options;

	[SerializeField]
	private ListHint Hint;

	[SerializeField]
	private GangTortureScreen TortureScreen;

	private GangInterrogation interrogation;

	private GangInterrogationQuestion selectedQuestion;

	private bool firstQuestion;

	public void Show(GangInterrogation interrogation)
	{
		this.interrogation = interrogation;
		InterrogationImage.vectorGraphics = interrogation.InterrogationImage;
		ScreenFade.FadeOut(delegate
		{
			BaseWindowSingleton<GangScreen>.Instance.Close();
			base.Open();
		});
	}

	public void OpenDossier()
	{
		BaseWindowSingleton<GangInterrogationDossier>.Instance.Open();
	}

	protected override void OnOpen()
	{
		ScreenFade.FadeIn();
		BaseWindowSingleton<GangInterrogationDossier>.Instance.Initialize(interrogation);
		BaseWindowSingleton<GangInterrogationDossier>.Instance.Open();
		if (GameSettings.Current.Tutorial.GangTortureEnabled && !GameSettings.Current.Tutorial.GangTortureShown)
		{
			BaseWindowSingleton<DeputyGenericTutorialWindow>.Instance.Show(TextDatabase.GetLocalizedText("GangTortureTutorialMessage2"), showDarkScreen: true, null);
		}
		StartCoroutine(InterrogateCoroutine());
	}

	private IEnumerator InterrogateCoroutine()
	{
		yield return new WaitWhile(() => BaseWindowSingleton<GangInterrogationDossier>.Instance.IsOpen);
		int wrongQuestions = 0;
		firstQuestion = true;
		int i = 0;
		while (i < interrogation.QuestionPacks.Count)
		{
			GangInterrogationQuestionPack pack = interrogation.QuestionPacks[i];
			StartCoroutine(ShowQuestions(pack));
			selectedQuestion = null;
			yield return new WaitUntil(() => selectedQuestion != null);
			if (selectedQuestion.IsRight)
			{
				i++;
				continue;
			}
			wrongQuestions++;
			if (wrongQuestions != 2)
			{
				continue;
			}
			break;
		}
		if (wrongQuestions < 2)
		{
			Answer.Hide();
			yield return new WaitForSeconds(0.5f);
			interrogation.Success();
			BaseWindowSingleton<InterrogationConfessionWindow>.Instance.Show(interrogation.Confession, delegate
			{
				StartCoroutine(ShowGangScreenCoroutine());
			});
		}
		else
		{
			StartCoroutine(ShowTortureOptions());
		}
	}

	private IEnumerator ShowQuestions(GangInterrogationQuestionPack pack)
	{
		if (firstQuestion)
		{
			Answer.Show($"<b>{interrogation.Name}...</b>");
			firstQuestion = false;
		}
		yield return new WaitForSeconds(0.5f);
		foreach (GangInterrogationQuestion question in pack)
		{
			if (!question.IsUsed)
			{
				AddQuestion(question);
				yield return new WaitForSeconds(0.1f);
			}
		}
		yield return new WaitForSeconds(0.5f);
		yield return new WaitUntil(() => base.HasFocus);
		Options.SelectList();
		Hint.ShowSelectHint();
	}

	private void AddQuestion(GangInterrogationQuestion question)
	{
		Options.AddNewButton(question.Question, delegate
		{
			StartCoroutine(ShowAnswer(question));
		});
	}

	private IEnumerator ShowAnswer(GangInterrogationQuestion question)
	{
		Hint.HideHints();
		question.IsUsed = true;
		Answer.Show($"<b>{interrogation.Name}:</b> {question.Answer}");
		yield return new WaitForSeconds(0.75f);
		Hint.ShowContinueHint();
		yield return new WaitUntil(() => base.HasFocus && InputManager.AnyButtonDown);
		Hint.HideHints();
		Options.ExitAllButtons();
		yield return new WaitForSeconds(0.5f);
		Options.ClearButtons();
		selectedQuestion = question;
	}

	private IEnumerator ShowTortureOptions()
	{
		AddTortureOption(shouldTorture: true);
		yield return new WaitForSeconds(0.1f);
		AddTortureOption(shouldTorture: false);
		yield return new WaitForSeconds(0.5f);
		if (GameSettings.Current.Tutorial.GangTortureEnabled && !GameSettings.Current.Tutorial.GangTortureShown)
		{
			BaseWindowSingleton<DeputyGenericTutorialWindow>.Instance.Show(TextDatabase.GetLocalizedText("GangTortureTutorialMessage3"), showDarkScreen: true, null);
		}
		yield return new WaitUntil(() => base.HasFocus);
		Options.SelectList();
	}

	private void AddTortureOption(bool shouldTorture)
	{
		string text = null;
		text = ((!shouldTorture) ? TextDatabase.GetLocalizedText("EndInterrogation") : TextDatabase.GetLocalizedText("StartTorture"));
		Options.AddNewButton(text, delegate
		{
			StartCoroutine(SelectTortureOption(shouldTorture));
		});
	}

	private IEnumerator SelectTortureOption(bool shouldTorture)
	{
		yield return new WaitForSeconds(0.75f);
		if (shouldTorture)
		{
			StartCoroutine(AcceptTortureOptions(shouldTorture));
			yield break;
		}
		Options.ExitAllButtons();
		yield return new WaitForSeconds(0.5f);
		Options.ClearButtons();
		bool shouldTorture2 = default(bool);
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("StopTortureConfirmationMessage"), delegate(bool sure)
		{
			if (sure)
			{
				Options.ClearButtons();
				StartCoroutine(AcceptTortureOptions(shouldTorture2));
			}
			else
			{
				StartCoroutine(ShowTortureOptions());
			}
		});
	}

	private IEnumerator AcceptTortureOptions(bool shouldTorture)
	{
		Answer.Hide();
		Options.ExitAllButtons();
		yield return new WaitForSeconds(0.5f);
		Options.ClearButtons();
		if (shouldTorture)
		{
			TortureScreen.Show(interrogation, delegate
			{
				if (interrogation.IsTortureSuccessful)
				{
					BaseWindowSingleton<InterrogationConfessionWindow>.Instance.Show(interrogation.Confession, delegate
					{
						StartCoroutine(ShowGangScreenCoroutine());
					});
				}
				else
				{
					StartCoroutine(ShowGangScreenCoroutine());
				}
			});
		}
		else
		{
			interrogation.Fail();
			StartCoroutine(ShowGangScreenCoroutine());
		}
	}

	private IEnumerator ShowGangScreenCoroutine()
	{
		if (GameSettings.Current.Tutorial.GangTortureEnabled && !GameSettings.Current.Tutorial.GangTortureShown)
		{
			GameSettings.Current.Tutorial.GangTortureShown = true;
			GameSettings.Current.Save();
		}
		ScreenFade.FadeOut();
		yield return new WaitForSeconds(0.5f);
		Close();
		BaseWindowSingleton<GangScreen>.Instance.Show(interrogation.Gang);
		yield return new WaitForSeconds(0.5f);
		ScreenFade.FadeIn();
	}
}
