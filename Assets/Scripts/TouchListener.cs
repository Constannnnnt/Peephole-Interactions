using SocketIOClient;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using static UnityEngine.UI.GridLayoutGroup;
using System.Text;

public class TouchLis : MonoBehaviour
{
    private SocketIO socket;
    private string SocketURL = Configs.URL; // "http://192.168.0.244:5000/";
    // private string SocketURL = "http://localhost:5000/";
    public CalibrationHandler calibrationHandler;

    [Serializable]
    public class TouchEventVector3
    {
        public string eventType { get; set; }
        public string touch { get; set; }
    }

    [Serializable]
    public class TouchEvent
    {
        [JsonProperty("eventType")]
        public string eventType { get; set; }
        [JsonProperty("x")]
        public int x { get; set; }
        [JsonProperty("y")]
        public int y { get; set; }
    }

    void Start()
    {
        // Create a new GameObject and attach the Socket.IO component to it
        socket = new SocketIO(SocketURL);

        socket.On("touch", response =>
        {
            EventManager.TriggerEvent("Touch");
        });

        socket.On("calibrate", response =>
        {
            var ret = response.GetValue<TouchEvent>();
            calibrationHandler.AddTouchCalibrationPoints(ret.eventType, ret.x, ret.y);
            // TouchEvent dictRet = JsonConvert.DeserializeObject<TouchEvent>(ret);
        });

        socket.OnConnected += async (sender, e) =>
        {
            //// Emit a string
            print("Unity Client Connected");
            await socket.EmitAsync("onunityconnect");

            //// Emit a string and an object
            //var dto = new TestDTO { Id = 123, Name = "bob" };
            //await client.EmitAsync("register", "source", dto);
        };

        socket.OnDisconnected += (sender, e) =>
        {
            print("Unity Client Disconnected");
            //await socket.EmitAsync("onunitydisconnect");
        };

        socket.ConnectAsync();

    }

    private void Update()
    {
        if (socket != null && socket.Connected)
        {
            socket.EmitAsync("get_touch");
        }
    }

    public void SendTouchSignals(Vector3 touch)
    {
        var data = new TouchEventVector3 { eventType = "DOWN", touch = touch.ToString("F5").Replace(',', ';') };
        string jsondata = JsonConvert.SerializeObject(data);
        socket.EmitAsync("QTouch", jsondata);
    }

    public void SendPenMarks(string corner, Vector3 mark)
    {
        var data = new TouchEventVector3 { eventType = corner, touch = mark.ToString("F5").Replace(',', ';') };
        string jsondata = JsonConvert.SerializeObject(data);
        socket.EmitAsync("penMark", jsondata);
    }

    public void ResetPenMarks()
    {
        socket.EmitAsync("penMarkReset");
    }

    public void SendPenMarkEnd()
    {
        socket.EmitAsync("penMarkEnd");
    }

    void OnDisable()
    {
        // Disconnect from the Socket.IO server when the GameObject is destroyed
        if (socket != null && socket.Connected)
        {
            socket.EmitAsync("onunitydisconnect");
        }
    }

    private void OnDestroy()
    {
        // Disconnect from the Socket.IO server when the GameObject is destroyed
        if (socket != null && socket.Connected)
        {
            socket.DisconnectAsync();
        }
    }
}
