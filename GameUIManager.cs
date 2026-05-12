using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 게임 전반의 UI 버튼 이벤트 및 게임 흐름을 관리하는 컨트롤러.
/// 동물/나무/굴착기 선택 모드, 점수 계산, 씬 전환을 담당한다.
/// </summary>
public class GameUIManager : MonoBehaviour
{
    // =========================================================
    // Inspector Fields
    // =========================================================

    [Header("Animal Prefabs")]
    [SerializeField] private GameObject[] _animalPrefabs;
    [SerializeField] private GameObject[] _treePrefabs;
    [SerializeField] private Transform _prefabParent;

    [Header("UI Panels")]
    [SerializeField] private GameObject _idleUI;
    [SerializeField] private GameObject _ingameUI;
    [SerializeField] private GameObject _resultUI;
    [SerializeField] private GameObject _resultUI01;
    [SerializeField] private GameObject _resultUI02;

    [Header("Selection UI")]
    [SerializeField] private GameObject[] _animalSelectOn;
    [SerializeField] private GameObject[] _animalSelectOff;
    [SerializeField] private GameObject _treeSelectOn;
    [SerializeField] private GameObject _treeSelectOff;
    [SerializeField] private GameObject _excavatorSelectOn;
    [SerializeField] private GameObject _excavatorSelectOff;

    [Header("Result Texts")]
    [SerializeField] private Text _cowText;
    [SerializeField] private Text _sheepText;
    [SerializeField] private Text _chickenText;
    [SerializeField] private Text _pigText;
    [SerializeField] private Text _totalText;

    [Header("Plane Objects")]
    [SerializeField] private GameObject _animalPlane;
    [SerializeField] private GameObject[] _treePlanes;

    [Header("External References")]
    [SerializeField] private MousePoint _mousePoint;
    [SerializeField] private AsyncClient _asyncClient;
    [SerializeField] private Serial_R_W _serialRW;
    [SerializeField] private int _stationIndex;

    // =========================================================
    // Constants & Data Tables
    // =========================================================

    // 동물별 단가 (0:Cow, 1:Sheep, 2:Chicken, 3:Pig)
    private static readonly int[] AnimalUnitPrices = { 1699, 1530, 3, 128 };

    private readonly struct ScoreRange
    {
        public readonly int MinScore;
        public readonly string NetworkCommand;
        public readonly string LedCommand;

        public ScoreRange(int min, string netCmd, string ledCmd)
        {
            MinScore = min;
            NetworkCommand = netCmd;
            LedCommand = ledCmd;
        }
    }

    private static readonly ScoreRange[] ScoreTable =
    {
        new ScoreRange(    0, "-4/", "2"),
        new ScoreRange( 2000, "-3/", "2"),
        new ScoreRange( 4000, "-2/", "2"),
        new ScoreRange( 6000, "-1/", "2"),
        new ScoreRange( 8000,  "0/", "2"),
        new ScoreRange(10000,  "1/", "1"),
        new ScoreRange(12000,  "2/", "1"),
        new ScoreRange(14000,  "3/", "1"),
        new ScoreRange(16000,  "4/", "1"),
    };

    // =========================================================
    // Private State
    // =========================================================

    private struct TreePlaneCache
    {
        public MeshRenderer Renderer;
        public Animator Animator;
        public Transform Transform;
    }

    private TreePlaneCache[] _treePlaneCache;
    private Dictionary<(int, string), string> _ledCommandMap;
    private AudioManager _audioManager;
    private int _totalValue;

    private bool _isFirstScene = true;
    public bool IsFirstScene => _isFirstScene;

    public void SetStationIndex(int index)
    {
        _stationIndex = index;
    }

    public void SpawnAnimal(int animalIndex, Vector3 pos)
    {
        switch (animalIndex)
        {
            case 0:
                SpawnCow(pos);
                break;
            case 1:
                SpawnSheep(pos);
                break;
            case 2:
                SpawnChicken(pos);
                break;
            case 3:
                SpawnPig(pos);
                break;
            default:
                Debug.LogWarning($"[{nameof(GameUIManager)}] Invalid animal index: {animalIndex}");
                break;
        }
    }

    public void Tree_Clone(Vector3 pos, Transform parent)
    {
        SpawnTree(pos, parent);
    }

    // =========================================================
    // Unity Lifecycle
    // =========================================================

    private void Awake()
    {
        CacheComponents();
        ValidateReferences();
    }

    private void Start()
    {
        BuildLedCommandMap();
    }

    private void Update()
    {
        HandleNetworkMessage();
    }

    // =========================================================
    // Initialization
    // =========================================================

    private void CacheComponents()
    {
        _audioManager = FindObjectOfType<AudioManager>();

        _treePlaneCache = new TreePlaneCache[_treePlanes.Length];
        for (int i = 0; i < _treePlanes.Length; i++)
        {
            _treePlaneCache[i] = new TreePlaneCache
            {
                Renderer = _treePlanes[i].GetComponent<MeshRenderer>(),
                Animator = _treePlanes[i].GetComponent<Animator>(),
                Transform = _treePlanes[i].transform
            };
        }
    }

    private void ValidateReferences()
    {
        if (_asyncClient == null)
            Debug.LogError($"[{nameof(GameUIManager)}] AsyncClient is not assigned on '{gameObject.name}'.");
        if (_serialRW == null)
            Debug.LogError($"[{nameof(GameUIManager)}] Serial_R_W is not assigned on '{gameObject.name}'.");
        if (_mousePoint == null)
            Debug.LogError($"[{nameof(GameUIManager)}] MousePoint is not assigned on '{gameObject.name}'.");
        if (_audioManager == null)
            Debug.LogWarning($"[{nameof(GameUIManager)}] AudioManager not found in scene.");
    }

    private void BuildLedCommandMap()
    {
        _ledCommandMap = new Dictionary<(int, string), string>
        {
            { (2, "led:2/"), "1" }, { (2, "led:1/"), "0" },
            { (2, "led:3/"), "0" }, { (2, "led:4/"), "0" },

            { (3, "led:3/"), "1" }, { (3, "led:1/"), "0" },
            { (3, "led:2/"), "0" }, { (3, "led:4/"), "0" },
        };
    }

    // =========================================================
    // Network Message Handling
    // =========================================================

    private void HandleNetworkMessage()
    {
        string msg = _asyncClient.currentMessage;
        if (string.IsNullOrEmpty(msg)) return;

        if (msg == "ledOff/")
        {
            _serialRW.SendSerialData("0");
            _asyncClient.currentMessage = string.Empty;
            return;
        }

        if (_ledCommandMap.TryGetValue((_stationIndex, msg), out string command))
        {
            _serialRW.SendSerialData(command);
            _asyncClient.currentMessage = string.Empty;
        }
    }

    // =========================================================
    // Button Event Handlers
    // =========================================================

    public void OnGameStartButton()
    {
        if (_asyncClient == null || !_asyncClient.connected) return;

        _audioManager?.PlaySound("Btn");
        _asyncClient.BeginSend("gameStart/");

        _isFirstScene = false;
        _ingameUI.SetActive(true);
        _idleUI.SetActive(false);
    }

    public void OnSelectAnimalButton(int num)
    {
        _audioManager?.PlaySound("Btn");

        DeactivateAllSelectionModes();

        _animalPlane.SetActive(true);
        RefreshTreePlaneVisibility(_ => false);

        _animalSelectOn[num].SetActive(true);
        _animalSelectOff[num].SetActive(false);
        _mousePoint.animalSelection[num] = true;
    }

    public void OnSelectTreeButton()
    {
        _audioManager?.PlaySound("Btn");

        DeactivateAllSelectionModes();

        _animalPlane.SetActive(false);
        RefreshTreePlaneVisibility(i => _treePlaneCache[i].Transform.childCount < 1);

        _treeSelectOn.SetActive(true);
        _treeSelectOff.SetActive(false);
        _mousePoint.isTreeActive = true;
    }

    public void OnSelectExcavatorButton()
    {
        _audioManager?.PlaySound("Btn");

        DeactivateAllSelectionModes();

        _animalPlane.SetActive(false);
        RefreshTreePlaneVisibility(i => _treePlaneCache[i].Transform.childCount == 1);

        _excavatorSelectOn.SetActive(true);
        _excavatorSelectOff.SetActive(false);
        _mousePoint.isExcavatorActive = true;
    }

    public void OnCompleteButton()
    {
        _audioManager?.PlaySound("Btn");

        RefreshTreePlaneVisibility(_ => false);
        _animalPlane.SetActive(false);
        _mousePoint.enabled = false;

        _resultUI.SetActive(true);
        _ingameUI.SetActive(false);

        CalculateAndDisplayScore();
        SendScoreResult(_totalValue);

        StartCoroutine(DelayedSkyColorReset(10f));
    }

    public void OnCompleteNextButton()
    {
        _audioManager?.PlaySound("Btn");

        _resultUI02.SetActive(true);
        _resultUI01.SetActive(false);

        StartCoroutine(DelayedSceneReload(30f));
    }

    public void OnEndgameButton()
    {
        CancelInvoke();
        StopAllCoroutines();
        _audioManager?.PlaySound("Btn");

        SceneManager.LoadScene(0);
    }

    // =========================================================
    // Spawn Methods
    // =========================================================

    public void SpawnCow(Vector3 pos) => SpawnObject(_animalPrefabs[0], pos, _prefabParent);
    public void SpawnSheep(Vector3 pos) => SpawnObject(_animalPrefabs[1], pos, _prefabParent);
    public void SpawnChicken(Vector3 pos) => SpawnObject(_animalPrefabs[2], pos, _prefabParent);
    public void SpawnPig(Vector3 pos) => SpawnObject(_animalPrefabs[3], pos, _prefabParent);

    public void SpawnTree(Vector3 pos, Transform parent)
    {
        GameObject tree = Instantiate(
            _treePrefabs[Random.Range(0, _treePrefabs.Length)],
            parent);

        tree.transform.localPosition = pos;

        // 나무 크기 조절
        tree.transform.localScale = Vector3.one * 5;
    }

    private void SpawnObject(GameObject prefab, Vector3 localPosition, Transform parent)
    {
        if (prefab == null)
        {
            Debug.LogError($"[{nameof(GameUIManager)}] SpawnObject: prefab is null.");
            return;
        }

        GameObject spawned = Instantiate(prefab, parent);
        spawned.transform.localPosition = localPosition;
    }

    // =========================================================
    // Score Calculation
    // =========================================================

    private void CalculateAndDisplayScore()
    {
        int cow = _mousePoint.animalLimits[0] * AnimalUnitPrices[0];
        int sheep = _mousePoint.animalLimits[1] * AnimalUnitPrices[1];
        int chicken = _mousePoint.animalLimits[2] * AnimalUnitPrices[2];
        int pig = _mousePoint.animalLimits[3] * AnimalUnitPrices[3];

        _cowText.text = cow.ToString("N0");
        _sheepText.text = sheep.ToString("N0");
        _chickenText.text = chicken.ToString("N0");
        _pigText.text = pig.ToString("N0");

        _totalValue = cow + sheep + chicken + pig;
        _totalText.text = _totalValue.ToString("N0");
    }

    private void SendScoreResult(int score)
    {
        for (int i = ScoreTable.Length - 1; i >= 0; i--)
        {
            if (score >= ScoreTable[i].MinScore)
            {
                _asyncClient.BeginSend(ScoreTable[i].NetworkCommand);
                _serialRW.SendSerialData(ScoreTable[i].LedCommand);
                return;
            }
        }
    }

    // =========================================================
    // UI Helper Methods
    // =========================================================

    private void DeactivateAllSelectionModes()
    {
        for (int i = 0; i < _animalSelectOn.Length; i++)
        {
            _animalSelectOn[i].SetActive(false);
            _animalSelectOff[i].SetActive(true);
            _mousePoint.animalSelection[i] = false;
        }

        _treeSelectOn.SetActive(false);
        _treeSelectOff.SetActive(true);
        _mousePoint.isTreeActive = false;

        _excavatorSelectOn.SetActive(false);
        _excavatorSelectOff.SetActive(true);
        _mousePoint.isExcavatorActive = false;
    }

    private void RefreshTreePlaneVisibility(System.Func<int, bool> shouldShow)
    {
        for (int i = 0; i < _treePlaneCache.Length; i++)
        {
            bool show = shouldShow(i);
            _treePlaneCache[i].Renderer.enabled = show;
            _treePlaneCache[i].Animator.enabled = show;
            if (show)
                _treePlaneCache[i].Animator.Play("Tree_Plane", -1, 0);
        }
    }

    // =========================================================
    // Coroutines
    // =========================================================

    private IEnumerator DelayedSkyColorReset(float delay)
    {
        yield return new WaitForSeconds(delay);
        _serialRW.SendSerialData("0");
    }

    private IEnumerator DelayedSceneReload(float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(0);
    }
}
