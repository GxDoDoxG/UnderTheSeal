using UnityEngine;
using UnityEngine.AI;

public class MonsterFootsteps : MonoBehaviour
{
    [Header("腳步聲 AudioSource（會自動 Loop，記得 Spatial Blend 設 1 = 3D）")]
    public AudioSource walkSource;
    public AudioSource runSource;

    [Header("判斷門檻")]
    public float moveThreshold = 0.2f;
    public float runSpeedThreshold = 3.2f;

    NavMeshAgent _agent;
    MonsterBrain _brain;
    ChaseMonster _chaseMonster;

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _brain = GetComponent<MonsterBrain>();
        _chaseMonster = GetComponent<ChaseMonster>();

        SetupSource(walkSource);
        SetupSource(runSource);
    }

    void SetupSource(AudioSource src)
    {
        if (src == null) return;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 1f; // 3D 方位音效
        src.Stop();
    }

    void Update()
    {
        bool moving = false;
        bool running = false;

        if (_chaseMonster != null)
        {
            moving = _chaseMonster.IsRunning && !ChaseMonster.IsJumpscaring;
            running = moving;
        }
        else if (_agent != null && _agent.enabled)
        {
            float speed = _agent.velocity.magnitude;
            moving = speed > moveThreshold;
            running = moving && ((_brain != null && _brain.Current is ChaseState) || speed >= runSpeedThreshold);
        }

        SetPlaying(walkSource, moving && !running);
        SetPlaying(runSource, running);
    }

    void OnDisable()
    {
        if (walkSource != null) walkSource.Stop();
        if (runSource != null) runSource.Stop();
    }

    void SetPlaying(AudioSource src, bool play)
    {
        if (src == null) return;
        if (play && !src.isPlaying) src.Play();
        else if (!play && src.isPlaying) src.Stop();
    }
}