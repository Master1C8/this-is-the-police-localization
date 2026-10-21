using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DebugDayChanger : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI ValueText;

	private int day = 1;

	public void Add()
	{
		day++;
		day = Mathf.Clamp(day, 1, 180);
		UpdateText();
	}

	public void Subtract()
	{
		day--;
		day = Mathf.Clamp(day, 1, 180);
		UpdateText();
	}

	public void Apply()
	{
		if (!GameManager.GameInitialized)
		{
			return;
		}
		ScreenFade.FadeOut(delegate
		{
			GameManager.GameOver();
			GameManager.TryLoadingProgress(null);
			MusicManager.Instance.StopMusic(0f);
			if (SceneManager.GetActiveScene().name == "DayStart")
			{
				GameManager.State.Day = day - 1;
			}
			else
			{
				GameManager.State.Day = day;
			}
			if (SceneManager.GetActiveScene().name == "Map")
			{
				if (GameManager.State.PressConference.HasPressConference)
				{
					SceneManager.LoadScene("PressConference");
				}
				else if (GameManager.State.SpecialEvents.HasHearing)
				{
					SceneManager.LoadScene("Hearing");
				}
				else
				{
					SceneManager.LoadScene(SceneManager.GetActiveScene().name);
				}
			}
			else
			{
				SceneManager.LoadScene(SceneManager.GetActiveScene().name);
			}
			ScreenFade.FadeIn();
		});
	}

	public void UpdateValue()
	{
		if (GameManager.GameInitialized)
		{
			day = GameManager.State.Day;
			UpdateText();
		}
	}

	private void Start()
	{
		SceneManager.sceneLoaded += SceneLoaded;
		if (GameManager.GameInitialized)
		{
			day = GameManager.State.Day;
			UpdateText();
		}
	}

	private void OnDestroy()
	{
		SceneManager.sceneLoaded -= SceneLoaded;
	}

	private void SceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (GameManager.GameInitialized)
		{
			day = GameManager.State.Day;
			UpdateText();
		}
	}

	private void UpdateText()
	{
		ValueText.text = day.ToString();
	}
}
