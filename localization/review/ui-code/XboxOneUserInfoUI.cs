using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class XboxOneUserInfoUI : MonoBehaviour
{
	[SerializeField]
	private RawImage Picture;

	[SerializeField]
	private TextMeshProUGUI Text;

	public void ShowUserPicker()
	{
	}

	private void Awake()
	{
		base.gameObject.SetActive(value: false);
	}
}
