using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AlignOpticTrackHMD : MonoBehaviour
{
    public GameObject RigidBody;
    public GameObject HMDEye;
    public GameObject HMD;
    public Vector3 Offset;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //if (Input.GetKey(KeyCode.LeftControl) && Input.GetKey(KeyCode.LeftAlt) && Input.GetKeyDown(KeyCode.C))
        //{
        //    HMD.transform.position = RigidBody.transform.position;
        //    Debug.Log(Vector3.Distance(HMDEye.transform.position, RigidBody.transform.position));
        //}
    }
}
