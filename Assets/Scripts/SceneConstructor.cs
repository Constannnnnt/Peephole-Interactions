using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.Tilemaps;
using System.IO;
using UnityEditor;
using System.Linq;

public class SceneConstructor : Singleton<SceneConstructor>
{

    #region private members

    // creates a pesudo plane as the table surface
    private Plane m_table_surface;
    private Plane m_touch_marker_plane;
    private bool m_table_initialized;
    private Dictionary<Int32, Vector3> m_table_points;
    private Vector3[] m_table_marker_positions;
    private Vector3[] m_transformed_table_marker_positions;

    private Dictionary<Int32, Vector3> m_display_points;
    private Vector3[] m_display_marker_positions;
    private Vector3[] m_transformed_display_marker_positions;

    private float width = 0.86f;
    public float DisplayWidth => width;
    private float height = 0.46f;
    public float DisplayHeight => height;

    [Serializable]
    private struct Marker
    {
        public string type;
        public string label;
        public string id;
        public string position;
        public string rotation;
    }

    private Marker[] m_markers;

    #endregion

    public string OptiTrackDataJson = "optitrack_data.json";
    public bool IsRealTimeReconstruction = true;

    [Tooltip("The object containing the OptiTrackStreamingClient script.")]
    public OptitrackStreamingClient StreamingClient;

    [Tooltip("The Streaming ID of the table rigid body in Motive")]
    public Int32 tableID;

    [Tooltip("Subscribes to this asset when using Unicast streaming.")]
    public bool NetworkCompensation = true;

    public Vector3 Clock_Manual_Offset = Vector3.zero;
    public GameObject Table_Model;

    public Dictionary<int, Vector3> TableMarkerIDs { get { return m_table_points; } }


    public Plane getTableSurface()
    {
        return m_table_surface;
    }

    private void Awake()
    {
        //Cursor.visible = false;

        // Load the scene data
        var filePath = "Assets/Prefabs/" + OptiTrackDataJson;
#if !UNITY_EDITOR
        filePath = System.IO.Directory.GetCurrentDirectory() + Path.DirectorySeparatorChar + filePath;
        if (!File.Exists(filePath)) {
           filePath = System.IO.Directory.GetCurrentDirectory() + Path.DirectorySeparatorChar + OptiTrackDataJson;
        }
#endif
        if (File.Exists(filePath))
        {

            string dataAsJson = File.ReadAllText(filePath);
            dataAsJson = "{\"Items\":" + dataAsJson + "}";

            m_markers = JsonHelper.FromJson<Marker>(dataAsJson);
        }
    }

        // Start is called before the first frame update
    void Start()
    {
        
        
        m_table_initialized = false;
        m_table_points = new Dictionary<int, Vector3>();
        m_table_surface = new Plane();
        m_transformed_table_marker_positions = new Vector3[3];

        m_display_points = new Dictionary<int, Vector3>();
        m_display_marker_positions = new Vector3[4];
        m_transformed_display_marker_positions = new Vector3[4];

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

        this.StreamingClient.RegisterRigidBody(this, tableID);
        //this.StreamingClient.RegisterRigidBody(this, clockID);

    }

#if UNITY_2017_1_OR_NEWER
    void OnEnable()
    {
        Application.onBeforeRender += OnBeforeRender;
    }


    void OnDisable()
    {
        Application.onBeforeRender -= OnBeforeRender;
    }


    void OnBeforeRender()
    {
        initTable();
    }
#endif

    // Update is called once per frame
    void Update()
    {
        if (!m_table_initialized)
        {
            initTable();
            Debug.Log("Table initialization is finised...");
        }
    }

    public Vector3[] GetTableMarkerPositions()
    {
        return m_table_marker_positions;
    }

    public Vector3[] GetDisplayMarkerPositions()
    {
        return m_display_marker_positions;
    }

    public void SetTransformedTablePositions(Vector3[] tp)
    {
        for (int i = 0; i < tp.Length; i++)
        {
            m_transformed_table_marker_positions[i] = tp[i];
        }  
    }

    public Vector3[] GetTransformedTablePositions()
    {
        return m_transformed_table_marker_positions;
    }

    public void SetTransformedDisplayPositions(Vector3[] tp)
    {
        for (int i = 0; i < tp.Length; i++)
        {
            m_transformed_display_marker_positions[i] = tp[i];
        }
    }

    public Vector3[] GetTransformedDisplayPositions()
    {
        return m_transformed_display_marker_positions;
    }

    public void SetTouchTrackedPlane(Vector3 normal, Vector3 center)
    {
        m_touch_marker_plane = new Plane(normal, center);
    }

    public Plane GetTouchTrackedPlane()
    {
        return m_touch_marker_plane;
    }
    
    private List<Marker> GetMarkersByName(string name)
    {
        List<Marker> markers = new List<Marker>();

        string rigidbodyid = string.Empty;

        foreach(var marker in m_markers)
        {
            if (marker.type == "Rigid Body")
            {
                if (marker.label == name)
                {
                    rigidbodyid = marker.id;
                }
            }
        }

        foreach (var marker in m_markers)
        {
            //if (marker.type == "Marker")
            //{
            //    string[] labels = marker.label.Split(":");
            //    if (labels[0] == name)
            //    {
            //        markers.Add(marker);
            //    }
            if (marker.type == "Rigid Body Marker")
            {
                if (marker.id == rigidbodyid)
                {
                    markers.Add(marker);
                }
            } else if (marker.type == "Rigid Body")
            {
                if (marker.label == name)
                {
                    markers.Add(marker);
                }
            }
        }

        return markers;
    }

    private void SetMarkersPositionsByName(string name, List<Marker> markers)
    {
        for (int i = 0; i < markers.Count; i++)
        {
            Marker marker = markers[i];
            if (marker.type == "Rigid Body Marker")
            {
                Int32 id = Int32.Parse(marker.id[marker.id.Length - 1].ToString()) + i;
                string[] pstr;
                if (marker.position[1] == ' ')
                {
                    pstr = marker.position.Substring(2, marker.position.Length - 3).Split();
                    pstr = pstr.Where(x => !string.IsNullOrEmpty(x)).ToArray();
                }
                else
                {
                    pstr = marker.position.Substring(1, marker.position.Length - 2).Split();
                    pstr = pstr.Where(x => !string.IsNullOrEmpty(x)).ToArray();
                }

                // invert the x-coordinate
                Vector3 pos = new Vector3(-float.Parse(pstr[0]), float.Parse(pstr[1]), float.Parse(pstr[2]));

                if (name == "Table")
                {
                    m_table_points.Add(id, pos);
                } else if (name == "Display")
                {
                    m_display_points.Add(id, pos);
                }
            }
        }
    }

    private void initTable()
    {
        if (m_table_initialized) return;

        // RealTime tracking the markers or loaded the markers by default
        if (IsRealTimeReconstruction)
        {
            OptitrackRigidBodyState rbState = StreamingClient.GetLatestRigidBodyState(tableID, NetworkCompensation);

            if (rbState == null) return;

            List<OptitrackMarkerState> markerState = StreamingClient.GetLatestMarkerStates();

            foreach (OptitrackMarkerState ms in markerState)
            {
                if (Math.Abs(ms.Position.y - rbState.Pose.Position.y) < 0.05)
                {
                    if (!m_table_points.ContainsKey(ms.Id))
                    {
                        m_table_points.Add(ms.Id, ms.Position);
                    }
                    else if (m_table_points.ContainsKey(ms.Id))
                    {
                        m_table_points[ms.Id] = ms.Position;
                    }
                }
            }



            // the plane must be created from three points
            if (m_table_points.Count != 3)
            {
                m_table_points.Clear();
                return;
            }

        } 
        else {
            List<Marker> markers = GetMarkersByName("Table");

            SetMarkersPositionsByName("Table", markers);

            if (m_table_points.Count != 3)
            {
                m_table_points.Clear();
                return;
            }

            markers = GetMarkersByName("Display");

            SetMarkersPositionsByName("Display", markers);

            if (m_display_points.Count != 4)
            {
                m_display_points.Clear();
                return;
            }
        }
 
        Vector3[] points = new Vector3[m_table_points.Count];
        int cnt = 0;
        foreach (KeyValuePair<Int32, Vector3> point in m_table_points)
        {
            points[cnt++] = point.Value;
        }

        float surface_offset = (points[0].y + points[1].y + points[2].y) / 3;

        // this is an offset created by the setup
        Vector3 calibrated_plane = new Vector3(0, surface_offset, 0);

        // an estimation of the real surface
        m_table_surface.Set3Points(points[0] - calibrated_plane, points[1] - calibrated_plane, points[2] - calibrated_plane);

        m_table_marker_positions = new Vector3[3] { points[0] - calibrated_plane, points[1] - calibrated_plane, points[2] - calibrated_plane };

        Vector3[] display_points = new Vector3[m_display_points.Count];
        cnt = 0;
        foreach (KeyValuePair<Int32, Vector3> point in m_display_points)
        {
            display_points[cnt++] = point.Value;
        }

        surface_offset = (display_points[0].y + display_points[1].y + display_points[2].y + display_points[3].y) / 4;
        calibrated_plane = new Vector3(0, surface_offset, 0);

        m_display_marker_positions = new Vector3[4] { display_points[0] - calibrated_plane, display_points[1] - calibrated_plane, display_points[2] - calibrated_plane, display_points[3] - calibrated_plane };

        m_table_initialized = true;
    }
}
