// JumpClipPlayer.cs - plays a mount's hand-made jump clip

using System.Collections;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     Plays a mount's hand-made jump clip (D-040) on every client that sees the jump: a PlayableGraph with one
///     AnimationClipPlayable on the mount's Animator, its time driven by <see cref="JumpClipRules.NextTime" /> from the
///     real flight (the animator's synced "onGround" bool, so it works on the owner and on every other client alike).
///     Added at the key press (JumpSync), removed when the clip is over; the game's animator controller then plays on.
///     A mount without a jump clip (modded) keeps the game's pose.
/// </summary>
internal sealed class JumpClipPlayer : MonoBehaviour
{
    private const float PoseCheckSeconds = 0.5f;

    // ZSyncAnimation keeps an animator bool in the mount's ZDO as an int 1 / 0 at 438569 + its hash (decompiled
    // SetBool, Valheim 1.0.30);
    // the Animator's own parameter is NOT readable this way (lab a4jclip1: "on ground False" the whole jump, the clip
    // held 6 s)
    private static readonly int OnGroundZdoKey = 438569 + ZSyncAnimation.GetHash("onGround");
    private Animator _animator;
    private Character _character;
    private AnimationClipPlayable _clip;
    private float _elapsed;

    private PlayableGraph _graph;
    private float _held;
    private bool _leftGround;
    private float _nextPoseCheck;
    private float _poseAfterEvaluate;
    private float _time;
    private ZNetView _view;

    /// <summary>
    ///     What the last finished jump clip did on this client (lab hooks and logs), e.g. "WSADMounts_Lox_Jump: left
    ///     the ground True, held 0.10 s, ended".
    /// </summary>
    internal static string LastReport { get; set; } = "none";

    private void Update()
    {
        if (!_graph.IsValid())
        {
            if (ModLog.IsDue("JumpClipPlayer.noGraph", LogPace.Seldom))
            {
                ModLog.Verbose($"JumpClipPlayer: {name} has no graph (ended)");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("JumpClipPlayer.Update:53", LogPace.Often,
                        $"JumpClipPlayer.Update: returns (line 53; graph valid {_graph.IsValid()})");
                }

                return;
            }
        }

        bool onGround = OnGround();
        _leftGround |= !onGround && _time >= JumpClipRules.PushTime;
        _elapsed += Time.deltaTime;
        float next = JumpClipRules.NextTime(_time, Time.deltaTime, onGround, _leftGround, _elapsed);
        if (Mathf.Approximately(next, JumpClipRules.HoldTime) && Mathf.Approximately(_time, JumpClipRules.HoldTime))
        {
            _held += Time.deltaTime;
        }

        if (next < 0f)
        {
            End("clip over");
            Destroy(this);
            ModLog.Verbose($"JumpClipPlayer: {name} finished - {LastReport}");
            return;
        }

        _time = next;
        _clip.SetTime(_time);
        ModLog.Every("JumpClipPlayer.Update", LogPace.Quick,
            $"JumpClipPlayer: {name} at {_time:0.00}/{JumpClipRules.EndTime:0.00} s, on ground {onGround}, left " +
            $"ground {_leftGround}, held {_held:0.00} s");
    }

    /// <summary>
    ///     Evaluates the clip after the game's Animator (user report 2026-11-25: the jump did not look like the Blender
    ///     gifs). A probe logs the sum of every bone's local rotation right after our evaluation and at the end of the
    ///     frame. Expected outcome: equal when our clip is what is drawn.
    /// </summary>
    private void LateUpdate()
    {
        if (!_graph.IsValid() || _animator == null)
        {
            ModLog.Every("JumpClipPlayer.LateUpdate.idle", LogPace.Seldom,
                $"JumpClipPlayer.LateUpdate: {name} drew nothing - graph valid {_graph.IsValid()}, " +
                $"animator {(_animator != null ? "present" : "missing")} (no jump clip is playing, the game's " +
                $"own pose stays)");
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("JumpClipPlayer.LateUpdate:93", LogPace.Often,
                        $"JumpClipPlayer.LateUpdate: returns (line 93; graph valid {_graph.IsValid()}, " +
                        $"animator {_animator != null})");
                }

                return;
            }
        }

        // The game's Animator evaluates its controller between Update and LateUpdate and overwrote the pose we wrote in
        // Update (lab a6pose 2026-11-25: "the game's animator changed the pose after us" on every sample), so the clip
        // is evaluated here, after it.
        _graph.Evaluate(0f);
        ModLog.Every("JumpClipPlayer.LateUpdate", LogPace.Quick,
            $"JumpClipPlayer.LateUpdate: {name} drew the jump clip at {_time:0.00}/{JumpClipRules.EndTime:0.00} s " +
            $"after the game's animator ran (a pose written in Update is replaced by the animator)");
        _poseAfterEvaluate = PoseSum();
        if (Time.unscaledTime >= _nextPoseCheck)
        {
            _nextPoseCheck = Time.unscaledTime + PoseCheckSeconds;
            StartCoroutine(CheckPoseAtEndOfFrame());
        }
    }

    private void OnDestroy()
    {
        if (_graph.IsValid())
        {
            _graph.Destroy();
            ModLog.Verbose($"JumpClipPlayer.OnDestroy: {name} graph destroyed with the mount");
        }
    }

    /// <summary>
    ///     Starts the jump clip on this mount (again from the start when one is still playing). Expected outcome: true
    ///     when a clip plays.
    /// </summary>
    internal static bool StartOn(GameObject mount)
    {
        AnimationClip clip = mount != null ? HandMadeClips.JumpFor(mount.name) : null;
        Animator animator = mount != null ? mount.GetComponentInChildren<Animator>() : null;
        if (clip == null || animator == null)
        {
            ModLog.Verbose(
                $"JumpClipPlayer.StartOn: {(mount != null ? mount.name : "<none>")} keeps the game's pose " +
                $"(clip {clip != null}, animator {animator != null})");
            {
                bool returnedAt133 = clip != null && animator != null;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("JumpClipPlayer.StartOn:133", LogPace.Often,
                        $"JumpClipPlayer.StartOn: returns {returnedAt133} (line 133)");
                }

                return returnedAt133;
            }
        }

        BackwardWalkPlayer.StopOn(mount, "jump");
        JumpClipPlayer player = mount.GetComponent<JumpClipPlayer>() ?? mount.AddComponent<JumpClipPlayer>();
        player.Begin(animator, clip);
        bool playing = player._graph.IsValid() && player._graph.IsPlaying();
        ModLog.Verbose(
            $"JumpClipPlayer.StartOn: {mount.name} clip {clip.name} {clip.length:0.00} s -> playing {playing}");
        {
            bool returnedAt142 = playing;
            if (RuleLog.IsOn())
            {
                ModLog.Every("JumpClipPlayer.StartOn:142", LogPace.Often,
                    $"JumpClipPlayer.StartOn: returns {returnedAt142} (line 142)");
            }

            return returnedAt142;
        }
    }

    private void Begin(Animator animator, AnimationClip clip)
    {
        if (_graph.IsValid())
        {
            _graph.Destroy();
        }

        _animator = animator;
        _character = GetComponent<Character>();
        _view = GetComponent<ZNetView>();
        _graph = PlayableGraph.Create($"WSADMounts jump {name}");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var output = AnimationPlayableOutput.Create(_graph, "WSADMounts jump", animator);
        _clip = AnimationClipPlayable.Create(_graph, clip);
        _clip.SetApplyFootIK(false);
        output.SetSourcePlayable(_clip);
        _time = 0f;
        _elapsed = 0f;
        _held = 0f;
        _leftGround = false;
        _graph.Play();
        ModLog.State($"jump look of {name}", "none", clip.name, "jump pressed");
    }

    private IEnumerator CheckPoseAtEndOfFrame()
    {
        yield return new WaitForEndOfFrame();
        if (!_graph.IsValid() || _animator == null)
        {
            yield break;
        }

        float late = PoseSum();
        bool same = Mathf.Abs(late - _poseAfterEvaluate) < 0.0001f;
        string verdict = same ? "our clip is drawn" : "something changed the pose after us";
        string controller = _animator.runtimeAnimatorController != null
            ? _animator.runtimeAnimatorController.name
            : "none";
        ModLog.Info(
            $"JumpClipPlayer.Pose: {name} at {_time:0.00} s pose after our graph {_poseAfterEvaluate:0.0000}, " +
            $"end of frame {late:0.0000} -> {verdict} (controller {controller}, enabled {_animator.enabled})");
    }

    private float PoseSum()
    {
        float sum = 0f;
        int bones = 0;
        foreach (Transform bone in _animator.GetComponentsInChildren<Transform>())
        {
            Quaternion q = bone.localRotation;
            sum += q.x + q.y + q.z;
            bones++;
        }

        ModLog.Every("JumpClipPlayer.PoseSum", LogPace.Often,
            $"JumpClipPlayer.PoseSum: {name} {bones} bone(s), rotation sum {sum:0.0000} (compared before and after " +
            $"the end of the frame to see whether something replaced our pose; 0 bones means that check can tell " +
            $"nothing)");
        {
            float returnedAt203 = sum;
            if (RuleLog.IsOn())
            {
                ModLog.Every("JumpClipPlayer.PoseSum:203", LogPace.Often,
                    $"JumpClipPlayer.PoseSum: returns {returnedAt203} (line 203)");
            }

            return returnedAt203;
        }
    }

    /// <summary>
    ///     The mount stands on the ground: the owner asks the game's physics, every other client reads the synced
    ///     animator bool.
    /// </summary>
    private bool OnGround()
    {
        bool owner = _view != null && _view.IsValid() && _view.IsOwner();
        ZDO zdo = _view != null && _view.IsValid() ? _view.GetZDO() : null;
        bool result = owner && _character != null
            ? _character.IsOnGround()
            : zdo == null || zdo.GetInt(OnGroundZdoKey, 1) == 1;
        if (ModLog.IsDue("JumpClipPlayer.OnGround", 1d))
        {
            ModLog.Verbose($"JumpClipPlayer.OnGround: {name} owner {owner} -> {result}");
        }

        {
            bool returnedAt222 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Every("JumpClipPlayer.OnGround:222", LogPace.Often,
                    $"JumpClipPlayer.OnGround: returns {returnedAt222} (line 222)");
            }

            return returnedAt222;
        }
    }

    private void End(string why)
    {
        LastReport =
            $"{(_clip.IsValid() ? _clip.GetAnimationClip().name : "?")}: left the ground {_leftGround}, " +
            $"held {_held:0.00} s, {_elapsed:0.00} s, ended ({why})";
        if (_graph.IsValid())
        {
            _graph.Destroy();
        }

        ModLog.State($"jump look of {name}", "jump clip", "none", LastReport);
    }
}
