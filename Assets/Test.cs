using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class MonsterAnimTest : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] float walkSpeed = 1.5f;
    [SerializeField] float runSpeed = 500f;
    [SerializeField] float acceleration = 3f;
    [SerializeField] bool moveForward = true;

    float targetSpeed = 0f;
    float currentSpeed = 0f;
    string step = "";

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();

        var agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;

        var ai = GetComponent("MonsterAI") as Behaviour;
        if (ai != null) ai.enabled = false;
    }

    IEnumerator Start()
    {
        while (true)
        {
            yield return Step("Idle", 0f, 2f);
            yield return Step("Walk", walkSpeed, 3f);
            yield return Step("Run", runSpeed, 3f);
            yield return Step("Slow down", 0f, 1.5f);

            step = "Attack";
            animator.SetTrigger("Attack");
            yield return new WaitForSeconds(2.5f);

            yield return Step("Idle", 0f, 2f);
            transform.Rotate(0f, 180f, 0f);
        }
    }

    IEnumerator Step(string name, float speed, float duration)
    {
        step = name;
        targetSpeed = speed;
        yield return new WaitForSeconds(duration);
    }

    void Update()
    {
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
        animator.SetFloat("Speed", currentSpeed);

        if (moveForward)
        {
            transform.position += transform.forward * currentSpeed * Time.deltaTime;
        }
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 32 };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 20, 600, 50), step + "    Speed: " + currentSpeed.ToString("0.0"), style);
    }
}