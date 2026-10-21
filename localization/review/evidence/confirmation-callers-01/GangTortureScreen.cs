using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GangTortureScreen : MonoBehaviour
{
	[SerializeField]
	private GameObject InterrogationBackground;

	[SerializeField]
	private GameObject RootObject;

	[SerializeField]
	private Animator BackgroundAnimator;

	[SerializeField]
	private Animator StatsAnimator;

	[SerializeField]
	private Image Portrait;

	[SerializeField]
	private HealthBar HP;

	[SerializeField]
	private HealthBar WP;

	[SerializeField]
	private TortureButtonManager ButtonManager;

	[SerializeField]
	private AudioSource SoundOutput;

	[SerializeField]
	private Button StopTortureButton;

	private GangInterrogation interrogation;

	private Action callback;

	private bool waitingForAction;

	public void Show(GangInterrogation interrogation, Action callback)
	{
		this.interrogation = interrogation;
		this.callback = callback;
		Portrait.sprite = interrogation.Portrait;
		StartCoroutine(TortureCoroutine());
	}

	public void StopTorture()
	{
		if (interrogation.Failed)
		{
			return;
		}
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("StopTortureConfirmationMessage"), delegate(bool agree)
		{
			if (agree)
			{
				FailAndStopTorture();
			}
		});
	}

	private void Awake()
	{
		RootObject.SetActive(value: false);
	}

	private IEnumerator TortureCoroutine()
	{
		ScreenFade.FadeOut();
		yield return new WaitForSeconds(0.5f);
		InterrogationBackground.SetActive(value: false);
		RootObject.SetActive(value: true);
		ScreenFade.FadeIn();
		yield return new WaitForSeconds(0.5f);
		BackgroundAnimator.SetTrigger("TurnOn");
		yield return new WaitForSeconds(1.5f);
		BackgroundAnimator.SetTrigger("TurnOnLamp");
		yield return new WaitForSeconds(1f);
		HP.FillBar();
		WP.FillBar();
		StatsAnimator.SetBool("IsVisible", value: true);
		yield return new WaitForSeconds(0.5f);
		if (GameSettings.Current.Tutorial.GangTortureEnabled && !GameSettings.Current.Tutorial.GangTortureShown)
		{
			BaseWindowSingleton<DeputyGenericTutorialWindow>.Instance.Show(TextDatabase.GetLocalizedText("GangTortureTutorialMessage4"), showDarkScreen: true, null);
		}
		ButtonManager.Initialize(interrogation, OnTortureUsed);
		while (true)
		{
			if (interrogation.Failed)
			{
				if (interrogation.IsDead)
				{
					StartCoroutine(DeathCoroutine());
				}
				yield break;
			}
			if (interrogation.HasFainted && !interrogation.IsReanimated)
			{
				StartCoroutine(ShowReaimateOptionsCoroutine());
			}
			else
			{
				if (interrogation.IsTortureSuccessful)
				{
					break;
				}
				ButtonManager.EnableOptions();
			}
			waitingForAction = true;
			yield return new WaitWhile(() => waitingForAction);
		}
		callback();
	}

	private void OnTortureUsed(TortureOption torture)
	{
		ButtonManager.DisableOptions();
		StartCoroutine(UseTorture(torture));
	}

	private IEnumerator UseTorture(TortureOption torture)
	{
		BackgroundAnimator.SetTrigger("TurnOffLamp");
		yield return new WaitForSeconds(1f);
		if (torture.Type == GangTortureTypes.LightSwitch)
		{
			BackgroundAnimator.SetTrigger("TurnOff");
			yield return new WaitForSeconds(1f);
		}
		SoundOutput.PlayOneShot(torture.Sound);
		yield return new WaitForSeconds(5f);
		if (torture.Type == GangTortureTypes.LightSwitch)
		{
			BackgroundAnimator.SetTrigger("TurnOn");
			yield return new WaitForSeconds(1f);
		}
		interrogation.UseTorture(torture);
		StatsAnimator.SetTrigger("Shake");
		HP.AnimateToNewValue(interrogation.HP);
		WP.AnimateToNewValue(interrogation.WP);
		yield return new WaitForSeconds(1f);
		BackgroundAnimator.SetTrigger("TurnOnLamp");
		yield return new WaitForSeconds(1f);
		yield return new WaitForSeconds(1f);
		yield return new WaitUntil(() => BaseWindowSingleton<GangInterrogationScreen>.Instance.HasFocus && !SoundOutput.isPlaying);
		waitingForAction = false;
	}

	private IEnumerator ShowReaimateOptionsCoroutine()
	{
		bool waiting = true;
		BaseWindowSingleton<ReanimateMessageWindow>.Instance.Show(delegate(bool reanimate)
		{
			if (reanimate)
			{
				interrogation.Reanimate();
				HP.AnimateToNewValue(interrogation.HP);
				WP.AnimateToNewValue(interrogation.WP);
				waiting = false;
			}
			else
			{
				FailAndStopTorture();
				waiting = false;
			}
		});
		yield return new WaitWhile(() => waiting);
		yield return new WaitForSeconds(0.5f);
		waitingForAction = false;
	}

	private IEnumerator DeathCoroutine()
	{
		StopTortureButton.interactable = false;
		BackgroundAnimator.SetTrigger("TurnOffLamp");
		yield return new WaitForSeconds(1f);
		MapWindowManager.OverlayScreenBlurEffect.IsBlurred = true;
		yield return new WaitForSeconds(1f);
		BaseWindowSingleton<GangInterrogationMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("TortureDeadTitle"), TextDatabase.GetLocalizedText("TortureDeadMessage"), "Messages/Gangs/TortureDeath", delegate
		{
			callback();
			MapWindowManager.OverlayScreenBlurEffect.IsBlurred = false;
			StopTortureButton.interactable = true;
		});
	}

	private void FailAndStopTorture()
	{
		interrogation.Fail();
		callback();
	}
}
