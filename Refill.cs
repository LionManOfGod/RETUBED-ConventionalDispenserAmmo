using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Footlong;
using Footlong.Content;
using HarmonyLib;
using UnityEngine;

[HarmonyPatch]
internal static class Refill
{
    const float Rate = 3f;

    // Only for the length of the call, so switching the mod off gives the game's own speed.
    [HarmonyPrefix, HarmonyPatch(typeof(TippyTerminal), "UpdateInteraction")]
    static void LooseRate(ref float ____roundSpawnRate, out float __state)
    {
        __state = ____roundSpawnRate;
        if (DispenserAmmo.On) ____roundSpawnRate *= Rate;
    }

    [HarmonyFinalizer, HarmonyPatch(typeof(TippyTerminal), "UpdateInteraction")]
    static void OwnRate(ref float ____roundSpawnRate, float __state) => ____roundSpawnRate = __state;

    // Redirect only the two terminals' calls. The original TryLoad still handles
    // capacity and compatibility, and the terminal charges only on success.
    [HarmonyPatch]
    static class MachineLoad
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(TippyTerminal), "LoadRoundInSelectedLoadable");
            yield return AccessTools.Method(typeof(TippyTerminalOld), "LoadRoundInSelectedLoadable");
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
        {
            var original = AccessTools.Method(typeof(ILoadable), nameof(ILoadable.TryLoad));
            var replacement = AccessTools.Method(typeof(Refill), nameof(Insert));
            foreach (var op in code)
            {
                if (op.Calls(original))
                {
                    op.opcode = OpCodes.Call;
                    op.operand = replacement;
                }
                yield return op;
            }
        }
    }

    static readonly AccessTools.FieldRef<Magazine,float> Align = AccessTools.FieldRefAccess<Magazine,float>("roundAlignDurationOriginal");
    static readonly AccessTools.FieldRef<Magazine,float> Push = AccessTools.FieldRefAccess<Magazine,float>("roundInsertDurationOriginal");
    static readonly AccessTools.FieldRef<Magazine,float> End = AccessTools.FieldRefAccess<Magazine,float>("roundEndDurationOriginal");
    static readonly AccessTools.FieldRef<StripperClip,RoundInsertAnimator> Animator = AccessTools.FieldRefAccess<StripperClip,RoundInsertAnimator>("_insertAnimator");
    static readonly AccessTools.FieldRef<RevolverSpeedloader,int> Pending = AccessTools.FieldRefAccess<RevolverSpeedloader,int>("_justLoadedRounds");
    static readonly AccessTools.FieldRef<RevolverSpeedloader,BoolTimer> Timer = AccessTools.FieldRefAccess<RevolverSpeedloader,BoolTimer>("_recentlyLoaded");

    internal static bool Insert(ILoadable target, RoundData round, Transform pose, InteractionHand hand)
    {
        if (!DispenserAmmo.On) return target.TryLoad(round, pose, hand);
        if (target is Magazine mag)
        {
            if (mag.RoundInsertAnimatorPlaying) return false;
            float align = Align(mag), push = Push(mag), end = End(mag);
            try
            {
                Align(mag) = align / Rate;
                Push(mag) = push / Rate;
                End(mag) = end / Rate;
                return target.TryLoad(round, pose, hand);
            }
            finally
            {
                Align(mag) = align;
                Push(mag) = push;
                End(mag) = end;
            }
        }
        if (target is StripperClip clip)
        {
            var a = Animator(clip);
            if (a.playing) return false;
            Restore(a);
            var timing = new Timing(a);
            clips.Add(a, timing);
            a.alignDuration /= Rate;
            a.insertDuration /= Rate;
            a.endDuration /= Rate;
            try { return target.TryLoad(round, pose, hand); }
            finally { if (!a.playing) Restore(a); }
        }
        bool loaded = target.TryLoad(round, pose, hand);
        if (loaded && target is RevolverSpeedloader loader)
        {
            // Update normally consumes this counter to start a 0.2 second timer.
            Pending(loader) = 0;
            Timer(loader).Set(0.2f / Rate);
        }
        return loaded;
    }

    sealed class Timing
    {
        internal readonly float align, push, end;
        internal Timing(RoundInsertAnimator a)
        {
            align = a.alignDuration;
            push = a.insertDuration;
            end = a.endDuration;
        }
    }

    static readonly ConditionalWeakTable<RoundInsertAnimator,Timing> clips = new ConditionalWeakTable<RoundInsertAnimator,Timing>();

    static void Restore(RoundInsertAnimator a)
    {
        if (!clips.TryGetValue(a, out var t)) return;
        a.alignDuration = t.align;
        a.insertDuration = t.push;
        a.endDuration = t.end;
        clips.Remove(a);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(StripperClip), "Update")]
    static void FinishClip(RoundInsertAnimator ____insertAnimator)
    {
        if (!____insertAnimator.playing) Restore(____insertAnimator);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(RoundInsertAnimator), "CancelAnimation")]
    static void Cancel(RoundInsertAnimator __instance) => Restore(__instance);
}
