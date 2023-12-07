using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Filtering.Windowing;
using MathNet.Numerics.Integration;
using MathNet.Numerics.Statistics;
using UnityEngine.Windows;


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
    private readonly Queue<Action> _mainThreadActions = new Queue<Action>();

    private Thread m_eventThread;
    public bool mainthread_running = false;

    private int m_queueSize = 150;  // Window size for smoothing

    private List<double> m_touches = new List<double>();
    private List<double> m_touchesTimes = new List<double>();
    private Queue<double> m_signalsWindow = new Queue<double>();
    private GaussWindow m_gaussWindow = new GaussWindow(5);
    private double[] m_gaussianWindow;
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

    private TouchDetector m_touchDetector;
    [Tooltip("The signal amplitude (height) of the peak signals")]
    public double peak_threshold = 1.0d;
    [Tooltip("The window threshold size (width) of the peak signals")]
    public int peak_threshold_window = 3;


    private OneEuroFilter m_oneEuroFilter; 


    private void Awake()
    {
    }
    // Start is called before the first frame update
    void Start()
    {
        m_touchDetector = new TouchDetector(350);
        m_gaussianWindow = m_gaussWindow.CopyToArray();

        mainthread_running = true;
        m_eventThread = new Thread(Listen2ButtonEvents);

        m_eventThread.IsBackground = true;
        m_eventThread.Start();

    }

    // Update is called once per frame
    void Update()
    {
        // Lock for thread safe access 
        lock (_lock)
        {
            // Run all queued actions in order and remove them from the queue
            while (_mainThreadActions.Count > 0)
            {
                var action = _mainThreadActions.Dequeue();

                action?.Invoke();
            }
        }
    }

    // This gaussian filter is based on the python implementation: https://docs.scipy.org/doc/scipy/reference/generated/scipy.ndimage.gaussian_filter1d.html
    public double[] GaussianFilter1D(double[] values, double sigma)
    {
        int size = values.Length;
        double[] output = new double[size];
        double sigmaSq = sigma * sigma;
        int radius = (int)(4.0 * sigma + 0.5);

        for (int i = 0; i < size; i++)
        {
            double sum = 0;
            double weightSum = 0;
            for (int j = i - radius; j <= i + radius; j++)
            {
                if (j >= 0 && j < size)
                {
                    double weight = Math.Exp(-(j - i) * (j - i) / (2 * sigmaSq));
                    sum += weight * values[j];
                    weightSum += weight;
                }
            }
            output[i] = sum / weightSum;
        }

        return output;
    }

    public double[] ApplyGaussianFilter(double[] data)
    {
        // Apply the window to the data
        double[] filteredData = new double[data.Length];
        for (int i = 0; i < data.Length; i++)
        {
            for (int j = 0; j < m_gaussianWindow.Length; j++)
            {
                if (i - j >= 0 && i - j < data.Length)
                {
                    filteredData[i] += data[i - j] * m_gaussianWindow[j];
                }
            }
        }

        return filteredData;
    }

    void Listen2ButtonEvents()
    {
        Debug.Log("Listening to events");

        while (mainthread_running)
        {
            double signal = (double)GetButtonEvent(1);

            // empirical value obtained by placing the static ring at the table surface
            signal -= 11;

            double[] signalsArray;
            // Add the processed signal to the data window
            lock(_thread_lock)
            {
                m_signalsWindow.Enqueue(signal);
                signalsArray = m_signalsWindow.ToArray();
            }

            double[] gaussianFilteredSignals = GaussianFilter1D(signalsArray, 5);

            int[] peaks_indexes = Enumerable.Range(0, gaussianFilteredSignals.Length)
                           .Where(i => gaussianFilteredSignals[i] > peak_threshold)
                           .ToArray();

            if (peaks_indexes.Length > peak_threshold_window)
            {
                double touchTime = (double)DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalMilliseconds;
                List<int> detected_indexes = m_touchDetector.Detect(peaks_indexes, touchTime);

                if (detected_indexes.Count > 0)
                {
                    Debug.Log("Touch Detect");

                    lock (_thread_lock)
                    {
                        m_signalsWindow.Clear();
                    }
                }
            }

            lock (_thread_lock)
            {
                // Check if the data window is filled
                if (m_signalsWindow.Count >= m_queueSize)
                {
                    // Remove the oldest data point to maintain the window size
                    m_signalsWindow.Clear();
                }
            }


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
    }

    private void OnApplicationQuit()
    {


    }

    private void OnDestroy()
    {
    }
}
