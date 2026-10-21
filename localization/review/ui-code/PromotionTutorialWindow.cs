using System.Collections;
using UnityEngine;

public class PromotionTutorialWindow : GenericTutorialWindow
{
	private const int lastTutorial = 2;

	[SerializeField]
	private PromotionTutorialAnimation PromotionAnimation;

	private bool playingAnimation;

	private int currentTutorial = 1;

	public override void Open()
	{
		base.Open();
		currentTutorial = 1;
		StartCoroutine(UpdateTutorial());
	}

	public void OnProceed()
	{
		if (playingAnimation)
		{
			return;
		}
		if (currentTutorial == 2)
		{
			Close();
			return;
		}
		playingAnimation = true;
		PromotionAnimation.PlayAnimation(delegate
		{
			playingAnimation = false;
			currentTutorial++;
			StartCoroutine(UpdateTutorial());
		});
	}

	private IEnumerator UpdateTutorial()
	{
		if (currentTutorial > 1)
		{
			FadeText(fadeIn: false);
			yield return new WaitForSeconds(0.4f);
		}
		Text.text = TextDatabase.GetLocalizedText($"PromotionTutorial{currentTutorial}");
		if (currentTutorial < 2)
		{
			ButtonText.text = TextDatabase.GetLocalizedText("Proceed");
		}
		else
		{
			ButtonText.text = TextDatabase.GetLocalizedText("Close");
		}
		FadeText(fadeIn: true);
	}

	private void FadeText(bool fadeIn)
	{
		Text.GetComponent<Animator>().SetBool("IsVisible", fadeIn);
		ButtonText.GetComponent<Animator>().SetBool("IsVisible", fadeIn);
	}
}
