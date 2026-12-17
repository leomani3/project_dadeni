using UnityEngine;

[RequireComponent(typeof(Camera))]
public class EditorPreviewCamera : MonoBehaviour
{
    private void Awake()
    {
        gameObject.SetActive(false);
    }
}
