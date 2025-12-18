using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine;

public class LoadTargetsPosition : MonoBehaviour
{
    TargetData data;
    private Transform[] targets;
    private int NumOfTargets = 10;

    public Transform targetPrefab; // Prefab for the target GameObject
    public Material defaultMaterial; // Material for unselected targets
    public Material selectedMaterial; // Material for selected targets
    private Dictionary<Transform, List<Transform>> targetRelationships;

    private GameObject currentTarget;
    private int currentIndex = 0;

    // Start is called before the first frame update
    void Start()
    {
        // Load the scene data
        targets = new Transform[NumOfTargets];
        targetRelationships = new Dictionary<Transform, List<Transform>>();

        var filePath = "Assets/Prefabs/targetsData.json";
#if !UNITY_EDITOR
        filePath = System.IO.Directory.GetCurrentDirectory() + Path.DirectorySeparatorChar + filePath;
        if (!File.Exists(filePath)) {
           filePath = System.IO.Directory.GetCurrentDirectory() + Path.DirectorySeparatorChar + filePath;
        }
#endif
        if (File.Exists(filePath))
        {

            try
            {
                // Read the JSON file content
                string jsonContent = System.IO.File.ReadAllText(filePath);

                // Deserialize JSON into a Dictionary
                data = JsonConvert.DeserializeObject<TargetData>(jsonContent);

                LoadTargetsBasedOnBlockID(3, 3.841302253980942f);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error: {ex.Message}");
            }
        }
    }

    void GenerateObjects(List<float> positions, int idx)
    {
        targets[idx] = Instantiate(targetPrefab, new Vector3(positions[0], 0, positions[1]), Quaternion.identity * Quaternion.Euler(-90, 0, 0));
        targets[idx].AddComponent<MeshCollider>();
        targets[idx].GetComponent<Renderer>().material = defaultMaterial; // Set default material
        targets[idx].tag = "TARGETS"; // Set tag for raycasting
        targets[idx].name = "Target " + idx;

        //targets[idx].gameObject.SetActive(false);
    }

    void LoadTargetsBasedOnBlockID(int block, float id)
    {
        foreach (var b in data.Block)
        {
            if (b.Index == block && Math.Abs(id - b.ID) < 0.000001)
            {
                print(b.Index + " " + b.ID);

                for (int i =0; i < b.BlockInfo.Positions.Count; i++)
                {

                    List<float> position = b.BlockInfo.Positions[i];

                    GenerateObjects(b.BlockInfo.Positions[i], i);
                }

                targets[0].gameObject.SetActive(true);
                currentIndex = 0;
                currentTarget = targets[currentIndex].gameObject;
                HighlightTarget(currentTarget);


            }
            // Access other properties as needed 
        }
    }
    [Serializable]
    public class TargetData
    {
        public List<BlockInfos> Block { get; set; }
    }

    [Serializable]
    public class BlockInfos
    {
        public int Index { get; set; }
        public float ID { get; set; }
        public BlockInfoDetails BlockInfo { get; set; } = new BlockInfoDetails(); // Change this property name to match JSON
    }

    [Serializable]
    public class BlockInfoDetails
    {
        public int Width { get; set; }
        public float Amplitude { get; set; }
        public List<List<float>> Positions { get; set; } = new List<List<float>>();

        // Constructor to initialize Positions
        public BlockInfoDetails()
        {
            Positions = new List<List<float>>();
        }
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

            }
            else
            {
                Debug.Log("incorrectly selected");
            }
        }
    }

    void MoveToNextTarget()
    {
        if (currentIndex < NumOfTargets )
        {
            currentTarget.GetComponent<Renderer>().material = defaultMaterial;

            currentTarget.SetActive(false);

            // Move to the next target in the sequence
            currentIndex++;
            currentTarget = targets[currentIndex].gameObject;
            currentTarget.SetActive(true);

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
        if (currentIndex >= 0 && currentIndex < NumOfTargets)
        {
            t.GetComponent<Renderer>().material = selectedMaterial;
        }
    }
}
