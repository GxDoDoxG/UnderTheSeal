using UnityEngine;

/// <summary>
/// 追逐戰專用致死區（放在錯誤岔路盡頭、或掉下去的陷阱）。
/// 搭配 PlayerTrigger.onPlayerEnter 呼叫 Kill() → 觸發 OnChaseCaught 回長廊起點重來。
/// </summary>
public class ChaseKillZone : MonoBehaviour
{
    public void Kill()
    {
        if (GameManager.PlayerHidden) return;
        GameEvents.ChaseCaught();
    }
}