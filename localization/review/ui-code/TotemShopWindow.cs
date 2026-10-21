using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TotemShopWindow : BaseWindowSingleton<TotemShopWindow>
{
	[SerializeField]
	private Image AdvisorPortrait;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Message;

	public void Show(SpecialEvent e)
	{
		Button[] componentsInChildren = GetComponentsInChildren<Button>();
		foreach (Button button in componentsInChildren)
		{
			button.interactable = true;
		}
		Open();
		Message.text = e.AdvisorMessage;
		TotemButton[] componentsInChildren2 = GetComponentsInChildren<TotemButton>();
		foreach (TotemButton totemButton in componentsInChildren2)
		{
			totemButton.Initialize(e);
		}
	}

	public void OnTotemBought()
	{
		Button[] componentsInChildren = GetComponentsInChildren<Button>();
		foreach (Button button in componentsInChildren)
		{
			button.interactable = false;
		}
		Invoke("Close", 1f);
	}
}
