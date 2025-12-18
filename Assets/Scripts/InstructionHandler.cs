using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InstructionHandler : MonoBehaviour
{
    [SerializeField]
    private GameObject m_Demographics;
    [SerializeField]
    private Button m_CalibrationButton;
    [SerializeField]
    private Button m_TaskButton;
    [SerializeField]
    private GameObject m_Calibration;
    [SerializeField]
    private GameObject m_Task;
    // Start is called before the first frame update

    private void OnEnable()
    {
        if (m_Demographics.activeSelf) m_Demographics.SetActive(false);
    }

    void Start()
    {
        m_CalibrationButton.onClick.AddListener(OnProceedCalibration);
        m_TaskButton.onClick.AddListener(OnProceedTask);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnProceedCalibration()
    {
        if (!m_Calibration.activeSelf) m_Calibration.SetActive(true);
    }

    private void OnProceedTask()
    {
        if (!m_Calibration.activeSelf) m_Calibration.SetActive(true);
    }
}
