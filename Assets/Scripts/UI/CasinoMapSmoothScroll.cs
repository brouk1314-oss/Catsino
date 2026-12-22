using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(ScrollRect))]
public sealed class CasinoMapSmoothScroll : MonoBehaviour, IScrollHandler, IBeginDragHandler
{
    [SerializeField, Min(.01f)] float smoothTime = .12f;

    ScrollRect scroll;
    float sensitivity;
    float target;
    float lastPosition;
    float velocity;
    bool smoothing;

    void OnEnable()
    {
        scroll = GetComponent<ScrollRect>();
        sensitivity = scroll.scrollSensitivity;
        // ScrollRect still handles dragging and scrollbars; wheel motion is animated here.
        scroll.scrollSensitivity = 0;
        ResetScroll();
    }

    void OnDisable()
    {
        ResetScroll();
        if (!scroll) return;
        scroll.scrollSensitivity = sensitivity;
    }

    public void ResetScroll()
    {
        smoothing = false;
        velocity = 0;
        if (scroll) target = lastPosition = scroll.verticalNormalizedPosition;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) ResetScroll();
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || !scroll || !scroll.IsActive() || !scroll.vertical ||
            !scroll.content) return;
        RectTransform viewport = scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform;
        float overflow = scroll.content.rect.height - viewport.rect.height;
        if (overflow <= 0) { ResetScroll(); return; }
        float delta = eventData.scrollDelta.y;
        if (Mathf.Abs(eventData.scrollDelta.x) > Mathf.Abs(delta)) delta = eventData.scrollDelta.x;
        if (Mathf.Approximately(delta, 0)) return;

        scroll.StopMovement();
        if (!smoothing) target = lastPosition = scroll.verticalNormalizedPosition;
        // Accumulate against the destination so fast wheel ticks do not lose distance.
        target = Mathf.Clamp01(target + delta * sensitivity / overflow);
        // Reversing direction should respond immediately rather than coast the wrong way.
        if (velocity * (target - scroll.verticalNormalizedPosition) < 0) velocity = 0;
        smoothing = true;
    }

    void LateUpdate() => AnimateScroll(Time.unscaledDeltaTime);

    void AnimateScroll(float deltaTime)
    {
        if (!smoothing || !scroll || !scroll.IsActive() || !scroll.content) return;
        // Respect scrollbar changes and programmatic positioning between animation frames.
        if (Mathf.Abs(scroll.verticalNormalizedPosition - lastPosition) > .0001f)
        {
            ResetScroll();
            return;
        }
        float next = Mathf.SmoothDamp(scroll.verticalNormalizedPosition, target, ref velocity,
            smoothTime, Mathf.Infinity, deltaTime);
        RectTransform viewport = scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform;
        float overflow = Mathf.Max(1, scroll.content.rect.height - viewport.rect.height);
        if (Mathf.Abs(next - target) * overflow < .05f)
        {
            next = target;
            smoothing = false;
            velocity = 0;
        }
        scroll.verticalNormalizedPosition = next;
        lastPosition = scroll.verticalNormalizedPosition;
    }
}
