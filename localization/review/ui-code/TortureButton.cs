using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TortureButton : MonoBehaviour, IPointerExitHandler, IEventSystemHandler, ISelectHandler, IPointerEnterHandler, IDeselectHandler
{
	[SerializeField]
	private GangTortureTypes tortureType;

	[SerializeField]
	private Animator Tooltip;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private Button Button;

	private TortureOption torture;

	private Action<TortureOption> useCallback;

	private static int isVisible = Animator.StringToHash("IsVisible");

	public GangTortureTypes TortureType => tortureType;

	public bool Interactable => Button.interactable;

	public bool IsInitialized => torture != null;

	void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
	{
		if (Button.interactable)
		{
			Tooltip.SetBool(isVisible, value: true);
		}
	}

	void ISelectHandler.OnSelect(BaseEventData eventData)
	{
		if (Button.interactable)
		{
			Tooltip.SetBool(isVisible, value: true);
		}
	}

	void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
	{
		Deselect();
	}

	void IDeselectHandler.OnDeselect(BaseEventData eventData)
	{
		GameObject currentSelectedGameObject = EventSystem.current.currentSelectedGameObject;
		if (!(currentSelectedGameObject != null) || (!(currentSelectedGameObject == base.gameObject) && !IsChildObject(currentSelectedGameObject.transform, 4)))
		{
			Tooltip.SetBool(isVisible, value: false);
		}
	}

	public void Initialize(TortureOption torture, Action<TortureOption> useCallback)
	{
		this.useCallback = useCallback;
		this.torture = torture;
		Title.text = torture.Title;
		Description.text = torture.Description;
		base.gameObject.SetActive(value: true);
	}

	public void Use()
	{
		useCallback(torture);
	}

	public void Hide()
	{
		base.gameObject.SetActive(value: false);
	}

	public void Enable()
	{
		Button.interactable = true;
	}

	public void Disable()
	{
		Button.interactable = false;
		Tooltip.SetBool(isVisible, value: false);
	}

	public void Select()
	{
		if (Button.interactable)
		{
			Button.OnSelect(null);
			Tooltip.SetBool(isVisible, Button.interactable);
		}
	}

	public void Click()
	{
		Button.OnPointerClick(new PointerEventData(EventSystem.current));
	}

	public void Deselect()
	{
		if (Button.interactable)
		{
			Button.OnDeselect(null);
			Tooltip.SetBool(isVisible, value: false);
		}
	}

	private void Reset()
	{
		Button = GetComponent<Button>();
	}

	private void Awake()
	{
		Button.interactable = false;
	}

	private void OnDisable()
	{
		torture = null;
		useCallback = null;
		Button.interactable = false;
	}

	private bool IsChildObject(Transform t, int depth)
	{
		if (depth <= 0)
		{
			return false;
		}
		Transform parent = t.parent;
		if (base.transform == null)
		{
			return false;
		}
		if (parent == base.transform)
		{
			return true;
		}
		return IsChildObject(parent, --depth);
	}
}
