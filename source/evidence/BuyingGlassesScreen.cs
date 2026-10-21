using System.Collections;
using TMPro;
using UnityEngine;

public class BuyingGlassesScreen : MonoBehaviour
{
	[SerializeField]
	private GameObject Background;

	[SerializeField]
	private ShoppingDayScreen ShoppingScreen;

	[SerializeField]
	private UIGroupNavigation HeadsList;

	[SerializeField]
	private CanvasGroup HeadsListCanvas;

	[SerializeField]
	private Animator QuestionAnimator;

	[SerializeField]
	private TextMeshProUGUI QuestionText;

	[SerializeField]
	private InterrogationOptions Answers;

	[SerializeField]
	private BuyGlassesWindow BuyWindowPrefab;

	[SerializeField]
	private ListHint Hint;

	private int itemIndex;

	public void Buy(int index)
	{
		HeadsListCanvas.interactable = false;
		itemIndex = index;
		Invoke("ShowBuyWindow", 0.1f);
	}

	private void ShowBuyWindow()
	{
		BuyGlassesWindow buyGlassesWindow = Object.Instantiate(BuyWindowPrefab);
		DayStartScreen.PutOnOverlayCanvas(buyGlassesWindow.transform, fitToScreen: true);
		buyGlassesWindow.Show(itemIndex);
	}

	private IEnumerator Start()
	{
		Background.SetActive(value: false);
		ShoppingScreen.gameObject.SetActive(value: true);
		yield return StartCoroutine(ShoppingScreen.DoShopping());
		ShoppingScreen.gameObject.SetActive(value: false);
		Background.SetActive(value: true);
		ScreenFade.FadeIn();
		HeadsListCanvas.interactable = false;
		yield return new WaitForSeconds(1.5f);
		QuestionText.text = TextDatabase.GetLocalizedText("BuyingGlassesGreetings");
		QuestionAnimator.SetBool("IsVisible", value: true);
		QuestionAnimator.SetBool("TextIsVisible", value: true);
		yield return new WaitForSeconds(0.5f);
		Hint.ShowContinueHint();
		yield return new WaitUntil(() => InputManager.AnyButtonDown);
		Hint.HideHints();
		QuestionAnimator.SetBool("IsVisible", value: false);
		yield return new WaitForSeconds(0.5f);
		QuestionText.text = TextDatabase.GetLocalizedText("BuyingGlassesQuestion");
		QuestionAnimator.SetBool("IsVisible", value: true);
		yield return new WaitForSeconds(0.5f);
		bool answerSelected = false;
		for (int i = 0; i < 3; i++)
		{
			Answers.AddNewButton(TextDatabase.GetLocalizedText("BuyingGlassesAnswer" + (i + 1)), delegate
			{
				answerSelected = true;
			});
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(0.5f);
		yield return new WaitWhile(() => WindowManager.AnyWindowOpen);
		Answers.SelectList();
		Hint.ShowSelectHint();
		yield return new WaitUntil(() => answerSelected);
		Hint.HideHints();
		yield return new WaitForSeconds(1f);
		QuestionAnimator.SetBool("IsVisible", value: false);
		Answers.ExitAllButtons();
		yield return new WaitForSeconds(0.75f);
		Answers.ClearButtons();
		HeadsListCanvas.interactable = true;
		HeadsList.Activate(autoActivate: true);
	}
}
