using UnityEngine;
using UnityEngine.UI;

public class MirrorScript : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Image image;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void FixedUpdate()
    {
        if (image.sprite != spriteRenderer.sprite && spriteRenderer != null && image != null)
            image.sprite = spriteRenderer.sprite;
        // print(spriteRenderer.sprite);
        // print("Updated" + spriteRenderer.sprite);
    }
}
