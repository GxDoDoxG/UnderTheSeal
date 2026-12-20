using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家的物品欄（兩套合併後的版本）：
///   道具：4 格，切換／使用（藍飲料加速、綠飲料回體力、馬克杯丟出去）
///   鑰匙：另外記 id（A~D、Exit），不佔格子；對著門互動就會用
/// 被抓或新的一天：鑰匙清空。
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    [Header("容量設定")]
    [SerializeField] private int maxSlots = 4;

    [Header("馬克杯投擲設定")]
    [SerializeField] private ThrownMug mugPrefab;
    [SerializeField] private Transform throwOrigin;
    [SerializeField] private float throwForce = 12f;
    [SerializeField] private float upwardBoost = 1.5f;

    public List<ItemType> Items { get; } = new List<ItemType>();
    public int SelectedIndex { get; private set; } = -1;
    public ItemType? CurrentItem => (SelectedIndex >= 0 && SelectedIndex < Items.Count) ? Items[SelectedIndex] : (ItemType?)null;

    public IReadOnlyCollection<string> Keys => keys;

    public event Action OnInventoryChanged;

    private readonly HashSet<string> keys = new HashSet<string>();
    private PlayerControls _controls;
    private PlayerControllerAndStamina _playerController;
    private Camera _mainCamera;

    private void Awake()
    {
        _controls = new PlayerControls();
        _playerController = GetComponent<PlayerControllerAndStamina>();
        _mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        _controls.GamePlay.Enable();
        _controls.GamePlay.PreItem.performed += OnPrevItem;
        _controls.GamePlay.NextItem.performed += OnNextItem;
        _controls.GamePlay.UseItem.performed += OnUseItem;
        GameEvents.OnPlayerCaught += ClearKeys;
        GameEvents.OnDayStart += OnDayStart;
    }

    private void OnDisable()
    {
        _controls.GamePlay.PreItem.performed -= OnPrevItem;
        _controls.GamePlay.NextItem.performed -= OnNextItem;
        _controls.GamePlay.UseItem.performed -= OnUseItem;
        _controls.GamePlay.Disable();
        GameEvents.OnPlayerCaught -= ClearKeys;
        GameEvents.OnDayStart -= OnDayStart;
    }

    private void OnDestroy()
    {
        _controls?.Dispose();
    }

    private void OnPrevItem(InputAction.CallbackContext ctx) => SwitchItem(-1);
    private void OnNextItem(InputAction.CallbackContext ctx) => SwitchItem(1);
    private void OnUseItem(InputAction.CallbackContext ctx) => UseCurrentItem();
    private void OnDayStart(int day) => ClearKeys();

    // ───────────────────────── 鑰匙 ─────────────────────────

    public bool HasKey(string keyId) => !string.IsNullOrEmpty(keyId) && keys.Contains(keyId);

    public bool AddKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId))
        {
            Debug.LogWarning("[物品欄] 撿到沒有 keyId 的鑰匙");
            return false;
        }
        keys.Add(keyId);
        Debug.Log($"[物品欄] 拿到鑰匙：{keyId}");
        OnInventoryChanged?.Invoke();
        return true;
    }

    private void ClearKeys()
    {
        keys.Clear();
        OnInventoryChanged?.Invoke();
    }

    // ───────────────────────── 道具 ─────────────────────────

    public bool AddItem(ItemType item)
    {
        if (Items.Count >= maxSlots)
        {
            Debug.Log("[物品欄] 物品欄已滿，無法撿取！");
            return false;
        }

        Items.Add(item);
        if (SelectedIndex == -1) SelectedIndex = 0;

        Debug.Log($"[物品欄] 撿到：{ItemHelper.GetDisplayName(item)}（目前選中：{GetCurrentItemName()}）");
        OnInventoryChanged?.Invoke();
        return true;
    }

    public void SwitchItem(int direction)
    {
        if (Items.Count == 0)
        {
            SelectedIndex = -1;
            return;
        }

        SelectedIndex = (SelectedIndex + direction + Items.Count) % Items.Count;
        Debug.Log($"[物品欄] 切換為 [{SelectedIndex + 1}/{Items.Count}]：{GetCurrentItemName()}");
        OnInventoryChanged?.Invoke();
    }

    public void UseCurrentItem()
    {
        if (CurrentItem == null)
        {
            Debug.Log("[物品欄] 目前手上沒有道具");
            return;
        }

        bool consumed = false;
        switch (CurrentItem.Value)
        {
            case ItemType.BlueDrink:
                if (_playerController != null)
                {
                    _playerController.ApplySpeedBoost(1.5f, 5f);
                    Debug.Log("[道具使用] 喝下藍色飲料！移動速度提升 5 秒");
                    consumed = true;
                }
                break;

            case ItemType.GreenDrink:
                if (_playerController != null)
                {
                    _playerController.RestoreFullStamina();
                    Debug.Log("[道具使用] 喝下綠色飲料！體力已回滿");
                    consumed = true;
                }
                break;

            case ItemType.Mug:
                consumed = ThrowMug();
                break;
        }

        if (consumed) ConsumeSelectedItem();
    }

    private bool ThrowMug()
    {
        if (mugPrefab == null)
        {
            Debug.LogWarning("[馬克杯] 尚未指定 Mug Prefab！");
            return false;
        }

        Transform origin = throwOrigin != null ? throwOrigin : (_mainCamera != null ? _mainCamera.transform : transform);
        Vector3 forward = origin.forward;
        const float spawnOffset = 0.6f;
        Vector3 spawnPos = origin.position + forward * spawnOffset;
        if (Physics.Raycast(origin.position, forward, out RaycastHit hit, spawnOffset, ~0, QueryTriggerInteraction.Ignore))
        {
            // 沿法線退回 0.1f，避免貼牆或斜牆投擲時生成在牆體內
            spawnPos = hit.point + hit.normal * 0.1f;
        }
        Vector3 dir = (forward + Vector3.up * (upwardBoost / Mathf.Max(throwForce, 0.1f))).normalized;

        ThrownMug mug = Instantiate(mugPrefab, spawnPos, origin.rotation);
        mug.Launch(dir, throwForce, gameObject);
        Debug.Log("[道具使用] 丟出馬克杯！");
        return true;
    }

    public void ConsumeSelectedItem() => RemoveItemAt(SelectedIndex);

    /// <summary>道具和鑰匙全部清空（遊戲從第 1 天重來時 GameManager 呼叫）</summary>
    public void ClearAll()
    {
        Items.Clear();
        SelectedIndex = -1;
        keys.Clear();
        OnInventoryChanged?.Invoke();
    }

    public void RemoveItemAt(int index)
    {
        if (index < 0 || index >= Items.Count) return;

        Items.RemoveAt(index);

        if (Items.Count == 0) SelectedIndex = -1;
        else if (SelectedIndex >= Items.Count) SelectedIndex = Items.Count - 1;
        else if (index < SelectedIndex) SelectedIndex--;

        OnInventoryChanged?.Invoke();
    }

    public string GetCurrentItemName()
    {
        return CurrentItem.HasValue ? ItemHelper.GetDisplayName(CurrentItem.Value) : "None";
    }
}
