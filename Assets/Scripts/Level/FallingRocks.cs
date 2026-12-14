using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 落石：把石頭（cubes）放在這個物件底下當子物件，擺在半空。
///   平常固定不動；Drop() 時全部受重力掉下來（例如 PlayerTrigger 的 onPlayerEnter 呼叫）
///   被抓、新的一天：回到原位，追逐戰重來時可以再掉一次
/// 擋路的透明牆另外放（一直都在），這支只負責畫面。
/// 子物件沒有 Rigidbody 會自動加；cube 本身要有 Collider 才會落在地上。
/// </summary>
public class FallingRocks : MonoBehaviour
{
    [Tooltip("每顆石頭之間隔幾秒掉（0 = 同時掉）")]
    public float delayBetween = 0.05f;

    [Tooltip("選填：落石音效")]
    public AudioSource audioSource;
    public AudioClip clip;

    Rigidbody[] rocks;
    Vector3[] startPositions;
    Quaternion[] startRotations;

    void Awake()
    {
        var list = new List<Rigidbody>();
        foreach (Transform child in transform)
        {
            var rb = child.GetComponent<Rigidbody>();
            if (rb == null) rb = child.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true; // 掉之前固定在半空
            list.Add(rb);
        }

        rocks = list.ToArray();
        startPositions = new Vector3[rocks.Length];
        startRotations = new Quaternion[rocks.Length];
        for (int i = 0; i < rocks.Length; i++)
        {
            startPositions[i] = rocks[i].transform.position;
            startRotations[i] = rocks[i].transform.rotation;
        }
    }

    void OnEnable()
    {
        GameEvents.OnPlayerCaught += ResetRocks;
        GameEvents.OnDayStart += OnDayStart;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerCaught -= ResetRocks;
        GameEvents.OnDayStart -= OnDayStart;
    }

    void OnDayStart(int day) => ResetRocks();

    public void Drop()
    {
        StopAllCoroutines();
        StartCoroutine(DropRoutine());
    }

    IEnumerator DropRoutine()
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);

        foreach (var rb in rocks)
        {
            rb.isKinematic = false;
            rb.WakeUp();
            if (delayBetween > 0f) yield return new WaitForSeconds(delayBetween);
        }
    }

    public void ResetRocks()
    {
        StopAllCoroutines();
        for (int i = 0; i < rocks.Length; i++)
        {
            if (!rocks[i].isKinematic)
            {
                rocks[i].linearVelocity = Vector3.zero;
                rocks[i].angularVelocity = Vector3.zero;
            }
            rocks[i].isKinematic = true;
            rocks[i].transform.SetPositionAndRotation(startPositions[i], startRotations[i]);
        }
    }
}
