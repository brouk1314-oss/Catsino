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
    Vector3 lastFollowPosition;
    bool hasFollowPosition;
    float lastExplorationSize;
    float lastCombatSize;
    float lastZoomScale;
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
        if (!hasFollowPosition)
        {
            lastFollowPosition = Vector3.zero;
            hasFollowPosition = true;
        }
        Vector3 movement = position - lastFollowPosition;
        lastFollowPosition = position;
        Transform rig = transform.parent ? transform.parent : transform;
        rig.position += movement;
        var local = transform.localPosition;
        if (Mathf.Abs(local.x) < .00001f) local.x = 0f;
        if (Mathf.Abs(local.y) < .00001f) local.y = 0f;
        if (Mathf.Abs(local.z) < .00001f) local.z = 0f;
        transform.localPosition = local;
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
        lastExplorationSize = explorationSize;
        lastCombatSize = combatSize;
        lastZoomScale = zoomScale;
        zoomFrom = lastOrthographic ? targetCamera.orthographicSize : targetCamera.fieldOfView;
        zoomElapsed = Mathf.Max(.01f, zoomDuration);
    }

internal void TickZoom(bool inCombatSequence, float unscaledDeltaTime)
    {
        if (!targetCamera) targetCamera = GetComponent<Camera>();
        bool orthographic = targetCamera.orthographic;
        float duration = Mathf.Max(.01f, zoomDuration);
        bool settingsChanged = !Mathf.Approximately(lastExplorationSize, explorationSize) ||
            !Mathf.Approximately(lastCombatSize, combatSize) || !Mathf.Approximately(lastZoomScale, zoomScale);
        if (inCombatSequence != combatZoom || orthographic != lastOrthographic || settingsChanged)
        {
            combatZoom = inCombatSequence;
            lastOrthographic = orthographic;
            lastExplorationSize = explorationSize;
            lastCombatSize = combatSize;
            lastZoomScale = zoomScale;
            zoomFrom = orthographic ? targetCamera.orthographicSize : targetCamera.fieldOfView;
            zoomElapsed = 0f;
        }
        if (zoomElapsed >= duration) return;
        zoomElapsed = Mathf.Min(duration, zoomElapsed + Mathf.Max(0f, unscaledDeltaTime));
        float t = zoomElapsed / duration;
        float destination = ZoomValue(inCombatSequence, orthographic);
        float value = Mathf.Lerp(zoomFrom, destination, t * t * (3f - 2f * t));
        if (orthographic) targetCamera.orthographicSize = value;
        else targetCamera.fieldOfView = value;
    }


float ZoomValue(bool combat, bool orthographic)
    {
        float size = combat ? combatSize : explorationSize;
        return orthographic ? Mathf.Max(.25f, size / Mathf.Max(.01f, zoomScale)) : PerspectiveFieldOfView(size);
    }
}
