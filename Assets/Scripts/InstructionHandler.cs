using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InstructionHandler : MonoBehaviour
{
    [SerializeField]
    private GameObject m_Demographics;
    [SerializeField]
    private Button m_InstructionButton;
    [SerializeField]
    private GameObject m_Task;
    // Start is called before the first frame update

    private void OnEnable()
    {
        if (m_Demographics.activeSelf) m_Demographics.SetActive(false);
    }

    void Start()
    {
        m_InstructionButton.onClick.AddListener(OnProceedTask);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnProceedTask()
    {
        if (!m_Task.activeSelf) m_Task.SetActive(true);
    }
}
