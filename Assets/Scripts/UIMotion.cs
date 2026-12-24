using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Small UI animations: idle bob/pulse and a squash on press. Works on any RectTransform.</summary>
public class UIMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float bobAmount = 0f;
    public float pulseAmount = 0f;
    public float speed = 1.5f;
    public bool pressSquash = true;
    public float phase = 0f;

    RectTransform rt;
    Vector2 basePos;
    float press = 1f, pressTarget = 1f;

    void Awake()
    {
        rt = (RectTransform)transform;
        basePos = rt.anchoredPosition;
        if (phase == 0f) phase = Random.value * 6f;
    }

    void Update()
    {
        float t = Time.unscaledTime * speed + phase;
        press = Mathf.Lerp(press, pressTarget, Time.unscaledDeltaTime * 18f);
        rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Sin(t) * bobAmount);
        rt.localScale = Vector3.one * ((1f + Mathf.Sin(t * 2f) * pulseAmount) * press);
    }

    public void OnPointerDown(PointerEventData e) { if (pressSquash) pressTarget = 0.92f; }
    public void OnPointerUp(PointerEventData e) { pressTarget = 1f; }
    public void OnPointerExit(PointerEventData e) { pressTarget = 1f; }
}
