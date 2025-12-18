using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LocomotionTeleport;

public class PeepholeIntersect : MonoBehaviour
{

    /// <summary>
    /// Method 2: Using compute shader to improve the performance for vertex intersection
    /// </summary>
    [SerializeField]
    private ComputeShader m_intersecCS;
    private MeshFilter m_meshFilter;
    private Mesh m_mesh;
    private ComputeBuffer m_resultBuffer;
    private ComputeBuffer m_VertexBuffer;
    private int kernelIndex;
    private TargetSelectable m_targetSelectable;
    private MeshCollider m_collider;

    [SerializeField]
    private GameObject m_peephole_window;

    public GameObject PeepholeWindow { get { return m_peephole_window; } set { m_peephole_window = value; } }

    void Start()
    {

        m_targetSelectable = GetComponent<TargetSelectable>();
        m_collider = GetComponent<MeshCollider>();
        m_meshFilter = GetComponent<MeshFilter>();
        m_mesh = m_meshFilter.mesh;

        // Create a buffer for the results
        m_resultBuffer = new ComputeBuffer(m_mesh.vertices.Length, sizeof(float) * 1);

        // Find the index of the CSMain kernel
        kernelIndex = m_intersecCS.FindKernel("CSMain");

        // Set the buffer in the shader
        m_intersecCS.SetBuffer(kernelIndex, "_AlphaBuffer", m_resultBuffer);

        // Set up the object vertices buffer
        Vector3[] objectVertices = m_mesh.vertices;
        Vector3[] worldObjectVertices = System.Array.ConvertAll(objectVertices, v => m_meshFilter.transform.TransformPoint(v));
        m_VertexBuffer = new ComputeBuffer(worldObjectVertices.Length, sizeof(float) * 3);
        m_VertexBuffer.SetData(worldObjectVertices);
        m_intersecCS.SetBuffer(kernelIndex, "_ObjectVertices", m_VertexBuffer);

        // Set up the collider vertices buffer
        //m_peepholeFilter = m_peephole_window.GetComponent<MeshFilter>();
        //m_peepholeMesh = m_peepholeFilter.mesh;
        //Vector3[] peepholeVertices = m_peepholeMesh.vertices;
        //Vector3[] worldPeepholeVertices = System.Array.ConvertAll(peepholeVertices, v => m_peepholeFilter.transform.TransformPoint(v));
        //m_PeepholeVertexBuffer = new ComputeBuffer(worldPeepholeVertices.Length, sizeof(float) * 3);
        //m_PeepholeVertexBuffer.SetData(worldPeepholeVertices);
        //m_intersecCS.SetBuffer(kernelIndex, "_ColliderVertices", m_PeepholeVertexBuffer);


        GetComponent<MeshRenderer>().material.SetBuffer("_AlphaBuffer", m_resultBuffer);
    }


    public void UpdateMaterialBuffer()
    {
        GetComponent<MeshRenderer>().material.SetBuffer("_AlphaBuffer", m_resultBuffer);
    }

    private void UpdateVertex()
    {
        Vector3[] objectVertices = m_mesh.vertices;

        if (m_VertexBuffer != null)
            m_VertexBuffer.Release();

        Vector3[] worldObjectVertices = System.Array.ConvertAll(objectVertices, v => m_meshFilter.transform.TransformPoint(v));
        m_VertexBuffer = new ComputeBuffer(worldObjectVertices.Length, sizeof(float) * 3);
        m_VertexBuffer.SetData(worldObjectVertices);
        m_intersecCS.SetBuffer(kernelIndex, "_ObjectVertices", m_VertexBuffer);
    }

    private bool UpdateComputeShader()
    {
        ComputeBuffer PeepholeVertexBuffer = m_peephole_window.GetComponent<PeepholeWindowManager>().GetPeepholeVertexBuffer();
        if (PeepholeVertexBuffer == null) return false;
        m_intersecCS.SetBuffer(kernelIndex, "_ColliderVertices", PeepholeVertexBuffer);
        return true;
    }

    void Update()
    {
        if (!m_peephole_window) return;

        if (!UpdateComputeShader()) return;

        // Dispatch the compute shader
        int threadGroups = Mathf.CeilToInt(m_resultBuffer.count / 128.0f);
        m_intersecCS.Dispatch(kernelIndex, threadGroups, 1, 1);


        // Read back the results from the GPU
        float[] intersectionResults = new float[m_resultBuffer.count];
        m_resultBuffer.GetData(intersectionResults);

        CalculateVisiblePixels(intersectionResults);

        //GetComponent<MeshRenderer>().material.SetBuffer("_AlphaBuffer", m_resultBuffer);

        //UpdateMaterialColors(intersectionResults);
    }

    private void CalculateVisiblePixels(float[] intersectionResults)
    {
       
        int count = intersectionResults.Where(x => x > 0.0).Count();

        float visibleVerticesPercent = (float)count / (float)intersectionResults.Length;
        HandleCollider(visibleVerticesPercent);
    }

    private void HandleCollider(float visiblePercent)
    {
        if (visiblePercent < 0.0001)
        {

            if (m_targetSelectable.SelectableStatus == TargetSelectable.SELECTABLESTATUS.SELECTABLE)
            {
                m_targetSelectable.SelectableStatus = TargetSelectable.SELECTABLESTATUS.UNSELECTABLE;
                m_collider.enabled = false;
            }
        }
        else
        {
            if (m_targetSelectable.SelectableStatus == TargetSelectable.SELECTABLESTATUS.UNSELECTABLE)
            {
                m_collider.enabled = true;
                m_targetSelectable.SelectableStatus = TargetSelectable.SELECTABLESTATUS.SELECTABLE;
            }
        }
    }


    void OnDestroy()
    {
        // Release the compute buffers

        if (m_resultBuffer!=null)
        {
            m_resultBuffer.Release();
        }
        if (m_VertexBuffer != null)
        {
            m_VertexBuffer.Release();
        }
    }
}
