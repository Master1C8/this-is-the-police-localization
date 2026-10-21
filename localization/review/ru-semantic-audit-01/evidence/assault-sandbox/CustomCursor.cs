using UnityEngine;
using UnityEngine.UI;

public class CustomCursor : MonoBehaviour
{
	[SerializeField]
	private float FadeSpeed = 2f;

	[SerializeField]
	private Texture2D SystemCursorTexture;

	[SerializeField]
	private Vector2 SystemCursorHotspot;

	[SerializeField]
	private Canvas Canvas;

	[SerializeField]
	private Image Image;

	private static bool useCustomCursor;

	private static bool isEnabled;

	private static float fadeDirection = 1f;

	private bool imageEnabled = true;

	private static bool setSystemCursorTexture;

	private float alpha = 1f;

	private static bool PlatformSupported
	{
		get
		{
			if (Application.isEditor)
			{
				return true;
			}
			return Application.platform != RuntimePlatform.Android && Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.XboxOne && Application.platform != RuntimePlatform.PS4;
		}
	}

	public static void MouseInputEnabled()
	{
		isEnabled = true;
	}

	public static void SetCustomCursor(bool customCursor)
	{
		if (!PlatformSupported)
		{
			return;
		}
		useCustomCursor = customCursor;
		if (useCustomCursor)
		{
			if (!Application.isEditor)
			{
				Cursor.visible = false;
			}
		}
		else
		{
			Cursor.visible = true;
		}
	}

	public static void MouseInputDisabled()
	{
		isEnabled = false;
	}

	public static void FadeIn()
	{
		fadeDirection = 1f;
	}

	public static void FadeOut()
	{
		fadeDirection = -1f;
	}

	private void Awake()
	{
		if (PlatformSupported)
		{
			SetCustomCursor(useCustomCursor);
		}
		else
		{
			base.gameObject.SetActive(value: false);
		}
	}

	private void LateUpdate()
	{
		if (useCustomCursor)
		{
			if (!imageEnabled)
			{
				Image.enabled = true;
				imageEnabled = true;
			}
			UpdateCustomCursor();
			return;
		}
		if (imageEnabled)
		{
			Image.enabled = false;
			imageEnabled = false;
		}
		if (!setSystemCursorTexture)
		{
			Cursor.SetCursor(SystemCursorTexture, SystemCursorHotspot, CursorMode.Auto);
			setSystemCursorTexture = true;
		}
		Cursor.visible = fadeDirection > 0f;
	}

	private void UpdateCustomCursor()
	{
		Vector3 position = Canvas.worldCamera.ScreenToWorldPoint(Input.mousePosition);
		position.z = 0f;
		base.transform.position = position;
		float num = fadeDirection;
		if (!isEnabled)
		{
			num = -1f;
		}
		alpha += num * FadeSpeed;
		alpha = Mathf.Clamp01(alpha);
		Image.color = new Color(1f, 1f, 1f, alpha);
	}
}
