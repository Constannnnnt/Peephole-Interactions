// #define TOUCHTEST

using MathNet.Numerics.LinearAlgebra;
using Oculus.Interaction.PoseDetection;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;
using UnityEngine.Networking;
using Unity.VisualScripting;
using Newtonsoft.Json.Linq;
using OVRSimpleJSON;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.Statistics;

public class CalibrationHandler : MonoBehaviour
{
    public enum CalibrationStatus
    {
        INIT,
        START,
        TRACK_COMPUTE,
        TRACK_COMPUTE_END,
        TOUCH_START,
        TOUCH_CALIBRATE,
        TOUCH_CALIBRATE_END,
        END,
    }
    private static readonly System.Collections.Concurrent.ConcurrentQueue<Action> RunOnMainThread = new System.Collections.Concurrent.ConcurrentQueue<Action>();

    [SerializeField]
    private GameObject m_Instruction;
    [SerializeField]
    private Button m_CalibrationHeadsetButton;
    [SerializeField]
    private TextMeshProUGUI m_CalibrateText;
    [SerializeField]
    private TextMeshProUGUI m_PointNum;
    [SerializeField]
    private TextMeshProUGUI m_Accuracy;
    [SerializeField]
    private Button m_NextCalibrateButton;
    [SerializeField]
    private Button m_NextTaskButton;
    private bool m_MatrixSavedFirstTime;
    private bool m_MatrixComputing;
    [SerializeField]
    private GameObject m_Task;
    // Start is called before the first frame update

    [SerializeField]
    private GameObject m_OVRSpace;
    [SerializeField]
    private GameObject m_LeftHandAnchor;

    [SerializeField]
    private GameObject m_RightHandAnchor;

    
    [SerializeField]
    private GameObject m_visual_marker; 
    [SerializeField]
    private GameObject m_visual_tip;
    [SerializeField]
    private GameObject m_visual_touch;
    [SerializeField]
    private GameObject m_targetCircle;
    [SerializeField]
    private GameObject[] m_caliTargets = new GameObject[4];
    private bool m_move2Experiment = false;

    [SerializeField]
    private GameObject m_breakNotification;

    [SerializeField]
    private Material m_UnHoverMaterial;

    public int HeadsetID = 0;
    [SerializeField]
    private GameObject m_Stage1Description;
    [SerializeField]
    private GameObject m_Stage2Description;
    private CalibrationStatus m_CalibrateStatus;
    public CalibrationStatus CurrentCalibrateStatus { get { return m_CalibrateStatus; } set { m_CalibrateStatus = value; } }

    [Tooltip("The object containing the OptiTrackStreamingClient script.")]
    public OptitrackStreamingClient StreamingClient;
    [Tooltip("Subscribes to this asset when using Unicast streaming.")]
    public bool NetworkCompensation = false;

    [SerializeField]
    private SingleMarkerTrackingManager m_TrackingMarker;
    [SerializeField]
    private FingerTipTrackingManager m_FingerTracking;

    private static System.Random rng = new System.Random();

    public Transform LeftControllerPokeTransform;
    public Transform RightControllerPokeTransform;


    private List<Vector3> m_OptiTrackPoints = new List<Vector3>();
    private List<Vector3> m_OculusPoints = new List<Vector3>();

    // we assume that we have 
    private float m_initialTouchThicknessThreshold = 0.5f;
    //private List<Vector3> m_TouchCenterArrs = new List<Vector3>();
    private List<Vector3> m_TouchMarkers = new List<Vector3>();
    private List<Quaternion> m_TouchLocalUps = new List<Quaternion>();
    private List<Vector3> m_TouchPoses = new List<Vector3>();
    private List<Vector3> m_MarkerUp = new List<Vector3>();
    //private List<float> m_TouchDistances = new List<float>();
    private Vector3[] m_TouchCorners = new Vector3[4];
    private bool m_CornerSet = false;
    private bool m_TouchComputing = false;

    public GameObject Env;
    public TouchTracker m_touchtracker;

    private Matrix<double> m_ComputedMatrix;

    private Dictionary<string, float> calibrate_plane_dims = new Dictionary<string, float>();
    private Dictionary<string, Vector3> calibrate_plane_dirs = new Dictionary<string, Vector3>();

    public int NumSamplePoints = 4;

    private string MatrixUrl = Configs.URL + "compute_transformation_matrix";
    private string PlaneUrl = Configs.URL + "fit_plane";
    private string SphereUrl = Configs.URL + "model_sphere";
    private string VectorUrl = Configs.URL + "compute_vector";


    private void Awake()
    {
        m_MatrixSavedFirstTime = true;
        m_MatrixComputing = false;
        m_TouchComputing = false;
    }
    private void OnEnable()
    {
        if (m_Instruction.activeSelf) m_Instruction.SetActive(false);
        
    }

    void Start()
    {
        m_NextTaskButton.onClick.AddListener(OnProceedTask);
        m_NextCalibrateButton.onClick.AddListener(OnProceedCalibrate);
        m_CalibrationHeadsetButton.onClick.AddListener(OnCalibrationHeadset);
        m_NextTaskButton.gameObject.SetActive(false);
        m_NextCalibrateButton.gameObject.SetActive(false);
        if (m_Stage2Description.activeSelf) m_Stage2Description.SetActive(false);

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

        m_CalibrateStatus = CalibrationStatus.INIT;

        //m_visual_tracker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        //m_visual_tracker.name = "Visual Tracker";
        //m_visual_tracker.transform.localScale = Vector3.one * 0.01f;
        if (m_visual_marker.activeSelf) m_visual_marker.SetActive(false);
        if (m_visual_tip.activeSelf) m_visual_tip.SetActive(false);

        if (m_visual_touch.activeSelf) m_visual_touch.SetActive(false);
    }

    IEnumerator TestSendData()
    {
        // Create a JSON string or object to send


        Vector3[] testSrc = new Vector3[]
        {
            new Vector3(-0.32140f, 0.12330f, -0.35999f),
            new Vector3(-0.35541f, 0.13103f, -0.35876f),
            new Vector3(-0.31787f, 0.11558f, -0.36063f),
            new Vector3(-0.35397f, 0.12922f, -0.35706f),
            new Vector3(-0.69076f, 0.08406f, 0.00931f),
            new Vector3(-0.70842f, 0.37634f, 0.00238f),
            new Vector3(-0.71054f, 0.37842f, 0.00900f),
            new Vector3(-0.71093f, 0.35398f, -0.00834f),
            new Vector3(-0.62227f, 0.15598f, -0.01531f),
            new Vector3(-0.62039f, 0.15067f, -0.01657f),
            new Vector3(-0.62843f, 0.17134f, -0.01270f),
            new Vector3(-0.62160f, 0.15419f, -0.01560f),
            new Vector3(-0.62093f, 0.15226f, -0.01610f),
            new Vector3(-0.62143f, 0.14893f, -0.01792f),
            new Vector3(-0.63079f, 0.17564f, -0.01174f),
            new Vector3(-0.70923f, 0.35346f, -0.00901f),
        };


        Vector3[] dstSrc = new Vector3[]
        {
            new Vector3(0.13807f, 0.08514f, 0.16543f),
            new Vector3(0.15828f, 0.07927f, 0.19615f),
            new Vector3(0.19164f, 0.07861f, 0.19277f),
            new Vector3(0.16009f, 0.08263f, 0.19727f),
            new Vector3(0.49985f, -0.24580f, 0.02947f),
            new Vector3(0.47788f, 0.04926f, 0.01390f),
            new Vector3(0.48068f, 0.05339f, 0.02401f),
            new Vector3(0.57152f, -0.03746f, -0.00092f),
            new Vector3(0.56857f, -0.17775f, 0.00184f),
            new Vector3(.56930f, -0.18002f, 0.00112f),
            new Vector3(0.56316f, -0.16295f, 0.00339f),
            new Vector3(0.56894f, -0.17858f, 0.00174f),
            new Vector3(0.56916f, -0.17950f, 0.00132f),
            new Vector3(.56792f, -0.18188f, -0.00047f),
            new Vector3(0.56026f, -0.15732f, 0.00512f),
            new Vector3(0.53977f, -0.10388f, 0.01172f),
        };

        Dictionary<string, List<string>> dataDict = new Dictionary<string, List<string>>();


        //var t = EstimateAffineTransformationRANSAC(testSrc.ToList(), dstSrc.ToList());

        dataDict["src"] = testSrc.Select(x => x.ToString("F5")).ToList();
        dataDict["dst"] = dstSrc.Select(x => x.ToString("F5")).ToList();

        
        string jsonData = JsonConvert.SerializeObject(dataDict);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(MatrixUrl, jsonData))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = (UploadHandler)new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Parse the response from the server
                string result = request.downloadHandler.text;

                // Convert the JSON string to a C# object using JsonUtility
                var data = JsonConvert.DeserializeObject<Dictionary<string, List<List<double>>>>(result);
                List<List<double>> matrixData = data["matrix"];

                Matrix<double> matrix = Matrix<double>.Build.DenseOfRowArrays(matrixData.Select(row => row.ToArray()).ToArray());
            }
            else
            {
                Debug.LogError("Error: " + request.error);
            }
        }
    }

    [System.Serializable]
    private class MatrixResponse
    {
        public List<List<double>> matrix;
    }

    // Update is called once per frame
    void Update()
    {
        if (!RunOnMainThread.IsEmpty)
        {
            while (RunOnMainThread.TryDequeue(out var action))
            {
                action?.Invoke();
            }
        }

        if (m_CalibrateStatus == CalibrationStatus.START)
        {
            var markers = m_TrackingMarker.GetTrackedSingleMarkers();

            if (markers.Count != 1)
            {
                return;
            }

            if (StudyManager._instance.ParticipantHandedness == Oculus.Interaction.Input.Handedness.Left)
            {
                Vector3 v = markers.First().Value;
                m_OptiTrackPoints.Add(v);
                Vector3 o = RightControllerPokeTransform.position;

                m_OculusPoints.Add(o);

            }
            else if (StudyManager._instance.ParticipantHandedness == Oculus.Interaction.Input.Handedness.Right)
            {
                Vector3 v = markers.First().Value;
                m_OptiTrackPoints.Add(v);
                Vector3 o = RightControllerPokeTransform.position;
                m_OculusPoints.Add(o);
            }

            m_PointNum.text = m_OptiTrackPoints.Count.ToString();

            if (m_OptiTrackPoints.Count >= 500 && !m_MatrixComputing)
            {
                m_MatrixComputing = true;
                m_CalibrateStatus = CalibrationStatus.TRACK_COMPUTE;
                m_CalibrateText.text = "Computing";
                ComputeTransformation();
            }
        }

        if (m_CalibrateStatus == CalibrationStatus.TOUCH_START ||
            m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE ||
            m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE_END ||
            m_CalibrateStatus == CalibrationStatus.END)
        {
            var transformation = m_FingerTracking.GetTransformation(); // m_TracikingMarker.GetTrackedSingleMarkers();

            if (transformation != null)
            {
                Vector3 v = transformation.Item1;
                Vector3 dst = ApplyTransformation(m_ComputedMatrix, v);

                m_visual_marker.transform.position = dst;
                m_visual_marker.transform.rotation = transformation.Item2;

                if (m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE_END || m_CalibrateStatus == CalibrationStatus.END)
                {

                    Vector3 tip = ApplyTransformationWQuat(StudyManager._instance.TouchMatrix, StudyManager._instance.TouchScale, dst, m_visual_marker.transform.rotation, m_visual_marker.transform.up);

                    m_visual_tip.transform.position = tip;

                    if (m_visual_touch.activeSelf)
                    {
                        RaycastHit hit;
#if TOUCHTEST
                        var raycast = Physics.Raycast(m_visual_tip.transform.position, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));


                        if (m_CalibrateStatus == CalibrationStatus.END)
                        {
                            raycast = Physics.Raycast(m_visual_tip.transform.position, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Tablet"));
                        }

#else
                        var raycast = Physics.Raycast(m_visual_tip.transform.position, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

#endif
                        if (hit.collider != null)
                        {

                            Vector3 point = hit.point;
                            Vector3 normal = hit.normal;

                            m_visual_touch.transform.position = point + normal * 0.0056f;
                            m_visual_touch.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
                        }
                    }

                    if (m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE_END)
                    {
                        if (!m_move2Experiment)
                        {
                            m_move2Experiment = CheckCaliTargets();

#if TOUCHTEST
                            if (m_move2Experiment)
                            {
                                m_CalibrateStatus = CalibrationStatus.END;
                                OnProceedTouchTest();
                            }
#else
                            if (m_move2Experiment)
                            {
                                m_CalibrateStatus = CalibrationStatus.END;
                                OnProceedTask();
                            }
#endif
                        }
                    }
                }
            }
        }
    }

    public void SetTouchCorners(Vector3[] corners)
    {
        if (corners.Length != 4) return;

        for (int i = 0; i < corners.Length; i ++)
        {
            m_TouchCorners[i] = corners[i];
        }

        float width1 = Vector3.Distance(m_TouchCorners[0], m_TouchCorners[1]);
        float width2 = Vector3.Distance(m_TouchCorners[2], m_TouchCorners[3]);
        float height1 = Vector3.Distance(m_TouchCorners[0], m_TouchCorners[2]);
        float height2 = Vector3.Distance(m_TouchCorners[3], m_TouchCorners[1]);

        Vector3 top_left_2_top_right = (m_TouchCorners[1] - m_TouchCorners[0]).normalized;
        Vector3 bottom_left_2_bottom_right = (m_TouchCorners[3] - m_TouchCorners[2]).normalized;
        Vector3 top_left_2_bottom_left = (m_TouchCorners[2] - m_TouchCorners[0]).normalized;
        Vector3 top_right_2_bottom_right = (m_TouchCorners[3] - m_TouchCorners[1]).normalized;

        if (calibrate_plane_dirs.ContainsKey("width1"))
        {
            calibrate_plane_dims["width1"] = width1;
        }
        else
        {
            calibrate_plane_dims.Add("width1", width1);
        }

        if (calibrate_plane_dirs.ContainsKey("width2"))
        {
            calibrate_plane_dims["width2"] = width2;
        }
        else
        {
            calibrate_plane_dims.Add("width2", width2);
        }

        if (calibrate_plane_dirs.ContainsKey("height1"))
        {
            calibrate_plane_dims["height1"] = height1;
        }
        else
        {
            calibrate_plane_dims.Add("height1", height1);
        }

        if (calibrate_plane_dirs.ContainsKey("height2"))
        {
            calibrate_plane_dims["height2"] = height2;
        }
        else
        {
            calibrate_plane_dims.Add("height2", height2);
        }

        if (calibrate_plane_dirs.ContainsKey("top_left_2_top_right"))
        {
            calibrate_plane_dirs["top_left_2_top_right"] = top_left_2_top_right;
        }
        else
        {
            calibrate_plane_dirs.Add("top_left_2_top_right", top_left_2_top_right);
        }

        if (calibrate_plane_dirs.ContainsKey("bottom_left_2_bottom_right"))
        {
            calibrate_plane_dirs["bottom_left_2_bottom_right"] = bottom_left_2_bottom_right;
        }
        else
        {
            calibrate_plane_dirs.Add("bottom_left_2_bottom_right", bottom_left_2_bottom_right);
        }

        if (calibrate_plane_dirs.ContainsKey("top_left_2_bottom_left"))
        {
            calibrate_plane_dirs["top_left_2_bottom_left"] = top_left_2_bottom_left;
        }
        else
        {
            calibrate_plane_dirs.Add("top_left_2_bottom_left", top_left_2_bottom_left);
        }

        if (calibrate_plane_dirs.ContainsKey("top_right_2_bottom_right"))
        {
            calibrate_plane_dirs["top_right_2_bottom_right"] = top_right_2_bottom_right;
        }
        else
        {
            calibrate_plane_dirs.Add("top_right_2_bottom_right", top_right_2_bottom_right);
        }

        m_CornerSet = true;

        print("Corners Set");
    }    

    private Vector3 ConvertTouchto3D(int x, int y)
    {
        float x_pc = x / 2560.0f;
        float y_pc = y / 1600.0f;

        Vector3 pos1 = m_TouchCorners[0] + calibrate_plane_dirs["top_left_2_top_right"] * calibrate_plane_dims["width1"] * x_pc 
                                         + calibrate_plane_dirs["top_left_2_bottom_left"] * calibrate_plane_dims["height1"] * y_pc;

        Vector3 pos2 = m_TouchCorners[2] + calibrate_plane_dirs["bottom_left_2_bottom_right"] * calibrate_plane_dims["width2"] * x_pc 
                                         - calibrate_plane_dirs["top_left_2_bottom_left"] * calibrate_plane_dims["height1"] * (1 - y_pc);

        Vector3 pos3 = m_TouchCorners[1] - calibrate_plane_dirs["top_left_2_top_right"] * calibrate_plane_dims["width1"] * (1 - x_pc) 
                                         + calibrate_plane_dirs["top_right_2_bottom_right"] * calibrate_plane_dims["height2"] * y_pc;
        Vector3 pos4 = m_TouchCorners[3] - calibrate_plane_dirs["bottom_left_2_bottom_right"] * calibrate_plane_dims["width2"] * (1 - x_pc) 
                                         - calibrate_plane_dirs["top_right_2_bottom_right"] * calibrate_plane_dims["height2"] * (1 - y_pc);

        Vector3 ret = (pos1 + pos2 + pos3 + pos4) / 4;

        return ret;
    }

    public void AddTouchCalibrationPoints(string eventType, int x, int y)
    {

        RunOnMainThread.Enqueue(() =>
        {
            if (eventType != "UP")
            {
                if (m_CalibrateStatus == CalibrationStatus.TOUCH_START && m_TouchMarkers.Count <= 500 && !m_TouchComputing && m_CornerSet)
                {
                    Vector3 touchPos = ConvertTouchto3D(x, y);
                    Vector3 markerPos = m_visual_marker.transform.position;
                    m_TouchMarkers.Add(markerPos);
                    m_TouchLocalUps.Add(m_visual_marker.transform.rotation);
                    m_TouchPoses.Add(touchPos);
                    m_MarkerUp.Add(m_visual_marker.transform.up);
                }

                m_PointNum.text = m_TouchMarkers.Count.ToString();

                if (m_TouchMarkers.Count >= 500 && !m_TouchComputing)
                {
                    m_TouchComputing = true;
                    m_CalibrateStatus = CalibrationStatus.TOUCH_CALIBRATE;
                    m_CalibrateText.text = "Computing";
                    ComputeTouch();
                }
            }
        });
         
    }

    private bool CheckCaliTargets()
    {
        bool flag = true;

        foreach(GameObject t in m_caliTargets)
        {
            if (t.GetComponent<TargetSelectable>().SelectStatus != TargetSelectable.SELECTSTATUS.JUST_SELECTED &&
                t.GetComponent<TargetSelectable>().SelectStatus != TargetSelectable.SELECTSTATUS.BEEN_SELECTED)
            {
                flag = false;
            }
        }

        return flag;
    }

    // let users know what is a soft touch and hard touch: let them know about what is hard enough 
    private void OnProceedTask()
    {

        if (m_CalibrateStatus == CalibrationStatus.END)
        {
            for (int i =0; i < 4; i ++)
            {
                m_caliTargets[i].SetActive(false);
                Destroy(m_caliTargets[i]);
                m_caliTargets[i] = null;
            }

            if (!m_Task.activeSelf) m_Task.SetActive(true);
        }

    }

    private void OnProceedTouchTest()
    {
        if (m_CalibrateStatus == CalibrationStatus.END)
        {
            for (int i = 0; i < 4; i++)
            {
                m_caliTargets[i].SetActive(false);
                Destroy(m_caliTargets[i]);
                m_caliTargets[i] = null;
            }
        }
    }

    IEnumerator ComputeTransformationMatrix()
    {
        Dictionary<string, List<string>> dataDict = new Dictionary<string, List<string>>();


        //var t = EstimateAffineTransformationRANSAC(testSrc.ToList(), dstSrc.ToList());

        dataDict["src"] = m_OptiTrackPoints.Select(x => x.ToString("F12")).ToList();
        dataDict["dst"] = m_OculusPoints.Select(x => x.ToString("F12")).ToList();


        string jsonData = JsonConvert.SerializeObject(dataDict);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(MatrixUrl, jsonData))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = (UploadHandler)new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Parse the response from the server
                string result = request.downloadHandler.text;
                // Convert the JSON string to a C# object using JsonUtility
                var data = JsonConvert.DeserializeObject<Dictionary<string, List<List<double>>>>(result);
                List<List<double>> matrixData = data["matrix"];

                double accuracy = data["distance"][0][0];

                List<double> offsets = data["axisOffset"][0];

                Matrix<double> matrix = Matrix<double>.Build.DenseOfRowArrays(matrixData.Select(row => row.ToArray()).ToArray());

                m_Accuracy.text = accuracy.ToString("F2");

                if (m_MatrixSavedFirstTime)
                {
                    m_MatrixSavedFirstTime = false;
                }

                StudyManager._instance.UpdateTransformationMatrix(matrix);

                m_ComputedMatrix = matrix;

                Vector3[] tableMarkerPositions = SceneConstructor._instance.GetDisplayMarkerPositions();

                Vector3[] transformedMarkerPositions = new Vector3[4];

                for (int i = 0; i < tableMarkerPositions.Length; i++)
                {
                    Vector3 tp = ApplyTransformation(matrix, tableMarkerPositions[i]);
                    transformedMarkerPositions[i] = tp;
                }

                SceneConstructor._instance.SetTransformedDisplayPositions(transformedMarkerPositions);



                //Vector3 h = ApplyTransformation(matrix, new Vector3(0, 0, 0));

                if (!Env.activeSelf)
                {
                    Env.SetActive(true);
                }

                Vector3 transformed_center = (transformedMarkerPositions[0] + transformedMarkerPositions[1] + transformedMarkerPositions[2] + transformedMarkerPositions[3]) / 4.0f;


                //print("transformed points: " + transformed_center.ToString("F5"));
                Env.transform.position = transformed_center + new Vector3(0f, -0.01f, 0.125f);

                m_breakNotification.transform.position = new Vector3(m_breakNotification.transform.position.x + 0.1f, transformed_center.y + 0.15f, m_breakNotification.transform.position.z); ;

                // some offsets for visual match
                transformed_center += new Vector3(0, 0, 0.125f);

                //print("Env transform: " + Env.transform.position.ToString("F5"));
                m_touchtracker.HandleVisual(true);
                m_OptiTrackPoints.Clear();
                m_OculusPoints.Clear();
                m_visual_marker.SetActive(true);
                m_CalibrateStatus = CalibrationStatus.TRACK_COMPUTE_END;
                m_CalibrateText.text = "Re-Calibration";
                m_NextCalibrateButton.gameObject.SetActive(true);

                m_MatrixComputing = false;
            }
            else
            {
                Debug.LogError("Error: " + request.error);
            }
        }
    }

    private void ComputeTransformation()
    {
        StartCoroutine(ComputeTransformationMatrix());
    }

    IEnumerator ComputeTouchPlane()
    {
        Dictionary<string, List<string>> dataDict = new Dictionary<string, List<string>>();


        //var t = EstimateAffineTransformationRANSAC(testSrc.ToList(), dstSrc.ToList());

        dataDict["src"] = m_TouchMarkers.Select(x => x.ToString("F12")).ToList();

        string jsonData = JsonConvert.SerializeObject(dataDict);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(PlaneUrl, jsonData))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = (UploadHandler)new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Parse the response from the server
                string result = request.downloadHandler.text;
                // Convert the JSON string to a C# object using JsonUtility
                var data = JsonConvert.DeserializeObject<Dictionary<string, List<List<double>>>>(result);

                List<double> normalList = data["normal"][0];
                List<double> centerList = data["center"][0];

                Vector3 normal = new Vector3((float)normalList[0], (float)normalList[1], (float)normalList[2]);
                Vector3 center = new Vector3((float)centerList[0], (float)centerList[1], (float)centerList[2]);

                //GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                //plane.transform.position = center;
                //Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal);
                //plane.transform.rotation = rotation;
                double accuracy = data["accuracy"][0][0];

                m_Accuracy.text = accuracy.ToString("F3");

                SceneConstructor._instance.SetTouchTrackedPlane(normal, center);

                Plane p = SceneConstructor._instance.GetTouchTrackedPlane();

                // suppose we have a well-calibrated plane, then we can get the distance from the four markers on the table
                // to estimate an initial radius
                if (accuracy > 0.99f)
                {
                    Vector3[] points = SceneConstructor._instance.GetTransformedDisplayPositions();

                    float r = 0;

                    foreach (var point in points)
                    {
                        float dp = Mathf.Abs(p.GetDistanceToPoint(point));
                        r += dp;
                    }

                    r /= 4f;
                    m_visual_tip.transform.localPosition = Vector3.down * r;
                    m_visual_tip.transform.parent = m_visual_marker.transform;
                }

              


                m_TouchLocalUps.Clear();
                m_TouchMarkers.Clear();
                m_CalibrateStatus = CalibrationStatus.TOUCH_CALIBRATE_END;
                m_CalibrateText.text = "Re-Calibration";

            }
            else
            {
                Debug.LogError("Error: " + request.error);
            }
        }
    }

    IEnumerator ComputeModelSphere()
    {
        Dictionary<string, List<string>> dataDict = new Dictionary<string, List<string>>();

        //var t = EstimateAffineTransformationRANSAC(testSrc.ToList(), dstSrc.ToList());
        dataDict["src"] = m_TouchMarkers.Select(x => x.ToString("F12")).ToList();
        dataDict["dir"] = m_TouchLocalUps.Select(x => x.ToString("F12")).ToList();
        //dataDict["center"] = m_TouchCenterArrs.Select(x => x.ToString("F12")).ToList();
        //dataDict["radius"] = m_TouchDistances.Select(x => x.ToString("F12")).ToList();

        string jsonData = JsonConvert.SerializeObject(dataDict);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(SphereUrl, jsonData))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = (UploadHandler)new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Parse the response from the server
                string result = request.downloadHandler.text;
                // Convert the JSON string to a C# object using JsonUtility
                var data = JsonConvert.DeserializeObject<Dictionary<string, List<List<double>>>>(result);

                List<double> parametersList = data["params"][0];

                //Vector3 normal = new Vector3((float)normalList[0], (float)normalList[1], (float)normalList[2]);

                Vector3 center = new Vector3((float)parametersList[0], (float)parametersList[1], (float)parametersList[2]);
                float r = (float) parametersList[3];

                m_touchtracker.TouchCalibrateParams = center;
                m_touchtracker.TouchRadius = r;

                print(center + " " + r);

                //GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                //plane.transform.position = center;
                //Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal);
                //plane.transform.rotation = rotation;

                if (data["converage"][0][0] == 1)
                {
                    m_touchtracker.m_TouchCalibrated = true;
                    double accuracy = data["fun"][0][0];

                    m_Accuracy.text = accuracy.ToString("F3");

                    //m_visual_tip.transform.parent = m_visual_tracker.transform;

                    ////GameObject t = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    ////t.transform.localScale = Vector3.one * 0.01f;
                    ////t.transform.parent = m_visual_tracker.transform;

                    //Vector3 dir = (center - m_visual_tracker.transform.position).normalized;
                    //m_visual_tip.transform.position = m_visual_tracker.transform.position + r * 0.8f * dir;

                }
                else
                {
                    m_Accuracy.text = "Fail";
                }


                //SceneConstructor._instance.SetTouchTrackedPlane(normal, center);

                //m_TouchCenterArrs.Clear();
                m_TouchLocalUps.Clear();
                m_TouchMarkers.Clear();
                //m_TouchDistances.Clear();
                m_CalibrateStatus = CalibrationStatus.TOUCH_CALIBRATE_END;
                m_CalibrateText.text = "Re-Calibration";

            }
            else
            {
                Debug.LogError("Error: " + request.error);
            }
        }
    }

    private IEnumerator ComputeLocalVector()
    {
        Dictionary<string, List<string>> dataDict = new Dictionary<string, List<string>>();

        dataDict["src"] = m_TouchMarkers.Select(x => x.ToString("F12")).ToList();
        dataDict["dir"] = m_TouchLocalUps.Select(x => x.ToString("F12")).ToList();
        dataDict["touch"] = m_TouchPoses.Select(x => x.ToString("F12")).ToList();
        dataDict["normal"] = m_MarkerUp.Select(x => x.ToString("F12")).ToList();

        string jsonData = JsonConvert.SerializeObject(dataDict);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(VectorUrl, jsonData))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = (UploadHandler)new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Parse the response from the server
                string result = request.downloadHandler.text;
                // Convert the JSON string to a C# object using JsonUtility
                var data = JsonConvert.DeserializeObject<Dictionary<string, List<List<double>>>>(result);

                List<double> V = data["matrix"][0];
                double S = data["scale"][0][0];

                StudyManager._instance.UpdateTouchTransformationMatrix(V);
                StudyManager._instance.UpdateTouchScale(S);

                PenManager._instance.HideCalibrationSurface();

                Vector3[] targets = new Vector3[4];

                Vector3 candidateCenters = StudyManager._instance.AnchorCenter;

                targets[0] = candidateCenters + 0.1f * Vector3.left;
                targets[1] = candidateCenters + 0.1f * Vector3.right;
                targets[2] = candidateCenters + 0.1f * Vector3.forward;
                targets[3] = candidateCenters + 0.1f * Vector3.back;

                for (int i = 0; i < 4; i++)
                {
                    m_caliTargets[i] = Instantiate(m_targetCircle);
                    m_caliTargets[i].GetComponent<MeshRenderer>().material = m_UnHoverMaterial;
                    m_caliTargets[i].name = "CalibrateTarget" + i;
                    m_caliTargets[i].tag = "CALITARGETS";
                    m_caliTargets[i].GetComponent<TargetSelectable>().SelectableStatus = TargetSelectable.SELECTABLESTATUS.SELECTABLE;
                    m_caliTargets[i].transform.position = targets[i];
                    m_caliTargets[i].transform.localScale = Vector3.one * 4;
                }

                double accuracy = data["fun"][0][0];

                m_Accuracy.text = accuracy.ToString("F2");

                m_visual_marker.GetComponent<MeshRenderer>().enabled = false;

                //m_TouchCenterArrs.Clear();
                m_TouchLocalUps.Clear();
                m_TouchMarkers.Clear();
                m_TouchPoses.Clear();
                m_MarkerUp.Clear();
 
                m_CalibrateStatus = CalibrationStatus.TOUCH_CALIBRATE_END;
                m_CalibrateText.text = "Re-Calibration";

                m_TouchComputing = false;
            }
            else
            {
                Debug.LogError("Error: " + request.error);
            }
        }
    }

    private void ComputeTouch()
    {
        // StartCoroutine(ComputeTouchPlane());
        // StartCoroutine(ComputeModelSphere());
        StartCoroutine(ComputeLocalVector());
    }

    private void OnCalibrationHeadset()
    {

        if (m_CalibrateStatus == CalibrationStatus.INIT)
        {
            m_CalibrateStatus = CalibrationStatus.START;
            m_CalibrateText.text = "Collecting Points";
        } else if (m_CalibrateStatus == CalibrationStatus.START)
        {

        } else if (m_CalibrateStatus == CalibrationStatus.TRACK_COMPUTE_END)
        {
            m_visual_marker.SetActive(false);
            m_CalibrateStatus = CalibrationStatus.START;
            m_CalibrateText.text = "Collecting Points";
            m_NextCalibrateButton.gameObject.SetActive(false);
        } else if (m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE_END)
        {
            m_CalibrateStatus = CalibrationStatus.TRACK_COMPUTE_END;
            m_touchtracker.m_TouchCalibrated = false;
            //m_visual_tip.transform.parent = m_touchtracker.gameObject.transform;
            m_CalibrateText.text = "Calibrating Touch";
            PenManager._instance.ReCalibrate();
        }
    }

    private void OnProceedCalibrate()
    {
        if (m_Stage1Description.activeSelf) m_Stage1Description.SetActive(false);
        if (!m_Stage2Description.activeSelf) m_Stage2Description.SetActive(true);
        //m_CalibrateStatus = CalibrationStatus.TOUCH_CALIBRATE;
        m_CalibrateText.text = "Calibrate Touch";

        m_NextCalibrateButton.gameObject.SetActive(false);

        if (!m_visual_touch.activeSelf) m_visual_touch.SetActive(true);


        Vector3 shootPoint = Env.transform.position - new Vector3(0, 0, 0.1f) + Vector3.up * 3f;

        RaycastHit hit;
        var raycasthit = Physics.Raycast(shootPoint, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

        if (hit.collider != null)
        {
            Vector3 point = hit.point;
            Vector3 normal = hit.normal;

            Vector3 candidateCenters = point + normal * 0.0055f;

            StudyManager._instance.UpdateAnchorCenter(candidateCenters);

        }

        m_CalibrateStatus = CalibrationStatus.TOUCH_START;

    }

    public (List<Vector3> normalizedPoints, Matrix<double> T) Normalize(List<Vector3> points)
    {
        // Compute the centroid of the points
        Vector3 centroid = new Vector3(points.Average(p => p.x), points.Average(p => p.y), points.Average(p => p.z));

        // Compute the average distance from the points to the centroid
        double averageDistance = points.Average(p => Vector3.Distance(p, centroid));

        // Compute the scale factor
        double scaleFactor = Math.Sqrt(3) / averageDistance;

        // Construct the normalization transformation
        Matrix<double> T = Matrix<double>.Build.DenseIdentity(4);
        T[0, 0] = T[1, 1] = T[2, 2] = scaleFactor;
        T[0, 3] = -scaleFactor * centroid.x;
        T[1, 3] = -scaleFactor * centroid.y;
        T[2, 3] = -scaleFactor * centroid.z;

        // Normalize the points
        List<Vector3> normalizedPoints = points.Select(p => TransformPoint(p, T)).ToList();

        return (normalizedPoints, T);
    }

    private Vector<double> ToHomogeneous(Vector3 point)
    {
        return Vector<double>.Build.DenseOfArray(new double[] { point.x, point.y, point.z, 1 });
    }

    private Vector3 FromHomogeneous(Vector<double> point)
    {
        return new Vector3((float)(point[0] / point[3]), (float)(point[1] / point[3]), (float)(point[2] / point[3]));
    }

    public Vector3 TransformPoint(Vector3 point, Matrix<double> T)
    {
        Vector<double> homogeneousPoint = ToHomogeneous(point);
        Vector<double> transformedPoint = T * homogeneousPoint;

        return FromHomogeneous(transformedPoint);
    }

    private Vector3 ApplyTransformation(Matrix<double> transformationMatrix, Vector3 point)
    {
        // Augment the point with 1.0 and multiply by the transformation matrix
        Vector<double> augmentedPoint = ToHomogeneous(point);
        Vector<double> transformedPoint = transformationMatrix.Multiply(augmentedPoint);
        // Extract the transformed point without the augmentation
        return new Vector3((float)transformedPoint[0], (float)transformedPoint[1], (float)transformedPoint[2]);
    }

    private Matrix<double> CreateRotationMatrix(Quaternion quat)
    {
        float w = quat.w;
        float x = quat.x;
        float y = quat.y;
        float z = quat.z;

        double xx = (double) x * x;
        double yy = (double) y * y;
        double zz = (double) z * z;
        double xy = (double) x * y;
        double xz = (double) x * z;
        double xw = (double) x * w;
        double yz = (double) y * z;
        double yw = (double) y * w;
        double zw = (double) z * w;

        return Matrix<double>.Build.DenseOfArray(new double[,]
        {
            {1 - 2 * (yy + zz), 2 * (xy - zw), 2 * (xz + yw)},
            {2 * (xy + zw), 1 - 2 * (xx + zz), 2 * (yz - xw)},
            {2 * (xz - yw), 2 * (yz + xw), 1 - 2 * (xx + yy)},
        });
    }

    private Vector3 ApplyTransformationWQuat(Matrix<double> V, double S, Vector3 point, Quaternion quat, Vector3 up)
    {

        Matrix<double> rotationMatrix = CreateRotationMatrix(quat);
        double[] Up = new double[3] { up.x, up.y, up.z };
        Vector<double> rotatedUp = S * V.Multiply(Vector<double>.Build.DenseOfArray(Up));
        Vector<double> result = rotationMatrix.Multiply(rotatedUp);


        return new Vector3((float)result[0], (float)result[1], (float)result[2]) + point;
    }

}
