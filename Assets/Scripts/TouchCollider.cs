// #define TEST

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TouchCollider : MonoBehaviour
{

    public Material HoverredMat;
    public Material SelectMat;
    public Material UnHoverredMat;

    private GameObject m_currentTouchTarget;
    private bool m_isCollided = false;
    [SerializeField]
    private CalibrationHandler m_handler;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void resetCollider()
    {
        m_isCollided = false;
        m_currentTouchTarget = null;
    }

    public bool GetCollidedStatus()
    {
        return m_isCollided;
    }

    public GameObject GetCurrentTouchTarget()
    {
        return m_currentTouchTarget;
    }

    void OnTriggerEnter(Collider c)
    {
#if TEST
        if (c.gameObject.tag != "TEST") return;

        if (m_handler.gameObject.activeSelf && 
            m_handler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.TRACK_COMPUTE_END )
        {
            m_handler.CurrentCalibrateStatus = CalibrationHandler.CalibrationStatus.TOUCH_START;
        }

        //Debug.Log("Enter: "+ c.gameObject);

        if (c.gameObject.TryGetComponent<MeshRenderer>(out var mr))
        {
            m_isCollided = true;
            m_currentTouchTarget = c.gameObject;
            mr.material = HoverredMat;
        }
#else
        string tag = c.gameObject.tag;
        if (tag != "TARGETS" && tag != "CALITARGETS") return;

        if (tag == "TARGETS")
        {
            if (c.gameObject.TryGetComponent<TargetSelectable>(out var tSelect))
            {

                m_isCollided = true;
                m_currentTouchTarget = c.gameObject;
                tSelect.onHoverTrigger();
            }
        } else if (tag == "CALITARGETS")
        {

            //if (m_handler != null && 
            //    m_handler.gameObject.activeSelf &&
            //    m_handler.CurrentCalibrateStatus == CalibrationHandler.CalibrationStatus.TRACK_COMPUTE_END)
            //{
            //    m_handler.CurrentCalibrateStatus = CalibrationHandler.CalibrationStatus.TOUCH_START;
            //}

            //print("Enter " + this.gameObject.name);

            if (c.gameObject.TryGetComponent<TargetSelectable>(out var tSelect))
            {
                m_isCollided = true;
                m_currentTouchTarget = c.gameObject;
                tSelect.onHoverTrigger();
            }
        }
#endif
    }

    void OnTriggerExit(Collider c)
    {
#if TEST
        if (c.gameObject.tag != "TEST") return;
        //Debug.Log("Exit: " + c.gameObject);

        if (c.gameObject.TryGetComponent<MeshRenderer>(out var mr))
        {
            m_isCollided = false;
            m_currentTouchTarget = null;
            mr.material = UnHoverredMat;
        }

        if (c.gameObject.TryGetComponent<TargetSelectable>(out var ts))
        {
            ts.onTouchSelectTrigger(false, UnHoverredMat);
        }
#else

        string tag = c.gameObject.tag;
        if (tag != "TARGETS" && tag != "CALITARGETS") return;

        if (tag == "TARGETS")
        {
            if (c.gameObject.TryGetComponent<TargetSelectable>(out var tSelect))
            {

                m_isCollided = false;
                m_currentTouchTarget = null;
                tSelect.onUnHoverTrigger();
            }
        }
        else if (tag == "CALITARGETS")
        {
            if (c.gameObject.TryGetComponent<TargetSelectable>(out var tSelect))
            {
                m_isCollided = false;
                m_currentTouchTarget = null;
                tSelect.onUnHoverTrigger();
            }
        }
#endif
    }
}
