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
using MathNet.Filtering;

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
    private bool m_mainthread_running = false;

    private int m_windowSize = 20;  // Window size for smoothing
    private int m_polynomialOrder = 5;  // Polynomial order for smoothing
    public double peakDistanceFactor = 1.5;  // Adjust as needed

    private List<double> m_touches = new List<double>();
    private List<double> m_touchesTimes = new List<double>();
    private Queue<double> m_signalsWindow = new Queue<double>();

    public float disconnect_button_seconds = 1500f;
    public float connect_lamp_cursor_seconds = 3000f;

    private void Awake()
    {
    }
    // Start is called before the first frame update
    void Start()
    {


        m_mainthread_running = true;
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

    static bool IsPeak(double currentValue, double[] data, List<double> peakTimes, double peakDistanceFactor)
    {
        // Check if the current value is a local peak
        if (currentValue > data[0] && currentValue > data[data.Length - 1])
        {
            double t = (double)DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalMilliseconds;
            // Check if the detected peak is far enough from the previous peaks
            if (peakTimes.Count == 0 || t - peakTimes[^1] >= CalculateDynamicPeakDistance(peakTimes, peakDistanceFactor))
            {
                return true;
            }
        }

        return false;
    }

    // Calculate the dynamic minimum peak distance based on the average time between peaks
    static int CalculateDynamicPeakDistance(List<double> peakTimes, double peakDistanceFactor)
    {
        if (peakTimes.Count >= 2)
        {
            double averageTimeBetweenPeaks = (peakTimes[^1] - peakTimes[0]) / (peakTimes.Count - 1);
            return (int)(averageTimeBetweenPeaks * peakDistanceFactor);
        }

        // Default value if there are not enough peaks for calculation
        return 1;
    }

    // Savitzky-Golay filter for smoothing
    static double[] SavitzkyGolaySmooth(double[] data, int polynomialOrder)
    {

        // Apply Savitzky-Golay smoothing
        var filteredSignal = data;

        // Convert the result back to an array
        return filteredSignal;
    }

    void Listen2ButtonEvents()
    {
        List<double> released_time = new List<double>();

        while (m_mainthread_running)
        {
            Debug.Log("Listening to events");
            double signal = (double)GetButtonEvent(1);

            // Add the processed signal to the data window
            m_signalsWindow.Enqueue(signal);

            // Check if the data window is filled
            if (m_signalsWindow.Count >= m_windowSize)
            {
                // Smooth the signal using Savitzky-Golay filter
                double[] smoothedData = SavitzkyGolaySmooth(m_signalsWindow.ToArray(), m_polynomialOrder);

                // Apply peak detection
                if (IsPeak(smoothedData[m_windowSize / 2], smoothedData, m_touchesTimes, peakDistanceFactor))
                {
                    m_touches.Add(smoothedData[m_windowSize / 2]);
                    m_touchesTimes.Add((double)DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalMilliseconds);  // Record the time of the detected peak

                    // Add your other processing logic here

                    Debug.Log("Touch");
                }

                // Remove the oldest data point to maintain the window size
                m_signalsWindow.Dequeue();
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
