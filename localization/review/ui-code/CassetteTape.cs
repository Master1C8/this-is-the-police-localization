using System;
using TMPro;
using UnityEngine;

public class CassetteTape : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private MeshRenderer BodyMesh;

	[SerializeField]
	private TextMeshPro Text1;

	[SerializeField]
	private TextMeshPro Text2;

	private Action getOutCallback;

	private static int GetOutHash = Animator.StringToHash("GetOut");

	private Action getInCallback;

	private static int GetInHash = Animator.StringToHash("GetIn");

	public bool IsFrozen { get; set; }

	public void Initialize(Vinyl vinyl)
	{
		Text1.text = vinyl.Title;
		Text2.text = vinyl.Title;
		BodyMesh.material.color = vinyl.VinylColor;
	}

	public void GetOutOfPlayer(Action callback)
	{
		getOutCallback = callback;
		Animator.SetTrigger(GetOutHash);
	}

	public void OnGetOutAnimationCompleted()
	{
		Action action = getOutCallback;
		if (action != null)
		{
			getOutCallback = null;
			action();
		}
	}

	public void GetInThePlayer(Action callback)
	{
		getInCallback = callback;
		Animator.SetTrigger(GetInHash);
	}

	public void OnGetInAnimationCompleted()
	{
		Action action = getInCallback;
		if (action != null)
		{
			getInCallback = null;
			action();
		}
	}

	private void LateUpdate()
	{
		if (IsFrozen)
		{
			base.transform.localPosition = Vector3.zero;
			base.transform.localRotation = Quaternion.identity;
			base.transform.localScale = Vector3.one;
		}
	}
}
