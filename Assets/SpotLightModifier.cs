using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

[ExecuteInEditMode]
public class SpotLightModifier : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Light light = GetComponent<Light>();

        if (light.shape != UnityEngine.LightShape.Pyramid)
        {
            light.shape = LightShape.Pyramid;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
