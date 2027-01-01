using UnityEngine;

using UnityEngine.XR;

using System;

using System.Reflection;



namespace GorillaChess.Interaction;



internal static class XRHands

{

    private static bool _pollerResolved;

    private static float _nextPollerScan;

    private static object? _poller;

    private static Type? _pollerType;

    private static MemberInfo? _leftDigital, _rightDigital, _leftAnalog, _rightAnalog;



    internal static bool TryPose(XRNode node, out Vector3 worldPos, out Quaternion worldRot)

    {

        worldPos = Vector3.zero; worldRot = Quaternion.identity;







        VRRig? rig = VRRig.LocalRig;

        Transform? hand = rig == null ? null : node == XRNode.LeftHand

            ? rig.leftHandTransform : rig.rightHandTransform;

        if (hand != null)

        {

            worldPos = hand.position;

            worldRot = hand.rotation;

            return true;

        }



        var device = InputDevices.GetDeviceAtXRNode(node);

        if (!device.isValid || !device.TryGetFeatureValue(CommonUsages.devicePosition, out var localPos)) return false;

        Quaternion localRot = Quaternion.identity;

        if (!device.TryGetFeatureValue(CommonUsages.deviceRotation, out localRot)) localRot = Quaternion.identity;

        var cam = Camera.main; if (cam == null) return false;

        Transform trackingSpace = cam.transform.parent != null ? cam.transform.parent : cam.transform;

        worldPos = trackingSpace.TransformPoint(localPos);

        worldRot = trackingSpace.rotation * localRot;

        return true;

    }

    internal static bool Grip(XRNode node)

    {

        var d = InputDevices.GetDeviceAtXRNode(node);

        if (d.isValid && d.TryGetFeatureValue(CommonUsages.gripButton, out bool pressed) && pressed) return true;





        if (d.isValid && d.TryGetFeatureValue(CommonUsages.grip, out float amount) && amount >= 0.55f) return true;





        return ReadGameGrip(node);

    }

    internal static bool Trigger(XRNode node)

    {

        var d = InputDevices.GetDeviceAtXRNode(node);

        if (!d.isValid) return false;

        if (d.TryGetFeatureValue(CommonUsages.triggerButton, out bool value) && value) return true;

        return d.TryGetFeatureValue(CommonUsages.trigger, out float amount) && amount >= 0.55f;

    }



    private static bool ReadGameGrip(XRNode node)

    {

        if (!_pollerResolved) ResolvePoller();

        MemberInfo? digital = node == XRNode.LeftHand ? _leftDigital : _rightDigital;

        MemberInfo? analog = node == XRNode.LeftHand ? _leftAnalog : _rightAnalog;

        return ReadBool(digital) || ReadFloat(analog) >= 0.55f;

    }



    private static void ResolvePoller()

    {

        if (Time.unscaledTime < _nextPollerScan) return;

        _nextPollerScan = Time.unscaledTime + 2f;

        try

        {

            if (_pollerType == null)

            {

                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())

                {

                    _pollerType = assembly.GetType("ControllerInputPoller", false) ??

                        assembly.GetType("GorillaLocomotion.ControllerInputPoller", false);

                    if (_pollerType != null) break;

                }

            }

            Type? type = _pollerType;

            if (type == null) return;

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

            _poller = type.GetField("instance", flags)?.GetValue(null) ?? type.GetProperty("instance", flags)?.GetValue(null, null);

            if (_poller == null) return;

            Type instanceType = _poller.GetType();

            _leftDigital = FindMember(instanceType, flags, "leftGrab", "leftGrip", "leftControllerGrip");

            _rightDigital = FindMember(instanceType, flags, "rightGrab", "rightGrip", "rightControllerGrip");

            _leftAnalog = FindMember(instanceType, flags, "leftControllerGripFloat", "leftGripFloat", "leftGrabFloat");

            _rightAnalog = FindMember(instanceType, flags, "rightControllerGripFloat", "rightGripFloat", "rightGrabFloat");

            _pollerResolved = true;

            Plugin.Log.LogInfo("Gorilla Tag controller poller found; digital left/right=" +

                (_leftDigital != null) + "/" + (_rightDigital != null) + ", analogue left/right=" +

                (_leftAnalog != null) + "/" + (_rightAnalog != null) + ".");

        }

        catch (Exception ex) { Plugin.Log.LogWarning("Could not inspect Gorilla Tag controller grip input: " + ex.Message); }

    }



    private static MemberInfo? FindMember(Type type, BindingFlags flags, params string[] names)

    {

        foreach (string name in names)

        {

            MemberInfo? member = (MemberInfo?)type.GetField(name, flags) ?? type.GetProperty(name, flags);

            if (member != null) return member;

        }

        return null;

    }



    private static object? ReadMember(MemberInfo? member)

    {

        if (member == null || _poller == null) return null;

        try

        {

            if (member is FieldInfo field) return field.GetValue(_poller);

            if (member is PropertyInfo property) return property.GetValue(_poller, null);

        }

        catch { }

        return null;

    }



    private static bool ReadBool(MemberInfo? member) => ReadMember(member) is bool value && value;

    private static float ReadFloat(MemberInfo? member)

    {

        object? value = ReadMember(member);

        return value is float amount ? amount : value is double doubleAmount ? (float)doubleAmount : 0f;

    }

}
