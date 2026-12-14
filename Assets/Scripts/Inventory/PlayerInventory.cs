using System;
using System.Collections.Generic;
using UnityEngine;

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
    public ItemType? CurrentItem => (SelectedIndex >= 0 && SelectedIndex < Items.Count) ? Items[SelectedIndex] : null;

    public event Action OnInventoryChanged;

    private PlayerControls _controls;
    private PlayerControllerAndStamina _playerController;
    private PlayerInteractor _interactor;
    private Camera _mainCamera;

    private void Awake()
    {
        _controls = new PlayerControls();
        _playerController = GetComponent<PlayerControllerAndStamina>();
        _interactor = GetComponent<PlayerInteractor>();
        _mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        _controls.GamePlay.Enable();
        _controls.GamePlay.PreItem.performed += _ => SwitchItem(-1);
        _controls.GamePlay.NextItem.performed += _ => SwitchItem(1);
        _controls.GamePlay.UseItem.performed += _ => UseCurrentItem();
    }

    private void OnDisable()
    {
        _controls.GamePlay.Disable();
    }

    public bool AddItem(ItemType item)
    {
        if (Items.Count >= maxSlots)
        {
            Debug.Log("[物品欄] 物品欄已滿，無法撿取！");
            return false;
        }

        Items.Add(item);
        if (SelectedIndex == -1)
        {
            SelectedIndex = 0;
        }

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

        ItemType item = CurrentItem.Value;
        bool consumed = false;

        switch (item)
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

            case ItemType.Key:
                Debug.Log("[道具使用] 鑰匙請對準上鎖的門按互動鍵開門。");
                break;
        }

        if (consumed)
        {
            ConsumeSelectedItem();
        }
    }

    private bool ThrowMug()
    {
        if (mugPrefab == null)
        {
            Debug.LogWarning("[馬克杯] 尚未指定 Mug Prefab！");
            return false;
        }

        Transform origin = throwOrigin != null ? throwOrigin : (_mainCamera != null ? _mainCamera.transform : transform);
        Vector3 spawnPos = origin.position + origin.forward * 0.6f;
        Vector3 dir = (origin.forward + Vector3.up * (upwardBoost / Mathf.Max(throwForce, 0.1f))).normalized;

        ThrownMug mug = Instantiate(mugPrefab, spawnPos, origin.rotation);
        mug.Launch(dir, throwForce, gameObject);
        Debug.Log("[道具使用] 丟出馬克杯！");
        return true;
    }

    public void ConsumeSelectedItem()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Items.Count) return;

        Items.RemoveAt(SelectedIndex);
        if (Items.Count == 0)
        {
            SelectedIndex = -1;
        }
        else if (SelectedIndex >= Items.Count)
        {
            SelectedIndex = Items.Count - 1;
        }

        OnInventoryChanged?.Invoke();
    }
    public void RemoveItemAt(int index)
{
    if (index < 0 || index >= Items.Count) return;

    Items.RemoveAt(index);

    if (Items.Count == 0)
    {
        SelectedIndex = -1;
    }
    else if (SelectedIndex >= Items.Count)
    {
        SelectedIndex = Items.Count - 1;
    }
    else if (index < SelectedIndex)
    {
        SelectedIndex--;
    }

    OnInventoryChanged?.Invoke();
}

    public string GetCurrentItemName()
    {
        return CurrentItem.HasValue ? ItemHelper.GetDisplayName(CurrentItem.Value) : "無";
    }
}