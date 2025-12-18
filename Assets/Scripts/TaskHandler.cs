using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskHandler : MonoBehaviour
{

    [SerializeField]
    private GameObject m_Calibration;
    [SerializeField]
    private Image m_TaskImage;
    [SerializeField]
    private TextMeshProUGUI m_Manipulation;
    [SerializeField]
    private TextMeshProUGUI m_Blocks;
    [SerializeField]
    private TextMeshProUGUI m_Trials;
    [SerializeField]
    private Button m_TaskButton;
    [SerializeField]
    private Button m_ImageButton;
    [SerializeField]
    private InputManager m_InputManager;
    [SerializeField]
    private Button m_NextTaskButton;
    [SerializeField]
    private Button m_NextBlockButton;

    [SerializeField]
    private GameObject m_CoupledDesc;
    [SerializeField]
    private GameObject m_DecoupledDesc;

    [SerializeField]
    private TouchTracker m_TouchTracker;

    private void OnEnable()
    {
        if (m_Calibration.activeSelf) m_Calibration.SetActive(false);
        m_InputManager.ChangeControllerStatus(StudyManager._instance.ParticipantHandedness, false);
        if (m_TouchTracker.gameObject.activeSelf)
        {
            m_TouchTracker.HandleVisual(false);
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        //if (m_ImageButton.gameObject.activeSelf) m_ImageButton.gameObject.SetActive(false);
        if (m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(false);
        if (m_NextBlockButton.gameObject.activeSelf) m_NextBlockButton.gameObject.SetActive(false);

        m_Manipulation.text = StudyManager._instance.currentSelection.ToString();
        m_Blocks.text = Configs.NUM_BLOCKS.ToString();
        m_Trials.text = Configs.NUM_TOTAL_TRIALS.ToString();

        if (StudyManager._instance.currentSelection == Configs.SELECTION.DECOUPLED)
        {
            if (m_CoupledDesc.gameObject.activeSelf) m_CoupledDesc.SetActive(false);
            if (!m_DecoupledDesc.gameObject.activeSelf) m_DecoupledDesc.SetActive(true);
        } 
        else if (StudyManager._instance.currentSelection == Configs.SELECTION.COUPLED)
        {
            if (!m_CoupledDesc.gameObject.activeSelf) m_CoupledDesc.SetActive(true);
            if (m_DecoupledDesc.gameObject.activeSelf) m_DecoupledDesc.SetActive(false);
        }

        m_TaskButton.onClick.AddListener(StartExperiment);
        m_NextTaskButton.onClick.AddListener(Move2NextTask);

        StudyManager._instance.onLoadTargets();
    }

    private void StartExperiment()
    {
        if (m_TaskButton.gameObject.activeSelf) m_TaskButton.gameObject.SetActive(false);
        if (m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(false);
        m_InputManager.SetOriginalRayInteractors(false);
        StudyManager._instance.onExperimentStart();
    }

    public void ShowNextTask()
    {
        m_InputManager.SetOriginalRayInteractors(true);
        //if (m_ImageButton.gameObject.activeSelf) m_ImageButton.gameObject.SetActive(false);
        if (m_TaskButton.gameObject.activeSelf) m_TaskButton.gameObject.SetActive(false);
        if (!m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(true);
    }

    private void Move2NextTask()
    {
        //if (!m_ImageButton.gameObject.activeSelf) m_ImageButton.gameObject.SetActive(true);
        if (m_TaskButton.gameObject.activeSelf) m_TaskButton.gameObject.SetActive(false);
        if (m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(false);
        m_InputManager.SetOriginalRayInteractors(false);
        StudyManager._instance.onTaskstart();
    }
}
