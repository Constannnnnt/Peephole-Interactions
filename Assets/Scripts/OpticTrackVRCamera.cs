using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OpticTrackVRCamera : MonoBehaviour
{
    [Tooltip("The object containing the OptiTrackStreamingClient script.")]
    public OptitrackStreamingClient StreamingClient;

    [Tooltip("The Streaming ID of the rigid body in Motive")]
    public Int32 RigidBodyId;

    [Tooltip("Subscribes to this asset when using Unicast streaming.")]
    public bool NetworkCompensation = true;

    private bool m_init = false;
    public bool tracked_once = false;
    public Vector3 EnvOffset;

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

        this.StreamingClient.RegisterRigidBody(this, RigidBodyId);
        this.transform.localRotation = Quaternion.Euler(0, 90, 0);

    }

    // Update is called once per frame
    void Update()
    {
        if (tracked_once)
        {
            if (!m_init)
                UpdatePose();
        } else
        {
            UpdatePose();
        }


        // 
    }

    private void UpdatePose()
    {
        OptitrackRigidBodyState rbState = StreamingClient.GetLatestRigidBodyState(RigidBodyId, NetworkCompensation);
        if (rbState != null)
        {

            this.transform.position = rbState.Pose.Position;

        }
        m_init = true;
    }
}
