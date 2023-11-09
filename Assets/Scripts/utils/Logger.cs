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

    public void LogParticipantInformation(int pid, Configs.MANIPULATION[] tasks)
    {
        LogSchema();

        logger.WriteLine("{0}, {1}", "ParticipantID", pid.ToString());
        string taskOrder = tasks.Aggregate("", (acc, x) => acc + x.ToString() + "/");
        logger.WriteLine("{0}, {1}", "TaskOrder", taskOrder.Substring(0, taskOrder.Length - 1));

        logger.Flush();
    }

    public void LogSchema()
    {
        logger.WriteLine("schema, {type: LOAD, description: loading past data, FI, Time: xxx, Task: xxx, Block: xxx");
        logger.WriteLine("schema, {type: FI, description: finger information, FI, Time: xxx, FingerType: xxx (index or thumb), Handness: left or right, Position: xxx, Rotation: xxx, Velocity: xxx, AngularVelocity: xxx, VelocityAcceleration: xxx");
        logger.WriteLine("schema, {type: TI, description: task informaation, TI, Time: xxx, Type: start/end, Task: xxx}");
        logger.WriteLine("schema, {type: HI, description: hand information (in Oculus API, this is wrist information), HI, Time: xxx, Handness, left or right, Position: xxx, Rotation: xxx, Velocity: xxx, AngularVelocity: xxx, VelocityAcceleration: xxx");
        logger.WriteLine("schema, {type: CI, description: camera information, CI, Time: xxx, Position: xxx, Rotation: xxx");
        logger.WriteLine("schema, {type: TRI, description: trial information, TRI, Time: xxx, Task: xxx, Block: xxx, Amplitude: xxx, Width: xxx, TrialNum: xxx, PrimaryPosition: xxx, PrimaryRotation: xxx, DualPosition: xxx, DualRotation: xxx");
        logger.WriteLine("schema, {type: SI, description: selection information, SI, Time: xxx, Trial: xxx, Handness: xxx, Task: xxx, TargetType: (start/primary/dual), Position: xxx, Rotation: xxx, IndexFingerPosition: xxx, IndexFingerRotation: xxx, ThumbsFingerPosition: xxx, ThumbsFingerRotation: xxx, Selected: True/False, ErrorType: Enter/Exit/Miss/Pass, SelectionType: Down/Up}");
    }

    // log this information each time a trial starts 
    public void LogLampCalibrationPose()
    {

    }

    public void LogLampPose()
    {

    }

    public void LogFingerTip(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("FI,Time:" + input[0] + ",FingerType:" + input[1] + ",Handness:" + input[2] + ",Position:" + input[3] +
                ",Rotation:" + input[4] + ",Velocity:" + input[5] + ",AngularVelocity:" + input[6] + ",Acceleration:" + input[7]);
    }

    public void LogHand(string[] input)
    {
        if (logger.BaseStream == null) return;
        //logger.WriteLine("HI,Time:" + input[0] + ",Handness:" + input[1] + ",Position:" + input[2] +
        //    ",Rotation:" + input[3] + ",Velocity:" + input[4] + ",AngularVelocity:" + input[5] + ",Acceleration:" + input[6]);
        logger.WriteLine("HI,Time:" + input[0] + ",Handness:" + input[1] + ",Position:" + input[2] +
            ",Rotation:" + input[3]);
    }

    public void LogCamera(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("CI,Time:" + input[0] + ",Position:" + input[1] + ",Rotation:" + input[2]);
    }

    public void LogTask(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.Flush();
        logger.WriteLine("TI,Time:" + input[0] + ",Type:" + input[1] + ",Manipulation:" + input[2]);
        logger.Flush();
    }

    public void LogTrial(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("TRI,Time:" + input[0] + ",Task:" + input[1] + ",Block:" + input[2] +
            ",Amplitude:" + input[3] + ",Width:" + input[4] + ",Direction:" + input[5] + ",TrialNum:" + input[6] +
            ",PrimaryPosition:" + input[7] + ",PrimaryRotation:" + input[8] +
            ",DualPosition:" + input[9] + ",DualRotation:" + input[10] + ",TargetType:" + input[11]);
    }

    // LogSelection should be called when correctly selected; or falsely selected
    //public void LogSelection (string[] input) {
    //    if (logger.BaseStream == null) return;
    //    logger.WriteLine("SI,Time:" + input[0] + ",Trial:" + input[1] + ",Handness:" + input[2] + ",Task:" + input[3] + ",TargetType:" + input[4] +
    //       ",Position:" + input[5] + ",Rotation:" + input[6] + 
    //       ",IndexFingerPosition:" + input[7] + ",IndexFingerRotation:" + input[8] +
    //       ",ThumbsFingerPosition:" + input[9] + ",ThumbsFingerRotation:" + input[10] +
    //       ",Selected:" + input[11] + ",ErrorType:" + input[12] + ",SelectionType:" + input[13] + ",SubTask:" + input[14]);
    //    logger.Flush();
    //}
    public void LogSelection(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("SI,Time:" + input[0] + ",Trial:" + input[1] + ",Handness:" + input[2] + ",Task:" + input[3] + ",TargetType:" + input[4] +
            ",Position:" + input[5] + ",Rotation:" + input[6] +
            ",Selected:" + input[7] + ",ErrorType:" + input[8] + ",SelectionType:" + input[9] + ",SubTask:" + input[10]);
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