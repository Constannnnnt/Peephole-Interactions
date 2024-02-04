using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SelectionLogger : Singleton<SelectionLogger>
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnLogSelection()
    {
        string[] input = new string[] { Time.time.ToString().Replace(",", ".") };
        Logger._instance.LogSelection(input);
    }

    public void OnLogEvent()
    {
        string[] input = new string[] { Time.time.ToString().Replace(",", ".")};
        Logger._instance.LogSelectionEvent(input);
    }
}
