using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FingerTipTrackingManager : MonoBehaviour
{

    [Tooltip("The object containing the OptiTrackStreamingClient script.")]
    public OptitrackStreamingClient StreamingClient;

    [Tooltip("The Streaming ID of the lamp rigid body in Motive")]
    public Int32 TipID;

    [Tooltip("Subscribes to this asset when using Unicast streaming.")]
    public bool NetworkCompensation = true;

    private Vector3 m_position;
    private Quaternion m_rotation;

    // Start is called before the first frame update
    void Start()
    {
        // If the user didn't explicitly associate a client, find a suitable default.
        if (this.StreamingClient == null)
        {
            this.StreamingClient = OptitrackStreamingClient.FindDefaultClient();

            // If we still couldn't find one, disable this component.
            if (this.StreamingClient == null)
            {
                Debug.LogError(GetType().FullName + ": Streaming client not set, and no " + typeof(OptitrackStreamingClient).FullName + " components found in scene; disabling this component.", this);
                this.enabled = false;
                return;
            }
        }

        this.StreamingClient.RegisterRigidBody(this, TipID);

    }

    // Update is called once per frame
    void Update()
    {
        OptitrackRigidBodyState rbState = StreamingClient.GetLatestRigidBodyState(TipID, NetworkCompensation);
        if (rbState != null)
        {
            m_position = rbState.Pose.Position;
            m_rotation = rbState.Pose.Orientation;//  * Quaternion.Euler(0, 0, -rbState.Pose.Orientation.eulerAngles.z);
        }
    }

    public Tuple<Vector3, Quaternion> GetTransformation()
    {
        return new Tuple<Vector3, Quaternion>(m_position, m_rotation);
    }
}
