using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design;
using UnityEngine;

public class TargetSelectable : MonoBehaviour
{
    public enum SELECTSTATUS
    {
        UNSELECTED = 0,
        BEFORE_SELECTED = 1,
        JUST_SELECTED = 2,
        BEEN_SELECTED = 3,
    };

    private SELECTSTATUS m_selectStatus = SELECTSTATUS.UNSELECTED;

    public SELECTSTATUS SelectStatus { get { return m_selectStatus; } set { m_selectStatus = value; } }

    public enum SELECTABLESTATUS
    {
        UNSELECTABLE = 0,
        SELECTABLE = 1
    }

    private SELECTABLESTATUS m_selectableStatus = SELECTABLESTATUS.UNSELECTABLE;
    public SELECTABLESTATUS SelectableStatus { get { return m_selectableStatus; } set { m_selectableStatus = value; } }

    private MeshRenderer m_Render;
    [SerializeField]
    private PeepholeReveal m_PeepholeReveal;

    private bool m_IsSelected;

    [SerializeField]
    private Material m_Selected;
    [SerializeField]
    private Material m_UnSelectedHoverred;
    [SerializeField]
    private Material m_UnSelectedUnHoverred;
    [SerializeField]
    private Material m_NextSelectableUnHoverred;
    [SerializeField]
    private Material m_NextSelectableHoverred;
    [SerializeField]
    private Material m_CaliUnSelectedUnHoverred;
    [SerializeField]
    private Material m_CaliSelectedUnHoverred;
    [SerializeField]
    private Material m_CaliSelected;
    [SerializeField]
    private Material m_CaliHoverred;

    private HashSet<GameObject> m_neighbors = new HashSet<GameObject>();

    public int TrialIndex;

    public PeepholeWindowManager PWM;

    private void OnEnable()
    {        
    }

    // Start is called before the first frame update
    void Start()
    {
        m_Render = GetComponent<MeshRenderer>();

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void AddNeighbors(GameObject t)
    {
        Debug.Log(this.gameObject.name + " " + t.name);

        if (!m_neighbors.Contains(t))
        {
            m_neighbors.Add(t);
        }
    }

    public GameObject GetNextNeighbor()
    {
        GameObject next = null;
        foreach (GameObject t in m_neighbors)
        {
            if (t.TryGetComponent<TargetSelectable>(out var tselect))
            {
                if (tselect.SelectStatus == SELECTSTATUS.UNSELECTED)
                {
                    next = t;
                }
            }
        }

        return next;
    }

    public void OnSelect()
    {
        Dictionary<string, string> data = new Dictionary<string, string>();
        data["event"] = "select";
        AudioPlayer._instance.PlayNotificationSound("select");
        string dataJson = JsonConvert.SerializeObject(data);
        string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
        Logger._instance.LogTargetEvents(input);
        StudyManager._instance.OnTrialUpdate(this);
    }


    public void onHoverTrigger()
    {
        if (this.gameObject.tag == "TARGETS")
        {
            Dictionary<string, string> data = new Dictionary<string, string>();
            data["event"] = "hover";
            string dataJson = JsonConvert.SerializeObject(data);
            string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
            Logger._instance.LogTargetEvents(input);
            InputManager._instance.EnablePointed();
            UpdateMaterial(m_UnSelectedHoverred);
            UpdateMaterialBuffer();
        }
        else if (this.gameObject.tag == "CALITARGETS")
        {
            UpdateMaterial(m_CaliHoverred);
        }

    }

    public void onUnHoverTrigger()
    {
        if (this.gameObject.tag == "TARGETS")
        {
            Dictionary<string, string> data = new Dictionary<string, string>();
            data["event"] = "unhover";
            string dataJson = JsonConvert.SerializeObject(data);
            string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
            Logger._instance.LogTargetEvents(input);
            InputManager._instance.DisablePointed();
            UpdateMaterial(m_UnSelectedUnHoverred);
            UpdateMaterialBuffer();
        }
        else if (this.gameObject.tag == "CALITARGETS")
        {
            UpdateMaterial(m_CaliUnSelectedUnHoverred);
        }
    }

    public void onSelectTrigger()
    {
        if (this.gameObject.tag == "TARGETS")
        {
            OnSelect();

            UpdateMaterial(m_Selected);

            UpdateMaterialBuffer();
        } else if (this.gameObject.tag == "CALITARGETS")
        {
            UpdateMaterial(m_CaliSelected);
        }

    }

    public void UpdateMaterialBuffer()
    {
        if (PWM == null) return;

        ComputeBuffer ret = PWM.GetResultBufferByIdx(TrialIndex);

        if (ret == null) return;

        GetComponent<MeshRenderer>().material.SetBuffer("_AlphaBuffer", ret);
    }

    public void UpdateMaterial(Material mat)
    {

        if (this.gameObject.tag == "TARGETS")
        {
            if (mat == m_NextSelectableUnHoverred)
            {
                // the only place will trigger this is in studyManager.cs
                if (m_Render == null)
                {
                    m_Render = GetComponent<MeshRenderer>();
                }
                m_Render.material = mat;
                UpdateMaterialBuffer();
                return;
            }

            if (SelectableStatus == SELECTABLESTATUS.SELECTABLE)
            {

                if (mat == m_UnSelectedHoverred)
                {
                    if (SelectStatus == SELECTSTATUS.BEFORE_SELECTED)
                    {
                        m_Render.material = m_NextSelectableHoverred;
                    }
                    else
                    {
                        m_Render.material = mat;
                    }
                }
                else if (mat == m_UnSelectedUnHoverred)
                {
                    if (SelectStatus == SELECTSTATUS.JUST_SELECTED)
                    {
                        SelectStatus = SELECTSTATUS.BEEN_SELECTED;
                        m_Render.material = m_UnSelectedUnHoverred;
                    }
                    else if (SelectStatus == SELECTSTATUS.BEFORE_SELECTED)
                    {
                        m_Render.material = m_NextSelectableUnHoverred;
                    }
                    else
                    {
                        m_Render.material = mat;
                    }
                }
                else if (mat == m_Selected)
                {
                    m_Render.material = mat;
                    SelectStatus = SELECTSTATUS.JUST_SELECTED;
                }
            }
        }
        else if (this.gameObject.tag == "CALITARGETS")
        {
            if (SelectableStatus == SELECTABLESTATUS.SELECTABLE)
            {
                if (mat == m_CaliHoverred)
                {
                    if (SelectStatus == SELECTSTATUS.BEEN_SELECTED)
                    {
                        m_Render.material = m_CaliSelected;
                    } else
                    {
                        m_Render.material = mat;
                    }
                }
                else if (mat == m_CaliUnSelectedUnHoverred)
                {
                    if (SelectStatus == SELECTSTATUS.JUST_SELECTED)
                    {
                        SelectStatus = SELECTSTATUS.BEEN_SELECTED;
                        m_Render.material = m_CaliSelectedUnHoverred;
                    }
                    else if (SelectStatus == SELECTSTATUS.BEEN_SELECTED)
                    {
                        m_Render.material = m_CaliSelectedUnHoverred;
                    }
                    else
                    {
                        m_Render.material = mat;
                    }
                }
                else if (mat == m_CaliSelected)
                {
                    m_Render.material = mat;
                    SelectStatus = SELECTSTATUS.JUST_SELECTED;
                }
            }
            
        }
    }
}
