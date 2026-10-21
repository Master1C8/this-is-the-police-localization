using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class NewspaperScreen : MonoBehaviour
{
	[SerializeField]
	private Newspaper[] Newspapers;

	[SerializeField]
	private GameObject CupSteam;

	[SerializeField]
	private GameObject EveningLight;

	[SerializeField]
	private Button GoToWorkButton;

	[SerializeField]
	private Button GoButton;

	[SerializeField]
	private AudioSource AudioSource;

	[SerializeField]
	private AudioClip MorningSound;

	[SerializeField]
	private AudioClip WintergSound;

	[SerializeField]
	private AudioClip EveningSound;

	private bool goingToWork;

	private bool showingEnding;

	public void GoToWork()
	{
		if (!goingToWork)
		{
			goingToWork = true;
			DayStartScreen.GoToWork();
		}
	}

	public void ShowEnding()
	{
		if (!showingEnding)
		{
			showingEnding = true;
			DayStartScreen.ShowEnding();
		}
	}

	private void Awake()
	{
		Newspaper[] newspapers = Newspapers;
		foreach (Newspaper newspaper in newspapers)
		{
			newspaper.gameObject.SetActive(value: false);
		}
		CupSteam.SetActive(value: false);
		EveningLight.SetActive(value: false);
		GoToWorkButton.gameObject.SetActive(value: false);
		GoButton.gameObject.SetActive(value: false);
	}

	private IEnumerator Start()
	{
		if (GameManager.State.Day != GameParametersDatabase.Instance.NumDays)
		{
			CupSteam.SetActive(value: true);
			GoToWorkButton.gameObject.SetActive(value: true);
			GoToWorkButton.interactable = false;
		}
		else
		{
			EveningLight.SetActive(value: true);
			GoButton.gameObject.SetActive(value: true);
			GoButton.interactable = false;
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.NumDays)
		{
			EveningSound.Play(AudioSource);
		}
		else if (GameManager.State.IsSnowing)
		{
			WintergSound.Play(AudioSource);
		}
		else
		{
			MorningSound.Play(AudioSource);
		}
		for (int i = 0; i < Newspapers.Length; i++)
		{
			Newspaper newspaper = Newspapers[i];
			newspaper.gameObject.SetActive(value: true);
			newspaper.Initialize(GameManager.State.Newspapers.GetNewspaperTitle((NewspaperTypes)i));
			yield return new WaitForSeconds(Random.Range(0.4f, 0.9f));
		}
		if (GameManager.State.Day != GameParametersDatabase.Instance.NumDays)
		{
			GoToWorkButton.interactable = true;
			yield break;
		}
		AchievementsManager.UnlockAchievement(Achievements.SinkingPequod);
		GoButton.interactable = true;
	}
}
