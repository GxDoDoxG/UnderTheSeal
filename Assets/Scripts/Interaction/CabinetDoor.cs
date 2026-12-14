using UnityEngine;

public class CabinetDoor : MonoBehaviour, IInteractable
{
    [Header("門板與旋轉設定")]
    [SerializeField] private Transform doorPivot;
    [SerializeField] private Vector3 openEulerAngles = new Vector3(0f, -90f, 0f);
    [SerializeField] private float openSpeed = 6f;

    [Header("提示文字")]
    [SerializeField] private string openPrompt = "打開櫃子";
    [SerializeField] private string closePrompt = "關上櫃子";

    public bool IsOpen { get; private set; }
    public string PromptText => IsOpen ? closePrompt : openPrompt;

    private Quaternion _closedRot;
    private Quaternion _openRot;

    private void Awake()
    {
        if (doorPivot == null)
        {
            doorPivot = transform;
        }

        _closedRot = doorPivot.localRotation;
        _openRot = _closedRot * Quaternion.Euler(openEulerAngles);
    }

    private void Update()
    {
        Quaternion targetRot = IsOpen ? _openRot : _closedRot;
        doorPivot.localRotation = Quaternion.Lerp(doorPivot.localRotation, targetRot, Time.deltaTime * openSpeed);
    }

    public void Interact(PlayerInteractor interactor)
    {
        IsOpen = !IsOpen;
        Debug.Log($"[櫃子] {(IsOpen ? "打開" : "關上")}了 {gameObject.name}");
    }
}