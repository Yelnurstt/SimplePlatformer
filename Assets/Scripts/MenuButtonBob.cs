using UnityEngine;

// Level buttons gently move up and down, each a bit later than the one before
public class MenuButtonBob : MonoBehaviour
{
    private RectTransform rt;
    private Vector2 start;
    private float phase;

    void Start()
    {
        rt = (RectTransform)transform;
        start = rt.anchoredPosition;
        phase = transform.GetSiblingIndex() * 0.7f;
    }

    void Update()
    {
        rt.anchoredPosition = start + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 2f + phase) * 6f);
    }
}
