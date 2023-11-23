using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TargetSelectable : MonoBehaviour
{
    public Configs.TARGETTYPE TargetType;
    private Configs.TRIALSTAGE m_TrialStage;
    public Configs.TRIALSTAGE TrialStage { get { return m_TrialStage; } set { m_TrialStage = value; } }
    private bool m_selected = false;
    public bool Selected { get { return m_selected; } set { m_selected = value; } }

    private MeshRenderer m_Render;
    [SerializeField]
    private PeepholeReveal m_PeepholeReveal;

    [SerializeField]
    private Material m_SelectedUnHoverred;
    [SerializeField]
    private Material m_SelectedHoverred;
    [SerializeField]
    private Material m_UnSelectedHoverred;
    [SerializeField]
    private Material m_UnSelectedUnHoverred;

    private HashSet<GameObject> m_neighbors = new HashSet<GameObject>(); 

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
                if (!tselect.Selected)
                {
                    next = t;
                }
            }
        }

        return next;
    }

    public void OnSelect()
    {
        StudyManager._instance.OnTrialUpdate(this);
    }

    public void UpdateMaterial(Material mat)
    {
        if (m_selected)
        {
            if (mat == m_SelectedHoverred)
            {
                m_Render.material = m_SelectedHoverred;
            } else if (mat == m_UnSelectedHoverred)
            {
                m_Render.material = m_SelectedHoverred;
            } else if (mat == m_UnSelectedUnHoverred)
            {
                m_Render.material = m_SelectedUnHoverred;
            }
        }
        else
        {
            if (mat == m_SelectedHoverred && TrialStage == Configs.TRIALSTAGE.INITIAL2UNKNOWN)
            {
                m_Render.material = m_UnSelectedHoverred;
            } else if (mat == m_SelectedHoverred && TrialStage == Configs.TRIALSTAGE.KNOWN2INITIAL) {

            } else
            {
                m_Render.material = mat;
            }
        }
        m_PeepholeReveal.PeepholeMat = m_Render.material;
    }
}
