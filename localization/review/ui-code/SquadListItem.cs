using System;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class SquadListItem : ListUIItem, IDragHandler, IEndDragHandler, IEventSystemHandler, IBeginDragHandler
{
	[SerializeField]
	private AssaultUnits UnitType;

	[SerializeField]
	private bool IsPrivateSWAT;

	[SerializeField]
	private SVGImage Image;

	[SerializeField]
	private TextMeshProUGUI Count;

	[SerializeField]
	private AssaultUnitObject UnitPrefab;

	[SerializeField]
	private AssaultPlanUI Plan;

	private AssaultUnitObject draggingObject;

	private List<AssaultUnit> units = new List<AssaultUnit>();

	private bool CanDrag => units.Count > 0;

	void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
	{
		PickUp();
	}

	void IDragHandler.OnDrag(PointerEventData eventData)
	{
	}

	void IEndDragHandler.OnEndDrag(PointerEventData eventData)
	{
		Plan.Drop();
	}

	public void PickUp()
	{
		if (!CanDrag)
		{
			return;
		}
		if (draggingObject == null)
		{
			draggingObject = UnityEngine.Object.Instantiate(UnitPrefab);
		}
		draggingObject.gameObject.SetActive(value: true);
		draggingObject.Initialize(units.PopItemAt(0), Plan);
		draggingObject.transform.position = base.transform.position;
		Plan.StartDragging(draggingObject, delegate
		{
			if (draggingObject.Unit.CurrentSlot == AssaultSlots.None)
			{
				UpdateCounter(onlyVisuals: false);
			}
			else
			{
				draggingObject = null;
			}
		});
		UpdateCounter(onlyVisuals: true);
	}

	public void PutBack(AssaultUnitObject unit)
	{
		unit.Unit.CurrentSlot = AssaultSlots.None;
		draggingObject = unit;
		unit.gameObject.SetActive(value: false);
		UpdateCounter(onlyVisuals: false);
	}

	public void ShowInfo()
	{
		BaseWindowSingleton<AssaultUnitDescriptionWindow>.Instance.Show(Image.vectorGraphics, Image.color, UnitType.GetDescription(IsPrivateSWAT));
	}

	public void ShowInfo(Action openCallback, Action closeCallback)
	{
		BaseWindowSingleton<AssaultUnitDescriptionWindow>.Instance.Show(Image.vectorGraphics, Image.color, UnitType.GetDescription(IsPrivateSWAT), openCallback, closeCallback);
	}

	public void UpdateCounter(bool onlyVisuals)
	{
		if (!onlyVisuals)
		{
			units.Clear();
			foreach (AssaultUnit unit in GameManager.State.Climax.Units)
			{
				if (unit.UnitType == UnitType && unit.CurrentSlot == AssaultSlots.None)
				{
					units.Add(unit);
				}
			}
		}
		Count.text = units.Count.ToString();
		Color color = Image.color;
		if (units.Count == 0)
		{
			color.a = 0.5f;
		}
		else
		{
			color.a = 1f;
		}
		Image.color = color;
	}

	protected override void Awake()
	{
		base.Awake();
		foreach (AssaultUnit unit in GameManager.State.Climax.Units)
		{
			if (unit.UnitType == UnitType && unit.CurrentSlot != AssaultSlots.None)
			{
				AssaultUnitObject assaultUnitObject = UnityEngine.Object.Instantiate(UnitPrefab);
				assaultUnitObject.Initialize(unit, Plan);
				Plan.PutOnSlot(assaultUnitObject, unit.CurrentSlot);
			}
		}
	}

	private void OnEnable()
	{
		UpdateCounter(onlyVisuals: false);
	}

	protected override void OnClick()
	{
		if (!Plan.IsDragging)
		{
			if (InputManager.UsingGamepad)
			{
				PickUp();
			}
			else
			{
				ShowInfo();
			}
		}
	}
}
