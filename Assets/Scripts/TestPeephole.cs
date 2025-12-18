using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestPeephole : MonoBehaviour
{

    public PeepholeWindowManager windowManager;
    // Start is called before the first frame update
    void Start()
    {
        windowManager.AddObject(this.gameObject);
        windowManager.InitializeMeshes();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
