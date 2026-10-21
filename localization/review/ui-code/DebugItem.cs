using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DebugItem : MonoBehaviour
{
	public delegate float GetValueDelegate();

	public delegate void SetValueDelegate(float value);

	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private Slider Slider;

	[SerializeField]
	private GameObject TickTemplate;

	[SerializeField]
	private RectTransform TicksRoot;

	private SetValueDelegate setCallback;

	private GetValueDelegate getCallback;

	private bool disableEvents;

	public string Label
	{
		get
		{
			return Text.text;
		}
		set
		{
			Text.text = value;
		}
	}

	public void AddTick(float value, Color color)
	{
		GameObject gameObject = Object.Instantiate(TickTemplate);
		gameObject.SetActive(value: true);
		gameObject.GetComponentInChildren<Image>().color = color;
		gameObject.transform.SetParent(TicksRoot);
		gameObject.transform.localScale = Vector3.one;
		gameObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(TicksRoot.rect.width * value, 0f);
	}

	public void OnSetValue(SetValueDelegate callback)
	{
		setCallback = callback;
	}

	public void OnGetValue(GetValueDelegate callback)
	{
		getCallback = callback;
	}

	private void Awake()
	{
		Slider.onValueChanged.AddListener(OnValueChanged);
		TickTemplate.SetActive(value: false);
	}

	private void Update()
	{
		bool flag = false;
		if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == base.gameObject)
		{
			disableEvents = true;
			float num = getCallback();
			float axisRaw = InputManager.GetAxisRaw("Horizontal");
			if (axisRaw > 0.25f)
			{
				num += Time.deltaTime * (Slider.maxValue - Slider.minValue);
				flag = true;
			}
			if (axisRaw < -0.25f)
			{
				num -= Time.deltaTime * (Slider.maxValue - Slider.minValue);
				flag = true;
			}
			if (flag)
			{
				setCallback(num);
				Slider.value = num;
			}
			disableEvents = false;
		}
		if (getCallback != null && !flag)
		{
			disableEvents = true;
			Slider.value = getCallback();
			disableEvents = false;
		}
	}

	private void OnValueChanged(float value)
	{
		if (!disableEvents && setCallback != null)
		{
			setCallback(value);
		}
	}
}
