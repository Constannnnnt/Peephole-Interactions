using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InfoLogger : MonoBehaviour
{
    public string logName;
    // Start is called before the first frame update

    // Update is called once per frame
    void Update()
    {
        if (StudyManager._instance.ExperimentStarted)
        {
            Vector3 position = this.gameObject.transform.position;
            Vector3 rotation = this.gameObject.transform.rotation.eulerAngles;
            string[] input = new string[] { logName, Time.time.ToString().Replace(",", "."), position.ToString("F6").Replace(',', ';'), rotation.ToString("F6").Replace(',', ';') };
            Logger._instance.LogObjectInfo(input);
        }
    }
}
