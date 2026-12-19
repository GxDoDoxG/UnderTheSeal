using System;
using UnityEngine;

// =====================================================================
// 全專案共用：道具種類、所有介面、全域事件
// =====================================================================

/// <summary>
/// 道具種類（櫃子內容、地上的道具、物品欄共用這一個）。
/// ⚠ 數字不要改：prefab 上存的是數字，改了 prefab 會變成別的道具。
/// </summary>
public enum ItemType
{
    BlueDrink = 0,  // 藍色飲料：短時間加速
    GreenDrink = 1, // 綠色飲料：瞬間回滿體力
    Mug = 2,        // 馬克杯：丟出去讓怪物暈眩
    Key = 3,        // 鑰匙（房門 A~D、出口 Exit，用 keyId 區分）
    Empty = 4       // 空櫃子
}

public static class ItemHelper
{
    public static string GetDisplayName(ItemType type)
    {
        switch (type)
        {
            case ItemType.BlueDrink: return "Blue Drink(Speed)";
            case ItemType.GreenDrink: return "Green Drink(Stamina)";
            case ItemType.Mug: return "Mug";
            case ItemType.Key: return "Key";
            default: return type.ToString();
        }
    }
}

// ───────────────────────── 介面 ─────────────────────────

/// <summary>可以被玩家互動的東西（門、櫃子、地上的道具）</summary>
public interface IInteractable
{
    string PromptText { get; }
    void Interact(PlayerInteractor interactor);
}

/// <summary>可以被暈眩的東西（怪物）。馬克杯砸到時呼叫。</summary>
public interface IStunnable
{
    void Stun(float duration);
}

/// <summary>怪物的狀態（徘徊、追緝、停留、暈眩、抓到玩家）</summary>
public interface IMonsterState
{
    string Name { get; }
    bool ReactsToPlayer { get; } // 這個狀態下看到玩家要不要追
    bool ReactsToSound { get; }  // 這個狀態下聽到聲音要不要去看
    void Enter(MonsterBrain m);
    void Tick(MonsterBrain m);
    void Exit(MonsterBrain m);
}

// ───────────────────────── 全域事件 ─────────────────────────

/// <summary>
/// 全域事件。發事件的人不用知道誰在聽，聽的人自己 += / -=（一定要成對）。
/// </summary>
public static class GameEvents
{
    /// <summary>新的一天開始（參數：第幾天）。道具刷新、門重置、怪物出現與否都聽這個。</summary>
    public static event Action<int> OnDayStart;

    /// <summary>玩家被怪物抓到（Jumpscare 演完後）。道具刷新、門重置、清鑰匙、怪物回起點都聽這個。</summary>
    public static event Action OnPlayerCaught;

    /// <summary>玩家在追逐戰中被追逐怪抓到。GameManager 送回長廊起點、追逐戰重置。</summary>
    public static event Action OnChaseCaught;

    public static event Action<Cabinet> OnCabinetOpened;
    public static event Action<string> OnDoorOpened;

    /// <summary>發出聲音（參數：位置）。開門、開櫃子時發，怪物判斷距離和區域後決定要不要衝過去。</summary>
    public static event Action<Vector3> OnNoise;

    public static void DayStart(int day) => OnDayStart?.Invoke(day);
    public static void PlayerCaught() => OnPlayerCaught?.Invoke();
    public static void ChaseCaught() => OnChaseCaught?.Invoke();
    public static void CabinetOpened(Cabinet c) => OnCabinetOpened?.Invoke(c);
    public static void DoorOpened(string keyId) => OnDoorOpened?.Invoke(keyId);
    public static void Noise(Vector3 position) => OnNoise?.Invoke(position);

    // 關掉 Domain Reload 時，static 事件不會自動清空，這裡手動清
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        OnDayStart = null;
        OnPlayerCaught = null;
        OnChaseCaught = null;
        OnCabinetOpened = null;
        OnDoorOpened = null;
        OnNoise = null;
    }
}
