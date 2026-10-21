using TMPro;
using UnityEngine;

public class WCScore : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	private Animator animator;

	private static int ShowHash = Animator.StringToHash("Show");

	public void Show(int score, Vector2 position)
	{
		Text.text = "$ " + score;
		animator.SetTrigger(ShowHash);
		base.transform.position = position;
	}

	private void Awake()
	{
		animator = GetComponent<Animator>();
	}
}
