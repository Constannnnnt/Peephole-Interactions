using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskHandler : MonoBehaviour
{

    [SerializeField]
    private GameObject m_Insturction;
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

    private void OnEnable()
    {
        if (m_Insturction.activeSelf) m_Insturction.SetActive(false);
    }

    // Start is called before the first frame update
    void Start()
    {
        if (m_ImageButton.gameObject.activeSelf) m_ImageButton.gameObject.SetActive(false);
        if (m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(false);

        m_Manipulation.text = StudyManager._instance.m_Manipulation.ToString();
        m_Blocks.text = Configs.NUM_BLOCKS.ToString();
        m_Trials.text = Configs.NUM_TOTAL_TRIALS.ToString();

        if (StudyManager._instance.m_Manipulation == Configs.MANIPULATION.SCROLL)
        {

        }
        else if (StudyManager._instance.m_Manipulation == Configs.MANIPULATION.TILT)
        {

        }

        m_TaskButton.onClick.AddListener(StartExperiment);
        m_NextTaskButton.onClick.AddListener(Move2NextTask);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void StartExperiment()
    {
        if (!m_ImageButton.gameObject.activeSelf) m_ImageButton.gameObject.SetActive(true);
        if (m_TaskButton.gameObject.activeSelf) m_TaskButton.gameObject.SetActive(false);
        if (m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(false);
        m_InputManager.SetOriginalRayInteractors(false);
        StudyManager._instance.onExperimentStart();
    }

    public void ShowNextTask()
    {
        m_InputManager.SetOriginalRayInteractors(true);
        if (m_ImageButton.gameObject.activeSelf) m_ImageButton.gameObject.SetActive(false);
        if (m_TaskButton.gameObject.activeSelf) m_TaskButton.gameObject.SetActive(false);
        if (!m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(true);
    }

    private void Move2NextTask()
    {
        if (!m_ImageButton.gameObject.activeSelf) m_ImageButton.gameObject.SetActive(true);
        if (m_TaskButton.gameObject.activeSelf) m_TaskButton.gameObject.SetActive(false);
        if (m_NextTaskButton.gameObject.activeSelf) m_NextTaskButton.gameObject.SetActive(false);
        m_InputManager.SetOriginalRayInteractors(false);
        StudyManager._instance.onTaskstart();
    }
}
