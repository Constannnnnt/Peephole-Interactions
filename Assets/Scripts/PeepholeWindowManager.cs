using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

[ExecuteInEditMode]
public class PeepholeWindowManager : MonoBehaviour
{
    [SerializeField]
    private GameObject m_peepholeDevice;

    private void OnEnable()
    {
        
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (m_peepholeDevice && m_peepholeDevice.activeSelf)
        {
            RaycastHit hit;
            var raycast = Physics.Raycast(m_peepholeDevice.transform.position, m_peepholeDevice.transform.forward, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

            if (hit.collider != null)
            {
                transform.position = hit.point + new Vector3(0, 0.001f, 0);
            }
        }
    }

    private void OnDisable()
    {

    }
}
