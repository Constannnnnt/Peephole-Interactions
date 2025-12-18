#define TEST
//#define TOUCHTEST

using MathNet.Numerics.LinearAlgebra;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using TMPro;
using Newtonsoft.Json;
using System.Security.Cryptography;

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
    private GameObject m_tip;
    [SerializeField]
    private GameObject m_touch_cursor;

    [SerializeField]
    private SingleMarkerTrackingManager m_TracikingMarker;

    [SerializeField]
    private FingerTipTrackingManager m_FingerTracking;

    [SerializeField]
    private InfoLogger m_fingerLogger;
    private bool is_finger_moving = false;
    [SerializeField]
    private InfoLogger m_touchLogger;
    [SerializeField]
    private InfoLogger m_markerLogger;

    public CalibrationHandler calibrationHandler;

    private GameObject m_currentTouchTarget;

    public GameObject Env;

    public TextMeshProUGUI touch_text;

    private bool m_touchtracker_enabled;

    private Vector3 m_last_position = Vector3.zero;

    public float MovingDistThreshold = 0.01f;

    [SerializeField]
    private TouchLis m_touchLis;

    private float m_touch_time;

    public bool TouchTrackEnabled { get { return m_touchtracker_enabled; } set { m_touchtracker_enabled = value; } }

    public bool m_TouchCalibrated;
    private Vector3 m_TouchCalibrateParams;
    public Vector3 TouchCalibrateParams { get { return m_TouchCalibrateParams; } set { m_TouchCalibrateParams = value; } }
    private float m_TouchRadius;
    public float TouchRadius { get { return m_TouchRadius; } set { m_TouchRadius = value; } }

    private void OnEnable()
    {
        if (EventManager._instance != null)
        {
            EventManager.RegisterEvent("Touch", OnTouch);
        }
        m_touch_time = Time.unscaledTime;
        m_TouchCalibrated = false;
    }

    private void OnTouch()
    {
        /// When there is a vibration signal from the sensor, it could be touch-up/touch-down. 
        //Debug.Log("Touch at " + DateTimeOffset.UtcNow);
        RunOnMainThread.Enqueue(() =>
        {
#if TOUCHTEST
            if (m_touchtracker_enabled)
            {
                float current_time = Time.unscaledTime;
                //print((current_time - m_touch_time) * 1000f);
                // if a touch event is received within 300 milliseconds, we ignore it
                if ((current_time - m_touch_time) * 1000f <= 300)
                {
                    return;
                }
                m_touch_time = current_time;
                if (calibrationHandler.enabled && calibrationHandler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.END)
                {
                    Vector3 touchPos = m_touch_cursor.transform.position;
                    m_touchLis.SendTouchSignals(touchPos);
                } else 
                {
                    bool isCollided = m_touch_cursor.GetComponent<TouchCollider>().GetCollidedStatus();
                    m_currentTouchTarget = m_touch_cursor.GetComponent<TouchCollider>().GetCurrentTouchTarget();

                    //print(isCollided + " " + m_currentTouchTarget);
                    if (isCollided && m_currentTouchTarget != null &&
                        ((calibrationHandler.enabled && calibrationHandler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.TOUCH_CALIBRATE_END) ||
                        StudyManager._instance.ExperimentStarted))
                    {

                        m_currentTouchTarget.GetComponent<TargetSelectable>().onSelectTrigger();

                        m_touch_cursor.GetComponent<TouchCollider>().resetCollider();
                    }

                }
            }
#else
            if (m_touchtracker_enabled)
            {
                float current_time = Time.unscaledTime;
                if ((current_time - m_touch_time) * 1000f <= 300)
                {
                    return;
                }
                m_touch_time = current_time;

                m_touchLogger.onTouchDown();
                // Get the position of the relative sphere
                bool isCollided = m_touch_cursor.GetComponent<TouchCollider>().GetCollidedStatus();
                m_currentTouchTarget = m_touch_cursor.GetComponent<TouchCollider>().GetCurrentTouchTarget();

                //print(isCollided + " " + m_currentTouchTarget);
                if (isCollided && m_currentTouchTarget != null &&
                    ((calibrationHandler.enabled && calibrationHandler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.TOUCH_CALIBRATE_END) ||
                    StudyManager._instance.ExperimentStarted))
                {

                    m_currentTouchTarget.GetComponent<TargetSelectable>().onSelectTrigger();

                    m_touch_cursor.GetComponent<TouchCollider>().resetCollider();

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
#endif
        });
    }

    public void HandleVisual(bool state)
    {
        m_tip_sphere.gameObject.SetActive(state);
        m_tip.gameObject.SetActive(state);
        m_touch_cursor.gameObject.SetActive(state);
        m_touchtracker_enabled = state;
    }

    void Start()
    {
        m_filter = new OneEuroFilter<Vector3>(1000, MinCutOff, Beta);
    }

    private bool IsFingerMovingChecked()
    {
        float dist = Vector3.Distance(m_touch_cursor.transform.position, m_last_position);
        m_last_position = m_touch_cursor.transform.position;

        if (dist >= MovingDistThreshold)
        {
            return true;
        } else
        {
            return false;
        }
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

            var transformation = m_FingerTracking.GetTransformation();

            if (transformation != null)
            {
                Vector3 v = transformation.Item1;
                Vector3 dst = ApplyTransformation(StudyManager._instance.TransformationMatrix, v);

                m_tip_sphere.transform.position = dst;
                m_tip_sphere.transform.rotation = transformation.Item2;

                Vector3 tip = ApplyTransformationWQuat(StudyManager._instance.TouchMatrix, StudyManager._instance.TouchScale, dst, m_tip_sphere.transform.rotation, m_tip_sphere.transform.up);

                m_tip.transform.position = tip;

                if (m_tip_sphere.activeSelf && m_tip.activeSelf && m_touch_cursor.activeSelf)
                {
                    RaycastHit hit;
                    var raycast = Physics.Raycast(m_tip.transform.position, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

                    if (hit.collider != null)
                    {
                        Vector3 point = hit.point;
                        Vector3 normal = hit.normal;

                        m_touch_cursor.transform.position = point + normal * 0.0056f;
                        m_touch_cursor.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
                    }
                }

                if (!is_finger_moving && IsFingerMovingChecked())
                {
                    is_finger_moving = true;
                    m_fingerLogger.onFingerMove();
                    m_touchLogger.onFingerMove();
                    m_markerLogger.onFingerMove();
                }
                else if (is_finger_moving && !IsFingerMovingChecked())
                {
                    is_finger_moving = false;
                    m_fingerLogger.onFingerStop();
                    m_touchLogger.onFingerStop();
                    m_markerLogger.onFingerStop();
                }

            }
        }

        //    if (markers.Count == 1)
        //    {
        //        Vector3 v = markers.First().Value;
        //        Vector3 dst = ApplyTransformation(StudyManager._instance.TransformationMatrix, v);

        //        Vector3 tip = ApplyTransformationWQuat(StudyManager._instance.TouchMatrix, StudyManager._instance.TouchScale, dst, m_visual_marker.transform.rotation, m_visual_marker.transform.up);


        //        m_tip_sphere.transform.position = dst;
        //        m_tip.transform.position = m_tip_sphere.transform.position;


        //        if (m_tip_sphere.activeSelf)
        //        {
        //            RaycastHit hit;
        //            var raycast = Physics.Raycast(m_tip.transform.position, Vector3.down, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

        //            if (hit.collider != null)
        //            {
        //                Vector3 point = hit.point;
        //                Vector3 normal = hit.normal;

        //                m_touch_cursor.transform.position = point + normal * 0.006f;
        //                m_touch_cursor.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
        //            }
        //        }
        //        if (!is_finger_moving)
        //        {
        //            is_finger_moving = true;
        //            m_fingerLogger.onFingerMove();
        //            m_touchLogger.onFingerMove();
        //        }
        //    } else if (markers.Count == 0)
        //    {
        //        if (is_finger_moving)
        //        {
        //            is_finger_moving = false;
        //            m_fingerLogger.onFingerStop();
        //            m_touchLogger.onFingerStop();
        //        }
        //    }
        //}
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

        double xx = (double)x * x;
        double yy = (double)y * y;
        double zz = (double)z * z;
        double xy = (double)x * y;
        double xz = (double)x * z;
        double xw = (double)x * w;
        double yz = (double)y * z;
        double yw = (double)y * w;
        double zw = (double)z * w;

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
