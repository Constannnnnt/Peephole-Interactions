using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;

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

    public void LogSchema()
    {
        logger.WriteLine("schema, {Type: L, subtype: l, description: whether the experiment is resumed or not, data: {type: loaded/unloaded, condition: int, block: int, aw: int, trial: int}");
        logger.WriteLine("schema, {Type: E, subtype: e, descrption: experiment, data: {Time: datetime, type: start/end, PID: participant ID, ConditionOrder: condition order of the experiment}}");
        logger.WriteLine("schema, {Type: E, subtype: c, descrption: condition, data: {type: start/end, value: string}}");
        logger.WriteLine("schema, {Type: E, subtype: b, descrption: block, data: {type: start/end, value: int}}");
        logger.WriteLine("schema, {Type: E, subtype: t, descrption: trial, data: {type: start/end, value: int, amplitude: float, width: float, position: Vector3}}");
        logger.WriteLine("schema, {Type: I, subtype: l, descrption: lamp pose, data: {event: enterred/grabbed/pressed/unpressed/released/left/, position: vector3, rotation: vector3}}");
        logger.WriteLine("schema, {Type: I, subtype: w, descrption: revealing window, data: {event: reveal/hide, value: float,  position: vector3, rotation: vector3}}");
        logger.WriteLine("schema, {Type: I, subtype: m, descrption: finger marker, data: {event: stopped/moved, position: vector3, rotation: vector3}}");
        logger.WriteLine("schema, {Type: I, subtype: f, descrption: finger tip, data: {event: stopped/moved, position: vector3, rotation: vector3}}");
        logger.WriteLine("schema, {Type: I, subtype: t, descrption: touch, data: {event: down/moved, position: vector3, rotation: vector3}}");
        logger.WriteLine("schema, {Type: T, subtype: t, descrption: trial events, data: {event: hover/unhover/select/miss}}");
        logger.Flush();
    }

    public void LogExperiment(int pid, Configs.EXPTASK2[] tasks, string status)
    {
        // Time, E, e, {Time: dateTime, PID: pid, conditionorder: order}
        //logger.WriteLine("{0}, {1}", "ParticipantID", pid.ToString());
        string conditionorder = tasks.Aggregate("", (acc, x) => acc + x.GetSELECTION().ToString() + "/");
        //logger.WriteLine("{0}, {1}", "TaskOrder", taskOrder.Substring(0, taskOrder.Length - 1));
        float time = (Time.unscaledTime * 1000f); // the unscaled time since the start of the game in milliseconds
        Dictionary<string, string> data = new Dictionary<string, string>();
        data["time"] = System.DateTime.Now.ToString("yyyy-MM-dd hh-mm-ss");
        data["type"] = status;
        data["pid"] = pid.ToString();
        data["conditionorder"] = conditionorder.Substring(0, conditionorder.Length - 1);
        string log = JsonConvert.SerializeObject(data);
        logger.WriteLine("{0}, {1}, {2}, {3}", time, "E", "e", log);

        logger.Flush();
    }


    public void LogCondition(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.Flush();

        logger.WriteLine("{0}, {1}, {2}, {3}", input[0], "E", "c", input[1]);

        logger.Flush();
    }

    public void LogBlock(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.Flush();

        logger.WriteLine("{0}, {1}, {2}, {3}", input[0], "E", "b", input[1]);

        logger.Flush();
    }


    public void LogTrial(string[] input)
    {
        if (logger.BaseStream == null) return;
        //logger.WriteLine("TRI,Time:" + input[0] + ",Task:" + input[1] + ",Block:" + input[2] +
        //   ",Amplitude:" + input[3] + ",Width:" + input[4] + ",TrialNum:" + input[5] + ",Position:" + input[6]);
        logger.WriteLine("{0}, {1}, {2}, {3}", input[0], "E", "t", input[1]);
    }

    // log this information each time a trial starts

    public void LogInput(string subtype, string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("{0}, {1}, {2}, {3}", input[0], "I", subtype, input[1]);
    }

    public void LogTargetEvents(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("{0}, {1}, {2}, {3}", input[0], "T", "t", input[1]);
        logger.Flush();
    }


    public void LogLoadingPastData(string[] input)
    {
        if (logger.BaseStream == null) return;
        logger.WriteLine("{0}, {1}, {2}, {3}", input[0], "L", "l", input[1]);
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