using UnityEngine;
using UnityEngine.XR;

namespace GorillaChess.Interaction;

internal static class XRHands
{
    internal static bool TryPose(XRNode node, out Vector3 worldPos, out Quaternion worldRot)
    {
        worldPos = Vector3.zero; worldRot = Quaternion.identity;
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid || !device.TryGetFeatureValue(CommonUsages.devicePosition, out var localPos)) return false;
        device.TryGetFeatureValue(CommonUsages.deviceRotation, out var localRot);
        var cam = Camera.main; if (cam == null) return false;
        // XR devicePosition/deviceRotation are expressed in tracking-space coordinates.
        // Transform them through the XR Origin parent, not the HMD camera (which would
        // apply head pose a second time and make tracked hands orbit around the head).
        Transform trackingSpace = cam.transform.parent != null ? cam.transform.parent : cam.transform;
        worldPos = trackingSpace.TransformPoint(localPos);
        worldRot = trackingSpace.rotation * localRot;
        return true;
    }
    internal static bool Grip(XRNode node)
    {
        var d = InputDevices.GetDeviceAtXRNode(node);
        return d.isValid && d.TryGetFeatureValue(CommonUsages.gripButton, out bool value) && value;
    }
    internal static bool Trigger(XRNode node)
    {
        var d = InputDevices.GetDeviceAtXRNode(node);
        return d.isValid && d.TryGetFeatureValue(CommonUsages.triggerButton, out bool value) && value;
    }
}
