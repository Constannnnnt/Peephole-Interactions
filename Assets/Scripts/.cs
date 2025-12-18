using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SocketIOClient;


public class TestSocket : MonoBehaviour
{
    private SocketIO socket;
    private string SocketURL = "http://localhost:5000/";

    void Start()
    {
        // Create a new GameObject and attach the Socket.IO component to it
        socket = new SocketIO(SocketURL);

        //socket.On("connect", response =>
        //{
        //    // You can print the returned data first to decide what to do next.
        //    // output: ["hi client"]
        //    print("Connected");

        //    //string text = response.GetValue<string>();

        //    //// The socket.io server code looks like this:
        //    //// socket.emit('hi', 'hi client');
        //});

        socket.On("touch", response =>
        {
            print("never succeed");
            print("What");
            //string text = response.GetValue<string>();
            //print("touch at: " + text);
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


    void OnDisable()
    {
        // Disconnect from the Socket.IO server when the GameObject is destroyed
        if (socket != null && socket.Connected)
        {
            socket.DisconnectAsync();
        }
    }

    private void OnDestroy()
    {

    }
}
