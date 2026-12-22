using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[AddComponentMenu("Nine Lives/Camera Framing")]
public sealed class CasinoCameraFraming : MonoBehaviour
{
    [Min(0f)] public float followTargetHeight = .55f;
    [Min(.25f)] public float explorationSize = 8f;
    [Min(.25f)] public float combatSize = 6f;
    [Min(.01f)] public float zoomDuration = 1.15f;

    internal bool RouteBackdropActive { get; set; }

    Camera targetCamera;
    bool combatZoom;
    float zoomFrom;
    float zoomElapsed;
    bool lastOrthographic;
    public Vector3 focusOffset;
    public Vector3 orbitAngles;
    [Min(.1f)] public float cameraDistance;
    [Min(.01f)] public float zoomScale = 1f;

    public void InitializePose()
    {
        if (cameraDistance > 0f) return;
        orbitAngles = transform.eulerAngles;
        cameraDistance = Mathf.Max(1f, Vector3.Distance(transform.position, Vector3.up * followTargetHeight));
    }

    internal void Follow(Vector3 position)
    {
        InitializePose();
        var rotation = Quaternion.Euler(orbitAngles);
        var focus = position + Vector3.up * followTargetHeight + focusOffset;
        transform.SetPositionAndRotation(focus - rotation * Vector3.forward * cameraDistance, rotation);
    }

public void Preview(bool combat)
    {
        Follow(Vector3.zero);
        var cam = GetComponent<Camera>();
        if (cam.orthographic) cam.orthographicSize = Mathf.Max(.25f, (combat ? combatSize : explorationSize) / Mathf.Max(.01f, zoomScale));
        else cam.fieldOfView = PerspectiveFieldOfView(combat ? combatSize : explorationSize);
    }

    public float PerspectiveFieldOfView(float verticalHalfHeight)
    {
        if (!targetCamera) targetCamera = GetComponent<Camera>();
        InitializePose();
        float distance = cameraDistance * Mathf.Max(.01f, zoomScale);
        return Mathf.Clamp(2f * Mathf.Atan(Mathf.Max(.25f, verticalHalfHeight) / distance) *
            Mathf.Rad2Deg, 1f, 120f);
    }

internal void ResetZoom()
    {
        if (!targetCamera) targetCamera = GetComponent<Camera>();
        InitializePose();
        combatZoom = false;
        lastOrthographic = targetCamera.orthographic;
        zoomFrom = ZoomValue(false, lastOrthographic);
        zoomElapsed = Mathf.Max(.01f, zoomDuration);
        if (lastOrthographic) targetCamera.orthographicSize = zoomFrom;
        else targetCamera.fieldOfView = zoomFrom;
    }

internal void TickZoom(bool inCombatSequence, float unscaledDeltaTime)
    {
        if (!targetCamera) targetCamera = GetComponent<Camera>();
        bool orthographic = targetCamera.orthographic;
        float duration = Mathf.Max(.01f, zoomDuration);
        float destination = ZoomValue(inCombatSequence, orthographic);
        if (inCombatSequence != combatZoom || orthographic != lastOrthographic)
        {
            combatZoom = inCombatSequence;
            lastOrthographic = orthographic;
            zoomFrom = orthographic ? targetCamera.orthographicSize : targetCamera.fieldOfView;
            zoomElapsed = 0f;
        }
        if (zoomElapsed < duration)
        {
            zoomElapsed = Mathf.Min(duration, zoomElapsed + Mathf.Max(0f, unscaledDeltaTime));
            float t = zoomElapsed / duration;
            destination = Mathf.Lerp(zoomFrom, destination, t * t * (3f - 2f * t));
        }
        if (orthographic) targetCamera.orthographicSize = destination;
        else targetCamera.fieldOfView = destination;
    }


float ZoomValue(bool combat, bool orthographic)
    {
        float size = combat ? combatSize : explorationSize;
        return orthographic ? Mathf.Max(.25f, size / Mathf.Max(.01f, zoomScale)) : PerspectiveFieldOfView(size);
    }
}
