using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using MathNet.Numerics.Statistics;
using static Configs;

public class RingDetector : MonoBehaviour
{
    // https://forum.unity.com/threads/dllnotfoundexception-when-depend-on-another-dll.31083/#post-1042180
    // https://stackoverflow.com/questions/10003028/dllnotfoundexception-in-unity3d-plugin-for-c-dll
    static RingDetector() // static Constructor
    {
        var currentPath = Environment.GetEnvironmentVariable("PATH",
            EnvironmentVariableTarget.Process);
#if UNITY_EDITOR_32
    var dllPath = System.IO.Directory.GetCurrentDirectory()
        + Path.DirectorySeparatorChar + "SomePath"
        + Path.DirectorySeparatorChar + "Plugins"
        + Path.DirectorySeparatorChar + "x86";
#elif UNITY_EDITOR_64
        // https://www.reddit.com/r/Unity3D/comments/z1zfss/applicationdatapath_no_longer_working/
        var dllPath = System.IO.Directory.GetCurrentDirectory()
            + Path.DirectorySeparatorChar + "Plugins"
            + Path.DirectorySeparatorChar + "x86_64";
#else // Player
    var dllPath = System.IO.Directory.GetCurrentDirectory()
        + Path.DirectorySeparatorChar + "Plugins";

#endif
        if (currentPath != null && currentPath.Contains(dllPath) == false)
            Environment.SetEnvironmentVariable("PATH", currentPath + Path.PathSeparator
                + dllPath, EnvironmentVariableTarget.Process);
    }

    [DllImport("TurboButton", EntryPoint = "getButtonEvent")]
    public static extern int GetButtonEvent(int is_running);

    /// <summary>
    /// <para>Implements a Savitzky-Golay smoothing filter, as found in [1].</para>
    /// <para>[1] Sophocles J.Orfanidis. 1995. Introduction to Signal Processing. Prentice-Hall, Inc., Upper Saddle River, NJ, USA.</para>
    /// This code credits to and modified from: https://github.com/mathnet/mathnet-filtering/issues/4
    /// </summary>

    // An object used to LOCK for thread safe accesses
    private readonly object _lock = new object();
    private readonly object _thread_lock = new object();
    // Here we will add actions from the background thread
    // that will be "delayed" until the next Update call => Unity main thread
    //private readonly Queue<Action> _mainThreadActions = new Queue<Action>();

    private Thread m_eventThread;
    public bool mainthread_running = false;

    private int m_queueSize = 300;  // Window size for smoothing

    private Queue<float> m_signalsWindow = new Queue<float>();
    private List<int> m_signalsIndex = new List<int>();


    public float MinCutoff = 0.006f;
    public float Beta = 0.001f;
    private OneEuroFilter m_oneEuroFilter;

    private MinMaxScalar m_minMaxScalar;
    private RobustScalar m_robustScalar;

    public int Lag = 10;
    public float Threshold = 4.5f;
    public float Influence = 0.5f;
    private ZscoreThresholder m_zscoreThresholder;

    public int PeakProximity = 5;

    private class TouchDetector 
    {
        private double min_timespan;
        private double? last_peak_time;

        public TouchDetector(double min_timespan)
        {
            this.min_timespan = min_timespan;
            this.last_peak_time = null;
        }

        public List<int> Detect(int[] peaks, double time)
        {
            List<int> detected_peaks = new List<int>();
            for (int i = 0; i < peaks.Length; i++)
            {
                // actually, this only applies for the signal at the first index
                if (this.last_peak_time == null || (time - this.last_peak_time) >= this.min_timespan)
                {
                    detected_peaks.Add(peaks[i]);
                    this.last_peak_time = time;
                    break;
                }
            }
            return detected_peaks;
        }
    }


    private class MinMaxScalar
    {
        private float m_min;
        private float m_max;

        public MinMaxScalar()
        {
            m_min = 0f;
            m_max = 0f;
        }

        public void Update(float d)
        {
            m_min = Mathf.Min(m_min, d);
            m_max = Mathf.Max(m_max, d);
        }

        public float Scale(float d)
        {
            if (m_max == m_min)
            {
                return d;
            } else
            {
                return (d - m_min) / (m_max - m_min);
            }
        }

    }

    private class RobustScalar
    {
        private float m_center;
        private float m_scale;

        public RobustScalar()
        {
            m_center = 0;
            m_scale = 0;
        }

        public RobustScalar Fit(float[] arr)
        {
            if (arr.Length == 0)
            {
                return this;
            }

            m_center = arr.Median();
            float q1 = Statistics.Quantile(arr, 0.25);
            float q3 = Statistics.Quantile(arr, 0.75);
            m_scale = q3 - q1;

            return this;
        }

        public float Transform(float d)
        {
            if (m_scale == 0)
            {
                return d;
            } else
            {
                return (d - m_center) / m_scale;
            }
        }

        public float FitTransform(float d)
        {
            return Fit(new float[] {d}).Transform(d);
        }
    }

    private class ZscoreThresholder
    {
        private int m_lag;
        private float m_threshold;
        private float m_influence;

        public ZscoreThresholder(int lag, float threshold, float influence)
        {
            m_lag = lag;
            m_threshold = threshold;
            m_influence = influence;
        }

        // Credit: https://stackoverflow.com/questions/22583391/peak-signal-detection-in-realtime-timeseries-data
        public float[] Compute(float[] arr)
        {
            float[] signals = Enumerable.Repeat(0f, arr.Length).ToArray();
            float[] meanFilter = Enumerable.Repeat(0f, arr.Length).ToArray();
            float[] stdFilter = Enumerable.Repeat(0f, arr.Length).ToArray();

            // deep copy of an array here
            float[] _arr = new float[arr.Length];
            Array.Copy(arr, _arr, arr.Length);

            float mean = arr.Take(m_lag).Average();
            meanFilter[m_lag - 1] = mean;

            float std = Mathf.Sqrt(arr.Take(m_lag).Sum(d => Mathf.Pow(d - mean, 2)) / (m_lag - 1));
            stdFilter[m_lag - 1] = std;

            for (int i = m_lag; i < arr.Length; i ++)
            {
                if (Mathf.Abs(arr[i] - meanFilter[i - 1]) > m_threshold * stdFilter[i - 1])
                {
                    if (arr[i] > meanFilter[i - 1])
                    {
                        signals[i] = 1;
                    } else
                    {
                        signals[i] = -1;
                    }

                    _arr[i] = m_influence * arr[i] + (1.0f - m_influence) * _arr[i - 1];
                    meanFilter[i] = _arr.Skip(i + 1 - m_lag).Take(m_lag).Average();
                    std = Mathf.Sqrt(_arr.Skip(i + 1 - m_lag).Take(m_lag).Sum(d => Mathf.Pow(d - mean, 2)) / (m_lag - 1));
                    stdFilter[i] = std;
                } else
                {
                    signals[i] = 0;
                    _arr[i] = arr[i];
                    meanFilter[i] = _arr.Skip(i + 1 - m_lag).Take(m_lag).Average();
                    std = Mathf.Sqrt(_arr.Skip(i + 1 - m_lag).Take(m_lag).Sum(d => Mathf.Pow(d - mean, 2)) / (m_lag - 1));
                    stdFilter[i] = std;
                }
            }

            return signals;
        }
    }


    private void Awake()
    {
    }
    // Start is called before the first frame update
    void Start()
    {
        m_oneEuroFilter = new OneEuroFilter(1000, MinCutoff, Beta);
        m_minMaxScalar = new MinMaxScalar();
        m_robustScalar = new RobustScalar();
        m_zscoreThresholder = new ZscoreThresholder(Lag, Threshold, Influence);


        mainthread_running = true;
        m_eventThread = new Thread(Listen2ButtonEvents);

        m_eventThread.IsBackground = true;
        m_eventThread.Start();
    }

    // Update is called once per frame
    void Update()
    {
        // Lock for thread safe access 
        //lock (_lock)
        //{
        //    // Run all queued actions in order and remove them from the queue
        //    while (_mainThreadActions.Count > 0)
        //    {
        //        var action = _mainThreadActions.Dequeue();

        //        action?.Invoke();
        //    }
        //}
    }

    // Merge Peaks that are proximity in time to avoid multiple peaks at a short period
    public int[] MergePeaks(int[] arr)
    {
        List<int> result = new List<int>();

        List<int> cntgroup = new List<int>();

        for (int i = arr.Length - 1; i >= 0;  i --) {
            if (cntgroup.Count != 0 && Mathf.Abs(arr[i] - cntgroup[^1]) <= PeakProximity)
            {
                cntgroup.Add(arr[i]);
            } else
            {
                if (cntgroup.Count != 0)
                    result.Add(cntgroup.Max());
                cntgroup.Clear();
                cntgroup.Add(arr[i]);
            }
        }

        if (cntgroup.Count != 0)
        {
            result.Add(cntgroup.Max());
        }

        return result.ToArray();
    }

    public void PrintArray<T>(T[] arr, string arr_lable)
    {
        Debug.Log(arr_lable + ": " + string.Join(", ", arr));
    }

    void DetectTouchSignal(int[] touch_signals)
    {
        foreach (int ts in touch_signals)
        {
            bool updateFlag = false;
            for (int i = 0; i < m_signalsIndex.Count; i ++)
            {
                if (Mathf.Abs(m_signalsIndex[i] - ts) <= 1)
                {
                    updateFlag = true;
                    m_signalsIndex[i] = ts;
                }
            }

            if (!updateFlag)
            {
                m_signalsIndex.Add(ts);
                EventManager.TriggerEvent("Touch");
            }
        }

        m_signalsIndex.RemoveAll(item => item == 0);
        
    }


    void Listen2ButtonEvents()
    {
        Debug.Log("Listening to ring events");

        float signal;
        while (mainthread_running)
        {
            signal = (float)GetButtonEvent(1);

            // empirical value obtained by placing the static ring at the table surface
            signal -= 11.0f;

            //// Apply standardization and normalization
            //float[] signalsArray;
            //// Add the processed signal to the data window
            //lock(_thread_lock)
            //{
            //    signalsArray = m_signalsWindow.ToArray();
            //}
            //RobustScalar rs = m_robustScalar.Fit(signalsArray);

            //float standard_d = rs.Transform(signal);
            
            //float normalize_d = m_minMaxScalar.Scale(standard_d);
            //m_minMaxScalar.Update(standard_d);


            float filtered_d = m_oneEuroFilter.Filter(signal, (float) DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

            lock (_thread_lock)
            {
                m_signalsWindow.Enqueue(filtered_d);
            }


            if (m_signalsWindow.Count > Lag)
            {
                float[] signals = m_signalsWindow.ToArray();

                float[] result = m_zscoreThresholder.Compute(signals);


                // find all peaks
                int[] peak_indexes = result.Select((value, index) => new { Value = value, Index = index })
                    .Where(item => item.Value > 0f)
                    .Select(item => item.Index).ToArray();
                //PrintArray(peak_indexes, "peaks");

                //Debug.Log("Array: " + string.Join(", ", peak_indexes));


                // merge peaks indexes
                int[] merged_peak_indexes = MergePeaks(peak_indexes);

                //int[] non_pos_signals_idx = merged_peak_indexes
                //                           .Select((peak, index) => (Index: index, Value: peak))
                //                           .Where(item => signals[item.Value] <= 0 || result[item.Value] <= 0)
                //                           .Select(item => item.Index)
                //                           .ToArray();
                //List<int> merged_peaks_list = merged_peak_indexes.ToList();
                //foreach (int idx in non_pos_signals_idx)
                //{
                //    merged_peaks_list.RemoveAt(idx);
                //}

                //merged_peak_indexes = merged_peaks_list.ToArray();

                //PrintArray(merged_peak_indexes, "merged peaks");

                if (merged_peak_indexes.Length != 0)
                {
                    DetectTouchSignal(merged_peak_indexes);
                }
            }




            //double[] gaussianFilteredSignals = GaussianFilter1D(signalsArray, 5);

            lock (_thread_lock)
            {
                // Check if the data window is filled
                if (m_signalsWindow.Count >= m_queueSize)
                {
                    // Remove the oldest data point to maintain the window size
                    m_signalsWindow.Dequeue();
                }
            }

            Thread.Sleep(5);


            // accept signals first and store them in the buffer
            // emit signals based on the events in the buffer

            //Debug.Log(data);

            //if (data == 255)
            //{
            //    released_time.Add((double)DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalMilliseconds);

            //    if (released_time.Count > 2)
            //    {
            //        if (released_time[released_time.Count - 1] - released_time[released_time.Count - 2] < disconnect_button_seconds)
            //        {
            //            lock (_thread_lock)
            //            {
            //                m_mainthread_running = false;
            //                //EventManager.TriggerEvent("ButtonDisconnect");
            //                Debug.Log("Safely exit the button thread");
            //            }
            //        }
            //    }

            //    EventManager.TriggerEvent("ButtonReleased");
            //}
            //else if (data == 1)
            //{
            //    EventManager.TriggerEvent("ButtonPressed");
            //}
        }

        signal = (float)GetButtonEvent(-1);
    }

    private void OnApplicationQuit()
    {
        if (m_eventThread != null)
        {
            m_eventThread.Abort();
            m_eventThread = null;
        }
    }

    private void OnDestroy()
    {
        if (m_eventThread != null)
        {
            m_eventThread.Abort();
            m_eventThread = null;
        }
    }
}
