#define HOST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Configs
{

#if HOST
    public static string URL = "http://192.168.0.244:5000/";
#else
    public static string URL = "http://localhost:5000/";
#endif

    public struct EventParam
    {
        public string name;
        public Int64 objectID;
        public bool isDraggingLaunched;
        public TouchDeviceEvents touchEvent;
        public Vector2 touchPos;
        public int oneAppIconIndex;
        public string oneAppHueValue;

        public EventParam(string n, 
            Int64 id, 
            bool dragLaunched, 
            TouchDeviceEvents t, 
            Vector2 pos,
            int iconindex,
            string huevalue)
        {
            name = n;
            objectID = id;
            isDraggingLaunched = dragLaunched;
            touchEvent = t;
            touchPos = pos;
            oneAppIconIndex = iconindex;
            oneAppHueValue = huevalue;
        }
    }

    public static float CameraMaximumHeight = 0.8f;
    public static float CameraMinimumHeight = 0.1f;

    public static float ContentMaximumArea = 150000;
    public static float ContentMinimumArea = 3000;

    public static float CameraMargin = 50;

    public static float CameraStateMagnThreshold = 0.001f;
    public static float CameraStateTimeThreshold = 1.5f;
    public static float CameraOrientationThreshold = 0.5f;

    public static Color PublicSpaceColor = Color.cyan;
    public static Color PersonalSpaceColor = Color.red;
    public static Color AmbientSpaceColor = Color.yellow;
    public static Color DefaultColor = Color.grey;


    public enum CameraState
    {
        UNDEFINED,
        STABLE,
        MOVING,
        STABLIZING,
    }

    public enum AnchorType
    {
        WORLD, // the content is absolute-anchord in the world
        LAMP,  // the content is moving with camera, and it is invariant to camera rotation
        HAND,   // the content is either world-anchord but re-appears when hands appear
        UNDEFINED
    }

    public enum WolrdStatus
    {
        VISIBLE,
        INVISIBLE
    }

    public enum SurfaceHitByCameraAngles
    {
        WALL_LOWER_MIN = 0,
        WALL_LOWER_MAX = 45,
        WALL_UPPER_MIN = 290,
        WALL_UPPER_MAX = 360,
        TABLE_MIN = 45,
        TABLE_MAX = 90,
        CEILING_MIN = 270,
        CEILING_MAX = 290
    }

    public enum SurfaceHitByCamera
    {
        TABLE,
        WALL,
        CEILING,
        MONITOR,
        UNDEFINED
    }

    public enum ProximityState
    {
        LOW,
        MEDIUM,
        HIGH,
        UNDEFINED
    }

    public enum InteractionSpace
    {
        PERSONAL,
        PUBLIC,
        AMBIENT,
        UNDEFINED
    }

    public enum ButtonStatus
    {
        PRESSED,
        RELEASED,
        HELD,
        UNDEFINED
    }

    public enum CursorStatus
    {
        TOUCH,
        NOTOUCH
    }

    public enum DisplayStatus
    {
        RADAR,
        HOVER,
        FOCUS,
        DRAG,
        UNDEFINED
    }

    public enum TouchDeviceEvents
    {
        DOWN,
        UP,
        MOVE,
        UNDEFINED
    }

    public enum WindowHistoryActions
    {
        LAUNCHED,
        MOVED,
        HIDDEN,
        DISPLAYED,
        RELOADED,
    }

    public enum CalibratedSurface
    {
        TABLE,
        MONITOR,
        WALL,
        UNDEFINED
    }

    public enum PointingDevice
    {
        PEN,
        FINGER
    }

    public struct WindowHistoryStates
    {
        public Vector3 position;
        public Quaternion quaternion;
        public Vector3 scale;
        public InteractionSpace iSpace;

        public WindowHistoryStates(Vector3 v, Quaternion q, Vector3 s, InteractionSpace space)
        {
            this.position = v;
            this.quaternion = q;
            this.scale = s;
            this.iSpace = space;
        }
    }

    public enum MANIPULATION
    {
        SCROLL = 0,
        SCALE = 1,
        TILT = 2,
        ANYFORM = 3,
        DEFAULT = -1
    }

    public enum SELECTION
    {
        COUPLED = 0,
        DECOUPLED = 1
    }

    public enum TARGETTYPE
    {
        PK = 0, // Target with prior knowledge
        NONPK = 1, // Target without prior knowledge
    }

    public enum TRIALSTAGE
    {
        INITIAL2UNKNOWN = 0,
        KNOWN2INITIAL = 1
    }

    public enum STUDYTYPE
    {
        CONSTRAINED = 0,
        FREE = 1
    }

    //public static Dictionary<int, List<MANIPULATION>> TaskBalance = new Dictionary<int, List<MANIPULATION>>
    //{
    //    // Latin Square
    //    [0] = new List<MANIPULATION> { MANIPULATION.SCROLL, MANIPULATION.SCALE, MANIPULATION.TILT,},
    //    [1] = new List<MANIPULATION> { MANIPULATION.TILT, MANIPULATION.SCROLL, MANIPULATION.SCALE },
    //    [2] = new List<MANIPULATION> { MANIPULATION.SCALE, MANIPULATION.TILT, MANIPULATION.SCROLL },
    //};

    public struct EXPTASK1
    {
        public MANIPULATION manipulation;
        public SELECTION selection;

        public EXPTASK1(MANIPULATION m, SELECTION s)
        {
            manipulation = m;
            selection = s;
        }

        public MANIPULATION GetMANIPULATION()
        {
            return manipulation;
        }

        public SELECTION GetSELECTION()
        {
            return selection;
        }
    }

    public struct EXPTASK2
    {
        public SELECTION selection;

        public EXPTASK2(SELECTION s)
        {
            selection = s;
        }

        public SELECTION GetSELECTION()
        {
            return selection;
        }
    }
    public static Dictionary<int, List<EXPTASK2>> TaskBalance = new Dictionary<int, List<EXPTASK2>>
    {
        // Factorial Latin Square
        [0] = new List<EXPTASK2> { new EXPTASK2(Configs.SELECTION.COUPLED),
                                   new EXPTASK2(Configs.SELECTION.DECOUPLED)},
        [1] = new List<EXPTASK2> { new EXPTASK2(Configs.SELECTION.DECOUPLED),
                                   new EXPTASK2(Configs.SELECTION.COUPLED)},
    };

    //public static Dictionary<int, List<EXPTASK1>> TaskBalance = new Dictionary<int, List<EXPTASK1>>
    //{
    //    // Factorial Latin Square
    //    [0] = new List<EXPTASK1> { new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.COUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.DECOUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.COUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.DECOUPLED)},
    //    [1] = new List<EXPTASK1> { new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.DECOUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.COUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.DECOUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.COUPLED)},
    //    [2] = new List<EXPTASK1> { new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.COUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.DECOUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.COUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.DECOUPLED)},
    //    [3] = new List<EXPTASK1> { new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.DECOUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.COUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.SCROLL, Configs.SELECTION.DECOUPLED),
    //                               new EXPTASK1(Configs.MANIPULATION.TILT, Configs.SELECTION.COUPLED)},
    //};

    public static int NUM_TASKs = TaskBalance[0].Count;
    public const int NUM_BLOCKS = 5;
    public static int NUM_TRIALS = 5;
    public static Vector3 ANCHOR_POS = new Vector3(0f, 0.7f, 0.4f);
    public static float ANCHOR_DOWN = 0.2f;
    public static float ANCHOR_FORWARD = 0.35f;

    public static float TIME_INSTRUCTION = 10f;
    public static float TIME_BLOCK = 5f;
    public static float TIME_TASK = 30f;
    public static float TIME_TASK_DESC = 10f;

    public static float[] AMPLITUDEs = { 0.32f, 0.48f, 0.64f}; 
    public static float[] WIDTHs = { 2f, 4f};
    public static Dictionary<float, List<Tuple<float, float>>> UNSORTED_IDs = AMPLITUDEs
                .SelectMany(amplitude => WIDTHs, (amplitude, width) => new { Key = Mathf.Log(((amplitude * 100) / width + 1), 2), Value = new Tuple<float, float>(amplitude, width) })
                .GroupBy(pair => pair.Key)
                .ToDictionary(group => group.Key, group => group.Select(pair => pair.Value).ToList());
    public static SortedDictionary<float, List<Tuple<float, float>>> SORTED_IDs = new SortedDictionary<float, List<Tuple<float, float>>>(UNSORTED_IDs);
    public static List<float> IDs = new List<float>(SORTED_IDs.Keys);
    public static List<Tuple<float, float>> SORTED_AWs = IDs.SelectMany(key => UNSORTED_IDs[key]).ToList();
    public static int[] TRAIL_ORDERs = Enumerable.Range(0, NUM_TRIALS).ToArray();
    
    public static float[] SIZEs = { 12f };
    public static int NUM_TOTAL_TRIALS = NUM_TRIALS * AMPLITUDEs.Length * WIDTHs.Length;

    public static void PrintArray<T>(T[] arr, string arr_lable)
    {
        Debug.Log(arr_lable + ": " + string.Join(", ", arr));
    }

}