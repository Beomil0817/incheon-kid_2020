using System;
using System.IO;
using UnityEngine;

[Serializable]
public struct GameSettings
{
    public int screenWidth;
    public int screenHeight;
    public bool fullScreen;
    public bool cursorVisible;
    public float backTime;
    public string host;
    public int port;
    public string comPort;
    public int baud;
    public string receiveMode;
    public int buildIndex;
}

public class Setting : MonoBehaviour
{
    private GameSettings settings;
    private const string settingsFilePath = "Setting.txt";

    public float BackTime => settings.backTime;

    public AsyncClient asyncScript;
    public Serial_R_W serialScript;
    public GameUIManager btnScript;

    private void Awake()
    {
        // 기본 설정 초기화
        settings = new GameSettings
        {
            screenWidth = 800,
            screenHeight = 600,
            fullScreen = false,
            cursorVisible = true,
            backTime = 0.0f,
            host = "localhost",
            port = 8080,
            comPort = "COM1",
            baud = 9600,
            receiveMode = "default",
            buildIndex = 0
        };

        LoadSettings(); // 파일에서 설정 불러오기
        ApplySettings(); // 설정 적용
    }

    private void LoadSettings()
    {
        if (File.Exists(settingsFilePath))
        {
            using (StreamReader theReader = new StreamReader(settingsFilePath))
            {
                string[] stringArray = theReader.ReadToEnd().Split('\n');

                settings.screenWidth = int.Parse(stringArray[0].Split('=')[1].Trim());
                settings.screenHeight = int.Parse(stringArray[1].Split('=')[1].Trim());
                settings.fullScreen = bool.Parse(stringArray[2].Split('=')[1].Trim());
                settings.cursorVisible = bool.Parse(stringArray[3].Split('=')[1].Trim());
                settings.backTime = float.Parse(stringArray[4].Split('=')[1].Trim());
                settings.host = stringArray[5].Split('=')[1].Trim();
                settings.port = int.Parse(stringArray[6].Split('=')[1].Trim());
                settings.comPort = stringArray[7].Split('=')[1].Trim();
                settings.baud = int.Parse(stringArray[8].Split('=')[1].Trim());
                settings.receiveMode = stringArray[9].Split('=')[1].Trim();
                settings.buildIndex = int.Parse(stringArray[10].Split('=')[1].Trim());
            }
        }
        else
        {
            Debug.LogWarning($"[{nameof(Setting)}] '{settingsFilePath}' not found. Using default settings.");
        }
    }

    private void ApplySettings()
    {
        // 화면 해상도 및 커서 상태 적용
        Screen.SetResolution(settings.screenWidth, settings.screenHeight, settings.fullScreen);
        Cursor.visible = settings.cursorVisible;

        if (asyncScript != null)
        {
            asyncScript.HOST = settings.host;
            asyncScript.PORT = settings.port;
        }
        else
        {
            Debug.LogWarning($"[{nameof(Setting)}] asyncScript is not assigned.");
        }

        if (serialScript != null)
        {
            serialScript.comPort = settings.comPort;
            serialScript.baud = settings.baud;
            serialScript.receiveMode = settings.receiveMode;
        }
        else
        {
            Debug.LogWarning($"[{nameof(Setting)}] serialScript is not assigned.");
        }

        if (btnScript != null)
        {
            btnScript.SetStationIndex(settings.buildIndex);
        }
        else
        {
            Debug.LogWarning($"[{nameof(Setting)}] btnScript is not assigned.");
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleCursorVisibility();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
    }

    private void ToggleCursorVisibility()
    {
        settings.cursorVisible = !settings.cursorVisible;
        Cursor.visible = settings.cursorVisible;
    }
}
