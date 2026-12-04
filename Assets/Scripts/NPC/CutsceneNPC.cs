using UnityEngine;

/// <summary>
/// Simple cutscene NPC. Attach to the Mage (Animator = MageAnimator)
/// or the Monster (Animator = MonsterAnimator).
/// The Idle state plays automatically as the controller's default state.
/// For the monster, call PlayRoar() (e.g. from a cutscene sequence or UI Event)
/// to fire the "Roar" trigger; the controller returns to Idle on its own.
/// </summary>
public class CutsceneNPC : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string roarTriggerName = "Roar";

    [Header("Optional: roar automatically when the scene starts (cutscene entry)")]
    [SerializeField] private bool roarOnStart = false;
    [SerializeField, Min(0f)] private float roarDelay = 0f;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    private void Start()
    {
        if (roarOnStart)
        {
            PlayRoar(roarDelay);
        }
    }

    /// <summary>Fires the Roar trigger immediately.</summary>
    public void PlayRoar()
    {
        PlayRoar(0f);
    }

    /// <summary>Fires the Roar trigger after the given delay.</summary>
    public void PlayRoar(float delay)
    {
        if (animator == null)
        {
            Debug.LogWarning($"[{name}] CutsceneNPC: no Animator assigned.", this);
            return;
        }

        if (delay <= 0f)
        {
            animator.SetTrigger(roarTriggerName);
        }
        else
        {
            StartCoroutine(RoarAfterDelay(delay));
        }
    }

    /// <summary>Cancels a pending roar (does not stop one already playing).</summary>
    public void CancelRoar()
    {
        StopAllCoroutines();
        if (animator != null)
        {
            animator.ResetTrigger(roarTriggerName);
        }
    }

    private System.Collections.IEnumerator RoarAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        animator.SetTrigger(roarTriggerName);
    }
}
