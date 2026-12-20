using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WrongPathKillZone : MonoBehaviour
{
    int playerCount;
    bool monsterPassed;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnEnable()
    {
        GameEvents.OnChaseCaught += ResetZone;
        GameEvents.OnDayStart += OnDayStart;
    }

    void OnDisable()
    {
        GameEvents.OnChaseCaught -= ResetZone;
        GameEvents.OnDayStart -= OnDayStart;
    }

    void OnDayStart(int day) => ResetZone();

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            playerCount++;
            if (monsterPassed) Kill();
            return;
        }

        ChaseMonster monster = other.GetComponentInParent<ChaseMonster>();
        if (monster != null && monster.IsRunning)
        {
            monsterPassed = true;
            if (playerCount > 0) Kill();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            playerCount = Mathf.Max(0, playerCount - 1);
    }

    void Kill()
    {
        ResetZone();
        GameEvents.ChaseCaught();
    }

    public void ResetZone()
    {
        playerCount = 0;
        monsterPassed = false;
    }
}