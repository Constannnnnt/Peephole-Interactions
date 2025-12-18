using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//[ExecuteInEditMode]
public class PeepholeWindowManager : MonoBehaviour
{
    [SerializeField]
    private GameObject m_peepholeDevice;

    private MeshFilter m_peepholeFilter;
    private Mesh m_peepholeMesh;
    private ComputeBuffer m_PeepholeVertexBuffer;
    private Vector3[] worldPeepholeVertices;
    private Vector3[] peepholeVertices;
    private object m_Lock = new object();

    [SerializeField]
    private ComputeShader m_intersecCS;
    private List<GameObject> m_targets = new List<GameObject>();
    private List<ComputeBuffer> m_resultBuffer = new List<ComputeBuffer>();
    private List<ComputeBuffer> m_VertexBuffer = new List<ComputeBuffer>();
    private List<Tuple<bool, float>> m_objvisibility = new List<Tuple<bool, float>>();
    private int kernelIndex;
    private bool m_init;

    private InfoLogger m_infoLogger;

    private OneEuroFilter<Vector3> m_rayFilter;
    public float MinCutOff = 1;
    public float Beta = 1;

    private void Awake()
    {
        m_init = false;
    }

    private void OnEnable()
    {
        
    }

    // Start is called before the first frame update
    void Start()
    {
        m_peepholeFilter = GetComponent<MeshFilter>();
        m_peepholeMesh = m_peepholeFilter.mesh;
        peepholeVertices = m_peepholeMesh.vertices;
        kernelIndex = m_intersecCS.FindKernel("CSMain");
        m_infoLogger = GetComponent<InfoLogger>();

        m_rayFilter = new OneEuroFilter<Vector3>(120, MinCutOff, Beta);
    }

    private void UpdatePeepholeVertex()
    {

        if (m_PeepholeVertexBuffer != null)
            m_PeepholeVertexBuffer.Release();

        lock(m_Lock)
        {
            //Debug.Log(peepholeVertices.Length);
            worldPeepholeVertices = System.Array.ConvertAll(peepholeVertices, v => m_peepholeFilter.transform.TransformPoint(v));
            m_PeepholeVertexBuffer = new ComputeBuffer(worldPeepholeVertices.Length, sizeof(float) * 3);
            m_PeepholeVertexBuffer.SetData(worldPeepholeVertices);
            m_intersecCS.SetBuffer(kernelIndex, "_ColliderVertices", m_PeepholeVertexBuffer);
        }
    }

    public void AddObject(GameObject t)
    {
        if (!m_targets.Contains(t))
        {
            m_targets.Add(t);

            MeshFilter meshFilter = t.GetComponent<MeshFilter>();
            Mesh mesh = meshFilter.mesh;
            Vector3[] vertices = mesh.vertices;
            Vector3[] worldObjectVertices = System.Array.ConvertAll(vertices, v => meshFilter.transform.TransformPoint(v));
            MeshRenderer meshRenderer = t.GetComponent<MeshRenderer>();

            m_resultBuffer.Add(new ComputeBuffer(worldObjectVertices.Length, sizeof(float)));
            m_VertexBuffer.Add(new ComputeBuffer(worldObjectVertices.Length, sizeof(float) * 3));
            meshRenderer.material.SetBuffer("_AlphaBuffer", m_resultBuffer.Last());
            m_VertexBuffer.Last().SetData(worldObjectVertices);
            m_objvisibility.Add(new Tuple<bool, float>(false, 0));
        }

    }

    public ComputeBuffer GetResultBufferByIdx(int idx)
    {
        if (m_resultBuffer.Count == 0) {
            return null;
        } else
        {
            return m_resultBuffer[idx];
        }
    }

    public void RemoveObjects()
    {
        foreach (ComputeBuffer cb in m_resultBuffer)
        {
            if (cb != null) cb.Release();
        }

        foreach (ComputeBuffer cb in m_VertexBuffer)
        {
            if (cb != null) cb.Release();
        }

        m_resultBuffer.Clear();
        m_VertexBuffer.Clear();
        m_objvisibility.Clear();

        m_targets.Clear();
        m_init = false;
    }

    public void InitializeMeshes()
    {
        m_init = true;
    }

    public ComputeBuffer GetPeepholeVertexBuffer()
    {
        return m_PeepholeVertexBuffer;
    }

    // Update is called once per frame
    void Update()
    {

        if (m_peepholeDevice && m_peepholeDevice.activeSelf)
        {
            if ((MinCutOff != m_rayFilter.mincutoff || Beta != m_rayFilter.beta) && MinCutOff > 0 && Beta > 0)
            {
                m_rayFilter.UpdateParams(120f, MinCutOff, Beta);
            }

            RaycastHit hit;
            Vector3 filteredForward = m_rayFilter.Filter(m_peepholeDevice.transform.forward);
            //print("Ray forward: " + m_peepholeDevice.transform.forward.ToString("F5") + " " + filteredForward.ToString("F5"));
            var raycast = Physics.Raycast(m_peepholeDevice.transform.position, m_peepholeDevice.transform.forward, out hit, Mathf.Infinity, LayerMask.GetMask("Surface"));

            if (hit.collider != null)
            {
                transform.position = hit.point + new Vector3(0, 0.003f, 0);
            }
        }

        if (!m_init) return;

        if (this.enabled)
        {
            UpdatePeepholeVertex();
        }

        for (int i = 0; i < m_resultBuffer.Count; i++)
        {
            m_intersecCS.SetBuffer(kernelIndex, "_AlphaBuffer", m_resultBuffer[i]);
            m_intersecCS.SetBuffer(kernelIndex, "_ObjectVertices", m_VertexBuffer[i]);

            int threadGroups = Mathf.CeilToInt(m_resultBuffer[i].count / 128.0f);
            m_intersecCS.Dispatch(kernelIndex, threadGroups, 1, 1);

            // Read back the results from the GPU
            float[] intersectionResults = new float[m_resultBuffer[i].count];
            m_resultBuffer[i].GetData(intersectionResults);

            m_objvisibility[i] = CalculateVisiblePixels(intersectionResults, i);
        }

        bool isAnyVisible = false;
        float isAnyVisbilePercent = 0f;
        for (int i = 0; i< m_objvisibility.Count; i++)
        {
            if (m_objvisibility[i].Item1)
            {
                isAnyVisible = true;
                isAnyVisbilePercent = m_objvisibility[i].Item2;
            }
        }

        if (isAnyVisible)
        {
            m_infoLogger.onWindowReveal(isAnyVisbilePercent);
        } else
        {
            m_infoLogger.onWindowHide(isAnyVisbilePercent);
        }
    }

    private Tuple<bool, float> CalculateVisiblePixels(float[] intersectionResults, int trialIdx)
    {

        int count = intersectionResults.Where(x => x > 0.0).Count();

        float visibleVerticesPercent = (float)count / (float)intersectionResults.Length;
        return new Tuple<bool, float>(HandleCollider(visibleVerticesPercent, trialIdx), visibleVerticesPercent);
    }

    private bool HandleCollider(float visiblePercent, int trialIdx)
    {
        TargetSelectable ts = m_targets[trialIdx].GetComponent<TargetSelectable>();
        MeshCollider mc = m_targets[trialIdx].GetComponent<MeshCollider>();

        bool isVisible = false;

        if (visiblePercent < 0.001f)
        {
            if (ts.SelectableStatus == TargetSelectable.SELECTABLESTATUS.SELECTABLE)
            {
                ts.SelectableStatus = TargetSelectable.SELECTABLESTATUS.UNSELECTABLE;
                mc.enabled = false;
            }
        }
        else
        {
            if (ts.SelectableStatus == TargetSelectable.SELECTABLESTATUS.UNSELECTABLE)
            {
                mc.enabled = true;
                ts.SelectableStatus = TargetSelectable.SELECTABLESTATUS.SELECTABLE;
            }
            isVisible = true;
        }

        return isVisible;
    }

    private void OnDisable()
    {

    }

    private void OnDestroy()
    {
        if (m_PeepholeVertexBuffer != null)
        {
            m_PeepholeVertexBuffer.Release();
        }

        foreach (ComputeBuffer cb in m_resultBuffer)
        {
            if (cb!=null) cb.Release();
        }

        foreach (ComputeBuffer cb in m_VertexBuffer)
        {
            if (cb != null) cb.Release();
        }

        m_resultBuffer.Clear();
        m_VertexBuffer.Clear();
    }
}
