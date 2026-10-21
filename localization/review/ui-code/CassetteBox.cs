using TMPro;
using UnityEngine;

public class CassetteBox : MonoBehaviour
{
	[SerializeField]
	private TextMeshPro Description;

	[SerializeField]
	private MeshRenderer CoverMesh;

	[SerializeField]
	private Transform CassettePlaceholder;

	public void Initialize(Texture2D cover, string description)
	{
		CoverMesh.material.mainTexture = cover;
		Description.text = description;
	}
}
