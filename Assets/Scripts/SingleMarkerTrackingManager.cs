using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class SingleMarkerTrackingManager : MonoBehaviour
{

    [Tooltip("The object containing the OptiTrackStreamingClient script.")]
    public OptitrackStreamingClient StreamingClient;
    [Tooltip("Subscribes to this asset when using Unicast streaming.")]
    public bool NetworkCompensation = false;

    private HashSet<int> m_static_markers = new HashSet<int>();

    private Dictionary<int, Vector3> m_markers_position = new Dictionary<int, Vector3>();
    private int m_buffer_size = 5;
    private Dictionary<int, Queue<Vector3>> m_stable_markers_buffer = new Dictionary<int, Queue<Vector3>>();

    public float tracked_marker_precision = 0.1f;
    public float moving_marker_precision = 0.1f;
    private HashSet<int> m_tracked_markers = new HashSet<int>();
    private object m_marker_lock = new object();
    private Dictionary<int, Vector3> m_tracked_markers_position = new Dictionary<int, Vector3>();

    [SerializeField]
    private InfoLogger m_infoLogger;


    private Vector3 m_decouple_last_tracked_position;
    private GameObject m_visual_tracker;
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
    }

    // Update is called once per frame
    void Update()
    {
        TrackSingleMarkers();
    }

    List<OptitrackMarkerState> GetMovingMarkers(List<OptitrackMarkerState> markerState)
    {
        List<OptitrackMarkerState> result = new List<OptitrackMarkerState>();

        // check if we previous have this marker in memory
        foreach (var marker in markerState)
        {
            if (m_markers_position.ContainsKey(marker.Id))
            {
                float dist = Vector3.Distance(marker.Position, m_markers_position[marker.Id]);

                if (dist < tracked_marker_precision && m_static_markers.Contains(marker.Id)) {
                    continue;
                }
                else if (dist < tracked_marker_precision && !m_static_markers.Contains(marker.Id))
                {
                    m_static_markers.Add(marker.Id);
                }
                else if (dist >= tracked_marker_precision && m_static_markers.Contains(marker.Id))
                {
                    m_static_markers.Remove(marker.Id);
                    result.Add(marker);
                } else if (dist >= tracked_marker_precision && !m_static_markers.Contains(marker.Id))
                {
                    result.Add(marker);

                }
                m_markers_position[marker.Id] = marker.Position;
            }
            else
            {
                m_markers_position.Add(marker.Id, marker.Position);
            }
        }

        return result;
    }

    Dictionary<int, Vector3> GetStableMovingMarkers(List<OptitrackMarkerState> movingMarkers)
    {
        Dictionary<int, Vector3> result = new Dictionary<int, Vector3>();
        HashSet<int> idkeys = new HashSet<int>();

        // get all moving markers ID
        foreach (OptitrackMarkerState marker in movingMarkers)
        {
            idkeys.Add(marker.Id);
            result[marker.Id] = marker.Position;
        }

        // remove dummy ids if it previously appeared in buffer, but now disappeared
        List<int> removeKeys = new List<int>();
        foreach (KeyValuePair<int, Queue<Vector3>> markerpairs in m_stable_markers_buffer)
        {
            if (!idkeys.Contains(markerpairs.Key))
            {
                removeKeys.Add(markerpairs.Key);
            }
        }

        foreach (int id in removeKeys)
        {
            m_stable_markers_buffer[id].Clear();
            m_stable_markers_buffer.Remove(id);
        }

        //Dictionary<int, Vector3> tmp = new Dictionary<int, Vector3>();
        //foreach (var kv in result)
        //{
        //    if (m_stable_markers_buffer.ContainsKey(kv.Key)) {
        //        Vector3 average = Vector3.zero;
        //        Queue<Vector3> pos_buffer = m_stable_markers_buffer[kv.Key];
        //        if (pos_buffer.Count > 0)
        //        {
        //            foreach (Vector3 p in pos_buffer)
        //            {
        //                average += p;
        //            }
        //            average /= pos_buffer.Count;
        //        }

        //        float dist = Vector3.Distance(kv.Value, average);

        //        if (dist >= moving_marker_precision)
        //        {
        //            tmp[kv.Key] = average;
        //        }
        //    }
        //}

        //foreach (var kv in tmp)
        //{
        //    result[kv.Key] = kv.Value;
        //}

        foreach (KeyValuePair<int, Vector3> marker in result)
        {
            if (!m_stable_markers_buffer.ContainsKey(marker.Key))
            {
                m_stable_markers_buffer.Add(marker.Key, new Queue<Vector3>());
                m_stable_markers_buffer[marker.Key].Enqueue(marker.Value);
            }
            else if (m_stable_markers_buffer[marker.Key].Count < m_buffer_size)
            {
                m_stable_markers_buffer[marker.Key].Enqueue(marker.Value);
            }
            else if (m_stable_markers_buffer[marker.Key].Count >= m_buffer_size)
            {
                m_stable_markers_buffer[marker.Key].Dequeue();
                m_stable_markers_buffer[marker.Key].Enqueue(marker.Value);
            }
        }

        return result;
    }

    bool IsMarkerAppear(List<OptitrackMarkerState> markerState)
    {
        bool result = false;

        foreach (OptitrackMarkerState ms in markerState)
        {
            if (m_tracked_markers.Contains(ms.Id))
            {
                result = true;
            }
        }

        return result;
    }

    void TrackSingleMarkers()
    {
        List<OptitrackMarkerState> markerState = StreamingClient.GetLatestMarkerStates();

        if (markerState == null || markerState.Count == 0) return;

        bool is_marker_appear = IsMarkerAppear(markerState);

        List<OptitrackMarkerState> moving_markers = GetMovingMarkers(markerState);

        // filter hyperjupter markers
        Dictionary<int, Vector3> stable_moving_markers = GetStableMovingMarkers(moving_markers);

        //foreach (var kv in stable_moving_markers)
        //{
        //    print(kv.Key + " " + kv.Value);
        //}
        
        UpdateTrackedMarkers(stable_moving_markers);
       
    }

    private void UpdateTrackedMarkers(Dictionary<int, Vector3> markers)
    {
        lock(m_marker_lock)
        {
            foreach(var kv in markers)
            {
                if (m_tracked_markers_position.ContainsKey(kv.Key))
                {
                    m_tracked_markers_position[kv.Key] = kv.Value;
                } else
                {
                    m_tracked_markers_position.Add(kv.Key, kv.Value);
                }
            }

            HashSet<int> keys = new HashSet<int>();

            foreach (var kv in m_tracked_markers_position)
            {
                if (!markers.ContainsKey(kv.Key))
                {
                    keys.Add(kv.Key);
                }
            }

            foreach (int key in keys)
            {
                m_tracked_markers_position.Remove(key);
            }
        }
    }


    public Dictionary<int, Vector3> GetTrackedSingleMarkers()
    {
        Dictionary<int, Vector3> ret;
        
        ret = m_tracked_markers_position;

        return ret;
    }

    public Vector3 GetSingleMarkerByDecouple()
    {
        List<OptitrackMarkerState> markerState = StreamingClient.GetLatestMarkerStates();

        foreach (var marker in markerState)
        {
            if (m_tracked_markers_position.ContainsKey(marker.Id) && marker.Size < 0.01f)
            {
                m_decouple_last_tracked_position = m_tracked_markers_position[marker.Id];
                return m_decouple_last_tracked_position;
            }
        }

        return m_decouple_last_tracked_position;
    }


    public Vector3 GetSingleMarkerbySize(int size)
    {
        List<OptitrackMarkerState> markerState = StreamingClient.GetLatestMarkerStates();

        // smaller size marker
        if (size == 0)
        {
            foreach (var marker in markerState)
            {
                if (m_tracked_markers_position.ContainsKey(marker.Id) && marker.Size < 0.01f)
                {
                   return m_tracked_markers_position[marker.Id];
                }
            }
        }
        // bigger size marker
        else if (size == 1)
        {
            foreach (var marker in markerState)
            {
                if (m_tracked_markers_position.ContainsKey(marker.Id) && marker.Size > 0.01f)
                {
                    return m_tracked_markers_position[marker.Id];
                }
            }
        }

        return Vector3.zero;
    }
}
