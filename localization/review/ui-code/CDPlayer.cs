using System;
using TMPro;
using UnityEngine;

public class CDPlayer : BaseMusicPlayerObject
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshPro LCDText;

	[SerializeField]
	private CDOnPlayer CD;

	private bool isPlaying;

	private Action openCallback;

	private static int OpenHash = Animator.StringToHash("Open");

	private bool isOpen;

	private Action closeCallback;

	private static int CloseHash = Animator.StringToHash("Close");

	private static int LCDIsBlinkingHash = Animator.StringToHash("LCDIsBlinking");

	public override void PutOn(Vinyl vinyl, Action flyInCallback, Action playCallback)
	{
		if (isPlaying)
		{
			CD.gameObject.SetActive(value: true);
			CD.Initialize(MusicManager.Instance.CurrentMusic);
			CD.BeOnPlayer();
			Open(delegate
			{
				CD.FlyOut(delegate
				{
					FlyIn(vinyl, playCallback);
					flyInCallback();
				});
			});
		}
		else
		{
			Open(delegate
			{
				FlyIn(vinyl, playCallback);
				flyInCallback();
			});
		}
	}

	public void OnOpenAnimationEnded()
	{
		if (openCallback != null)
		{
			openCallback();
			openCallback = null;
		}
	}

	public void OnCloseAnimationEnded()
	{
		if (closeCallback != null)
		{
			closeCallback();
			closeCallback = null;
		}
		isOpen = false;
	}

	private void OnEnable()
	{
		CD.gameObject.SetActive(value: false);
		if (MusicManager.Instance.IsPlaying)
		{
			isPlaying = true;
		}
	}

	private void Open(Action callback)
	{
		openCallback = callback;
		Animator.SetTrigger(OpenHash);
		isOpen = true;
	}

	private void Close(Action callback)
	{
		closeCallback = callback;
		Animator.SetTrigger(CloseHash);
	}

	private void FlyIn(Vinyl vinyl, Action playCallback)
	{
		CD.gameObject.SetActive(value: true);
		CD.Initialize(vinyl);
		CD.FlyIn(delegate
		{
			Close(delegate
			{
				CD.gameObject.SetActive(value: false);
				playCallback();
				isPlaying = true;
			});
		});
	}

	private void Update()
	{
		UpdateLCD();
	}

	private void UpdateLCD()
	{
		Animator.SetBool(LCDIsBlinkingHash, isOpen || !isPlaying);
		if (isOpen)
		{
			LCDText.text = " EJECT ";
		}
		else if (isPlaying)
		{
			if (MusicManager.Instance.CurrentTime < 1f)
			{
				LCDText.text = " PLAY  ";
				return;
			}
			int num = Mathf.FloorToInt(MusicManager.Instance.CurrentTime / 60f);
			int num2 = Mathf.FloorToInt(MusicManager.Instance.CurrentTime % 60f);
			LCDText.text = $" {num:00}:{num2:00} ";
		}
		else
		{
			LCDText.text = " 00:00 ";
		}
	}
}
