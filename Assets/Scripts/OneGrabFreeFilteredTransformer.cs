using Oculus.Interaction;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static OVRLipSync;

// Modified from OneGrabFreeTransformer.cs
public class OneGrabFreeFilteredTransformer : MonoBehaviour, ITransformer
{

    private IGrabbable _grabbable;
    private Pose _grabDeltaInLocalSpace;

    public float MinCutoff = 1f;
    public float Beta = 1f;
    private OneEuroFilter<Quaternion> _filter;
    private float lasttimestep = 0;

    public void Initialize(IGrabbable grabbable)
    {
        _grabbable = grabbable;
        _filter = new OneEuroFilter<Quaternion>(72f, MinCutoff, Beta);

    }

    public void BeginTransform()
    {
        Pose grabPoint = _grabbable.GrabPoints[0];
        var targetTransform = _grabbable.Transform;
        _grabDeltaInLocalSpace = new Pose(targetTransform.InverseTransformVector(grabPoint.position - targetTransform.position),
                                        Quaternion.Inverse(grabPoint.rotation) * targetTransform.rotation);
    }

    public void UpdateTransform()
    {
        Pose grabPoint = _grabbable.GrabPoints[0];
        var targetTransform = _grabbable.Transform;

        if (MinCutoff != _filter.mincutoff || Beta != _filter.beta)
        {
            _filter.UpdateParams(72f, MinCutoff, Beta);
        }

        Quaternion rot = grabPoint.rotation * _grabDeltaInLocalSpace.rotation;
        Quaternion rotFiltered = _filter.Filter(rot);
        targetTransform.rotation = rotFiltered; // grabPoint.rotation * _grabDeltaInLocalSpace.rotation;
        targetTransform.position = grabPoint.position - targetTransform.TransformVector(_grabDeltaInLocalSpace.position);
    }

    public void EndTransform() { }
}
