using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

public class PeepholeReveal : MonoBehaviour
{
    private string DEBUGNAME;
    [SerializeField] private Light m_spotLight;
    [SerializeField] private Material m_peephole_mat;

    private float[] m_alphaValues;
    private Mesh m_mesh;
    private bool is_selectable;
    private MeshCollider m_collider;
    private Vector3[] m_vertexPositions;
    private Vector2[] m_uv;

    public Material PeepholeMat { get { return m_peephole_mat; } set { m_peephole_mat = value; } }
    public Light SpotLight { get { return m_spotLight; } set { m_spotLight = value; } }

    private void Awake()
    {
        DEBUGNAME = gameObject.name;
    }

    private void Start()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        m_mesh = meshFilter.mesh;
        m_collider = GetComponent<MeshCollider>();

        // Create a ComputeBuffer for storing alpha values
        m_alphaValues = new float[m_mesh.vertexCount];
        is_selectable = false;

        // Initialize UV and vertex positions
        m_uv = m_mesh.uv;
        m_vertexPositions = new Vector3[m_mesh.vertexCount];
        for (int i = 0; i < m_mesh.vertexCount; i++)
        {
            m_vertexPositions[i] = transform.TransformPoint(m_mesh.vertices[i]);
        }
    }

    private void Update()
    {
        if (m_spotLight != null && m_peephole_mat != null)
        {
            UpdateRevealByLight();
            CalculateVisiblePixels();
        }
    }

    private void UpdateRevealByLight()
    {
        
        m_peephole_mat.SetVector("_LightPosition", m_spotLight.transform.position);
        m_peephole_mat.SetVector("_LightDirection", -m_spotLight.transform.forward);
        m_peephole_mat.SetFloat("_LightAngle", m_spotLight.spotAngle);
    }

    private void CalculateVisiblePixels()
    {
        int count = 0;

        for (int i = 0; i < m_mesh.vertexCount; i++)
        {
            float alpha = CalculateVertexAlpha(m_vertexPositions[i], i);
            m_alphaValues[i] = alpha;

            if (alpha > 0)
            {
                count++;
            }
        }

        float visibleVerticesPercent = (float)count / (float)m_mesh.vertexCount;
        HandleCollider(visibleVerticesPercent);
    }

    private float CalculateVertexAlpha(Vector3 vertexPosition, int i)
    {
        Vector3 worldPos = vertexPosition;
        Vector2 uv = m_uv[i];
        Vector3 lightDirection = -m_spotLight.transform.forward;
        Vector3 lightPosition = m_spotLight.transform.position;

        Vector3 Dir = Vector3.Normalize(lightPosition - worldPos);
        float Scale = Vector3.Dot(Dir, lightDirection);
        float Strength = Scale - Mathf.Cos(m_spotLight.spotAngle * Mathf.Deg2Rad * 0.5f);
        Strength = Mathf.Clamp01(Strength * m_peephole_mat.GetFloat("_StrengthScalor"));

        Color RC = m_peephole_mat.GetColor("_Color") * ((Texture2D)m_peephole_mat.GetTexture("_MainTex")).GetPixelBilinear(uv.x, uv.y);
        float alpha = Strength * RC.a;

        return alpha;
    }

    private void HandleCollider(float percent)
    {
        if (percent < 0.0001)
        {
            if (is_selectable)
            {
                is_selectable = false;
                m_collider.enabled = false;
            }
        }
        else
        {
            if (!is_selectable)
            {
                m_collider.enabled = true;
                is_selectable = true;
            }
        }
    }
}