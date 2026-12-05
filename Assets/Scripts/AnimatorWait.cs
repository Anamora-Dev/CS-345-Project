using System.Collections;
using UnityEngine;

/// Shared by Toaster and EspressoMachine:
/// jump straight to an Animator state, then wait until it has played through once.
public static class AnimatorWait
{
    public static IEnumerator PlayAndWait(Animator animator, string state, float timeout = 10f)
    {
        animator.Play(state, 0, 0f);
        animator.Update(0f); // apply the Play() this frame so the check below is accurate

        if (!animator.GetCurrentAnimatorStateInfo(0).IsName(state))
        {
            Debug.LogError($"Animator '{animator.name}' has no state named '{state}' on layer 0.", animator);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < timeout)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);

            // Done when the clip has played once, or the Animator already moved on
            // (e.g. an exit transition back to Idle).
            if (!info.IsName(state) || info.normalizedTime >= 1f)
                yield break;

            elapsed += Time.deltaTime;
            yield return null;
        }

        Debug.LogWarning($"'{state}' never finished on '{animator.name}'. Is Loop Time on for its clip?", animator);
    }
}
