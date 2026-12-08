// V01 cameras: the baked clip (A_V01_Bake) keys each shot's field of view on a Camera component (switched off, it draws
// nothing). This copies that value into the Cinemachine lens every frame, so the zooms made in CharacterTest play here.
using Unity.Cinemachine;
using UnityEngine;

[ExecuteAlways, DefaultExecutionOrder(-200)]
public sealed class V01CamLens : MonoBehaviour
{
    Camera cam; CinemachineCamera cm;
    public void Copy()
    {
        if (cam == null) cam = GetComponent<Camera>(); if (cm == null) cm = GetComponent<CinemachineCamera>();
        if (cam == null || cm == null) return;
        var lens = cm.Lens; if (Mathf.Abs(lens.FieldOfView - cam.fieldOfView) > 1e-4f) { lens.FieldOfView = cam.fieldOfView; cm.Lens = lens; }
    }
    void LateUpdate() { Copy(); }
}
