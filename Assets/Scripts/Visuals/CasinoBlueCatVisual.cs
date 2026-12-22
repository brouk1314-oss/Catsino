using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("九命猫/蓝猫悬浮小手")]
public sealed class CasinoBlueCatVisual : MonoBehaviour
{
    [Header("悬浮小手 · 静止位置直接编辑子物体 Transform")]
    [SerializeField] Transform leftHand, rightHand;
    [SerializeField, Min(0)] float floatHeight = .025f;
    [SerializeField, Min(0)] float floatFrequency = 1.15f;
    [SerializeField, Range(0, 15)] float swayDegrees = 4;

    Vector3 leftPosition, rightPosition;
    Quaternion leftRotation, rightRotation;
    bool captured;

    void OnEnable()
    {
        if (!Application.IsPlaying(gameObject)) return;
        if (leftHand) { leftPosition = leftHand.localPosition; leftRotation = leftHand.localRotation; }
        if (rightHand) { rightPosition = rightHand.localPosition; rightRotation = rightHand.localRotation; }
        captured = true;
    }

    void LateUpdate()
    {
        if (!captured) return;
        float phase = Time.time * floatFrequency * Mathf.PI * 2;
        Float(leftHand, leftPosition, leftRotation, phase);
        Float(rightHand, rightPosition, rightRotation, phase + Mathf.PI);
    }

    void Float(Transform hand, Vector3 position, Quaternion rotation, float phase)
    {
        if (!hand) return;
        hand.localPosition = position + Vector3.up * (Mathf.Sin(phase) * floatHeight);
        hand.localRotation = rotation * Quaternion.Euler(0, 0, Mathf.Sin(phase * .7f) * swayDegrees);
    }

    void OnDisable()
    {
        if (!captured) return;
        if (leftHand) { leftHand.localPosition = leftPosition; leftHand.localRotation = leftRotation; }
        if (rightHand) { rightHand.localPosition = rightPosition; rightHand.localRotation = rightRotation; }
        captured = false;
    }
}
