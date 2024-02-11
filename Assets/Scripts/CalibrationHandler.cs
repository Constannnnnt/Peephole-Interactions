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
    private GameObject m_visual_tracker;
    [SerializeField]
    private GameObject m_visual_touch;
    [SerializeField]
    private GameObject m_targetCircle;
    [SerializeField]
    private GameObject[] m_caliTargets = new GameObject[4];
    private bool m_move2Experiment = false;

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
    private SingleMarkerTrackingManager m_TracikingMarker;

    private static System.Random rng = new System.Random();

    public Transform LeftControllerPokeTransform;
    public Transform RightControllerPokeTransform;


    private List<Vector3> m_OptiTrackPoints = new List<Vector3>();
    private List<Vector3> m_OculusPoints = new List<Vector3>();

    // we assume that we have 
    private float m_initialTouchThicknessThreshold = 0.5f;
    private List<float> m_TouchThicknessArrs = new List<float>();
    private List<Vector3> m_TouchThicknessMarkers = new List<Vector3>();
    private bool m_TouchComputing;
    private float m_TouchThicknessMean;
    private float m_TouchThicknessStd;
    public GameObject Env;
    public TouchTracker m_touchtracker;

    private Matrix<double> m_ComputedMatrix = Matrix<double>.Build.Dense(3, 4, 0.0f);

    public int NumSamplePoints = 4;

    private const string MatrixUrl = "http://localhost:5000/compute_transformation_matrix";
    private const string TouchUrl = "http://localhost:5000/fit_plane";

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
        if (m_visual_tracker.activeSelf) m_visual_tracker.SetActive(false);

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

        if (m_CalibrateStatus == CalibrationStatus.START)
        {
            var markers = m_TracikingMarker.GetTrackedSingleMarkers();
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


        if (m_CalibrateStatus == CalibrationStatus.TRACK_COMPUTE_END || 
            m_CalibrateStatus == CalibrationStatus.TOUCH_START || 
            m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE ||
            m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE_END)
        {
            Matrix<double> m = StudyManager._instance.TransformationMatrix;

            var markers = m_TracikingMarker.GetTrackedSingleMarkers();

            if (markers.Count == 1)
            {
                Vector3 v = markers.First().Value;
                Vector3 dst = ApplyTransformation(m, v);

                //if (m_filter.beta != Beta || m_filter.mincutoff != MinCutOff)
                //{
                //    m_filter.UpdateParams(1000, MinCutOff, Beta);
                //}

                //Vector3 filtered_dst = m_filter.Filter(dst, (float)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                m_visual_tracker.transform.position = dst;

                if (m_CalibrateStatus == CalibrationStatus.TOUCH_START)
                {
                    // Calculate the closest point on the plane to the given point
                    Vector3 closestPointOnPlane = SceneConstructor._instance.getTableSurface().ClosestPointOnPlane(dst);

                    // Calculate the orthogonal distance after transformation
                    float distance = Vector3.Distance(dst, closestPointOnPlane) - Env.transform.position.y;

                    //print("Now distance is: " + distance);

                    if (distance < m_initialTouchThicknessThreshold)
                    {
                        m_TouchThicknessArrs.Add(distance);
                        m_TouchThicknessMarkers.Add(dst);
                        m_PointNum.text = m_TouchThicknessArrs.Count.ToString();
                    }

                    if (m_TouchThicknessArrs.Count >= 300 && !m_TouchComputing)
                    {
                        m_TouchComputing = true;
                        m_CalibrateStatus = CalibrationStatus.TOUCH_CALIBRATE;
                        m_CalibrateText.text = "Computing";
                        ComputeTouch();
                    }
                } else if (m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE_END)
                {
                    if (!m_move2Experiment)
                    {
                        m_move2Experiment = CheckCaliTargets();

                        if (m_move2Experiment)
                        {
                            m_CalibrateStatus = CalibrationStatus.END;
                            OnProceedTask();
                        }
                    }
                }


                if (m_visual_touch.activeSelf) {
                    RaycastHit hit;
                    var raycast = Physics.Raycast(m_visual_tracker.transform.position, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

                    if (hit.collider != null)
                    {
                        Vector3 point = hit.point;
                        Vector3 normal = hit.normal;

                        m_visual_touch.transform.position = point + normal * 0.006f;
                        m_visual_touch.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
                    }
                }
            }
            else if (markers.Count > 1)
            {
                Vector3 v = m_TracikingMarker.GetSingleMarkerbySize(0);
                Vector3 dst = ApplyTransformation(m, v);

                //if (m_filter.beta != Beta || m_filter.mincutoff != MinCutOff)
                //{
                //    m_filter.UpdateParams(1000, MinCutOff, Beta);
                //}

                //Vector3 filtered_dst = m_filter.Filter(dst, (float)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                m_visual_tracker.transform.position = dst;
            }
            else
            {
                //Vector3 filtered_dst = m_filter.Filter(m_visual_tracker.transform.position, (float)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                //m_visual_tracker.transform.position = filtered_dst;
            }
        }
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

                m_Accuracy.text = accuracy.ToString("F3");

                if (m_MatrixSavedFirstTime)
                {
                    m_MatrixSavedFirstTime = false;
                }

                StudyManager._instance.UpdateTransformationMatrix(matrix);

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

                //GameObject gt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                //gt.transform.position = transformed_center;
                //gt.transform.localScale = Vector3.one * 0.01f;

                //Vector3[] targets = new Vector3[4];

                //targets[0] = transformed_center + SceneConstructor._instance.DisplayWidth / 2f * Vector3.left + SceneConstructor._instance.DisplayHeight / 2f * Vector3.forward;
                //targets[1] = transformed_center + SceneConstructor._instance.DisplayWidth / 2f* Vector3.left + SceneConstructor._instance.DisplayHeight / 2f * Vector3.back;
                //targets[2] = transformed_center + SceneConstructor._instance.DisplayWidth / 2f * Vector3.right + SceneConstructor._instance.DisplayHeight / 2f * Vector3.forward;
                //targets[3] = transformed_center + SceneConstructor._instance.DisplayWidth / 2f * Vector3.right + SceneConstructor._instance.DisplayHeight / 2f * Vector3.back;

                //for (int i = 0; i < 4; i++)
                //{
                //    GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                //    g.transform.position = targets[i];
                //    g.transform.localScale = Vector3.one * 0.01f;
                //}

                //print("transformed points: " + transformed_center.ToString("F5"));
                Env.transform.position = transformed_center + new Vector3(0f, -0.01f, 0.115f);
                // some offsets for visual match
                transformed_center += new Vector3(0, 0, 0.115f);

                //print("Env transform: " + Env.transform.position.ToString("F5"));
                m_touchtracker.HandleVisual(true);
                m_OptiTrackPoints.Clear();
                m_OculusPoints.Clear();
                m_visual_tracker.SetActive(true);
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

    private List<float> RemoveOutliers(List<float> touchthickness, float lowerBound, float Upperbound)
    {
        return touchthickness.Where(value => value >= lowerBound && value <= Upperbound).ToList();
    }

    IEnumerator ComputeTouchPlane()
    {
        Dictionary<string, List<string>> dataDict = new Dictionary<string, List<string>>();


        //var t = EstimateAffineTransformationRANSAC(testSrc.ToList(), dstSrc.ToList());

        dataDict["src"] = m_TouchThicknessMarkers.Select(x => x.ToString("F12")).ToList();

        string jsonData = JsonConvert.SerializeObject(dataDict);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(TouchUrl, jsonData))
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

                m_TouchThicknessArrs.Clear();
                m_TouchThicknessMarkers.Clear();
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
        StartCoroutine(ComputeTouchPlane());   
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
            m_visual_tracker.SetActive(false);
            m_CalibrateStatus = CalibrationStatus.START;
            m_CalibrateText.text = "Collecting Points";
            m_NextCalibrateButton.gameObject.SetActive(false);
        } else if (m_CalibrateStatus == CalibrationStatus.TOUCH_CALIBRATE_END)
        {
            m_CalibrateStatus = CalibrationStatus.TOUCH_START;
            m_CalibrateText.text = "Calibrate Touch";
        }
    }

    private void OnProceedCalibrate()
    {
        if (m_Stage1Description.activeSelf) m_Stage1Description.SetActive(false);
        if (!m_Stage2Description.activeSelf) m_Stage2Description.SetActive(true);
        //m_CalibrateStatus = CalibrationStatus.TOUCH_CALIBRATE;
        m_CalibrateText.text = "Calibrate Touch";

        m_NextCalibrateButton.gameObject.SetActive(false);
        // m_CalibrationHeadsetButton.gameObject.SetActive(false);
        // now we need to approximate touch
        // 1. need to create a touch object
        // 1.5 may need to estimate the position of the touch, either by interpolation or other approaches
        // 2. control the touch object based on the position
        // 3. save the interpolation values

        if (!m_visual_touch.activeSelf) m_visual_touch.SetActive(true);

        // This is top enough
        Vector3 shootPoint = Env.transform.position - new Vector3(0, 0, 0.1f) + Vector3.up * 3f;

        RaycastHit hit;
        var raycasthit = Physics.Raycast(shootPoint, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

        if (hit.collider != null)
        {
            Vector3 point = hit.point;
            Vector3 normal = hit.normal;

            Vector3 candidateCenters = point + normal * 0.005f;

            StudyManager._instance.UpdateAnchorCenter(candidateCenters);

            Vector3[] targets = new Vector3[4];

            targets[0] = candidateCenters + 0.1f * Vector3.left;
            targets[1] = candidateCenters + 0.1f * Vector3.right;
            targets[2] = candidateCenters + 0.1f * Vector3.forward;
            targets[3] = candidateCenters + 0.1f * Vector3.back;

            for (int i = 0; i < 4; i ++)
            {
                m_caliTargets[i] = Instantiate(m_targetCircle);
                m_caliTargets[i].GetComponent<MeshRenderer>().material = m_UnHoverMaterial;
                m_caliTargets[i].name = "CalibrateTarget" + i;
                m_caliTargets[i].tag = "CALITARGETS";
                m_caliTargets[i].GetComponent<TargetSelectable>().SelectableStatus = TargetSelectable.SELECTABLESTATUS.SELECTABLE;
                m_caliTargets[i].transform.position = targets[i];
                m_caliTargets[i].transform.localScale = Vector3.one * 4;
            }

        }

    }

    //public (List<Vector3> normalizedPoints, Matrix<double> T) Normalize(List<Vector3> points)
    //{
    //    Vector3 centroid = Vector3.zero;
    //    foreach (var point in points)
    //    {
    //        centroid += point;
    //    }
    //    centroid /= points.Count;

    //    float scale = 0;
    //    foreach (var point in points)
    //    {
    //        scale += (point - centroid).magnitude;
    //    }
    //    scale = Mathf.Sqrt(2) / (scale / points.Count);

    //    var T = Matrix<double>.Build.Dense(4, 4);
    //    T[0, 0] = scale;
    //    T[1, 1] = scale;
    //    T[2, 2] = scale;
    //    T[0, 3] = -scale * centroid.x;
    //    T[1, 3] = -scale * centroid.y;
    //    T[2, 3] = -scale * centroid.z;
    //    T[3, 3] = 1;

    //    var normalizedPoints = new List<Vector3>();
    //    foreach (var point in points)
    //    {
    //        var normalizedPoint = T * ToHomogeneous(point);
    //        normalizedPoints.Add(FromHomogeneous(normalizedPoint));
    //    }

    //    return (normalizedPoints, T);
    //}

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

    public Vector3 EstimateTranslation(List<Vector3> sourcePoints, List<Vector3> targetPoints)
    {
        // Check that the lists have the same length
        if (sourcePoints.Count != targetPoints.Count)
        {
            throw new ArgumentException("The lists must have the same length.");
        }

        // Calculate the translation vector as the average difference between corresponding points
        Vector3 translation = new Vector3();
        for (int i = 0; i < sourcePoints.Count; i++)
        {
            translation += targetPoints[i] - sourcePoints[i];
        }
        translation /= sourcePoints.Count;

        return translation;
    }

    private Matrix<double> EstimateAffineTransformationRANSAC(List<Vector3> sourcePoints, List<Vector3> targetPoints)
    {
        // Normalize the points and get the normalization transformations
        (List<Vector3> normalizedSourcePoints, Matrix<double> T_source) = Normalize(sourcePoints);
        (List<Vector3> normalizedTargetPoints, Matrix<double> T_target) = Normalize(targetPoints);

        // RANSAC parameters
        int numIterations = 2000; // Adjust as needed
        float threshold = 0.1f;   // Adjust as needed

        // Initialize the best transformation matrix and its inliers count
        Matrix<double> bestTransformationMatrix = null;
        int bestInliersCount = 0;

        for (int iteration = 0; iteration < numIterations; iteration++)
        {
            // Randomly sample a minimal subset of points
            var randomIndices = GetRandomIndicesSimple(normalizedSourcePoints.Count, NumSamplePoints);
            var sampledSourcePoints = randomIndices.Select(i => normalizedSourcePoints[i]).ToList();
            var sampledTargetPoints = randomIndices.Select(i => normalizedTargetPoints[i]).ToList();

            // Calculate the transformation matrix using the sampled points
            Matrix<double> currentTransformationMatrix = CalculateAffineTransformationMatrix(sampledSourcePoints, sampledTargetPoints);

            // Count inliers using the current transformation matrix
            int inliersCount = CountInliers(currentTransformationMatrix, normalizedSourcePoints, normalizedTargetPoints, threshold);

            // Update the best transformation matrix if the current one has more inliers
            if (inliersCount > bestInliersCount)
            {
                print(inliersCount);
                bestInliersCount = inliersCount;
                bestTransformationMatrix = currentTransformationMatrix;
            }
        }

        print(bestTransformationMatrix);

        // Compute the transformation that can be applied to the original points
        Matrix<double> finalTransformationMatrix = T_target.Inverse() * bestTransformationMatrix * T_source;

        //return finalTransformationMatrix;
        return finalTransformationMatrix;
    }

    private List<int> GetRandomIndices(int maxIndex, int count)
    {
        var indices = new List<int>(maxIndex);
        for (int i = 0; i < maxIndex; i++)
        {
            indices.Add(i);
        }

        // Fisher-Yates shuffle
        int n = indices.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            int value = indices[k];
            indices[k] = indices[n];
            indices[n] = value;
        }

        // Take the first 'count' indices
        return indices.GetRange(0, count);
    }

    private List<int> GetRandomIndicesSimple(int maxIndex, int count)
    {
        List<int> indices = new List<int>();

        if (count > maxIndex) count = maxIndex;

        for (int i = 0; i < count; i++)
        {
            int randomNumber = rng.Next(maxIndex);
            indices.Add(randomNumber);
        }

        return indices;
    }

    private Matrix<double> CalculateAffineTransformationMatrix(List<Vector3> sourcePoints, List<Vector3> targetPoints)
    {
        // Construct the matrices A and B for the system of linear equations Ax = B
        Matrix<double> A = BuildMatrixA(sourcePoints);
        Matrix<double> B = BuildMatrixB(targetPoints);

        // Solve for the transformation matrix using the least squares method
        // Matrix<double> transformationMatrix = A.QR().Solve(B);
        Matrix<double> transformationMatrix = A.PseudoInverse() * B;

        // Solve for the transformation matrix using the SVD
        //var svd = A.Svd();
        //Matrix<double> transformationMatrix = svd.U * svd.W.Inverse() * svd.VT * B;

        // Assuming the solution matrix is 12x1, manually reshape it to a 3x4 matrix
        // Convert the 3x4 matrix to a 4x4 matrix by adding an extra row
        transformationMatrix = ReshapeTo3x4(transformationMatrix);

        transformationMatrix = ConvertTo4x4(transformationMatrix);

        return transformationMatrix;
    }

    private Matrix<double> ConvertTo4x4(Matrix<double> matrix3x4)
    {
        var matrix4x4 = Matrix<double>.Build.Dense(4, 4);
        matrix4x4.SetSubMatrix(0, 0, matrix3x4);
        matrix4x4[3, 3] = 1;
        return matrix4x4;
    }


    private Matrix<double> ReshapeTo3x4(Matrix<double> matrix)
    {
        if (matrix.RowCount * matrix.ColumnCount != 12)
        {
            // Handle incorrect dimensions, or throw an exception
            throw new ArgumentException("Invalid matrix dimensions for reshaping to 4x4.");
        }

        // Manually construct a 3x4 matrix
        return Matrix<double>.Build.DenseOfRowMajor(3, 4, matrix.ToRowMajorArray());
    }


    private Matrix<double> BuildMatrixB(List<Vector3> points)
    {
        int numRows = points.Count * NumSamplePoints;
        int numCols = 1;

        Matrix<double> B = Matrix<double>.Build.Dense(numRows, numCols, 0.0f);

        for (int i = 0; i < points.Count; i++)
        {
            int row = i * NumSamplePoints;

            B[row, 0] = points[i].x;
            B[row + 1, 0] = points[i].y;
            B[row + 2, 0] = points[i].z;
        }

        return B;
    }

    private Matrix<double> BuildMatrixA(List<Vector3> points)
    {
        int numRows = points.Count * NumSamplePoints;
        int numCols = 12;

        Matrix<double> A = Matrix<double>.Build.Dense(numRows, numCols, 0.0f);

        for (int i = 0; i < points.Count; i++)
        {
            int row = i * NumSamplePoints;

            A[row, 0] = points[i].x;
            A[row, 1] = points[i].y;
            A[row, 2] = points[i].z;
            A[row, 3] = 1.0f;

            A[row + 1, 4] = points[i].x;
            A[row + 1, 5] = points[i].y;
            A[row + 1, 6] = points[i].z;
            A[row + 1, 7] = 1.0f;

            A[row + 2, 8] = points[i].x;
            A[row + 2, 9] = points[i].y;
            A[row + 2, 10] = points[i].z;
            A[row + 2, 11] = 1.0f;
        }

        return A;
    }

    private int CountInliers(Matrix<double> transformationMatrix, List<Vector3> sourcePoints, List<Vector3> targetPoints, double threshold)
    {
        int inliersCount = 0;

        for (int i = 0; i < sourcePoints.Count; i++)
        {
            // Transform source point using the estimated transformation matrix
            var transformedPoint = ApplyTransformation(transformationMatrix, sourcePoints[i]);

            // Check if the transformed point is close enough to the target point
            double distance = Vector3.Distance(targetPoints[i], transformedPoint);

            if (distance < threshold)
            {
                inliersCount++;
            }
        }

        return inliersCount;
    }

    private Vector3 ApplyTransformation(Matrix<double> transformationMatrix, Vector3 point)
    {
        // Augment the point with 1.0 and multiply by the transformation matrix
        Vector<double> augmentedPoint = ToHomogeneous(point);
        Vector<double> transformedPoint = transformationMatrix.Multiply(augmentedPoint);
        // Extract the transformed point without the augmentation
        return new Vector3((float)transformedPoint[0], (float)transformedPoint[1], (float)transformedPoint[2]);
    }

}
