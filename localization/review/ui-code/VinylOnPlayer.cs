using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VinylOnPlayer : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private Image Image;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Artist;

	private float speed;

	private Action flyInCallback;

	private Action flyOutCallback;

	private static int FlyInParam = Animator.StringToHash("FlyIn");

	private static int IsVisibleParam = Animator.StringToHash("IsVisible");

	private static int RotationSpeedParam = Animator.StringToHash("RotationSpeed");

	private static int ResetRotationParam = Animator.StringToHash("ResetRotation");

	public float Speed
	{
		get
		{
			return speed;
		}
		set
		{
			speed = Mathf.Clamp01(value);
			Animator.SetFloat(RotationSpeedParam, speed);
		}
	}

	public bool DiskIsOn { get; private set; }

	public void PutOnPlayer(Vinyl vinyl, Action flyInCallback, Action putOnCallback)
	{
		if (DiskIsOn)
		{
			FlyOut(delegate
			{
				flyInCallback();
				FlyIn(vinyl, putOnCallback);
			});
		}
		else
		{
			flyInCallback();
			FlyIn(vinyl, putOnCallback);
		}
	}

	public void PutOnPlayerInstantly(Vinyl vinyl)
	{
		if (!DiskIsOn)
		{
			Initialize(vinyl);
			DiskIsOn = true;
			Speed = 1f;
			Animator.SetBool(IsVisibleParam, value: true);
		}
	}

	public void OnDiskFlyInAnimationComplete()
	{
		DiskIsOn = true;
		Action action = flyInCallback;
		if (action != null)
		{
			flyInCallback = null;
			action();
		}
	}

	public void OnDiskFlyOutAnimationComplete()
	{
		DiskIsOn = false;
		Action action = flyOutCallback;
		if (action != null)
		{
			Animator.SetTrigger(ResetRotationParam);
			flyOutCallback = null;
			action();
		}
	}

	private void Initialize(Vinyl vinyl)
	{
		Image.color = vinyl.VinylColor;
		Title.text = vinyl.Title;
		Artist.text = vinyl.Artist;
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

	private void FlyIn(Vinyl vinyl, Action callback)
	{
		flyInCallback = callback;
		Initialize(vinyl);
		Animator.SetBool(IsVisibleParam, value: true);
		Animator.SetTrigger(FlyInParam);
	}

	private void FlyOut(Action callback)
	{
		Speed = 0f;
		flyOutCallback = callback;
		Animator.SetBool(IsVisibleParam, value: false);
	}

	private void OnDisable()
	{
		DiskIsOn = false;
	}

	private void Awake()
	{
	}
}
