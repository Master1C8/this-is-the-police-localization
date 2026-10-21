using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class CardList : MonoBehaviour
{
	[SerializeField]
	protected Transform List;

	[SerializeField]
	private UIGroupNavigation navigationGroup;

	private bool enabledHiddenCards;

	private bool putTravelingOnTheLeft;

	public UIGroupNavigation NavigationGroup => navigationGroup;

	public abstract void PutBack(ResourceCard card, bool withAnimation);

	public void SortCards(List<ResourceCard> animatedCards = null)
	{
		List<ResourceCard> list = new List<ResourceCard>();
		foreach (Transform item in List)
		{
			ResourceCard component = item.GetComponent<ResourceCard>();
			if (component != null)
			{
				list.Add(component);
			}
		}
		list.Sort(CardComparer);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].transform.GetSiblingIndex() == i)
			{
				continue;
			}
			if (animatedCards != null)
			{
				if (animatedCards.Contains(list[i]))
				{
					InsertTheCardWithAnimation(list[i], i);
				}
			}
			else
			{
				list[i].transform.SetSiblingIndex(i);
			}
		}
		enabledHiddenCards = true;
	}

	protected virtual void Awake()
	{
	}

	private void InsertTheCardWithAnimation(ResourceCard card, int index)
	{
		card.Exit(delegate
		{
			card.transform.SetSiblingIndex(index);
			card.Enter();
		});
	}

	protected virtual void Update()
	{
		if (!enabledHiddenCards)
		{
			return;
		}
		enabledHiddenCards = false;
		for (int i = 0; i < List.childCount; i++)
		{
			GameObject gameObject = List.GetChild(i).gameObject;
			if (!gameObject.activeSelf)
			{
				gameObject.SetActive(value: true);
				ResourceCard component = gameObject.GetComponent<ResourceCard>();
				if (component != null)
				{
					component.Enter();
				}
			}
		}
	}

	private int CardComparer(ResourceCard a, ResourceCard b)
	{
		Resource resource = a.Resource;
		Resource resource2 = b.Resource;
		if (putTravelingOnTheLeft && resource.TotalTravelTime != resource2.TotalTravelTime)
		{
			if (resource.TotalTravelTime == 0f)
			{
				return 1;
			}
			if (resource2.TotalTravelTime == 0f)
			{
				return -1;
			}
			return resource.TotalTravelTime.CompareTo(resource2.TotalTravelTime);
		}
		if (resource is Employee && resource2 is Employee)
		{
			return (resource2 as IComparable<Employee>).CompareTo(resource as Employee);
		}
		if (resource is Employee && !(resource2 is Employee))
		{
			return -1;
		}
		if (!(resource is Employee) && resource2 is Employee)
		{
			return 1;
		}
		if (resource is PaddyWagon)
		{
			return 1;
		}
		if (resource2 is PaddyWagon)
		{
			return -1;
		}
		return 0;
	}

	protected void UpdateCardSizes()
	{
		float width = GetComponent<RectTransform>().rect.width;
		int childCount = List.childCount;
		float num = 130f * (float)childCount;
		float listElementSize = Mathf.Clamp(width / num, 0f, 1.0833334f);
		for (int i = 0; i < childCount; i++)
		{
			ResourceCard component = List.GetChild(i).GetComponent<ResourceCard>();
			component.SetListElementSize(listElementSize);
		}
	}
}
