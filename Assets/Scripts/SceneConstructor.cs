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
    private bool m_table_initialized;
    private Dictionary<Int32, Vector3> m_table_points;

    // creates a pesudo plane as the wall surface
    private Plane m_wall_surface;
    private bool m_wall_initialized;
    private Dictionary<Int32, Vector3> m_wall_points;

    // creates a pesudo plane as the ceiling
    private Plane m_ceiling_surface;

    private Vector3 m_lampfoot = Vector3.zero;
    private Dictionary<Int32, Vector3> m_monitor_points;

    private bool m_monitor_initialized;
    private GameObject m_monitor;
    private Mesh m_monitor_mesh;
    private Material m_monitor_material;
    private Material m_wall_material;

    private Dictionary<Int32, Vector3> m_clock_points;
    private bool m_clock_initialized;

    private Dictionary<Int32, Vector3> m_lamp_points;
    private HashSet<int> m_optitrack_rigidbody_id;

    private bool m_lamp_points_added;

    [SerializeField]
    private GameObject clockPrefab;

    private GameObject m_clock;

    [SerializeField]
    private GameObject speakerPrefab;
    private GameObject m_speaker;
    private bool m_speaker_initialized;
    private Dictionary<Int32, Vector3> m_speaker_points;


    private GameObject m_tabletop;
    private float m_tabletop_width = 0.5f;
    private float m_tabletop_height = 0.5f * 9f / 16f;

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

    [Tooltip("The Streaming ID of the lamp rigid body in Motive")]
    public Int32 LampID;

    [Tooltip("The Streaming ID of the table rigid body in Motive")]
    public Int32 tableID;

    [Tooltip("The Streaming ID of the wall rigid body in Motive")]
    public Int32 wallID;

    [Tooltip("The Streaming ID of the monitor rigid body in Motive")]
    public Int32 monitorID;

    [Tooltip("The Streaming ID of the speaker rigid body in Motive")]
    public Int32 speakerID;

    //[Tooltip("The Streaming ID of the clock rigid body in Motive")]
    //public Int32 clockID;

    [Tooltip("Subscribes to this asset when using Unicast streaming.")]
    public bool NetworkCompensation = true;

    public Vector3 Clock_Manual_Offset = Vector3.zero;
    public GameObject Table_Model;

    public HashSet<int> RigidBodyMarkerIDs { get { return m_optitrack_rigidbody_id; } }
    public Dictionary<int, Vector3> MonitorMarkerIDs { get { return m_monitor_points; } }
    public Dictionary<int, Vector3> TableMarkerIDs { get { return m_table_points; } }
    public Dictionary<int, Vector3> WallMarkerIDs { get { return m_wall_points; } }

    public Plane getTableSurface()
    {
        return m_table_surface;
    }

    public Plane getWallSurface()
    {
        return m_wall_surface;
    }

    public Plane getCeilingSurface()
    {
        return m_ceiling_surface;
    }

    public Vector3 getLampFoot()
    {
        return m_lampfoot;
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
        m_optitrack_rigidbody_id = new HashSet<int>();
        m_lamp_points = new Dictionary<Int32, Vector3>();
        
        m_table_initialized = false;
        m_table_points = new Dictionary<int, Vector3>();
        m_table_surface = new Plane();

        m_wall_surface = new Plane();
        m_wall_points = new Dictionary<int, Vector3>();
        m_wall_initialized = false;

        m_clock_points = new Dictionary<int, Vector3>();
        //m_clock_initialized = false;

        m_monitor_initialized = false;
        m_monitor_points = new Dictionary<int, Vector3>();
        m_monitor_material = Resources.Load("Materials/UnlitBrowser", typeof(Material)) as Material;
        m_wall_material = Resources.Load("Materials/Wall", typeof(Material)) as Material;

        m_speaker_initialized = false;
        m_speaker_points = new Dictionary<int, Vector3>();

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
        this.StreamingClient.RegisterRigidBody(this, wallID);
        this.StreamingClient.RegisterRigidBody(this, monitorID);
        this.StreamingClient.RegisterRigidBody(this, LampID);
        this.StreamingClient.RegisterRigidBody(this, speakerID);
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
        initWall();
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

        if (!m_wall_initialized)
        {
            initWall();
            Debug.Log("Wall initialization is finished...");
        }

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

    private void initWall()
    {
        if (m_wall_initialized) return;

        if (IsRealTimeReconstruction)
        {
            OptitrackRigidBodyState rbState = StreamingClient.GetLatestRigidBodyState(wallID, NetworkCompensation);

            if (rbState == null) return;

            List<OptitrackMarkerState> markerState = StreamingClient.GetLatestMarkerStates();

            foreach (OptitrackMarkerState ms in markerState)
            {
                if (Math.Abs(ms.Position.z - rbState.Pose.Position.z) < 0.01)
                {
                    if (!m_wall_points.ContainsKey(ms.Id))
                    {
                        m_wall_points.Add(ms.Id, ms.Position);
                    }
                    else if (m_wall_points.ContainsKey(ms.Id))
                    {
                        m_wall_points[ms.Id] = ms.Position;
                    }
                }
            }

            // the plane must be created from three points
            if (m_wall_points.Count != 3)
            {
                m_wall_points.Clear();
                return;
            }
        }
        else
        {
            List<Marker> markers = GetMarkersByName("Wall");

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

                    Vector3 pos = new Vector3(-float.Parse(pstr[0]), float.Parse(pstr[1]), float.Parse(pstr[2]));
                    m_wall_points.Add(id, pos);
                }
            }


            if (m_wall_points.Count != 3)
            {
                m_wall_points.Clear();
                return;
            }
        }

        Vector3[] points = new Vector3[m_wall_points.Count];
        int cnt = 0;
        Vector3 highest_point = Vector3.zero;
        Vector3 lowest_point = Vector3.positiveInfinity;
        foreach (KeyValuePair<Int32, Vector3> point in m_wall_points)
        {
            if (point.Value.y > highest_point.y) highest_point = point.Value;
            if (point.Value.y < lowest_point.y) lowest_point = point.Value;
            points[cnt++] = point.Value;
            m_clock_points.Add(point.Key, point.Value);
        }


        // this is an offset created by the setup
        //Vector3 surface_offset = new Vector3(0, points[0].y, 0);

        // an estimation of the real surface
        m_wall_surface.Set3Points(points[0], points[1], points[2]);

        // create a cube-wall for visualization
        GameObject public_wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        public_wall.name = "Public Wall";
        public_wall.layer = 7;
        public_wall.tag = "WALL";
        public_wall.transform.position = (points[0] + points[1] + points[2]) / 3 + new Vector3(0f, -0.03f, -2.37f);
        public_wall.transform.localScale = new Vector3(6, 0.001f, 2.38f);
        public_wall.transform.localRotation = Quaternion.Euler(90, 90, 0);
        public_wall.GetComponent<MeshRenderer>().receiveShadows = false;
        public_wall.GetComponent<MeshRenderer>().material = m_wall_material;


        // Create another wall at left side
        GameObject public_wall_left = GameObject.CreatePrimitive(PrimitiveType.Cube);
        public_wall_left.name = "Public Wall";
        public_wall_left.layer = 7;
        public_wall_left.tag = "WALL";
        public_wall_left.transform.position = (points[0] + points[1] + points[2]) / 3 + new Vector3(-1.24f, -0.03f, 0.63f);
        public_wall_left.transform.localScale = new Vector3(2.5f, 0.001f, 3.1f);
        public_wall_left.transform.localRotation = Quaternion.Euler(90, 0, 0);
        public_wall_left.GetComponent<MeshRenderer>().receiveShadows = false;
        public_wall_left.GetComponent<MeshRenderer>().material = m_wall_material;


        // create a clock 
        m_clock = GameObject.Instantiate(clockPrefab);
        m_clock.name = "Clock";
        m_clock.layer = 8; // invisible layer

        // should make the text visible
        for (int i = 0; i <  m_clock.transform.childCount; i ++)
        {
            m_clock.transform.GetChild(i).gameObject.layer = 8;
        }

        m_clock.transform.position = (highest_point + lowest_point) / 2 + Clock_Manual_Offset;
        m_clock.transform.localScale = Vector3.one * (highest_point.y - lowest_point.y) / 10;
        m_clock.transform.localRotation = Quaternion.Euler(0, 90, 0);
        
        public_wall.transform.position -= new Vector3(public_wall.transform.position.x - 0.15f, 0, 0);


        foreach (KeyValuePair<int, Vector3> point in m_wall_points)
        {
            m_optitrack_rigidbody_id.Add(point.Key);
        }


        m_wall_initialized = true;
        m_clock_initialized = true;
    }

    private void initCeiling(Vector3[] points)
    {
        // this is an offset created by the setup
        Vector3 surface_offset = new Vector3(1.05f, points[0].y - 1.75f, 0);

        // an estimation of the real surface
        m_ceiling_surface.Set3Points(points[0] - surface_offset, points[1] - surface_offset, points[2] - surface_offset);

        GameObject ambient_ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ambient_ceiling.name = "Ambient Ceiling";
        ambient_ceiling.layer = 7;
        ambient_ceiling.tag = "CEILING";
        ambient_ceiling.transform.position = (points[0] + points[1] + points[2] - 3 * surface_offset) / 3 + new Vector3(0, 0.05f, - 2.37f);
        ambient_ceiling.transform.localScale = new Vector3(2.5f, 0.001f, 6f);
        ambient_ceiling.GetComponent<MeshRenderer>().receiveShadows = false;
        ambient_ceiling.GetComponent<MeshRenderer>().material = m_wall_material;
        //ambient_ceiling.transform.localRotation = Quaternion.Euler(90, 0, 0);
    }

    private void initTable()
    {
        if (m_table_initialized) return;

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

        } else
        {
            List<Marker> markers = GetMarkersByName("Table");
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
                    } else
                    {
                        pstr = marker.position.Substring(1, marker.position.Length - 2).Split();
                        pstr = pstr.Where(x => !string.IsNullOrEmpty(x)).ToArray();
                    }

                    // invert the x-coordinate
                    Vector3 pos = new Vector3(-float.Parse(pstr[0]), float.Parse(pstr[1]), float.Parse(pstr[2]));
                    m_table_points.Add(id, pos);
                }
            }


            if (m_table_points.Count != 3)
            {
                m_table_points.Clear();
                return;
            }
        }
 
        Vector3[] points = new Vector3[m_table_points.Count];
        int cnt = 0;
        foreach (KeyValuePair<Int32, Vector3> point in m_table_points)
        {
            points[cnt++] = point.Value;
        }
        

        // this is an offset created by the setup
        Vector3 surface_offset = new Vector3(0, points[0].y, 0);

        // an estimation of the real surface
        m_table_surface.Set3Points(points[0] - surface_offset, points[1] - surface_offset, points[2] - surface_offset);


        // now define a virtual center as the origin anchor of the lamp
        float[] diff = { (points[0] - points[1]).magnitude, (points[0] - points[2]).magnitude, (points[1] - points[2]).magnitude};

        if ((diff[0] < diff[1] && diff[0] > diff[2]) || (diff[0] > diff[1] && diff[0] < diff[2]))
        {
            m_lampfoot = (points[0] + points[1]) / 2;
        } else if ((diff[1] < diff[0] && diff[1] > diff[2]) || (diff[1] > diff[0] && diff[1] < diff[2]))
        {
            m_lampfoot = (points[0] + points[2]) / 2;
        } else
        {
            m_lampfoot = (points[1] + points[2]) / 2;
        }

        //GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        //table.name = "Table";
        //table.transform.position = (points[0] + points[1] + points[2]) / 3 + new Vector3(0f, -0.05f, 0);
        //table.transform.localScale = new Vector3(2, 0.01f, 3f);
        //table.GetComponent<MeshRenderer>().receiveShadows = false;


        //var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        //sphere.transform.parent = this.transform;
        //sphere.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        //sphere.transform.position = m_lampfoot;

        EventManager.TriggerEvent("updateWorldAnchor");

        // create a cube-wall for visualization
        GameObject personal_table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        personal_table.name = "Table";
        personal_table.layer = 7;
        personal_table.tag = "TABLE";
        personal_table.transform.position = (points[0] + points[1] + points[2] - 3 * surface_offset) / 3 + new Vector3(0, 0.005f, 0);
        personal_table.transform.localScale = new Vector3(2, 0.001f, 3f);
        personal_table.GetComponent<MeshRenderer>().receiveShadows = false;
        personal_table.GetComponent<MeshRenderer>().enabled = false;


        GameObject table_model = GameObject.Instantiate(Table_Model);
        table_model.layer = 8;
        table_model.transform.position = new Vector3(-0.36f, -0.02f, -0.76f);

        m_table_initialized = true;

        foreach (KeyValuePair<int, Vector3> point in m_table_points)
        {
            m_optitrack_rigidbody_id.Add(point.Key);
        }


        // init ceiling
        initCeiling(points);
    }
}
