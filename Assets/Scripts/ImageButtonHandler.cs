using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ImageButtonHandler : MonoBehaviour
{
    [SerializeField]
    private GameObject m_TaskImage;
    [SerializeField]
    private TextMeshProUGUI m_StatusText;
    [SerializeField]
    private Button m_ImageButton;
    // Start is called before the first frame update
    void Start()
    {
        m_ImageButton.onClick.AddListener(UpdateStatus);

        if (m_TaskImage.activeSelf)
        {
            m_StatusText.text = "Hide";
        } else
        {
            m_StatusText.text = "Show";
        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void UpdateStatus()
    {
        if (m_TaskImage.activeSelf)
        {
            m_TaskImage.SetActive(false);
            m_StatusText.text = "Show";
        } else
        {
            m_TaskImage.SetActive(true);
            m_StatusText.text = "Hide";
        }
    }
}
