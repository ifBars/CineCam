using System.Collections.Generic;
using UnityEngine;

namespace CineCam.Services.Animation
{
    public sealed class AnimationControlService
    {
        public AnimationTarget GetTarget(Transform root)
        {
            if (root == null)
            {
                return AnimationTarget.Unavailable("Animation root is null.");
            }

            Animator animator = root.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                return AnimationTarget.ForAnimator(root, animator);
            }

            UnityEngine.Animation animation = root.GetComponentInChildren<UnityEngine.Animation>(true);
            if (animation != null)
            {
                return AnimationTarget.ForLegacyAnimation(root, animation);
            }

            return AnimationTarget.Unavailable("No Animator or Animation component was found.");
        }

        public IReadOnlyList<string> ListClips(AnimationTarget target)
        {
            var names = new List<string>();
            if (target == null || !target.IsAvailable)
            {
                return names;
            }

            if (target.Animator != null && target.Animator.runtimeAnimatorController != null)
            {
                AnimationClip[] clips = target.Animator.runtimeAnimatorController.animationClips;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null)
                    {
                        names.Add(clips[i].name);
                    }
                }
            }

            if (target.LegacyAnimation != null)
            {
                foreach (AnimationState state in target.LegacyAnimation)
                {
                    if (state != null && !string.IsNullOrWhiteSpace(state.name))
                    {
                        names.Add(state.name);
                    }
                }
            }

            return names;
        }

        public bool Play(AnimationTarget target, string clipName)
        {
            if (target == null || !target.IsAvailable || string.IsNullOrWhiteSpace(clipName))
            {
                return false;
            }

            if (target.Animator != null)
            {
                target.Animator.Play(clipName);
                return true;
            }

            if (target.LegacyAnimation != null)
            {
                return target.LegacyAnimation.Play(clipName);
            }

            return false;
        }

        public bool CrossFade(AnimationTarget target, string clipName, float duration)
        {
            if (target == null || !target.IsAvailable || string.IsNullOrWhiteSpace(clipName))
            {
                return false;
            }

            if (target.Animator != null)
            {
                target.Animator.CrossFade(clipName, duration);
                return true;
            }

            if (target.LegacyAnimation != null)
            {
                target.LegacyAnimation.CrossFade(clipName, duration);
                return true;
            }

            return false;
        }

        public void Stop(AnimationTarget target)
        {
            if (target?.LegacyAnimation != null)
            {
                target.LegacyAnimation.Stop();
            }
        }

        public bool SampleAtNormalizedTime(AnimationTarget target, string clipName, float normalizedTime)
        {
            if (target == null || !target.IsAvailable || string.IsNullOrWhiteSpace(clipName))
            {
                return false;
            }

            float clampedTime = Mathf.Clamp01(normalizedTime);

            if (target.Animator != null)
            {
                target.Animator.Play(clipName, 0, clampedTime);
                target.Animator.Update(0f);
                return true;
            }

            if (target.LegacyAnimation != null)
            {
                AnimationState state = target.LegacyAnimation[clipName];
                if (state == null || state.clip == null)
                {
                    return false;
                }

                state.normalizedTime = clampedTime;
                state.enabled = true;
                state.clip.SampleAnimation(target.Root.gameObject, state.clip.length * clampedTime);
                return true;
            }

            return false;
        }
    }

    public sealed class AnimationTarget
    {
        private AnimationTarget(Transform root, Animator animator, UnityEngine.Animation legacyAnimation, string unavailableReason)
        {
            Root = root;
            Animator = animator;
            LegacyAnimation = legacyAnimation;
            UnavailableReason = unavailableReason;
        }

        public Transform Root { get; }
        public Animator Animator { get; }
        public UnityEngine.Animation LegacyAnimation { get; }
        public string UnavailableReason { get; }
        public bool IsAvailable => Animator != null || LegacyAnimation != null;

        public static AnimationTarget ForAnimator(Transform root, Animator animator)
        {
            return new AnimationTarget(root, animator, null, null);
        }

        public static AnimationTarget ForLegacyAnimation(Transform root, UnityEngine.Animation animation)
        {
            return new AnimationTarget(root, null, animation, null);
        }

        public static AnimationTarget Unavailable(string reason)
        {
            return new AnimationTarget(null, null, null, reason);
        }
    }
}
