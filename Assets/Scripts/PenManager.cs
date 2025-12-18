using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class PenManager : Singleton<PenManager>
{

    public CalibrationHandler calibrationHandler;

    private GameObject m_pen_top;
    private float m_pen_length = 0.1845f;
    private float m_tablet_width = 0.0217f;
    private float m_tablet_height = 0.0136f;
    // the tip is measured approximately 1845mm from the rigid body position along y-axis
    private GameObject m_pen_tip;

    public Vector3 PenTipPosition;

    public int cornerCount = 0;

    public Vector3 RotationAngles;

    [SerializeField]
    private TouchLis m_touchLis;

    private List<Vector3> m_penMarkedPos;

    private GameObject m_calibrate_plane;

    public class RegistraionStatus
    {

        public bool isRegistering = false; 
        public bool isRegistered = false;

        public RegistraionStatus(bool init)
        {
            isRegistering = init;
            isRegistered = init;
        }
    }

    [Tooltip("The object containing the OptiTrackStreamingClient script.")]
    public OptitrackStreamingClient StreamingClient;

    [Tooltip("The Streaming ID of the lamp rigid body in Motive")]
    public Int32 PenID;

    [Tooltip("Subscribes to this asset when using Unicast streaming.")]
    public bool NetworkCompensation = true;

    private void Awake()
    {

        m_pen_top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(m_pen_top.GetComponent<SphereCollider>());
        m_pen_top.name = "Pen";
        m_pen_top.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        m_pen_top.GetComponent<MeshRenderer>().receiveShadows = false;
        m_pen_top.transform.localScale = Vector3.one * 0.01f;

        m_pen_tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(m_pen_tip.GetComponent<SphereCollider>());
        m_pen_tip.layer = 8;
        m_pen_tip.name = "Pen-tip";
        m_pen_tip.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        m_pen_tip.GetComponent<MeshRenderer>().receiveShadows = false;
        m_pen_tip.transform.localPosition = Vector3.down * m_pen_length;
        m_pen_tip.transform.localScale = Vector3.one * 0.01f;
        m_pen_tip.transform.parent = m_pen_top.transform;

        m_penMarkedPos = new List<Vector3>();

        m_calibrate_plane = null;
    }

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

        this.StreamingClient.RegisterRigidBody(this, PenID);
  
    }

    // Update is called once per frame
    void Update()
    {

        UpdatePose();

        DetectKeys();
    }


    public void HideCalibrationSurface()
    {
        if (m_calibrate_plane != null && m_calibrate_plane.activeSelf)
        {
            m_calibrate_plane.SetActive(false);

            for (int i = 1; i < 5; i++)
            {
                GameObject.Find("tabletCorner" + i).SetActive(false);
            }
        }
    }

    public void ReCalibrate()
    {
        if (m_calibrate_plane != null && !m_calibrate_plane.activeSelf)
        {
            m_calibrate_plane.SetActive(true);
            cornerCount = 0;
            m_penMarkedPos.Clear();
        }
    }

    private void DetectKeys()
    {

        if (calibrationHandler.isActiveAndEnabled && calibrationHandler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.TOUCH_START)
        {
            if (m_calibrate_plane != null && !m_calibrate_plane.activeSelf && Input.GetKeyDown(KeyCode.F))
            {
                m_calibrate_plane.SetActive(true);
                return;
            } else
            {
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    if (cornerCount <= 3)
                    {
                        GameObject t = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        Destroy(t.GetComponent<SphereCollider>());
                        t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        t.GetComponent<MeshRenderer>().receiveShadows = false;
                        t.transform.position = PenTipPosition;
                        t.transform.localScale = Vector3.one * 0.005f;


                        m_penMarkedPos.Add(PenTipPosition);
                        cornerCount += 1;
                        t.name = "tabletCorner" + cornerCount;
                    }

                }
                else if (Input.GetKeyDown(KeyCode.D))
                {
                    if (cornerCount >= 1)
                    {
                        Destroy(GameObject.Find("tabletCorner" + cornerCount));
                        m_penMarkedPos.RemoveAt(cornerCount - 1);
                        cornerCount -= 1;
                        Debug.Log("ReMark Corner" + cornerCount);
                    }

                }
                else if (Input.GetKeyDown(KeyCode.R))
                {

                    for (int i = 1; i < 5; i++)
                    {
                        Destroy(GameObject.Find("tabletCorner" + i));
                    }

                    m_penMarkedPos.Clear();
                    cornerCount = 0;
                }
                else if (Input.GetKeyDown(KeyCode.F))
                {

                    calibrationHandler.SetTouchCorners(m_penMarkedPos.ToArray());

                    GameObject tablet = new GameObject();
                    tablet.name = "tablet";
                    tablet.layer = 7;

                    MeshFilter meshFilter = tablet.AddComponent<MeshFilter>();
                    MeshRenderer meshRenderer = tablet.AddComponent<MeshRenderer>();

                    Mesh mesh = new Mesh();
                    meshFilter.mesh = mesh;

                    // Define the vertices of the triangle
                    Vector3[] vertices = new Vector3[]
                    {
                        m_penMarkedPos[0], // - new Vector3(0, 0.005f, 0),
                        m_penMarkedPos[1], // - new Vector3(0, 0.005f, 0),
                        m_penMarkedPos[2], // - new Vector3(0, 0.005f, 0),
                        m_penMarkedPos[3], // - new Vector3(0, 0.005f, 0)
                    };

                    // Define the triangles using the vertices
                    int[] triangles = new int[]
                    {
                        0, 1, 2,  // First triangle
                        2, 1, 3   // Second triangle
                    };

                    // Set the mesh vertices and triangles
                    mesh.vertices = vertices;
                    mesh.triangles = triangles;

                    // You may also want to calculate normals and UVs for rendering
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();

                    // Assign a material for rendering
                    meshRenderer.material = new Material(Shader.Find("Standard"));
                    tablet.AddComponent<MeshCollider>();

                    m_penMarkedPos.Clear();
                    cornerCount = 0;

                    //calibrationHandler.CurrentCalibrateStatus = CalibrationHandler.CalibrationStatus.TOUCH_CALIBRATE;
                    m_calibrate_plane = tablet;
                }
            }
            
        } else if (calibrationHandler.isActiveAndEnabled && calibrationHandler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.END)
        {

            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (cornerCount <= 3)
                {
                    //GameObject t = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    //t.transform.position = PenTipPosition;
                    //t.transform.localScale = Vector3.one * 0.01f;
                    //t.GetComponent<MeshRenderer>().receiveShadows = false;
                    //t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    //Destroy(t.GetComponent<SphereCollider>());

                    m_touchLis.SendPenMarks("corner" + (cornerCount + 1), PenTipPosition);
                    m_penMarkedPos.Add(PenTipPosition);
                    cornerCount += 1;
                    Debug.Log("Mark Corner" + cornerCount + " at Position: " + PenTipPosition);
                }

            }
            else if (Input.GetKeyDown(KeyCode.D))
            {
                if (cornerCount >= 1)
                {
                    m_penMarkedPos.RemoveAt(cornerCount - 1);
                    cornerCount -= 1;
                    Debug.Log("ReMark Corner" + cornerCount);
                }

            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                m_touchLis.ResetPenMarks();
            }
            else if (Input.GetKeyDown(KeyCode.F))
            {
                m_touchLis.SendPenMarkEnd();

                // assume that we follow the order of top-left; top-right and then botton-left;
                Vector3 widthNormal = Vector3.Normalize(m_penMarkedPos[1] - m_penMarkedPos[0]);
                Vector3 heightNormal = Vector3.Normalize(m_penMarkedPos[2] - m_penMarkedPos[0]);

                GameObject tablet = new GameObject();
                tablet.layer = 7;

                MeshFilter meshFilter = tablet.AddComponent<MeshFilter>();
                MeshRenderer meshRenderer = tablet.AddComponent<MeshRenderer>();

                Mesh mesh = new Mesh();
                meshFilter.mesh = mesh;

                // Define the vertices of the triangle
                Vector3[] vertices = new Vector3[]
                {
                m_penMarkedPos[0], // - new Vector3(0, 0.005f, 0),
                m_penMarkedPos[1], // - new Vector3(0, 0.005f, 0),
                m_penMarkedPos[2], // - new Vector3(0, 0.005f, 0),
                m_penMarkedPos[3], // - new Vector3(0, 0.005f, 0)
                };

                // Define the triangles using the vertices
                int[] triangles = new int[]
                {
                0, 1, 2,  // First triangle
                2, 1, 3   // Second triangle
                };

                // Set the mesh vertices and triangles
                mesh.vertices = vertices;
                mesh.triangles = triangles;

                // You may also want to calculate normals and UVs for rendering
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                // Assign a material for rendering
                meshRenderer.material = new Material(Shader.Find("Standard"));
                tablet.AddComponent<MeshCollider>();

            }
        }

        
    }

    private Vector<double> QuaternionToNormal(Quaternion quaternion)
    {
        var rotationMatrix = Matrix<double>.Build.DenseOfArray(new double[,]
           {
                { 1 - 2 * (quaternion[2] * quaternion[2] + quaternion[3] * quaternion[3]), 2 * (quaternion[1] * quaternion[2] - quaternion[0] * quaternion[3]), 2 * (quaternion[1] * quaternion[3] + quaternion[0] * quaternion[2]) },
                { 2 * (quaternion[1] * quaternion[2] + quaternion[0] * quaternion[3]), 1 - 2 * (quaternion[1] * quaternion[1] + quaternion[3] * quaternion[3]), 2 * (quaternion[2] * quaternion[3] - quaternion[0] * quaternion[1]) },
                { 2 * (quaternion[1] * quaternion[3] - quaternion[0] * quaternion[2]), 2 * (quaternion[2] * quaternion[3] + quaternion[0] * quaternion[1]), 1 - 2 * (quaternion[1] * quaternion[1] + quaternion[2] * quaternion[2]) }
           });

        var normalVector = rotationMatrix.Column(2);

        return normalVector;
    }

    private void UpdatePose()
    {
        OptitrackRigidBodyState rbState = StreamingClient.GetLatestRigidBodyState(PenID, NetworkCompensation);
        if (rbState != null)
        {
            m_pen_top.transform.position = ApplyTransformation(StudyManager._instance.TransformationMatrix, rbState.Pose.Position);
            m_pen_top.transform.rotation = rbState.Pose.Orientation; //  * Quaternion.Euler(0, 0, -rbState.Pose.Orientation.eulerAngles.z);
            PenTipPosition = m_pen_tip.transform.position;
        }
    }

    private Vector3 ApplyTransformation(Matrix<double> transformationMatrix, Vector3 point)
    {
        // Augment the point with 1.0 and multiply by the transformation matrix
        Vector<double> augmentedPoint = ToHomogeneous(point);
        Vector<double> transformedPoint = transformationMatrix.Multiply(augmentedPoint);
        // Extract the transformed point without the augmentation
        return new Vector3((float)transformedPoint[0], (float)transformedPoint[1], (float)transformedPoint[2]);
    }

    private Vector<double> ToHomogeneous(Vector3 point)
    {
        return Vector<double>.Build.DenseOfArray(new double[] { point.x, point.y, point.z, 1 });
    }
}
