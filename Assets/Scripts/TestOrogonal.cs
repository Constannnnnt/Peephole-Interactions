using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestOrogonal : MonoBehaviour
{
    List<Vector3> testPositions;
    bool is_compute = false;
    public Transform poke;
    // Start is called before the first frame update
    void Start()
    {
        testPositions = new List<Vector3>();
    }

    // Update is called once per frame
    void Update()
    {
        if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger))
        {
            print(poke.position);
            testPositions.Add(poke.position);
        }

        if (testPositions.Count == 4 && !is_compute)
        {
            TestCompute();
            is_compute = true;
        }
    }


    void TestCompute()
    {
        Vector3 d1 = testPositions[1] - testPositions[0];
        Vector3 d2 = testPositions[2] - testPositions[0];

        print(d1.magnitude.ToString("F6"));
        print(d2.magnitude.ToString("F6"));

        Vector3 d3 = testPositions[3] - testPositions[0];

        print(Vector3.Angle(d1, d3).ToString("F6"));
        print(Vector3.Angle(d2, d3).ToString("F6"));
        print(Vector3.Angle(d1, d2).ToString("F6"));

    }

}
