using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

public class InfoLogger : MonoBehaviour
{
    public string InputType;
    // Start is called before the first frame update
    private Dictionary<string, string> log = new Dictionary<string, string>();
    private object logLock = new object();
    private string logJson;

    private void Start()
    {
        log["event"] = "stopped";
        log["value"] = "0";
        log["position"] = "";
        log["rotation"] = "";

        if (InputType == "w")
        {
            log["event"] = "hide";
        }

    }

    // Update is called once per frame
    private void Update()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {

            lock(logLock)
            {
                log["position"] = gameObject.transform.position.ToString("F5").Replace(',', ';');
                log["rotation"] = gameObject.transform.rotation.eulerAngles.ToString("F5").Replace(',', ';');
                logJson = JsonConvert.SerializeObject(log);
                string[] input = new string[] { (Time.unscaledTime * 1000).ToString("F5").Replace(",", "."), logJson };
                Logger._instance.LogInput(InputType, input);

                if (log["event"] == "unpressed" && InputType == "l")
                {
                    log["event"] = "grabbed";
                }

                if (log["event"] == "down" && InputType == "t")
                {
                    log["event"] = "moved";
                }
            }
        }
    }

    public void onDeviceEnterred()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "l")
                {
                    log["event"] = "enterred";
                }
            }
        }
    }

    public void onDeviceGrabbed()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "l")
                {
                    log["event"] = "grabbed";
                }
            }
        }
    }

    public void onDevicePressed()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "l")
                {
                    log["event"] = "pressed";
                }
            }
        }
    }

    public void onDeviceUnPressed()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "l")
                {
                    log["event"] = "unpressed";
                }
            }
        }
    }

    public void onDeviceReleased()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {

            lock (logLock)
            {
                if (InputType == "l")
                {
                    log["event"] = "released";
                }
            }
        }
    }

    public void onDeviceLeft()
    {
        if (StudyManager._instance != null &&  StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "l")
                {
                    log["event"] = "left";
                }
            }
        }
    }

    public void onWindowReveal(float v)
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "w" && log["event"] == "hide")
                {
                    log["event"] = "reveal";
                    log["value"] = v.ToString("F5");
                } else if (InputType == "w" && log["event"] == "reveal")
                {
                    log["value"] = v.ToString("F5");
                }
            }
        }
    }

    public void onWindowHide(float v)
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "w" && log["event"] == "reveal")
                {
                    log["event"] = "hide";
                    log["value"] = v.ToString("F5");
                }
            }
        }
    }

    public void onFingerMove()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "f" && log["event"] == "stopped")
                {
                    log["event"] = "moved";
                }
                else if (InputType == "t" && log["event"] == "stopped")
                {
                    log["event"] = "moved";
                }
                else if (InputType == "m" && log["event"] == "stopped")
                {
                    log["event"] = "moved";
                }
            }
        }
    }

    public void onFingerStop()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "f" && log["event"] == "moved")
                {
                    log["event"] = "stopped";
                }
                else if (InputType == "t" && log["event"] == "moved")
                {
                    log["event"] = "stopped";
                }
            }
        }
    }

    public void onTouchDown()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "t")
                {
                    log["event"] = "down";
                }
            }
        }
    }

    public void onTouchUp()
    {
        if (StudyManager._instance != null && StudyManager._instance.ExperimentStarted)
        {
            lock (logLock)
            {
                if (InputType == "t")
                {
                    log["event"] = "up";
                }
            }
        }
    }
}
