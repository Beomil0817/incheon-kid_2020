using UnityEngine;

public class MousePoint : MonoBehaviour
{
    private Camera _camera;

    public GameUIManager btnScript;

    public bool[] animalSelection;
    public int[] animalLimits;
    public int maxAnimals;

    public bool isTreeActive = false;
    public bool isExcavatorActive = false;

    public GameObject treeDestroyPrefab;
    public Transform treeDestroyParent;

    public int[] Limit => animalLimits;

    private void Awake()
    {
        _camera = GetComponent<Camera>();

        if (btnScript == null)
        {
            Debug.LogError($"[{nameof(MousePoint)}] btnScript is not assigned.");
        }
    }

    private void Update()
    {
        if (!Input.GetMouseButtonDown(0)) return;

        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity))
        {
            Vector3 targetPos = hit.point;

            for (int i = 0; i < animalSelection.Length; i++)
            {
                if (animalSelection[i] && animalLimits[i] < maxAnimals)
                {
                    btnScript.SpawnAnimal(i, targetPos);
                    animalLimits[i]++;
                }
            }

            HandleTreeActions(hit);
        }
    }

    private void HandleTreeActions(RaycastHit hit)
    {
        if (!hit.collider.CompareTag("Tree")) return;

        if (isTreeActive && hit.collider.transform.childCount < 1)
        {
            btnScript.Tree_Clone(Vector3.zero, hit.collider.transform);
            ToggleTreeComponents(hit.collider.gameObject, false);
        }
        else if (isExcavatorActive && hit.collider.transform.childCount == 1)
        {
            ClearChildren(hit.collider.transform);
            ToggleTreeComponents(hit.collider.gameObject, false);
            SpawnDestructionEffect(hit.collider.transform.position);
        }
    }

    private void ToggleTreeComponents(GameObject tree, bool state)
    {
        MeshRenderer renderer = tree.GetComponent<MeshRenderer>();
        Animator animator = tree.GetComponent<Animator>();

        if (renderer != null) renderer.enabled = state;
        if (animator != null) animator.enabled = state;
    }

    private void ClearChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            Destroy(child.gameObject);
        }
    }

    private void SpawnDestructionEffect(Vector3 position)
    {
        if (treeDestroyPrefab == null || treeDestroyParent == null) return;

        GameObject destroyClone = Instantiate(treeDestroyPrefab);
        destroyClone.transform.position = new Vector3(position.x, 1, position.z);
        destroyClone.transform.SetParent(treeDestroyParent);
    }
}