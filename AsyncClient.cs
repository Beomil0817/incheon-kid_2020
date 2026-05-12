using UnityEngine;
using System.Collections;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System;
using System.IO;
using System.Xml;

public class AsyncClient : MonoBehaviour
{
    private Socket hSock;
    private Socket ConnSock;
    private byte[] m_ReceiveByte;
    private const int MAXSIZE = 1024;
    private float timer = 0.0f;

    string[] stringArray;

    public string HOST;
    public int PORT;

    public bool connected = false;

    void Start()
    {
        Invoke("TryConnect", 1.5f);
    }

    void TryConnect()
    {
        hSock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        m_ReceiveByte = new byte[MAXSIZE];

        try
        {
            hSock.BeginConnect(HOST, PORT, new AsyncCallback(ConnectCallBack), hSock);
        }
        catch (SocketException se)
        {
            Debug.Log(se.ToString());
        }
    }

    void OnDisable()
    {
        CancelInvoke();
        if (hSock != null)
        {
            hSock.Close();
            hSock = null;
        }
    }

    public void SocketClose()
    {
        hSock.Close();
    }

    private void ConnectCallBack(IAsyncResult ar)
    {
        try
        {
            Socket s = (Socket)ar.AsyncState;
            IPEndPoint serEP = (IPEndPoint)s.RemoteEndPoint;
            s.EndConnect(ar);
            ConnSock = s;

            ConnSock.BeginReceive(this.m_ReceiveByte, 0, m_ReceiveByte.Length, SocketFlags.None, new AsyncCallback(OnReceiveCallBack), ConnSock);

            connected = true;
        }
        catch (SocketException se)
        {
            if (se.SocketErrorCode == SocketError.NotConnected)
            {

            }
        }
    }

    public void BeginSend(string message)
    {
        if (hSock == null) return;

        if (!hSock.Connected)
        {
            ResetSocket();
            return;
        }
        try
        {
            if (hSock.Connected)
            {
                byte[] t_sendByte = new UTF8Encoding().GetBytes(message);
                hSock.BeginSend(t_sendByte, 0, t_sendByte.Length, SocketFlags.None, new AsyncCallback(SendCallBack), message);
            }
        }
        catch (SocketException e)
        {
            ResetSocket();
        }
    }

    private void ResetSocket()
    {
        hSock.Close();
        hSock = null;

        TryConnect();
    }

    private void SendCallBack(IAsyncResult ar)
    {
        string Message = (string)ar.AsyncState;
    }

    public void Receive()
    {
        ConnSock.BeginReceive(this.m_ReceiveByte, 0, m_ReceiveByte.Length, SocketFlags.None, new AsyncCallback(OnReceiveCallBack), ConnSock);
    }

    private void OnReceiveCallBack(IAsyncResult ar)
    {
        try
        {
            Socket t_Sock = (Socket)ar.AsyncState;
            int num_read = t_Sock.EndReceive(ar);
            if (num_read != 0)
            {
                string message = new UTF8Encoding().GetString(m_ReceiveByte, 0, num_read);
                currentMessage = message;
                //Debug.Log("currentMessage : " + currentMessage);
            }
            this.Receive();
        }
        catch (SocketException se)
        {
            if (se.SocketErrorCode == SocketError.ConnectionReset)
            {

            }
            connected = false;
        }
    }

    public string currentMessage = "";

    void Update()
    {
        timer += Time.deltaTime;

        if (timer > 5f)
        {
            timer = 0.0f;
            BeginSend("check/");
        }
    }
}