using TMPro;
using UnityEngine;

public class OptionsListItem : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshProUGUI TextMesh;

	private static int IsLeftParam = Animator.StringToHash("IsLeft");

	private static int IsRightParam = Animator.StringToHash("IsRight");

	private static int GoCenteraram = Animator.StringToHash("GoCenterImmediately");

	public string Text
	{
		get
		{
			return TextMesh.text;
		}
		set
		{
			TextMesh.text = value;
		}
	}

	public bool IsInTransition => Animator.IsInTransition(0);

	public void GoToLeft()
	{
		if (base.gameObject.activeInHierarchy)
		{
			Animator.SetBool(IsLeftParam, value: true);
			Animator.SetBool(IsRightParam, value: false);
		}
	}

	public void GoToRight()
	{
		if (base.gameObject.activeInHierarchy)
		{
			Animator.SetBool(IsLeftParam, value: false);
			Animator.SetBool(IsRightParam, value: true);
		}
	}

	public void GoToCenter()
	{
		if (base.gameObject.activeInHierarchy)
		{
			Animator.SetBool(IsLeftParam, value: false);
			Animator.SetBool(IsRightParam, value: false);
		}
	}

	public void GoToCenterImmediately()
	{
		if (base.gameObject.activeInHierarchy)
		{
			Animator.SetTrigger(GoCenteraram);
			Animator.SetBool(IsLeftParam, value: false);
			Animator.SetBool(IsRightParam, value: false);
		}
	}

	private void Reset()
	{
		Animator = GetComponent<Animator>();
		TextMesh = GetComponent<TextMeshProUGUI>();
	}
}
