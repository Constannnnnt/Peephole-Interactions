using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Oculus.Interaction;

// Modified from OneGrabFreeTransformer.cs
public class OneGrabFreeRotateTransformer : MonoBehaviour, ITransformer
{

    private IGrabbable _grabbable;
    private Pose _grabDeltaInLocalSpace;

    public void Initialize(IGrabbable grabbable)
    {
        _grabbable = grabbable;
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
        targetTransform.rotation = grabPoint.rotation * _grabDeltaInLocalSpace.rotation;
        //targetTransform.position = grabPoint.position - targetTransform.TransformVector(_grabDeltaInLocalSpace.position);
    }

    public void EndTransform() { }
}
