using System.Collections;
using UnityEngine;
using System;
using System.IO.Ports;
using UnityEngine.UI;

public class Serial_R_W : MonoBehaviour
{
    public string currentMessage = "";

    public string comPort;
    public int baud;
    public string receiveMode;
    public bool serialOpened = false;

    SerialPort s_serial;
    int nCoroutineRunning = 0;

    void Start()
    {
        PortOpen(comPort, baud);
    }

    void PortOpen(string _port, int _baud)
    {
        if (s_serial == null)
        {
            //Debug.Log("ComPort : " + _port);
            s_serial = new SerialPort(comPort, _baud);
            s_serial.Open();
            s_serial.DiscardInBuffer();
        }

        if (s_serial.IsOpen)
        {
            serialOpened = true;
            //Debug.Log("Serial port is Open");
        }

        SendSerialData("0");
    }

    void Update()
    {
        if (s_serial != null && s_serial.IsOpen)
        {
            if (nCoroutineRunning == 0)
            {
                s_serial.ReadTimeout = 1;
                StartCoroutine(ReadSerialLoopWin());
            }
            else
            {
                nCoroutineRunning = 0;
            }
        }
    }

    public IEnumerator ReadSerialLoopWin()
    {
        while (true)
        {
            if (!enabled)
                yield break;

            nCoroutineRunning++;
            string serialIn = "";

            try
            {
                while (true)
                {
                    char c = (char)s_serial.ReadByte();
                    serialIn += c;
                }

            }
            catch (System.TimeoutException)
            {

            }

            catch (System.Exception e)
            {
                Debug.Log("System.Exception in serial.ReadLine: " + e.ToString());
            }

            if (s_serial != null && s_serial.IsOpen)
            {
                if (serialIn.Length > 0)
                {
                    ReceivedData(serialIn);
                }
            }
            yield return null;
        }
    }

    public void SendSerialData(string message)
    {
        Write(message);
    }

    public void Write(string message)
    {
        if (serialOpened)
        {
            if (receiveMode == "ascii")
                s_serial.WriteLine(message);
            else
            {
                string[] strArr = message.Split(' ');
                byte[] hexa = new byte[strArr.Length];

                for (int i = 0; i < strArr.Length; i++)
                {
                    hexa[i] = Convert.ToByte(strArr[i], 16);
                }

                s_serial.Write(hexa, 0, hexa.Length);
            }
        }
    }

    void ReceivedData(string data)
    {
        if (receiveMode == "ascii")
        {
            //Debug.Log(currentMessage);
            currentMessage = data;
        }
        else
        {
            currentMessage = ConvertStringToHex(data);
        }
    }

    string ConvertStringToHex(string asciiString)
    {
        string hex = "";
        foreach (char c in asciiString)
        {
            int tmp = c;
            hex += String.Format("{0:x2}", (uint)System.Convert.ToUInt32(tmp.ToString())) + " ";
        }
        return hex;
    }

    void OnDisable()
    {
        if (s_serial != null)
        {
            if (s_serial.IsOpen)
            {
                //Debug.Log("Closing serial port");
                s_serial.Close();
            }

            s_serial = null;
        }
    }

    public void OnApplicationQuit()
    {
        if (s_serial != null)
        {
            if (s_serial.IsOpen)
            {
                //Debug.Log("Closing serial port");
                s_serial.Close();
            }

            s_serial = null;
        }
    }
}