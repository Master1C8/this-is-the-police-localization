using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CDOnPlayer : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Artist;

	[SerializeField]
	private Image Image;

	private static int OnPlayerHash = Animator.StringToHash("OnPlayer");

	private Action flyInCallback;

	private static int FlyInHash = Animator.StringToHash("FlyIn");

	private Action flyOutCallback;

	private static int FlyOutHash = Animator.StringToHash("FlyOut");

	public void Initialize(Vinyl vinyl)
	{
		Title.text = vinyl.Title;
		Artist.text = vinyl.Artist;
		Image.color = vinyl.VinylColor;
		if (vinyl.VinylColor.grayscale < 0.5f)
		{
			Title.color = Color.white;
			Artist.color = Color.white;
		}
		else
		{
			Title.color = Color.black;
			Artist.color = Color.black;
		}
	}

	public void BeOnPlayer()
	{
		Animator.SetTrigger(OnPlayerHash);
	}

	public void FlyIn(Action callback)
	{
		flyInCallback = callback;
		Animator.SetTrigger(FlyInHash);
	}

	public void OnFlyInAnimationCompleted()
	{
		Action action = flyInCallback;
		if (action != null)
		{
			flyInCallback = null;
			action();
		}
	}

	public void FlyOut(Action callback)
	{
		flyOutCallback = callback;
		Animator.SetTrigger(FlyOutHash);
	}

	public void OnFlyOutAnimationCompleted()
	{
		Action action = flyOutCallback;
		if (action != null)
		{
			flyOutCallback = null;
			action();
		}
	}
}
