using System;
using SVGImporter;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BuyGlassesWindow : BaseWindow
{
	[SerializeField]
	private GlassesItem[] Items;

	[SerializeField]
	private Button PreviousButton;

	[SerializeField]
	private Button NextButton;

	[SerializeField]
	private StoryTextField Comments;

	[SerializeField]
	private SVGAsset BoughtGlassesBox;

	[SerializeField]
	private ShoppingItemMessageWindow BoughtMessageWindowPrefab;

	private int currentIndex;

	private float timeSinceLastChange = 1f;

	public void Show(int index)
	{
		base.Open();
		SetPositions(index);
	}

	public void NextItem()
	{
		if (currentIndex != Items.Length - 1 && !(timeSinceLastChange < 0.5f))
		{
			timeSinceLastChange = 0f;
			Items[currentIndex].GoToLeft();
			Items[++currentIndex].GoToLeft();
			UpdateUI();
		}
	}

	public void PreviousItem()
	{
		if (currentIndex > 0 && !(timeSinceLastChange < 0.5f))
		{
			timeSinceLastChange = 0f;
			Items[currentIndex].GoToRight();
			Items[--currentIndex].GoToRight();
			UpdateUI();
		}
	}

	public void Buy()
	{
		Close();
		ShoppingItemMessageWindow shoppingItemMessageWindow = UnityEngine.Object.Instantiate(BoughtMessageWindowPrefab);
		DayStartScreen.PutOnOverlayCanvas(shoppingItemMessageWindow.transform, fitToScreen: true);
		shoppingItemMessageWindow.Show(BoughtGlassesBox, TextDatabase.GetLocalizedText("GlassesBoughtMessage"), delegate
		{
			StoryScenePlayer.PlayScene("SGLASSES", delegate
			{
				AchievementsManager.UnlockAchievement(Achievements.AhabsProsthesis);
				GameLevelManager.LoadLevel("DayStart", checkpoint: true);
			});
		});
	}

	protected override void Update()
	{
		base.Update();
		timeSinceLastChange += Time.deltaTime;
		if (timeSinceLastChange > 0.5f)
		{
			float axisRaw = InputManager.GetAxisRaw("Horizontal");
			if (axisRaw > 0.75f)
			{
				NextButton.OnPointerClick(new PointerEventData(EventSystem.current));
			}
			else if (axisRaw < -0.75f)
			{
				PreviousButton.OnPointerClick(new PointerEventData(EventSystem.current));
			}
		}
	}

	private void SetPositions(int index)
	{
		switch (index)
		{
		case 0:
			Items[1].Location = GlassesLocation.Right;
			Items[2].Location = GlassesLocation.Right;
			break;
		case 1:
			Items[0].Location = GlassesLocation.Left;
			Items[2].Location = GlassesLocation.Right;
			break;
		case 2:
			Items[0].Location = GlassesLocation.Left;
			Items[1].Location = GlassesLocation.Left;
			break;
		default:
			throw new ApplicationException("Invalid index: " + index);
		}
		currentIndex = index;
		UpdateUI();
	}

	private void UpdateUI()
	{
		PreviousButton.interactable = currentIndex > 0;
		NextButton.interactable = currentIndex < Items.Length - 1;
		Comments.Hide();
		Invoke("ShowComment", 0.5f);
	}

	private void ShowComment()
	{
		Comments.Show(TextDatabase.GetLocalizedText("GlassesComment" + (currentIndex + 1)));
	}
}
