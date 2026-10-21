using TMPro;
using UnityEngine;

public class ShootingTimer : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI TimeText;

	[SerializeField]
	private AudioSource LowTimeSound;

	[SerializeField]
	private AudioSource TimeoutSound;

	private float time;

	private bool started;

	private int previousSeconds = -1;

	public float CurrentTime
	{
		get
		{
			return time;
		}
		set
		{
			SetTime(value);
		}
	}

	public bool TimedOut { get; private set; }

	public void StartTimer()
	{
		started = true;
	}

	private void Start()
	{
		CurrentTime = GameParametersDatabase.Instance.SandboxShootingTime;
	}

	private void Update()
	{
		if (started && !WindowManager.AnyWindowOpen && !TimedOut)
		{
			CurrentTime -= Time.deltaTime;
			if (CurrentTime < 5f && !LowTimeSound.isPlaying)
			{
				LowTimeSound.Play();
			}
			if (CurrentTime <= 0f)
			{
				TimedOut = true;
				TimeoutSound.Play();
				LowTimeSound.Stop();
			}
		}
	}

	private void SetTime(float time)
	{
		this.time = Mathf.Clamp(time, 0f, GameParametersDatabase.Instance.SandboxShootingTime);
		int num = (int)time;
		if (num != previousSeconds)
		{
			TimeText.text = $"{num / 60:00}:{num % 60:00}";
		}
		previousSeconds = num;
	}
}
