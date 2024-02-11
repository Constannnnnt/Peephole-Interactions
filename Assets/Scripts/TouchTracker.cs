#define TEST

using MathNet.Numerics.LinearAlgebra;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using TMPro;
using Newtonsoft.Json;

public class TouchTracker : MonoBehaviour
{
    // Start is called before the first frame update


    private static readonly System.Collections.Concurrent.ConcurrentQueue<Action> RunOnMainThread = new System.Collections.Concurrent.ConcurrentQueue<Action>();

    public float MinCutOff = 0.01f;
    public float Beta = 0f;
    public float TouchThreshold = 0.01f;
    private OneEuroFilter<Vector3> m_filter;

    public Material HoverredMat;
    public Material SelectMat;
    public Material UnHoverredMat;

    [SerializeField]
    private GameObject m_tip_sphere;
    [SerializeField]
    private GameObject m_touch_cursor;

    [SerializeField]
    private SingleMarkerTrackingManager m_TracikingMarker;

    [SerializeField]
    private InfoLogger m_fingerLogger;
    private bool is_finger_moving = false;
    [SerializeField]
    private InfoLogger m_touchLogger;

    public CalibrationHandler calibrationHandler;

    private GameObject m_currentTouchTarget;

    public GameObject Env;

    public TextMeshProUGUI touch_text;

    private bool m_touchtracker_enabled;

    public bool TouchTrackEnabled { get { return m_touchtracker_enabled; } set { m_touchtracker_enabled = value; } }


    private void OnEnable()
    {
        if (EventManager._instance != null)
        {
            EventManager.RegisterEvent("Touch", OnTouch);
        }
    }

    private void OnTouch()
    {
        /// When there is a vibration signal from the sensor, it could be touch-up/touch-down. 
        //Debug.Log("Touch at " + DateTimeOffset.UtcNow);
        RunOnMainThread.Enqueue(() =>
        {
            if (m_touchtracker_enabled)
            {
                m_touchLogger.onTouchDown();
                // Get the position of the relative sphere
                bool isCollided = m_touch_cursor.GetComponent<TouchCollider>().GetCollidedStatus();
                m_currentTouchTarget = m_touch_cursor.GetComponent<TouchCollider>().GetCurrentTouchTarget();

                //print(isCollided + " " + m_currentTouchTarget);
                if (isCollided && m_currentTouchTarget != null &&
                    ((calibrationHandler.enabled && calibrationHandler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.TOUCH_CALIBRATE_END) ||
                    StudyManager._instance.ExperimentStarted))
                {
                    Vector3 dst = m_tip_sphere.transform.position;
                    // Calculate the closest point on the plane to the given point
                    Vector3 closestPointOnPlane = SceneConstructor._instance.GetTouchTrackedPlane().ClosestPointOnPlane(dst);

                    // Calculate the orthogonal distance after transformation
                    float distance = Vector3.Distance(dst, closestPointOnPlane);

                    bool sided = SceneConstructor._instance.GetTouchTrackedPlane().GetSide(dst);

                    //print(sided + " " + distance.ToString("F5"));

                    // at this point, make sure the accuracy of the plane is over 90%, which means 90% of collected points are within the same plane
                    // for a touch event raised by the sensor, if the point is below the plane, then, it must be a down touch
                    //if (!sided)
                    //{
                    //    m_currentTouchTarget.GetComponent<TargetSelectable>().onSelectTrigger();
                    //    if (touch_text.gameObject.activeSelf)
                    //    {
                    //        touch_text.text = "Down";
                    //    }
                    //}
                    //else if (sided && distance <= TouchThreshold)
                    //{
                    //    m_currentTouchTarget.GetComponent<TargetSelectable>().onSelectTrigger();
                    //    if (touch_text.gameObject.activeSelf)
                    //    {
                    //        touch_text.text = "Down";
                    //    }
                    //} else
                    //{
                    //    Dictionary<string, string> data = new Dictionary<string, string>();
                    //    data["event"] = "miss";
                    //    string dataJson = JsonConvert.SerializeObject(data);
                    //    string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                    //    Logger._instance.LogTargetEvents(input);
                    //    StudyManager._instance.UpdateErrorTrialsinBlock();
                    //}

                    m_currentTouchTarget.GetComponent<TargetSelectable>().onSelectTrigger();

                    m_touch_cursor.GetComponent<TouchCollider>().resetCollider();
                    //if (touch_text.gameObject.activeSelf)
                    //{
                    //    touch_text.text = "Down";
                    //}

                    //else if (sided && distance > TouchThreshold)
                    //{
                    //    if (touch_text.gameObject.activeSelf)
                    //    {
                    //        touch_text.text = "Up";
                    //    }
                    //}
                } 
                else if (StudyManager._instance.ExperimentStarted)
                {
                    Dictionary<string, string> data = new Dictionary<string, string>();
                    data["event"] = "miss";
                    AudioPlayer._instance.PlayNotificationSound("miss");
                    string dataJson = JsonConvert.SerializeObject(data);
                    string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                    Logger._instance.LogTargetEvents(input);
                    StudyManager._instance.UpdateErrorTrialsinBlock();
                }
            }
        });
    }

    public void HandleVisual(bool state)
    {
        m_tip_sphere.gameObject.SetActive(state);
        m_touch_cursor.gameObject.SetActive(state);
        m_touchtracker_enabled = state;
    }

    void Start()
    {
        m_filter = new OneEuroFilter<Vector3>(1000, MinCutOff, Beta);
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

        if (m_touchtracker_enabled && StudyManager._instance.ExperimentStarted)
        {

            var markers = m_TracikingMarker.GetTrackedSingleMarkers();

            if (markers.Count == 1)
            {
                Vector3 v = markers.First().Value;
                Vector3 dst = ApplyTransformation(StudyManager._instance.TransformationMatrix, v);

                //if (m_filter.beta != Beta || m_filter.mincutoff != MinCutOff)
                //{
                //    m_filter.UpdateParams(1000, MinCutOff, Beta);
                //}

                //Vector3 filtered_dst = m_filter.Filter(dst, (float)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                m_tip_sphere.transform.position = dst;

                if (m_tip_sphere.activeSelf)
                {
                    RaycastHit hit;
                    var raycast = Physics.Raycast(m_tip_sphere.transform.position, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

                    if (hit.collider != null)
                    {
                        Vector3 point = hit.point;
                        Vector3 normal = hit.normal;

                        m_touch_cursor.transform.position = point + normal * 0.006f;
                        m_touch_cursor.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
                    }
                }
                if (!is_finger_moving)
                {
                    is_finger_moving = true;
                    m_fingerLogger.onFingerMove();
                    m_touchLogger.onFingerMove();
                }
            } else if (markers.Count == 0)
            {
                if (is_finger_moving)
                {
                    is_finger_moving = false;
                    m_fingerLogger.onFingerStop();
                    m_touchLogger.onFingerStop();
                }
            }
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

    private Vector3 FromHomogeneous(Vector<double> point)
    {
        return new Vector3((float)(point[0] / point[3]), (float)(point[1] / point[3]), (float)(point[2] / point[3]));
    }


    private void OnDisable()
    {
        if (EventManager._instance != null)
        {
            EventManager.UnregisterEvent("TouchDown", OnTouch);
        }
    }
}
