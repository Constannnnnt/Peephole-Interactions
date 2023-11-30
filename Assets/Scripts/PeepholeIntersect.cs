using System.Collections;
using System.Collections.Generic;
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
    private MeshFilter m_peepholeFilter;
    private Mesh m_peepholeMesh;
    private ComputeBuffer m_resultBuffer;
    private ComputeBuffer m_VertexBuffer;
    private ComputeBuffer m_PeepholeVertexBuffer;
    private int kernelIndex;

    [SerializeField]
    private GameObject m_peephole_window;

    void Start()
    {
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
        m_peepholeFilter = m_peephole_window.GetComponent<MeshFilter>();
        m_peepholeMesh = m_peepholeFilter.mesh;
        Vector3[] peepholeVertices = m_peepholeMesh.vertices;
        Vector3[] worldPeepholeVertices = System.Array.ConvertAll(peepholeVertices, v => m_peepholeFilter.transform.TransformPoint(v));
        m_PeepholeVertexBuffer = new ComputeBuffer(worldPeepholeVertices.Length, sizeof(float) * 3);
        m_PeepholeVertexBuffer.SetData(worldPeepholeVertices);
        m_intersecCS.SetBuffer(kernelIndex, "_ColliderVertices", m_PeepholeVertexBuffer);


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

    private void UpdatePeepholeVertex()
    {
        m_peepholeFilter = m_peephole_window.GetComponent<MeshFilter>();
        m_peepholeMesh = m_peepholeFilter.mesh;
        Vector3[] peepholeVertices = m_peepholeMesh.vertices;

        if (m_PeepholeVertexBuffer != null)
            m_PeepholeVertexBuffer.Release();

        Vector3[] worldPeepholeVertices = System.Array.ConvertAll(peepholeVertices, v => m_peepholeFilter.transform.TransformPoint(v));
        m_PeepholeVertexBuffer = new ComputeBuffer(worldPeepholeVertices.Length, sizeof(float) * 3);
        m_PeepholeVertexBuffer.SetData(worldPeepholeVertices);
        m_intersecCS.SetBuffer(kernelIndex, "_ColliderVertices", m_PeepholeVertexBuffer);
    }

    void Update()
    {
        UpdatePeepholeVertex();

        // Dispatch the compute shader
        int threadGroups = Mathf.CeilToInt(m_resultBuffer.count / 128.0f);
        m_intersecCS.Dispatch(kernelIndex, threadGroups, 1, 1);

        // Read back the results from the GPU
        //float[] intersectionResults = new float[m_resultBuffer.count];
        //m_resultBuffer.GetData(intersectionResults);

        //GetComponent<MeshRenderer>().material.SetBuffer("_AlphaBuffer", m_resultBuffer);

        //UpdateMaterialColors(intersectionResults);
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
        if (m_PeepholeVertexBuffer != null)
        {
            m_PeepholeVertexBuffer.Release();
        }
    }
}
