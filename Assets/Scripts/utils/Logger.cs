using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class Logger : Singleton<Logger>
{

    // protected Logger () { }
    private string file_path;
    private StreamWriter logger;

    private string folder_name;

    public void Setup(int pid)
    {
        folder_name = Path.DirectorySeparatorChar + "logs" + Path.DirectorySeparatorChar + "participant_" + pid.ToString();
        Directory.CreateDirectory((System.IO.Directory.GetCurrentDirectory() + folder_name));
        string folder_path = (System.IO.Directory.GetCurrentDirectory() + folder_name + Path.DirectorySeparatorChar);

        System.DateTime now = System.DateTime.Now;

        file_path = string.Concat(folder_path, "study_" + now.ToString("yyyy-MM-dd hh-mm-ss") + ".csv");
        logger = new StreamWriter(file_path, true);
    }

    public StreamWriter GetLogger()
    {
        return logger;
    }

    public void LogParticipantInformation(int pid, Configs.EXPTASK2[] tasks)
    {
        LogSchema();

        logger.WriteLine("{0}, {1}", "ParticipantID", pid.ToString());
        string taskOrder = tasks.Aggregate("", (acc, x) => acc + x.ToString() + "/");
        logger.WriteLine("{0}, {1}", "TaskOrder", taskOrder.Substring(0, taskOrder.Length - 1));

        logger.Flush();
    }

    public void LogSchema()
    {
        logger.WriteLine("schema, {type: LOAD, description: loading past data, LOAD, Time: xxx, Task: xxx, Block: xxx");
        logger.WriteLine("schema, {type: TI, description: task informaation, TI, Time: xxx, Type: start/end, Task: xxx}");
        logger.WriteLine("schema, {type: TRI, description: trial information, TRI, Time: xxx, Task: xxx, Block: xxx, Amplitude: xxx, Width: xxx, TrialNum: xxx, Position: xxx");
        logger.WriteLine("schema, {type: LP, description: lamp pose, LP, Time: xxx, Position: xxx, Rotation: xxx");
        logger.WriteLine("schema, {type: LW, description: lamp window, LW, Time: xxx, Position: xxx, Rotation: xxx");
        logger.WriteLine("schema, {type: FM, description: finger marker information, FM, Time: xxx, Position: xxx, Rotation: xxx");
        logger.WriteLine("schema, {type: TC, description: touch circle information, TC, Time: xxx, Position: xxx, Rotation: xxx");
        logger.WriteLine("schema, {type: SE, description: selection events, SE, Time: xxx");
        logger.WriteLine("schema, {type: SI, description: selection information, SI, Time: xxx");
    }

    public void LogTask(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.Flush();
        logger.WriteLine("TI,Time:" + input[0] + ",Type:" + input[1] + ",Task:" + input[2]);
        logger.Flush();
    }

    public void LogTrial(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("TRI,Time:" + input[0] + ",Task:" + input[1] + ",Block:" + input[2] +
           ",Amplitude:" + input[3] + ",Width:" + input[4] + ",TrialNum:" + input[5] + ",Position:" + input[6]);
    }

    // log this information each time a trial starts 

    public void LogLampPose(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("LP,Time:" + input[0] + ",Position:" + input[1] + ",Rotation:" + input[2]);
    }

    public void LogLampWindow(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("LW,Time:" + input[0] + ",Position:" + input[1] + ",Rotation:" + input[2]);
    }

    public void LogFingerSphere(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("FS,Time:" + input[0] + ",Handness:" + input[1] + ",Position:" + input[2]);
    }

    public void LogTouchCircle(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("TC,Time:" + input[0] + ",Position:" + input[1] + ",Rotation:" + input[2]);
    }

    public void LogObjectInfo(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine(input[0] + ",Time:" + input[1] + ",Position:" + input[2] + ",Rotation:" + input[3]);
    }

    public void LogSelection(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("SI,Time:" + input[0]);
        logger.Flush();
    }

    public void LogSelectionEvent(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("SE,Time:" + input[0]);
        logger.Flush();
    }

    public void LogLoadingPastData(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("LOAD,Time:" + input[0] + ",Task:" + input[1] + ",Block:" + input[2]);
    }

    public void LogEnd(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("END,Time:" + input[0]);
    }

    private void OnDestroy()
    {

        if (logger != null && logger.BaseStream != null)
        {
            logger.Flush();
            logger.Close();
        }
    }
}