using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityStandardAssets.CinematicEffects;

public class ScreenFade : MonoBehaviour
{
	private const float fadeSpeed = 1.5f;

	[SerializeField]
	private float StartupFadeInDelay = 0.5f;

	[SerializeField]
	private Animator SaveMessageAnimator;

	[SerializeField]
	private LensAberrations LenseAberration;

	[SerializeField]
	private FullScreenMessageWindow FullScreenMessage;

	[SerializeField]
	private CanvasGroup CanvasGroup;

	private static int postEffectsQuality = 2;

	private static bool aberrationEffectEnabled;

	private static Action fadeInCallback;

	private static Action fadeOutCallback;

	private static int showHandle = Animator.StringToHash("Show");

	private static int hideHandle = Animator.StringToHash("Hide");

	private bool fadeInEnded;

	private bool fadeOutEnded = true;

	private static ScreenFade instance;

	private Animator animator;

	private static int isVisibleHandle = Animator.StringToHash("IsVisible");

	private float defaultDistortion;

	private float defaultScale;

	private float visibility;

	private bool isFadingIn;

	private float life;

	public static int PostEffectsQuality
	{
		get
		{
			return postEffectsQuality;
		}
		set
		{
			postEffectsQuality = value;
			if (!(instance == null))
			{
				UpdateLenseAberrationEffect();
			}
		}
	}

	public static bool AberrationEffectEnabled
	{
		get
		{
			return aberrationEffectEnabled;
		}
		set
		{
			aberrationEffectEnabled = value;
			if (!(instance == null))
			{
				UpdateLenseAberrationEffect();
			}
		}
	}

	public static bool DistortionEnabled
	{
		get
		{
			if (instance == null)
			{
				return false;
			}
			return instance.LenseAberration.distortion.enabled;
		}
		set
		{
			if (instance == null)
			{
				return;
			}
			if (value)
			{
				if (!instance.LenseAberration.distortion.enabled)
				{
					instance.StartCoroutine(instance.EnableLenseDistortion());
				}
			}
			else if (instance.LenseAberration.distortion.enabled)
			{
				instance.StartCoroutine(instance.DisableLenseDistortion());
			}
		}
	}

	public static bool FullscreenMessageVisible { get; private set; }

	public static BaseWindow GetFullScreenMessageWindow()
	{
		if (instance == null)
		{
			return null;
		}
		return instance.FullScreenMessage;
	}

	public static void FadeIn(Action callback = null)
	{
		if (instance == null || instance.fadeInEnded)
		{
			instance.animator.SetBool(isVisibleHandle, value: false);
			instance.isFadingIn = true;
			callback?.Invoke();
		}
		else
		{
			instance.fadeInEnded = false;
			instance.fadeOutEnded = false;
			SetFadeInCallback(callback);
			instance.animator.SetBool(isVisibleHandle, value: false);
			instance.isFadingIn = true;
		}
	}

	private static void SetFadeInCallback(Action newCallback)
	{
		if (fadeInCallback != null)
		{
			if (newCallback != null)
			{
				Action oldCallback = fadeInCallback;
				fadeInCallback = delegate
				{
					oldCallback();
					newCallback();
				};
			}
		}
		else
		{
			fadeInCallback = newCallback;
		}
	}

	public static void FadeOut(Action callback = null)
	{
		if (instance == null || instance.fadeOutEnded)
		{
			instance.animator.SetBool(isVisibleHandle, value: true);
			instance.isFadingIn = false;
			callback?.Invoke();
		}
		else
		{
			instance.fadeInEnded = false;
			instance.fadeOutEnded = false;
			SetFadeoutCallback(callback);
			instance.animator.SetBool(isVisibleHandle, value: true);
			instance.isFadingIn = false;
		}
	}

	private static void SetFadeoutCallback(Action newCallback)
	{
		if (fadeOutCallback != null)
		{
			if (newCallback != null)
			{
				Action oldCallback = fadeOutCallback;
				fadeOutCallback = delegate
				{
					oldCallback();
					newCallback();
				};
			}
		}
		else
		{
			fadeOutCallback = newCallback;
		}
	}

	public static void ShowSaveMessage()
	{
		instance.SaveMessageAnimator.SetTrigger(showHandle);
	}

	public static void HideSaveMessage()
	{
		instance.SaveMessageAnimator.SetTrigger(hideHandle);
	}

	public static void ShowFullScreenMessage(string message, string option1, string option2, Action<int> callback)
	{
		if (!(instance == null) && !FullscreenMessageVisible)
		{
			FullscreenMessageVisible = true;
			FadeOut(delegate
			{
				instance.CanvasGroup.interactable = true;
				instance.CanvasGroup.blocksRaycasts = true;
				instance.FullScreenMessage.Show(message, option1, option2, callback);
			});
		}
	}

	public static void HideFullScreenMessage(Action callback = null)
	{
		if (instance == null || !instance.FullScreenMessage.IsOpen)
		{
			FullscreenMessageVisible = false;
			if (callback != null)
			{
				callback();
			}
			return;
		}
		instance.CanvasGroup.interactable = false;
		instance.CanvasGroup.blocksRaycasts = false;
		instance.FullScreenMessage.Hide(delegate
		{
			FullscreenMessageVisible = false;
			if (callback != null)
			{
				callback();
			}
		});
	}

	[ContextMenu("ShowTestMessage")]
	public void ShowTestMessage()
	{
		ShowFullScreenMessage("Message", "Close", string.Empty, delegate
		{
			HideFullScreenMessage();
			FadeIn();
		});
	}

	public void FadeInEnded()
	{
		fadeOutEnded = false;
		fadeInEnded = true;
		Action action = fadeInCallback;
		if (action != null)
		{
			fadeInCallback = null;
			action();
		}
	}

	public void FadeOutEnded()
	{
		fadeInEnded = false;
		fadeOutEnded = true;
		Action action = fadeOutCallback;
		if (action != null)
		{
			fadeOutCallback = null;
			action();
		}
	}

	private void Awake()
	{
		if (instance != null && instance != this)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		animator = GetComponent<Animator>();
		animator.SetBool(isVisibleHandle, value: true);
		defaultDistortion = LenseAberration.distortion.amount;
		defaultScale = LenseAberration.distortion.scale;
		SetDistortion(0f, 1f);
		instance = this;
		SceneManager.sceneLoaded += SceneLoaded;
	}

	private void OnDestroy()
	{
		SceneManager.sceneLoaded -= SceneLoaded;
	}

	private void SceneLoaded(Scene scene, LoadSceneMode mode)
	{
		Invoke("FadeInAfterSceneLoad", StartupFadeInDelay);
	}

	private void FadeInAfterSceneLoad()
	{
		FadeIn();
	}

	private IEnumerator Start()
	{
		UpdateLenseAberrationEffect();
		yield return new WaitForSeconds(StartupFadeInDelay);
		FadeIn();
	}

	private void Update()
	{
		if (isFadingIn)
		{
			visibility += Time.deltaTime * 1.5f;
		}
		else
		{
			visibility -= Time.deltaTime * 1.5f;
		}
		visibility = Mathf.Clamp01(visibility);
		AudioManager.SetScreenVisibility(visibility);
	}

	private IEnumerator EnableLenseDistortion()
	{
		float distortion = 0f;
		float scale = 1f;
		for (float time = 0f; time < 1f; time += Time.deltaTime * 2f)
		{
			distortion = Mathf.SmoothStep(0f, defaultDistortion, time);
			scale = Mathf.SmoothStep(1f, defaultScale, time);
			SetDistortion(distortion, scale);
			yield return 0;
		}
		SetDistortion(defaultDistortion, defaultScale);
	}

	private IEnumerator DisableLenseDistortion()
	{
		float distortion = defaultDistortion;
		float scale = defaultScale;
		for (float time = 0f; time < 1f; time += Time.deltaTime * 2f)
		{
			distortion = Mathf.SmoothStep(defaultDistortion, 0f, time);
			scale = Mathf.SmoothStep(defaultScale, 1f, time);
			SetDistortion(distortion, scale);
			yield return 0;
		}
		SetDistortion(0f, 1f);
	}

	private void SetDistortion(float amount, float scale)
	{
		LenseAberration.distortion.amount = amount;
		LenseAberration.distortion.scale = scale;
		LenseAberration.distortion.enabled = amount > 0f;
	}

	private static void UpdateLenseAberrationEffect()
	{
		switch (postEffectsQuality)
		{
		case 0:
			instance.LenseAberration.enabled = false;
			break;
		case 1:
			instance.LenseAberration.enabled = true;
			instance.LenseAberration.chromaticAberration.enabled = false;
			break;
		case 2:
			instance.LenseAberration.enabled = true;
			instance.LenseAberration.chromaticAberration.enabled = true;
			break;
		}
		float num = (float)Screen.width / 1920f;
		instance.LenseAberration.chromaticAberration.tangential = 0.3f * num;
		instance.LenseAberration.vignette.blur = 0.1f * num;
		instance.LenseAberration.chromaticAberration.enabled = aberrationEffectEnabled && postEffectsQuality >= 2;
		if (!aberrationEffectEnabled || postEffectsQuality < 1)
		{
			instance.LenseAberration.vignette.blur = 0f;
		}
	}
}
