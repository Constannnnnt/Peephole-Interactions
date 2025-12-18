//#define TOUCHTEST

using Oculus.Interaction.Input;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DemographicsHandler : MonoBehaviour
{
    [SerializeField]
    private Toggle m_LeftHandedness_Toggle;
    [SerializeField]
    private Toggle m_RightHandedness_Toggle;
    [SerializeField]
    private Toggle m_StudyOne_Toggle;
    [SerializeField]
    private Toggle m_StudyTwo_Toggle;
    [SerializeField]
    private TMP_Dropdown m_PID_Dropdown;
    [SerializeField]
    private Button m_Submit_Button;
    [SerializeField]
    private InputManager m_InputManager;
    [SerializeField]
    private GameObject m_Instruction;


    private Configs.STUDYTYPE m_StudyType = Configs.STUDYTYPE.CONSTRAINED;
    private Handedness m_Handedness = Handedness.Right;
    private int m_ParticipantID = 0;

    // Start is called before the first frame update
    void Start()
    {
        m_LeftHandedness_Toggle.onValueChanged.AddListener(OnLeftToggleValueChanged);
        m_RightHandedness_Toggle.onValueChanged.AddListener(OnRightToggleValueChanged);
        m_StudyOne_Toggle.onValueChanged.AddListener(OnStudyOneToggleValueChanged);
        m_StudyTwo_Toggle.onValueChanged.AddListener(OnStudyTwoToggleValueChanged);
        m_PID_Dropdown.onValueChanged.AddListener(OnUpdateParticipantID);
        m_Submit_Button.onClick.AddListener(OnDemographcsSubmit);
        StudyManager._instance.PartiticpantID = m_PID_Dropdown.value + 1;

        if (m_LeftHandedness_Toggle.isOn)
        {
            StudyManager._instance.ParticipantHandedness = Handedness.Left;
        } else if (m_RightHandedness_Toggle.isOn)
        {
            StudyManager._instance.ParticipantHandedness = Handedness.Right;
        }

        if (m_StudyOne_Toggle.isOn)
        {
            StudyManager._instance.StudyType = Configs.STUDYTYPE.CONSTRAINED;
        }
        else if (m_StudyTwo_Toggle.isOn)
        {
            StudyManager._instance.StudyType = Configs.STUDYTYPE.FREE;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnUpdateParticipantID (Int32 val)
    {
        // val is the index of the options
        m_ParticipantID = val + 1;
        StudyManager._instance.PartiticpantID = m_ParticipantID;
    }

    void OnDemographcsSubmit()
    {
        if (!m_Instruction.activeSelf) m_Instruction.SetActive(true);
        //StudyManager._instance.onExperimentStart();
#if TOUCHTEST
#else
        StudyManager._instance.InitExperiment();
#endif
    }

    void OnLeftToggleValueChanged(bool isOn)
    {
        if (isOn)
        {
            if (m_RightHandedness_Toggle.isOn)
            {
                m_RightHandedness_Toggle.isOn = false;
            }
            StudyManager._instance.ParticipantHandedness = Handedness.Left;
        }
        else
        {
            if (!m_RightHandedness_Toggle.isOn)
            {
                m_RightHandedness_Toggle.isOn = true;
                StudyManager._instance.ParticipantHandedness = Handedness.Right;

            }
        }
    }

    void OnRightToggleValueChanged(bool isOn)
    {
        if (isOn)
        {
            if (m_LeftHandedness_Toggle.isOn)
            {
                m_LeftHandedness_Toggle.isOn = false;
            }
            StudyManager._instance.ParticipantHandedness = Handedness.Right;

        }
        else
        {
            if (!m_LeftHandedness_Toggle.isOn)
            {
                m_LeftHandedness_Toggle.isOn = true;
                StudyManager._instance.ParticipantHandedness = Handedness.Left;
            }
        }
    }

    void OnStudyOneToggleValueChanged(bool isOn)
    {
        if (isOn)
        {
            if (m_StudyTwo_Toggle.isOn)
            {
                m_StudyTwo_Toggle.isOn = false;
            }
            StudyManager._instance.StudyType = Configs.STUDYTYPE.CONSTRAINED;

        }
        else
        {
            if (!m_StudyTwo_Toggle.isOn)
            {
                m_StudyTwo_Toggle.isOn = true;
                StudyManager._instance.StudyType = Configs.STUDYTYPE.FREE;

            }
        }
    }

    void OnStudyTwoToggleValueChanged(bool isOn)
    {
        if (isOn)
        {
            if (m_StudyOne_Toggle.isOn)
            {
                m_StudyOne_Toggle.isOn = false;
            }
            StudyManager._instance.StudyType = Configs.STUDYTYPE.FREE;
        }
        else
        {
            if (!m_StudyOne_Toggle.isOn)
            {
                m_StudyOne_Toggle.isOn = true;
                StudyManager._instance.StudyType = Configs.STUDYTYPE.CONSTRAINED;
            }
        }
    }
}
