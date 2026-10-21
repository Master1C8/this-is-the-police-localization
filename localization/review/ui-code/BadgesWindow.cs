using System.Collections;
using TMPro;
using UnityEngine;

public class BadgesWindow : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI NumBadges;

	[SerializeField]
	private TextMeshProUGUI AdditionalBadges;

	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private bool IsShiftStart;

	private int previousNumBadges = -1;

	private bool canBeUpdated;

	private static BadgesWindow instance;

	public static void Show()
	{
		instance.StartCoroutine(instance.ShowWithAnimation());
	}

	private void UpdateInfo()
	{
		if (GameManager.GameInitialized && canBeUpdated && previousNumBadges != GameManager.State.Badges)
		{
			NumBadges.text = GameManager.State.Badges.ToString();
			if (GameManager.State.Badges == 0)
			{
				NumBadges.gameObject.SetActive(value: false);
				Animator.SetBool("IsVisible", value: false);
			}
			previousNumBadges = GameManager.State.Badges;
		}
	}

	public void OnUpdateBadgeCount()
	{
		NumBadges.text = GameManager.State.Badges.ToString();
		canBeUpdated = true;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Update()
	{
		UpdateInfo();
	}

	private IEnumerator ShowWithAnimation()
	{
		yield return new WaitForSeconds(0.1f);
		if (GameManager.State.Badges > 0)
		{
			Animator.SetBool("IsVisible", value: true);
			if (IsShiftStart && GameManager.State.IsStartOfTheWeek && GameManager.State.Day != 1)
			{
				int newBadges = 1;
				NumBadges.text = (GameManager.State.Badges - newBadges).ToString();
				AdditionalBadges.text = "+" + newBadges;
				yield return new WaitForSeconds(0.5f);
				Animator.SetTrigger("NewBadge");
			}
			else
			{
				canBeUpdated = true;
			}
		}
	}
}
