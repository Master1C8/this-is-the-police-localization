using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

public class OptionsList : MonoBehaviour
{
	[SerializeField]
	private Transform ItemsRoot;

	[SerializeField]
	private OptionsListItem ItemTemplate;

	[SerializeField]
	private Selectable ParentElement;

	[SerializeField]
	private Button PreviousButton;

	[SerializeField]
	private Button NextButton;

	[SerializeField]
	private UnityEvent ValueChanged;

	[SerializeField]
	private AudioSource ChangeSound;

	private int currentIndex;

	private List<OptionsListItem> items = new List<OptionsListItem>();

	public int CurrentIndex
	{
		get
		{
			return currentIndex;
		}
		set
		{
			currentIndex = Mathf.Clamp(value, 0, items.Count - 1);
			for (int i = 0; i < items.Count; i++)
			{
				if (i < currentIndex)
				{
					items[i].GoToLeft();
				}
				else if (i > currentIndex)
				{
					items[i].GoToRight();
				}
				else
				{
					items[i].GoToCenterImmediately();
				}
			}
			UpdateButtons();
		}
	}

	public string CurrentItem => items[currentIndex].Text;

	public int Count => items.Count;

	public int AddItem(string text)
	{
		OptionsListItem component = Object.Instantiate(ItemTemplate.gameObject).GetComponent<OptionsListItem>();
		component.transform.SetParent(ItemsRoot);
		component.transform.localScale = Vector3.one;
		component.gameObject.SetActive(value: true);
		component.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
		component.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
		component.Text = text;
		items.Add(component);
		UpdateButtons();
		return items.Count - 1;
	}

	public void NextItem()
	{
		if (Count >= 2 && currentIndex != Count - 1)
		{
			items[currentIndex].GoToLeft();
			currentIndex++;
			items[currentIndex].GoToCenter();
			UpdateButtons();
			ValueChanged.Invoke();
			if (ChangeSound != null)
			{
				ChangeSound.Play();
			}
		}
	}

	public void PreviousItem()
	{
		if (Count >= 2 && currentIndex != 0)
		{
			items[currentIndex].GoToRight();
			currentIndex--;
			items[currentIndex].GoToCenter();
			UpdateButtons();
			ValueChanged.Invoke();
			if (ChangeSound != null)
			{
				ChangeSound.Play();
			}
		}
	}

	public void Clear()
	{
		foreach (OptionsListItem item in items)
		{
			item.gameObject.SetActive(value: false);
			Object.Destroy(item.gameObject);
		}
		items.Clear();
		UpdateButtons();
	}

	private void Awake()
	{
		ItemTemplate.gameObject.SetActive(value: false);
		for (int i = 0; i < ItemsRoot.childCount; i++)
		{
			OptionsListItem component = ItemsRoot.GetChild(i).GetComponent<OptionsListItem>();
			if (!(component == ItemTemplate))
			{
				if (component == null)
				{
					Debug.LogWarning("An item in options list does not have OptionsListItem component.", base.gameObject);
				}
				items.Add(component);
			}
		}
		if (items.Count > 0)
		{
			CurrentIndex = 0;
		}
	}

	private void Update()
	{
		UpdateInput();
	}

	private void UpdateInput()
	{
		if (items.Count != 0 && !items[currentIndex].IsInTransition && !(ParentElement == null) && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject == ParentElement.gameObject)
		{
			float num = Mathf.Abs(InputManager.GetAxisRaw("Vertical"));
			if (InputManager.GetAxisRaw("Horizontal") > 0.75f && num < 0.5f)
			{
				NextItem();
			}
			else if (InputManager.GetAxisRaw("Horizontal") < -0.75f && num < 0.5f)
			{
				PreviousItem();
			}
		}
	}

	private void UpdateButtons()
	{
		PreviousButton.interactable = items.Count > 1 && currentIndex > 0;
		NextButton.interactable = items.Count > 1 && currentIndex < items.Count - 1;
	}
}
