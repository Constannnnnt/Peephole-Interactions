using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using OculusSampleFramework;
using System.IO;
using System.Collections;
using System;
using Oculus.Interaction;
using UnityEngine.Events;
using Oculus.Platform.Models;
using Oculus.Interaction.Input;
using MathNet.Numerics.LinearAlgebra;
using Newtonsoft.Json;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;

public class StudyManager : Singleton<StudyManager>
{

    private int m_ParticipantID = 99;
    public int PartiticpantID { get { return m_ParticipantID; } set { m_ParticipantID = value;  } }

    private Handedness m_Handedness = Handedness.None;
    public Handedness ParticipantHandedness { get { return m_Handedness; } set { m_Handedness = value; } }

    private Configs.STUDYTYPE m_StudyType = Configs.STUDYTYPE.CONSTRAINED;
    public Configs.STUDYTYPE StudyType { get { return m_StudyType; } set { m_StudyType = value; } }

    double[,] matrixValues = {
            { 1.06426, 0.157772, -0.0507843, -0.198143 },
            { -0.034808, 0.94814, 0.0172857, -0.365831 },
            { 0.0970718, 0.0699611, 0.830223, 0.970496 },
            { 0, 0, 0, 1 }
        };

    private Matrix<double> m_transformationMatrix;
    private Matrix<double> m_touchMatrix;
    private double m_touchScale;

    public Matrix<double> TransformationMatrix { get { return m_transformationMatrix; } }
    public Matrix<double> TouchMatrix { get { return m_touchMatrix; } }
    public double TouchScale { get { return m_touchScale; } }

    public float m_TouchThicknessMean;
    public float m_TouchThicknessStd;

    [SerializeField]
    private TextMeshPro _timer;

    [SerializeField]
    private GameObject m_DemographicsUI;

    [SerializeField]
    private GameObject m_InstructionUI;

    [SerializeField]
    private GameObject m_TaskUI;

    [SerializeField]
    private GameObject m_CalibrationUI;

    [SerializeField]
    private TextMeshProUGUI m_TaskText;
    [SerializeField]
    private TextMeshProUGUI m_BlocksText;
    [SerializeField]
    private TextMeshProUGUI m_TrialsText;

    [SerializeField]
    private GameObject _UIHelper;

    [SerializeField]
    private TextMeshPro _selectionErr;

    [SerializeField]
    private TextMeshPro _taskErr;

    [SerializeField]
    private GameObject m_breakNotification;

    //[SerializeField]
    //private TextMeshPro _breakUI;
    [SerializeField]
    private GameObject m_targetIndicator;

    [SerializeField]
    private GameObject m_target;

    [SerializeField]
    private Material m_NextSelectableMat;

    [SerializeField]
    private InputManager m_InputManager;

    [SerializeField]
    private GameObject m_OVRCam;

    [SerializeField]
    private GameObject m_CoupledDesc;

    [SerializeField]
    private GameObject m_DecoupledDesc;

    [SerializeField]
    private GameObject m_BreakDesc;
    [SerializeField]
    private GameObject m_PostBreakDesc;

    [SerializeField]
    private Button m_NextBlockButton;

    private bool isPastExperiemtnLoaded = false;

    // Experiment Control
    //private int m_widthIdx = 0;
    //private int m_widthNum = 0;
    //private int m_amplituteIdx = 0;
    //private int m_amplituteNum = 0;
    private int m_awIdx = 0;
    private int m_awNum = 0;
    private int m_blockIdx = 0;
    private int m_blockNum = 0;
    private int m_trialIdx = 0;
    private int m_trialNum = 0;

    // Tasks
    public Configs.MANIPULATION m_Manipulation = Configs.MANIPULATION.SCROLL;
    public Configs.SELECTION m_Selection = Configs.SELECTION.COUPLED;
    private int m_TaskCounter;
    private List<Configs.EXPTASK2> m_Tasks = new List<Configs.EXPTASK2>();
    private Configs.EXPTASK2 m_Task;
    public Configs.MANIPULATION currentManipulation => m_Manipulation;
    public Configs.SELECTION currentSelection => m_Selection;

    // Targets
    [SerializeField]
    private GameObject m_Peephole_Device;
    [SerializeField]
    private GameObject m_Peephole_Window;

    private Vector3 m_anchorcenter;
    public Vector3 AnchorCenter { get { return m_anchorcenter; } }

    private List<GameObject> m_targets;
    private bool isBlockFinished = false;
    private bool loadStatus = false;
    private bool loadStudyData = false;
    private bool isExperimentStarted = false;
    public bool ExperimentStarted { get { return isExperimentStarted; } set { isExperimentStarted = value; } }

    private List<GameObject> m_errorTrials;
    private int m_errorCounter = 0;
    private bool m_ishandlingErrorTrials = false;

    private static System.Random rng = new System.Random();

    // Experiments Data
    private int[] m_pastExperimentData;

    public GameObject m_currentTrial = null;

    public int[] m_selectionErrBlock;
    //public int[] _taskErrBlock = new int[Configs.NUM_TOTAL_Trials];

    [SerializeField]
    private TouchTracker m_touchTracker;

    TargetData data;
    private Transform[] targets;
    private int NumOfTargets = 5;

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

    private void Awake()
    {
        m_blockNum = Configs.NUM_BLOCKS;
        //m_widthNum = Configs.WIDTHs.Length;
        //m_amplituteNum = Configs.AMPLITUDEs.Length;
        m_awNum = Configs.SORTED_AWs.Count;
        m_trialNum = Configs.NUM_TRIALS;
        m_TaskCounter = 0;
        m_pastExperimentData = new int[6];

        Configs.TaskBalance.TryGetValue(m_ParticipantID % 2, out m_Tasks);
        // _currentTask = Configs.TASK.THROWING;
        m_targets = new List<GameObject>();
        m_errorTrials = new List<GameObject>();
        m_selectionErrBlock = Enumerable.Repeat(0, Configs.NUM_TOTAL_TRIALS).ToArray();

        //m_widths = new List<float[]>();
        //m_amplitudes = new List<float[]>();

        m_transformationMatrix = Matrix<double>.Build.DenseOfArray(matrixValues);
        m_touchMatrix = Matrix<double>.Build.DenseOfArray(matrixValues);
    }

    private void OnApplicationQuit()
    {
        SaveStatus();
    }

    private void OnApplicationPause()
    {
#if UNITY_EDITOR
#else
        //SaveStatus();
#endif
    }

    private IEnumerator waitforCameraReady()
    {
        yield return new WaitUntil(() => GameObject.Find("CenterEyeAnchor").transform.position != Vector3.zero);

        if (GameObject.Find("CenterEyeAnchor"))
        {
            Configs.ANCHOR_POS = GameObject.Find("CenterEyeAnchor").transform.position
                        + Configs.ANCHOR_FORWARD * GameObject.Find("CenterEyeAnchor").transform.forward
                        - Configs.ANCHOR_DOWN * GameObject.Find("CenterEyeAnchor").transform.up;
        }

        // hide the information indicator
        //if (!_demographicsCanvas.gameObject.activeSelf) _demographicsCanvas.gameObject.SetActive(true);
        //_demographicsCanvas.gameObject.transform.position = Configs.ANCHOR_POS;
    }

    // Start is called before the first frame update
    void Start()
    {

        StartCoroutine(waitforCameraReady());

        //Configs.PrintArray<float>(Configs.IDs.ToArray(), "IDs:");

        if (!m_DemographicsUI.activeSelf) m_DemographicsUI.SetActive(true);
        if (m_TaskUI.activeSelf) m_TaskUI.SetActive(false);
        if (m_InstructionUI.activeSelf) m_InstructionUI.SetActive(false);
        if (m_CalibrationUI.activeSelf) m_CalibrationUI.SetActive(false);
        if (m_breakNotification.activeSelf) m_breakNotification.SetActive(false);
        if (m_targetIndicator.activeSelf) m_targetIndicator.SetActive(false);

        //if (_breakUI.gameObject.activeSelf) _breakUI.gameObject.SetActive(false);
        //if (_instructionUI.gameObject.activeSelf) _instructionUI.gameObject.SetActive(false);
        //if (_taskCanvas.gameObject.activeSelf) _taskCanvas.gameObject.SetActive(false);
        ////if (_pidText.gameObject.activeSelf) _pidText.gameObject.SetActive(false);
        //if (_taskText.gameObject.activeSelf) _taskText.gameObject.SetActive(false);
        //if (_blockText.gameObject.activeSelf) _blockText.gameObject.SetActive(false);
        //if (_trialText.gameObject.activeSelf) _trialText.gameObject.SetActive(false);
        ////if (_selectionErr.gameObject.activeSelf) _selectionErr.gameObject.SetActive(false);
        ////if (_taskErr.gameObject.activeSelf) _taskErr.gameObject.SetActive(false);
        //if (_timer.gameObject.activeSelf) _timer.gameObject.SetActive(false);
        //if (_taskDescription.gameObject.activeSelf) _taskDescription.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update() { 

    }

    private void InitializePeepholeDevice()
    {


        m_Peephole_Device.transform.position = m_OVRCam.transform.position +
            Vector3.forward * 0.4f;

        //m_Peephole_Window.transform.localScale *= 

    }

    public void UpdateTransformationMatrix(Matrix<double> m)
    {
        if (m != null)
        {
            m_transformationMatrix = m.Clone();
        }
    }

    public void UpdateTouchTransformationMatrix(List<double> V)
    {
        if (V != null)
        {
            m_touchMatrix = Matrix<double>.Build.DenseOfArray(new double[,] 
                            { { V[0], V[1], V[2] },
                              { V[3], V[4], V[5] },
                              { V[6], V[7], V[8] } 
                            });
        }
    }

    public void UpdateTouchScale(double s)
    {
        m_touchScale = s;
    }

    public void UpdateAnchorCenter (Vector3 position)
    {
        m_anchorcenter = position;
    }

    private void DestroAllTargets()
    {
        m_Peephole_Window.GetComponent<PeepholeWindowManager>().RemoveObjects();

        GameObject[] targets = GameObject.FindGameObjectsWithTag("TARGETS");

        foreach (GameObject t in targets)
        {
            GameObject.Destroy(t);
        }

        m_targets.Clear();

        //Destroy(m_Anchor);

        //m_Anchor = null;
    }

    private Vector3[] GenerateTargetsLocations2DFitts(float amplitude)
    {

        Vector3[] locs = new Vector3[Configs.NUM_TRIALS];
        float d = amplitude / (2 * Mathf.Sin(Mathf.Deg2Rad * (180f / Configs.NUM_TRIALS * ((Configs.NUM_TRIALS - 1) / 2))));
        for (int i = 0; i < Configs.NUM_TRIALS; i++)
        {
            float angle = (360.0f / (float)Configs.NUM_TRIALS) * i; // calculate the offset
            Vector3 offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * d;
            locs[i] = m_Peephole_Window.transform.position + offset;
        }

        return locs;
    }

    public void onLoadTargets()
    {
        // Load the scene data
        targets = new Transform[NumOfTargets];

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
                m_blockIdx = 0;
                m_awIdx = 0;
                m_trialIdx = 0;
                //LoadTargetsBasedOnBlockID(m_blockIdx, Configs.IDs[m_idIdx]);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error: {ex.Message}");
            }
        }
    }

    private void SpawnTargets(List<float> positions, int idx, float w, float a, float b)
    {
        GameObject target = Instantiate(m_target);
        //target.GetComponent<PeepholeIntersect>().PeepholeWindow = m_Peephole_Window;
        if (target.TryGetComponent<TargetSelectable>(out var ts))
        {
            //ts.TargetType = Configs.TARGETTYPE.NONPK;
            ts.SelectableStatus = TargetSelectable.SELECTABLESTATUS.UNSELECTABLE;
            ts.SelectStatus = TargetSelectable.SELECTSTATUS.UNSELECTED;
            ts.TrialIndex = idx;
            ts.PWM = m_Peephole_Window.GetComponent<PeepholeWindowManager>();
        }
        target.tag = "TARGETS";


        target.transform.position = m_anchorcenter + new Vector3(positions[0], 0, positions[1]);
        target.transform.localScale = Vector3.one * w;
        //target.transform.SetParent(m_Anchor.transform);
        //target.transform.localScale = Vector3.one * shuffleWidth[w];
        //target.transform.localPosition = locations[shuffleOrder[t]];
        target.name = "Block_" + b.ToString() +
            "_Amplitude_" + (a * 100).ToString().Replace(",", ".") +
            "_Width_" + w.ToString().Replace(",", ".") +
            "_Trial_" + idx.ToString();

        m_targets.Add(target);
        //target.SetActive(false);
    }

    void LoadTargetsBasedOnBlockAW(int block, Tuple<float, float> aw)
    {
        foreach (var b in data.Block)
        {
            if (b.Index == block)
            {
                BlockInfoDetails blockinfos = b.BlockInfo;
                float amplitude = blockinfos.Amplitude;
                float width = blockinfos.Width;

                if (Mathf.Abs(aw.Item1 - amplitude) < 0.00001 && Mathf.Abs(aw.Item2 - width) < 0.00001)
                {
                    for (int i = 0; i < blockinfos.Positions.Count; i++)
                    {

                        List<float> position = blockinfos.Positions[i];

                        SpawnTargets(position, i, width, amplitude, block);
                    }
                }
                

                //m_targets[0].SetActive(true);
                //targets[0].gameObject.SetActive(true);
                //currentIndex = 0;
                //currentTarget = targets[currentIndex].gameObject;
                //HighlightTarget(currentTarget);
            }
            // Access other properties as needed 
        }
    }

    public void UpdateErrorTrialsinBlock()
    {
        int currentTrialIdx = (m_awIdx * Configs.NUM_TRIALS + m_trialIdx);
        m_selectionErrBlock[currentTrialIdx] += 1;
    }

    // Generate all targets at the beginning, and reveal them based on the trail number
    //private void PreSpawnTargets()
    //{

    //    for (int b = 0; b < m_blockNum; b++)
    //    {
    //        SortedDictionary<float, Tuple<float, float>> SortedIDs = Configs.SORTED_IDs;

    //        List<List<GameObject>> _ptb = new List<List<GameObject>>();

    //        foreach (KeyValuePair<float, Tuple<float, float>> ID in SortedIDs)
    //        {
    //            float id = ID.Key;
    //            float a = ID.Value.Item1;
    //            float w = ID.Value.Item2;

    //            List<GameObject> _ptid = new List<GameObject>();

    //            Vector3[] locations = GenerateTargetsLocations2DFitts(a);

    //            for (int t = 0; t < m_trialNum; t++)
    //            {
    //                GameObject target = Instantiate(m_target);
    //                target.GetComponent<PeepholeIntersect>().PeepholeWindow = m_Peephole_Window;
    //                if (target.TryGetComponent<TargetSelectable>(out var ts))
    //                {
    //                    //ts.TargetType = Configs.TARGETTYPE.NONPK;
    //                    ts.SelectableStatus = TargetSelectable.SELECTABLESTATUS.UNSELECTABLE;
    //                    ts.SelectStatus = TargetSelectable.SELECTSTATUS.UNSELECTED;
    //                    ts.TrialIndex = t;
    //                    ts.PWM = m_Peephole_Window.GetComponent<PeepholeWindowManager>();
    //                }
    //                target.tag = "TARGETS";
               

    //                target.transform.position = locations[t];
    //                target.transform.localScale = Vector3.one * w;
    //                //target.transform.SetParent(m_Anchor.transform);
    //                //target.transform.localScale = Vector3.one * shuffleWidth[w];
    //                //target.transform.localPosition = locations[shuffleOrder[t]];
    //                target.name = "Block_" + b.ToString() +
    //                    "_Trial_" + t.ToString() +
    //                    "_Amplitude_" + (a * 100).ToString().Replace(",", ".") +
    //                    "_Width_" + w.ToString().Replace(",", ".");
    //                // target.SetActive(false);
    //                _ptid.Add(target);
    //            }

    //            for (int i = 0; i < m_trialNum; i++)
    //            {
    //                for (int j = 0; j < m_trialNum; j++)
    //                {
    //                    if (Mathf.Abs(Vector3.Distance(_ptid[i].transform.position, _ptid[j].transform.position) - a) <= 0.00001f)
    //                    {
    //                        if (_ptid[i].TryGetComponent<TargetSelectable>(out var tselect))
    //                        {
    //                            tselect.AddNeighbors(_ptid[j]);
    //                        }
    //                    }
    //                }
    //            }

    //            foreach (GameObject target in _ptid)
    //            {
    //                target.SetActive(false);
    //            }
    //            _ptb.Add(_ptid);
    //        }

    //        //m_targets.Add(_ptb);
    //    }

    //}

    //public void LogMissPassError(string type)
    //{
    //    if (!_targets[blockIdx][amplituteIdx][widthIdx][trialIdx].activeInHierarchy)
    //        return;
    //    string[] input = new string[] { Time.time.ToString().Replace(",","."),
    //                    _targets[blockIdx][amplituteIdx][widthIdx][trialIdx].name, "None",
    //                    _currentTask.ToString(), "PrimaryTarget",
    //                    _targets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.position.ToString("F6").Replace(',', ';'),
    //                    _targets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.rotation.eulerAngles.ToString("F6").Replace(',', ';'),
    //                    //Vector3.zero.ToString("F6").Replace(',', ';'), Vector3.zero.ToString("F6").Replace(',', ';'),
    //                    //Vector3.zero.ToString("F6").Replace(',', ';'), Vector3.zero.ToString("F6").Replace(',', ';'),
    //                    "False", type, "None", "Seq"};
    //    if (!IsPrimarySelect)
    //    {
    //        // input[14] = "Init";
    //        input[10] = "Init";
    //        countSelectionErrorTrials();
    //        Logger._instance.LogSelection(input);
    //    }
    //    else
    //    {

    //        if (_currentTask != Configs.TASK.TARGETING)
    //        {
    //            input = new string[] { Time.time.ToString().Replace(",","."),
    //            _targets[blockIdx][amplituteIdx][widthIdx][trialIdx].name, "None",
    //            _currentTask.ToString(), "DualTarget",
    //            _secondaryTargets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.position.ToString("F6").Replace(',', ';'),
    //            _secondaryTargets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.rotation.eulerAngles.ToString("F6").Replace(',', ';'),
    //            //Vector3.zero.ToString("F6").Replace(',', ';'), Vector3.zero.ToString("F6").Replace(',', ';'),
    //            //Vector3.zero.ToString("F6").Replace(',', ';'), Vector3.zero.ToString("F6").Replace(',', ';'),
    //                    "False", type, "None", "Seq"};
    //            Logger._instance.LogSelection(input);
    //        }
    //        else
    //        {
    //            Logger._instance.LogSelection(input);
    //        }
    //    }
    //}

    public void OnTrialUpdate(TargetSelectable ts)
    {
        //m_selectionErrBlock.Add(0);

        if (m_TaskCounter == Configs.NUM_TASKs)
        {
#if UNITY_EDITOR
            // Application.Quit() does not work in the editor so
            // UnityEditor.EditorApplication.isPlaying need to be set to false to end the game
            UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
        }
        else
        {

            //logger.WriteLine("TRI,Time:" + input[0] + ",Task:" + input[1] + ",Block:" + input[2] +
            //",Amplitude:" + input[3] + ",Width:" + input[4] + ",TrialNum:" + input[5] +
            //",PrimaryPosition:" + input[6] + ",PrimaryRotation:" + input[7] +
            //",DualPosition:" + input[8] + ",DualRotation:" + input[9]);

            if (!m_ishandlingErrorTrials)
            {
                //input = new string[] {
                //    Time.time.ToString().Replace(",","."), m_Manipulation.ToString(), condition[1], condition[5], condition[7], condition[9], condition[3],
                //    m_targets[m_blockIdx][m_amplituteIdx][m_widthIdx][m_trialIdx].transform.position.ToString("F6").Replace(',', ';'),
                //    m_targets[m_blockIdx][m_amplituteIdx][m_widthIdx][m_trialIdx].transform.rotation.eulerAngles.ToString("F6").Replace(',', ';'),
                //    Vector3.zero.ToString("F6").Replace(',', ';'), Vector3.zero.ToString("F6").Replace(',', ';'), "Primary"
                //};

                if (ts.SelectableStatus == TargetSelectable.SELECTABLESTATUS.SELECTABLE &&
                    ts.SelectStatus == TargetSelectable.SELECTSTATUS.BEFORE_SELECTED)
                {
                    ts.SelectStatus = TargetSelectable.SELECTSTATUS.JUST_SELECTED;
                    OnTrialFinish();
                }

                //if (ts.TargetType == Configs.TARGETTYPE.PK && !ts.Selected && m_currentTrial == null)
                //{
                //    ts.Selected = true;
                //    ts.TrialStage = Configs.TRIALSTAGE.KNOWN2INITIAL;
                //    m_targets[m_blockIdx][m_amplituteIdx][m_widthIdx][m_trialIdx].SetActive(true);
                //    m_currentTrial = m_targets[m_blockIdx][m_amplituteIdx][m_widthIdx][m_trialIdx];
                //} else if (ts.TargetType == Configs.TARGETTYPE.PK && ts.Selected && m_currentTrial != null && m_currentTrial.GetComponent<TargetSelectable>().Selected)
                //{
                //    // did not handle errors now, need to handle it later
                //    ts.Selected = false;
                //    ts.TrialStage = Configs.TRIALSTAGE.INITIAL2UNKNOWN;
                //    m_currentTrial = null;
                //    OnTrialFinish();
                //}
                //else if (ts.TargetType == Configs.TARGETTYPE.NONPK && m_Anchor.GetComponent<TargetSelectable>().Selected && !ts.Selected)
                //{
                //    ts.Selected = true;
                //    m_Anchor.GetComponent<TargetSelectable>().TrialStage = Configs.TRIALSTAGE.KNOWN2INITIAL;
                //    //m_targets[m_blockIdx][m_amplituteIdx][m_widthIdx][m_trialIdx].SetActive(false);
                //    //m_currentTrial = m_Anchor;
                //}


            }
            else
            {
                //condition = m_errorTrials[m_errorCounter].name.Split('_');
                //input = new string[] {
                //    Time.time.ToString().Replace(",","."), m_Manipulation.ToString(), condition[1], condition[5], condition[7], condition[9], condition[3],
                //    m_errorTrials[m_errorCounter].transform.position.ToString("F6").Replace(',', ';'),
                //    m_errorTrials[m_errorCounter].transform.rotation.eulerAngles.ToString("F6").Replace(',', ';'),
                //    Vector3.zero.ToString("F6").Replace(',', ';'), Vector3.zero.ToString("F6").Replace(',', ';'), "Primary"
                //};
                //m_errorTrials[m_errorCounter].SetActive(true);
                //m_currentTrial = m_errorTrials[m_errorCounter];
            }

            //Logger._instance.LogTrial(input);
            //if (m_currentManipulation != Configs.TASK.TARGETING)
            //{
            //    if (!ishandlingErrorTrials)
            //    {
            //        _secondaryTargets[blockIdx][amplituteIdx][widthIdx][trialIdx].SetActive(true);
            //        condition = _secondaryTargets[blockIdx][amplituteIdx][widthIdx][trialIdx].name.Split('_');
            //        input[5] = condition[9];
            //        input[9] = _secondaryTargets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.position.ToString("F6").Replace(',', ';');
            //        input[10] = _secondaryTargets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.rotation.eulerAngles.ToString("F6").Replace(',', ';');
            //        input[11] = "Dual";
            //    }
            //    else
            //    {
            //        _errorDualTrials[errorCounter].SetActive(true);
            //        condition = _errorDualTrials[errorCounter].name.Split('_');
            //        input[5] = condition[9];
            //        input[9] = _errorDualTrials[errorCounter].transform.position.ToString("F6").Replace(',', ';');
            //        input[10] = _errorDualTrials[errorCounter].transform.rotation.eulerAngles.ToString("F6").Replace(',', ';');
            //        input[11] = "Dual";
            //    }

            //    Logger._instance.LogTrial(input);
            //}
        }
        //dummy_target.SetActive(false);

        // Save the status when pressing the start target
        //SaveStatus();

        //Timer._instance.StartTimer();
        //Timer._instance.StartCoroutine(Timer._instance.CountdownTimer());

    }

    //public void countSelectionErrorTrials()
    //{
    //    print("Selection Error at Index " + amplituteIdx + " " + widthIdx + " " + trialIdx);
    //    if (_selectionErrBlock[_selectionErrBlock.Count - 1] == 0)
    //    {
    //        if (!ishandlingErrorTrials)
    //        {
    //            _errorTrials.Add(_targets[blockIdx][amplituteIdx][widthIdx][trialIdx]);
    //            if (_currentTask != Configs.TASK.TARGETING)

    //            {
    //                _errorDualTrials.Add(_secondaryTargets[blockIdx][amplituteIdx][widthIdx][trialIdx]);
    //            }
    //        }
    //        else
    //        {
    //            _errorTrials.Add(_errorTrials[errorCounter]);
    //            if (_currentTask != Configs.TASK.TARGETING)
    //            {
    //                _errorDualTrials.Add(_errorDualTrials[errorCounter]);
    //            }
    //        }
    //        _selectionErrBlock[_selectionErrBlock.Count - 1] += 1;
    //    }
    //    else
    //    {
    //        _selectionErrBlock[_selectionErrBlock.Count - 1] += 1;
    //    }
    //}

    //public void countTaskErrorTrials() 
    //{
    //    print("Task Error at Index " + amplituteIdx * 12 + widthIdx * 6 + trialIdx);
    //    _taskErrBlock[amplituteIdx * 12 + widthIdx * 6 + trialIdx] = 1;
    //}

    private void onNextBlock()
    {
        Dictionary<string, string> blockdata = new Dictionary<string, string>();
        blockdata["type"] = "start";
        blockdata["value"] = (m_blockIdx + 1).ToString();
        string dataJson = JsonConvert.SerializeObject(blockdata);
        string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
        Logger._instance.LogBlock(input);
        isBlockFinished = false;

        StartTrials();

        isExperimentStarted = true;

        m_BreakDesc.SetActive(false);
        m_PostBreakDesc.SetActive(false);
        m_NextBlockButton.gameObject.SetActive(false);
        InputManager._instance.SetOriginalRayInteractors(false);
        m_breakNotification.SetActive(false);

    }

    private IEnumerator TakeBreaks(float seconds)
    {
        if (seconds > 1f)
        {
            isExperimentStarted = false;
            m_breakNotification.SetActive(true);
            //_breakUI.gameObject.SetActive(true);
            float errorRate = ((float)m_selectionErrBlock.Count(n => n != 0) / m_selectionErrBlock.Length) * 100f;
            if (!m_BreakDesc.activeSelf) m_BreakDesc.SetActive(true);
            float timeRemaining = Configs.TIME_BLOCK;
            while (timeRemaining > 0)
            {
                m_BreakDesc.GetComponent<TextMeshProUGUI>().text = 
                    "You finish a block with an error rate " + errorRate.ToString("F2") + "%. Please take a 5-seconds break. End in " + timeRemaining.ToString("F1") + "s";
                yield return new WaitForSeconds(1f);

                timeRemaining--;
            }
        }

        // yield return new WaitForSeconds(seconds);

        m_BlocksText.text = (Configs.NUM_BLOCKS - (m_blockIdx)).ToString();

        if (!m_ishandlingErrorTrials)
        {
            m_TrialsText.text = (Configs.NUM_TOTAL_TRIALS - (m_awIdx * Configs.NUM_TRIALS + m_trialIdx)).ToString();
        }
        else
        {
            m_TrialsText.text = (m_errorTrials.Count - m_errorCounter).ToString();
        }


        if (seconds > 1f && seconds < 10f)
        {
            //m_BreakDesc.SetActive(false);
            m_PostBreakDesc.SetActive(true);
            InputManager._instance.SetOriginalRayInteractors(true);
            if (!m_NextBlockButton.gameObject.activeSelf) m_NextBlockButton.gameObject.SetActive(true);
            m_NextBlockButton.onClick.AddListener(onNextBlock);
            isBlockFinished = false;
            m_ishandlingErrorTrials = false;
            m_errorTrials.Clear();
            m_selectionErrBlock = Enumerable.Repeat(0, Configs.NUM_TOTAL_TRIALS).ToArray();
            m_errorCounter = 0;
        } else if (seconds > 10f)
        {
            m_PostBreakDesc.SetActive(true);
            isBlockFinished = false;
            m_ishandlingErrorTrials = false;
            m_errorTrials.Clear();
            m_selectionErrBlock = Enumerable.Repeat(0, Configs.NUM_TOTAL_TRIALS).ToArray();
            m_errorCounter = 0;
            m_TaskUI.GetComponent<TaskHandler>().ShowNextTask();
        }

        //_selectionErr.text = "SelectionErr: " + (((float)_selectionErrBlock.Count(n => n == 1) / Configs.NUM_TOTAL_Trials) * 100f).ToString("F1") + "%";
        // _taskErr.text = "TaskErr: " + (((float)_taskErrBlock.Count(n => n == 1) / Configs.NUM_TOTAL_Trials) * 100f).ToString("F1") + "%";
    }

    private string GetStatusFilePath()
    {
        string folder_name = Path.DirectorySeparatorChar + "Logs" + Path.DirectorySeparatorChar + "participant_" + m_ParticipantID.ToString();
        string folder_path = (System.IO.Directory.GetCurrentDirectory() + folder_name + Path.DirectorySeparatorChar);
        string file_path = string.Concat(folder_path, "status.txt");
        return file_path;
    }

    private string GetStudyDataFilePath()
    {
        string folder_name = Path.DirectorySeparatorChar + "Logs" + Path.DirectorySeparatorChar + "participant_" + m_ParticipantID.ToString();
        string folder_path = (System.IO.Directory.GetCurrentDirectory() + folder_name + Path.DirectorySeparatorChar);
        string file_path = string.Concat(folder_path, "studyData.txt");
        return file_path;
    }

    private void CheckPastExperimentData()
    {
        string statusPath = GetStatusFilePath();

        //if (File.Exists(studyDataPath))
        //{

        //    StreamReader reader = new StreamReader(studyDataPath);
        //    string line;
        //    List<string> studyData = new List<string>();
        //    while ((line = reader.ReadLine()) != null)
        //    {
        //        System.Console.WriteLine(line);
        //        studyData.Add(line);
        //    }

        //    // Load Amplitude Data
        //    //string[] amplitude = studyData[0].Split(new[] { " " }, System.StringSplitOptions.RemoveEmptyEntries);
        //    //loadedAmplitude = new float[] { float.Parse(amplitude[0]), float.Parse(amplitude[1]), float.Parse(amplitude[2]) };

        //    // Load Width Data
        //    //string[] width = studyData[1].Split(new[] { " " }, System.StringSplitOptions.RemoveEmptyEntries);
        //    //loadedWidth = new float[] { float.Parse(width[0]), float.Parse(width[1]) };

        //    //// Load Direction Data
        //    //string[] primaryDir = studyData[2].Split(new[] { " " }, System.StringSplitOptions.RemoveEmptyEntries);
        //    //loadedDirPrimary = new Vector3[6];
        //    //for (int i = 0; i < primaryDir.Length; i++)
        //    //{
        //    //    string[] val = primaryDir[i].Replace("(", string.Empty).Replace(")", string.Empty).Split(',');
        //    //    loadedDirPrimary[i] = new Vector3(float.Parse(val[0]), float.Parse(val[1]), float.Parse(val[2]));
        //    //}


        //    //string[] secondaryDir = studyData[3].Split(new[] { " " }, System.StringSplitOptions.RemoveEmptyEntries);
        //    //loadedDirSecondary = new Vector3[6];
        //    //for (int i = 0; i < secondaryDir.Length; i++)
        //    //{
        //    //    string[] val = secondaryDir[i].Replace("(", string.Empty).Replace(")", string.Empty).Split(',');
        //    //    loadedDirSecondary[i] = new Vector3(float.Parse(val[0]), float.Parse(val[1]), float.Parse(val[2]));
        //    //}

        //    loadStudyData = true;
        //    reader.Close();
        //}


        if (File.Exists(statusPath))
        {

            StreamReader reader = new StreamReader(statusPath);
            string status = reader.ReadLine();
            string[] splittedStatus = status.Split(new[] { " " }, System.StringSplitOptions.RemoveEmptyEntries);

            // selection Counter
            m_pastExperimentData[0] = int.Parse(splittedStatus[1]);
            // Block Counter
            m_pastExperimentData[1] = int.Parse(splittedStatus[2]);
            // amplitude-width Counter
            m_pastExperimentData[2] = int.Parse(splittedStatus[3]);
            // Trial Counter
            m_pastExperimentData[3] = int.Parse(splittedStatus[4]);
            //// Trial Counter
            //m_pastExperimentData[4] = int.Parse(splittedStatus[5]);
            //// Window Counter
            //m_pastExperimentData[5] = int.Parse(splittedStatus[6]);

            Dictionary<string, string> loadedData = new Dictionary<string, string>();
            loadedData["type"] = "loaded";
            loadedData["conditionidx"] = (m_pastExperimentData[0]).ToString();
            loadedData["blockidx"] = (m_pastExperimentData[1]).ToString();
            loadedData["awidx"] = (m_pastExperimentData[2]).ToString();
            loadedData["trialidx"] = (m_pastExperimentData[3]).ToString();
            string dataJson = JsonConvert.SerializeObject(loadedData);
            string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };


            Logger._instance.LogLoadingPastData(input);

            loadStatus = true;
            reader.Close();
        }

        isPastExperiemtnLoaded = loadStatus;

        //if (!loadStudyData && m_pastExperimentData[2] == 0 && m_pastExperimentData[3] == 0 && m_pastExperimentData[4] == 0)
        //{
        //    isPastExperiemtnLoaded = true;
        //}

    }

    public void InitExperiment()
    {
        if (m_DemographicsUI.activeSelf) m_DemographicsUI.SetActive(false);

        Logger._instance.Setup(m_ParticipantID);

        m_TaskCounter = 0;
        Configs.TaskBalance.TryGetValue(m_ParticipantID % 2, out m_Tasks);
        m_Task = m_Tasks[m_TaskCounter];
        //m_Manipulation = m_Task.GetMANIPULATION();
        m_Selection = m_Task.GetSELECTION();

        Logger._instance.LogSchema();


        Logger._instance.LogExperiment(m_ParticipantID, m_Tasks.ToArray(), "start");

        //_pidText.text = "Pid: " + participant_id.ToString();
        //_taskText.text = "Task: " + _currentTask.ToString();
        //_blockText.text = "Block: " + (blockIdx + 1).ToString();
        //_trialText.text = "Trial: " + (Configs.NUM_TOTAL_Trials - (amplituteIdx * 12 + widthIdx * 6 + trialIdx)).ToString();

        CheckPastExperimentData();
    }

    public void onExperimentStart()
    {
        //if (m_DemographicsUI.activeSelf) m_DemographicsUI.SetActive(false);

        //Logger._instance.Setup(m_ParticipantID);

        //m_ManipulationCounter = 0;
        //Configs.TaskBalance.TryGetValue(m_ParticipantID % 3, out m_Manipulations);
        //m_Manipulation = m_Manipulations[m_ManipulationCounter];

        //Logger._instance.LogParticipantInformation(m_ParticipantID, m_Manipulations.ToArray());

        ////_pidText.text = "Pid: " + participant_id.ToString();
        ////_taskText.text = "Task: " + _currentTask.ToString();
        ////_blockText.text = "Block: " + (blockIdx + 1).ToString();
        ////_trialText.text = "Trial: " + (Configs.NUM_TOTAL_Trials - (amplituteIdx * 12 + widthIdx * 6 + trialIdx)).ToString();

        //CheckPastExperimentData();

        //StartCoroutine(ShowInstruction());
        

        if (!m_Peephole_Device.activeSelf) m_Peephole_Device.SetActive(true);
        if (!m_Peephole_Window.activeSelf) m_Peephole_Window.SetActive(true);

        InitializePeepholeDevice();

        // test procedure
        onTaskstart();

        isExperimentStarted = true;
    }

    //private IEnumerator waitB4NextTask(bool isVis)
    //{

    //    float errorRate = ((float)_selectionErrBlock.Count(n => n != 0) / _selectionErrBlock.Count) * 100f;
    //    _breakUI.gameObject.SetActive(!isVis);
    //    float timeRemaining = Configs.TIME_TASK;
    //    while (timeRemaining > 0)
    //    {
    //        _breakUI.text = "You finish the last block with an error rate " + errorRate.ToString("F2") + "%. You finish a task and please take a 30-seconds break. End in " + timeRemaining.ToString("F1") + "s";
    //        yield return new WaitForSeconds(1f);

    //        timeRemaining--;
    //    }

    //    _taskCanvas.gameObject.SetActive(!isVis);
    //    //_pidText.gameObject.SetActive(isVis);
    //    _taskText.gameObject.SetActive(isVis);
    //    _blockText.gameObject.SetActive(isVis);
    //    _trialText.gameObject.SetActive(isVis);
    //    _timer.gameObject.SetActive(isVis);
    //    _UIHelper.gameObject.SetActive(!isVis);
    //    _breakUI.gameObject.SetActive(isVis);
    //}

    //private void HandleUIVisibility(bool isVis)
    //{
    //    if (!isVis)
    //    {
    //        StartCoroutine(waitB4NextTask(isVis));
    //        isBlockFinished = false;
    //        ishandlingErrorTrials = false;
    //        _errorTrials.Clear();
    //        _errorDualTrials.Clear();
    //        _selectionErrBlock.Clear();
    //        errorCounter = 0;
    //    }
    //    else
    //    {
    //        _instructionUI.gameObject.SetActive(!isVis);
    //        _taskCanvas.gameObject.SetActive(!isVis);
    //        //_pidText.gameObject.SetActive(isVis);
    //        _taskText.gameObject.SetActive(isVis);
    //        _blockText.gameObject.SetActive(isVis);
    //        _trialText.gameObject.SetActive(isVis);
    //        _timer.gameObject.SetActive(isVis);
    //        //_selectionErr.gameObject.SetActive(isVis);
    //        //_taskErr.gameObject.SetActive(isVis);
    //        _UIHelper.gameObject.SetActive(!isVis);
    //    }
    //}

    private IEnumerator ShowInstruction()
    {
        m_InstructionUI.SetActive(true);

        TextMeshPro instructionText = m_InstructionUI.GetComponentInChildren<TextMeshPro>();

        string instruction = instructionText.text;
        float timeRemaining = Configs.TIME_INSTRUCTION;
        while (timeRemaining > 0)
        {
            instructionText.text = instruction + "\n\n End in " + timeRemaining.ToString("F1") + "s";
            yield return new WaitForSeconds(1f);

            timeRemaining--;
        }

        //if (!m_TaskUI.activeSelf) m_TaskUI.SetActive(true);

    }

    //private IEnumerator showTaskDescription()
    //{

    //    // Reset the text indicator
    //    _taskText.text = "Task: " + _currentTask.ToString();
    //    _blockText.text = "Block: " + (blockIdx + 1).ToString();
    //    _trialText.text = "Trial: " + (Configs.NUM_TOTAL_Trials - (amplituteIdx * 12 + widthIdx * 6 + trialIdx)).ToString();

    //    _taskDescription.gameObject.SetActive(true);
    //    string description;
    //    Configs.TaskDescriptions.TryGetValue(_currentTask, out description);
    //    float timeRemaining = Configs.TIME_TASK_DESC;
    //    while (timeRemaining > 0)
    //    {
    //        _taskDescription.text = description + " Start the task in " + timeRemaining.ToString("F1") + "s";
    //        yield return new WaitForSeconds(1f);

    //        timeRemaining--;
    //    }

    //    _taskDescription.gameObject.SetActive(false);

    //    //Array.Clear(_selectionErrBlock, 0, _selectionErrBlock.Length);
    //    //Array.Clear(_taskErrBlock, 0, _taskErrBlock.Length);

    //    // show the dummy indicator
    //    dummy_target.transform.localScale = _targets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.localScale;
    //    dummy_target.SetActive(true);
    //    _currentTrial = dummy_target;
    //}

    private void UpdateCurrentTrialStatus()
    {
        m_currentTrial.GetComponent<TargetSelectable>().SelectStatus = TargetSelectable.SELECTSTATUS.BEFORE_SELECTED;
        m_currentTrial.GetComponent<TargetSelectable>().UpdateMaterial(m_NextSelectableMat);
    }


    private void StartTrials()
    {
        LoadTargetsBasedOnBlockAW(m_blockIdx, Configs.SORTED_AWs[m_awIdx]);

        foreach (GameObject go in m_targets)
        {
            m_Peephole_Window.GetComponent<PeepholeWindowManager>().AddObject(go);
            go.SetActive(false);
        }

        m_Peephole_Window.GetComponent<PeepholeWindowManager>().InitializeMeshes();
        m_currentTrial = m_targets[0];
        m_currentTrial.SetActive(true);
        UpdateCurrentTrialStatus();

        string[] trialinfos = m_currentTrial.name.Split('_'); ;

        Dictionary<string, string> trialdata = new Dictionary<string, string>();
        trialdata["type"] = "start";
        trialdata["value"] = trialinfos[7];
        trialdata["amplitude"] = trialinfos[3];
        trialdata["width"] = trialinfos[5];
        trialdata["position"] = m_currentTrial.transform.position.ToString("F5").Replace(',', ';');
        string dataJson = JsonConvert.SerializeObject(trialdata);
        string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
        Logger._instance.LogTrial(input);

        if (!m_targetIndicator.activeSelf)
        {
            m_targetIndicator.SetActive(true);
            m_targetIndicator.transform.position = m_currentTrial.transform.position + new Vector3(0, 0.05f, 0f);
        }

        //input = new string[] {
        //    Time.time.ToString().Replace(",","."), m_Selection.ToString(), condition[1], condition[3], F, condition[7],
        //    m_currentTrial.transform.position.ToString("F6").Replace(',', ';')
        //};

        //Logger._instance.LogTrial(input);

    }

    private void OnTrialFinish()
    {

        //if (!m_ishandlingErrorTrials)
        //{
        //    m_targets[m_blockIdx][m_idIdx][m_trialIdx].SetActive(false);
        //}
        //else
        //{
        //    m_errorTrials[m_errorCounter].SetActive(false);
        //}


        //Timer._instance.StopTimer();


        if (!m_ishandlingErrorTrials)
        {
            m_trialIdx += 1;

            if (m_trialIdx == m_trialNum)
            {
                string[] trialinfos = m_currentTrial.name.Split('_'); ;
                Dictionary<string, string> trialdata = new Dictionary<string, string>();
                trialdata["type"] = "end";
                trialdata["value"] = trialinfos[7];
                trialdata["amplitude"] = trialinfos[3];
                trialdata["width"] = trialinfos[5];
                trialdata["position"] = m_currentTrial.transform.position.ToString("F5").Replace(',', ';');
                string dataJson = JsonConvert.SerializeObject(trialdata);
                string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                Logger._instance.LogTrial(input);

                m_currentTrial.SetActive(false);

                m_currentTrial = null;

                m_Peephole_Window.GetComponent<PeepholeWindowManager>().RemoveObjects();

                for (int i = 0; i < m_targets.Count; i ++)
                {
                    if (m_targets[i].activeSelf)  m_targets[i].SetActive(false);
                    Destroy(m_targets[i]);
                }

                m_targets.Clear();

                m_awIdx += 1;

                m_trialIdx = 0;

                if (m_awIdx == m_awNum)
                {
                    m_awIdx = 0;

                    if (m_errorTrials.Count != 0)
                    {
                        m_ishandlingErrorTrials = true;
                    }
                    else
                    {
                        Dictionary<string, string> blockdata = new Dictionary<string, string>();
                        blockdata["type"] = "end";
                        blockdata["value"] = (m_blockIdx + 1).ToString();
                        dataJson = JsonConvert.SerializeObject(blockdata);
                        input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                        Logger._instance.LogBlock(input);

                        m_blockIdx += 1;
                        isBlockFinished = true;

                        if (m_blockIdx == m_blockNum)
                        {
                            onTaskFinish();
                            return;
                        } 
                        //else
                        //{
                        //    blockdata["type"] = "start";
                        //    blockdata["value"] = (m_blockIdx + 1).ToString();
                        //    dataJson = JsonConvert.SerializeObject(blockdata);
                        //    input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                        //    Logger._instance.LogBlock(input);
                        //    isBlockFinished = false;

                        //    StartTrials();
                        //}
                    }
                } else
                {
                    StartTrials();
                }
            } 
            else
            {
                string[] trialinfos = m_currentTrial.name.Split('_'); ;
                Dictionary<string, string> trialdata = new Dictionary<string, string>();
                trialdata["type"] = "end";
                trialdata["value"] = trialinfos[7];
                trialdata["amplitude"] = trialinfos[3];
                trialdata["width"] = trialinfos[5];
                trialdata["position"] = m_currentTrial.transform.position.ToString("F5").Replace(',', ';');
                string dataJson = JsonConvert.SerializeObject(trialdata);
                string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                Logger._instance.LogTrial(input);

                m_currentTrial.SetActive(false);

                m_currentTrial = m_targets[m_trialIdx];
                
                m_currentTrial.SetActive(true);

                trialinfos = m_currentTrial.name.Split('_'); ;
                trialdata["type"] = "start";
                trialdata["value"] = trialinfos[7];
                trialdata["amplitude"] = trialinfos[3];
                trialdata["width"] = trialinfos[5];
                trialdata["position"] = m_currentTrial.transform.position.ToString("F5").Replace(',', ';');
                dataJson = JsonConvert.SerializeObject(trialdata);
                input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
                Logger._instance.LogTrial(input);

                UpdateCurrentTrialStatus();

                if (m_trialIdx %  5 == 0)
                {
                    if (!m_targetIndicator.activeSelf)
                    {
                        m_targetIndicator.SetActive(true);
                        m_targetIndicator.transform.position = m_currentTrial.transform.position + new Vector3(0, 0.05f, 0f);
                    }
                } else
                {
                    if (m_targetIndicator.activeSelf)
                    {
                        m_targetIndicator.SetActive(false);
                    }
                }

                //string[] condition = m_currentTrial.name.Split('_'); ;
                //string[] input;

                //input = new string[] {
                //    Time.time.ToString().Replace(",","."), m_Selection.ToString(), condition[1], condition[3], condition[5], condition[7],
                //    m_currentTrial.transform.position.ToString("F6").Replace(',', ';')
                //};

                //Logger._instance.LogTrial(input);
            }
            //if (!m_ishandlingErrorTrials)
            //{
            //    dummy_target.transform.localScale = _targets[blockIdx][amplituteIdx][widthIdx][trialIdx].transform.localScale;
            //}
            //else
            //{
            //    dummy_target.transform.localScale = _errorTrials[errorCounter].transform.localScale;
            //}
        }
        else
        {
            m_errorCounter += 1;
            if (m_errorCounter == m_errorTrials.Count)
            {
                isBlockFinished = true;
                m_blockIdx += 1;

                if (m_blockIdx == m_blockNum)
                {
                    onTaskFinish();
                    return;
                }
            }
            //else
            //{
            //    dummy_target.transform.localScale = _errorTrials[errorCounter].transform.localScale;
            //}
        }


        if (isBlockFinished)
        {
            StartCoroutine(TakeBreaks(5f));
        }
        else
        {
            StartCoroutine(TakeBreaks(.5f));
        }

    }

    public void onTaskstart()
    {
        // hide the start button to start the task
        // true: hide the task start button; but show other experiments info
        //handleuivisibility(true);

        //_taskcanvas.transform.position = configs.anchor_pos;

        if (m_breakNotification.activeSelf) m_breakNotification.SetActive(false);
        if (m_BreakDesc.activeSelf) m_BreakDesc.SetActive(false);
        if (m_PostBreakDesc.activeSelf) m_PostBreakDesc.SetActive(false);

        // reset blocks and trials
        isExperimentStarted = true;

        if (isPastExperiemtnLoaded)
        {
            m_TaskCounter = m_pastExperimentData[0];

            if (m_TaskCounter == -1)
            {
                // save any game data here
#if UNITY_EDITOR
                // application.quit() does not work in the editor so
                // unityeditor.editorapplication.isplaying need to be set to false to end the game
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        if (isPastExperiemtnLoaded)
        {
            m_TaskCounter = m_pastExperimentData[0];
            m_Task = m_Tasks[m_TaskCounter];
            //m_Manipulation = m_Task.GetMANIPULATION();
            m_Selection = m_Task.GetSELECTION();

            if (m_Selection == Configs.SELECTION.COUPLED)
            {
                m_touchTracker.HandleVisual(false);
                if (m_DecoupledDesc.activeSelf) m_DecoupledDesc.SetActive(false);
                if (!m_CoupledDesc.activeSelf) m_CoupledDesc.SetActive(true);
            } else if (m_Selection == Configs.SELECTION.DECOUPLED)
            {
                m_touchTracker.HandleVisual(true);
                if (!m_DecoupledDesc.activeSelf) m_DecoupledDesc.SetActive(true);
                if (m_CoupledDesc.activeSelf) m_CoupledDesc.SetActive(false);
            }

            //m_InputManager.EnableManipulationConstraints();

            m_TaskText.text = m_Selection.ToString();

            Dictionary<string, string> data = new Dictionary<string, string>();
            data["type"] = "start";
            data["value"] = m_Selection.ToString();
            string dataJson = JsonConvert.SerializeObject(data);
            string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
            Logger._instance.LogCondition(input);


            m_blockIdx = m_pastExperimentData[1];
            //m_amplituteIdx = m_pastExperimentData[2];
            //m_widthIdx = m_pastExperimentData[3];
            m_awIdx = m_pastExperimentData[2];
            m_trialIdx = m_pastExperimentData[3];
            m_errorCounter = 0;
            m_errorTrials.Clear();
            m_selectionErrBlock = Enumerable.Repeat(0, Configs.NUM_TOTAL_TRIALS).ToArray();

            Dictionary<string, string> blockdata = new Dictionary<string, string>();
            blockdata["type"] = "start";
            blockdata["value"] = (m_blockIdx + 1).ToString();
            dataJson = JsonConvert.SerializeObject(blockdata);
            input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
            Logger._instance.LogBlock(input);

            // spawntargetsbased on the task type
            //SpawnTargets();
            isPastExperiemtnLoaded = false;
        }
        else
        {
            Configs.TaskBalance.TryGetValue(m_ParticipantID % 2, out m_Tasks);
            m_Selection = m_Task.GetSELECTION();

            //m_Manipulation = m_Task.GetMANIPULATION();

            //m_InputManager.EnableManipulationConstraints();

            if (m_Selection == Configs.SELECTION.COUPLED)
            {
                m_touchTracker.HandleVisual(false);
                if (m_DecoupledDesc.activeSelf) m_DecoupledDesc.SetActive(false);
                if (!m_CoupledDesc.activeSelf) m_CoupledDesc.SetActive(true);
            } else if (m_Selection == Configs.SELECTION.DECOUPLED)
            {
                m_touchTracker.HandleVisual(true);
                if (!m_DecoupledDesc.activeSelf) m_DecoupledDesc.SetActive(true);
                if (m_CoupledDesc.activeSelf) m_CoupledDesc.SetActive(false);
            }

            m_TaskText.text = m_Selection.ToString();

            Dictionary<string, string> data = new Dictionary<string, string>();
            data["type"] = "start";
            data["value"] = m_Selection.ToString();
            string dataJson = JsonConvert.SerializeObject(data);
            string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
            Logger._instance.LogCondition(input);

            m_blockIdx = 0;
            m_trialIdx = 0;
            m_awIdx = 0;
            m_errorCounter = 0;
            m_errorTrials.Clear();
            m_selectionErrBlock = Enumerable.Repeat(0, Configs.NUM_TOTAL_TRIALS).ToArray();

            Dictionary<string, string> blockdata = new Dictionary<string, string>();
            blockdata["type"] = "start";
            blockdata["value"] = (m_blockIdx + 1).ToString();
            dataJson = JsonConvert.SerializeObject(blockdata);
            input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
            Logger._instance.LogBlock(input);

            // spawntargetsbased on the task type
            // SpawnTargets();
        }

        //string[] input = new string[] { time.time.tostring().replace(",", ";"), "start", _currenttask.tostring() };
        //logger._instance.logtask(input);

        //startcoroutine("showtaskdescription");
        
        StartTrials();
    }

    private void onTaskFinish()
    {
        //Dictionary<string, string> blockdata = new Dictionary<string, string>();
        //blockdata["type"] = "end";
        //blockdata["value"] = (m_blockIdx + 1).ToString();
        //string dataJson = JsonConvert.SerializeObject(blockdata);
        //string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
        //Logger._instance.LogBlock(input);

        Dictionary<string, string> data = new Dictionary<string, string>();
        data["type"] = "end";
        data["value"] = m_Selection.ToString();
        string dataJson = JsonConvert.SerializeObject(data);
        string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), dataJson };
        Logger._instance.LogCondition(input);

        DestroAllTargets();
        // Show the start button to start the task
        //HandleUIVisibility(false);
        // Destory all previous targets and Re-spawn targets for next tasks

        m_TaskCounter += 1;

        if (m_TaskCounter == m_Tasks.Count)
        {
            Logger._instance.LogExperiment(m_ParticipantID, m_Tasks.ToArray(), "end");
            m_TaskCounter = -1;
            // save any game data here
#if UNITY_EDITOR
            // Application.Quit() does not work in the editor so
            // UnityEditor.EditorApplication.isPlaying need to be set to false to end the game
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        else
        {
            Configs.TaskBalance.TryGetValue(m_ParticipantID % 2, out m_Tasks);

            m_Task = m_Tasks[m_TaskCounter];
            //m_Manipulation = m_Task.GetMANIPULATION();
            m_Selection = m_Task.GetSELECTION();

            if (m_Selection == Configs.SELECTION.COUPLED)
            {
                m_touchTracker.HandleVisual(false);
                if (m_DecoupledDesc.activeSelf) m_DecoupledDesc.SetActive(false);
                if (!m_CoupledDesc.activeSelf) m_CoupledDesc.SetActive(true);
            }
            else if (m_Selection == Configs.SELECTION.DECOUPLED)
            {
                m_touchTracker.HandleVisual(true);
                if (!m_DecoupledDesc.activeSelf) m_DecoupledDesc.SetActive(true);
                if (m_CoupledDesc.activeSelf) m_CoupledDesc.SetActive(false);
            }

            m_TaskText.text = m_Selection.ToString();

            m_blockIdx = 0;
            //m_amplituteIdx = 0;
            //m_widthIdx = 0;
            m_awIdx = 0;
            m_trialIdx = 0;

            StartCoroutine(TakeBreaks(20f));
        }

        //Configs.ANCHOR_POS = GameObject.Find("CenterEyeAnchor").transform.position
        //              + Configs.ANCHOR_FORWARD * GameObject.Find("CenterEyeAnchor").transform.forward
        //              - Configs.ANCHOR_DOWN * GameObject.Find("CenterEyeAnchor").transform.up;
    }

    private void SaveStatus()
    {
        string file_path = GetStatusFilePath();
        using (StreamWriter statusLogger = new StreamWriter(file_path, false))
        {
            // More accurate way:
            // The first line is the currentTaskCounter, so we can know what exactly the task is
            // The second line is the block number
            // The third line is the amplitude array and amplitude index
            // The fouth line is the width array and width index
            // The fifth line is the trial index
            // More simpler way:
            // We only need to know the currentTaskCounter, and blockCounter and restart the entire block
            string[] status = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), m_TaskCounter.ToString(), m_blockIdx.ToString(), m_awIdx.ToString(), m_trialIdx.ToString() };

            //int[] status = new int[] { techCounter, blockCounter - 1, trailCounter };
            //string statustr = status.Aggregate("", (acc, x) => acc + x + " ");
            statusLogger.WriteLine("{0} {1} {2} {3} {4}", status[0], status[1], status[2], status[3], status[4]);
            statusLogger.Flush();
            if (Logger._instance != null && Logger._instance.GetLogger() != null)
            {
                Logger._instance.GetLogger().Close();
            }
            statusLogger.Close();
        }

        //string studydata_file_path = GetStudyDataFilePath();
        //using (StreamWriter studyDataLogger = new StreamWriter(studydata_file_path, false))
        //{
        //    // More accurate way:
        //    // The first line is the currentTaskCounter, so we can know what exactly the task is
        //    // The second line is the block number
        //    // The third line is the amplitude array and amplitude index
        //    // The fouth line is the width array and width index
        //    // The fifth line is the trial index
        //    // More simpler way:
        //    // We only need to know the currentTaskCounter, and blockCounter and restart the entire block
        //    string[] amplitude = new string[] { _amplitudes[blockIdx][0].ToString("F3"), _amplitudes[blockIdx][1].ToString("F3"), _amplitudes[blockIdx][2].ToString("F3") };
        //    studyDataLogger.WriteLine("{0} {1} {2}", amplitude[0], amplitude[1], amplitude[2]);

        //    string[] width = new string[] { _widths[blockIdx * 3 + amplituteIdx][0].ToString("F3"), _widths[blockIdx * 3 + amplituteIdx][1].ToString("F3") };
        //    studyDataLogger.WriteLine("{0} {1}", width[0], width[1]);

        //    string[] dirPrimary = new string[] { _dirsPrimary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][0].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsPrimary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][1].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsPrimary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][2].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsPrimary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][3].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsPrimary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][4].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsPrimary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][5].ToString("F3").Replace(" ", string.Empty)};
        //    string[] dirSecondary = new string[] {_dirsSecondary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][0].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsSecondary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][1].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsSecondary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][2].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsSecondary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][3].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsSecondary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][4].ToString("F3").Replace(" ", string.Empty),
        //                                             _dirsSecondary[blockIdx * 6 + amplituteIdx * 2 + widthIdx][5].ToString("F3").Replace(" ", string.Empty)};

        //    studyDataLogger.WriteLine("{0} {1} {2} {3} {4} {5}", dirPrimary[0], dirPrimary[1], dirPrimary[2], dirPrimary[3], dirPrimary[4], dirPrimary[5]);
        //    studyDataLogger.WriteLine("{0} {1} {2} {3} {4} {5}", dirSecondary[0], dirSecondary[1], dirSecondary[2], dirSecondary[3], dirSecondary[4], dirSecondary[5]);

        //    studyDataLogger.Flush();
        //    if (Logger._instance != null && Logger._instance.GetLogger() != null)
        //    {
        //        Logger._instance.GetLogger().Close();
        //    }
        //    studyDataLogger.Close();
        //}
    }

    void OnDestroy()
    {
        SaveStatus();
    }

}
