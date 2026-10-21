using System.Collections;
using TMPro;
using UnityEngine;

public class GangInterrogationAnswerItem : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	private Animator animator;

	private bool isVisible;

	private void Awake()
	{
		animator = GetComponent<Animator>();
	}

	public void Show(string text)
	{
		if (isVisible)
		{
			StartCoroutine(ShowNewText(text));
			return;
		}
		Text.text = text;
		animator.SetBool("TextIsVisible", value: true);
		animator.SetBool("IsVisible", value: true);
		isVisible = true;
	}

	public void Hide()
	{
		isVisible = false;
		animator.SetBool("IsVisible", value: false);
	}

	private IEnumerator ShowNewText(string text)
	{
		animator.SetBool("TextIsVisible", value: false);
		yield return new WaitForSeconds(0.3f);
		Text.text = text;
		animator.SetBool("TextIsVisible", value: true);
	}
}
