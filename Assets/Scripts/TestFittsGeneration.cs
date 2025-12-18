using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class FittsLawReciprocalTask : MonoBehaviour
{
    public int numberOfTargets = 5;
    public Transform targetPrefab; // Prefab for the target GameObject
    public Material defaultMaterial; // Material for unselected targets
    public Material selectedMaterial; // Material for selected targets
    public float amplitude = 5f;

    private Transform[] targets;
    private int currentTargetIndex = 0;
    private GameObject currentTarget = null;
    private float selectionDistance = 2.0f; // Distance A between targets

    private Dictionary<Transform, List<Transform>> targetRelationships;

    void Start()
    {
        targetRelationships = new Dictionary<Transform, List<Transform>>();
        InitializeTargets();
        HighlightTarget(currentTarget);
    }

    void InitializeTargets()
    {
        targets = new Transform[numberOfTargets];
        float angleIncrement = 360f / numberOfTargets;

        for (int i = 0; i < numberOfTargets; i++)
        {
            float angle = i * angleIncrement;
            Vector3 targetPosition = CalculatePosition(angle);
            targets[i] = Instantiate(targetPrefab, targetPosition, Quaternion.identity * Quaternion.Euler(-90, 0, 0));
            targets[i].AddComponent<MeshCollider>();
            targets[i].GetComponent<Renderer>().material = defaultMaterial; // Set default material
            targets[i].tag = "TARGETS"; // Set tag for raycasting
            targets[i].name = "Target " + i;
        }

        for (int i = 0; i < numberOfTargets; i++)
        {
            List<Transform> neighbors = new List<Transform>();

            for (int j = 0; j < numberOfTargets; j++)
            {
                if (i != j)
                {
                    //Debug.Log(i + " " + j + " " + Mathf.Abs(Vector3.Distance(targets[i].transform.position, targets[j].transform.position) - amplitude).ToString("F5"));
                }
                if (i!= j && Mathf.Abs(Vector3.Distance(targets[i].transform.position, targets[j].transform.position) - amplitude) < 0.00001f)
                {
                    neighbors.Add(targets[j]); // Next target
                } 
            }

            targetRelationships.Add(targets[i], neighbors);
        }

        currentTarget = targets[currentTargetIndex].gameObject;
    }

    Vector3 CalculatePosition(float angle)
    {
        float radians = Mathf.Deg2Rad * angle;
        float d = amplitude / (2 * Mathf.Sin(Mathf.Deg2Rad * (180f / numberOfTargets  * ((numberOfTargets - 1) / 2))));
        float x = d * Mathf.Cos(radians);
        float z = d * Mathf.Sin(radians);

        return new Vector3(x, 0f, z);
    }

    void Update()
    {
        // Check for user input, e.g., mouse click
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            var raycast = Physics.Raycast(ray, out hit, Mathf.Infinity);

            Debug.Log(hit.collider);

            if (raycast && hit.collider.gameObject.transform == currentTarget.transform)
            {
                MoveToNextTarget();

            } else
            {
                Debug.Log("incorrectly selected");
            }
        }
    }

    void MoveToNextTarget()
    {
        if (currentTargetIndex < numberOfTargets - 1)
        {
            List<Transform> neighbors = targetRelationships[currentTarget.transform];

            currentTarget.GetComponent<Renderer>().material = defaultMaterial;

            // Move to the next target in the sequence
            currentTargetIndex++;
            currentTarget = neighbors[0].gameObject;

            // Highlight the next target
            HighlightTarget(currentTarget);
        }
        else
        {
            Debug.Log("Task completed!");
            // You can perform any additional actions here when the task is completed
        }
    }

    void HighlightTarget(GameObject t)
    {
        // Highlight the target at the specified index
        if (currentTargetIndex >= 0 && currentTargetIndex < numberOfTargets)
        {
            t.GetComponent<Renderer>().material = selectedMaterial;
        }
    }
}