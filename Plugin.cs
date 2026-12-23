using System;
using System.Collections.Generic;
using BepInEx;
using Footlong;
using Footlong.Content;
using HarmonyLib;

[BepInPlugin(Id, "Conventional Dispenser Ammo", "1.1.2")]
[HarmonyPatch]
public sealed class DispenserAmmo : BaseUnityPlugin
{
    const string Id = "local.retubed.dispenserammo";
    const string Root = "extref://footlong.base/Round_";
    static readonly HashSet<string> choices = new HashSet<string>(StringComparer.Ordinal)
    {
        Root + "22Hornet_FMJ_M65", Root + "22WMR_FMJ_40gr",
        Root + "32ACP_FMJ_71gr", Root + "357SIG_FMJ_125gr",
        Root + "380ACP_FMJ_95gr", Root + "38Special_FMJ_130gr",
        Root + "40SW_FMJ_180gr", Root + "45ACP_FMJ_M1911",
        Root + "9x19mm_FMJ_115gr", Root + "57x28_FMJ_SS192",
        Root + "545x39mm_FMJ_7N6_PS", Root + "556x45mm_FMJ_M193",
        Root + "762x39mm_FMJ_M67", Root + "762x51mm_FMJ_M80",
        Root + "762x54mmR_FMJ_PS", Root + "8x50mmR_FMJ_BalleM",
        Root + "338LapuaMagnum_FMJ_250gr", Root + "50BMG_FMJ_M33",
        // These calibers have no FMJ asset in the base game.
        Root + "22LR_StandardVelocity40grLRN", Root + "22Short_LRN",
        Root + "357Magnum_JSP_158gr", Root + "41Short_Lead",
        Root + "455Webley_LRN_MkII", Root + "45_70Govt_LRNFP",
        Root + "500SW_SJSP_325gr", Root + "50RemingtonBlackPowder_LRN_M1868",
        Root + "577_450MartiniHenry_LRN_Mk2", Root + "9mmBelgian_LRN",
        // Shell lengths are separate RoundTypeDefs.
        Root + "12GA_1_75_No4Buck", Root + "12GA_2_75_00Buck",
        Root + "12GA_3_5_00BuckMagnum", Root + "16GA_2_75_No1Buck",
        Root + "20GA_2_75_00Buck", Root + "410Bore_000Buck"
    };

    void Awake()
    {
        new Harmony(Id).PatchAll(typeof(DispenserAmmo).Assembly);
        Logger.LogInfo("Conventional Dispenser Ammo ready");
    }

    [HarmonyPatch]
    static class Selection
    {
        static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(TippyTerminal), "TryGetFrangibleRound");
            yield return AccessTools.Method(typeof(TippyTerminalOld), "TryGetFrangibleRound");
        }

        static bool Prefix(RoundTypeDef __0, ref ItemRoundDef __1, ref bool __result)
        {
            foreach (var round in ItemDb.GetRoundTypeRounds(__0))
            {
                if (!round || !round.Item || !choices.Contains(round.Item.RefId.RefId)) continue;
                __1 = round;
                __result = true;
                return false;
            }
            return true; // Preserve vanilla behavior for unrecognized modded calibers.
        }
    }

    // Avoid a second random substitution after the selected ammo is displayed.
    [HarmonyPrefix, HarmonyPatch(typeof(TippyTerminal), "SpawnRoundForSelectedLoadable")]
    static void Loose(ref float ___chaffWeatherBadRoundChance, ref float ___chaffWeatherGoodRoundChance)
    {
        ___chaffWeatherBadRoundChance = ___chaffWeatherGoodRoundChance = 0f;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(TippyTerminal), "LoadRoundInSelectedLoadable")]
    static void Fill(ref float ___chaffWeatherGoodRoundChance)
    {
        ___chaffWeatherGoodRoundChance = 0f;
    }
}
