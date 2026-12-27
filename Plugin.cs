using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using Footlong;
using Footlong.Content;
using HarmonyLib;
using TMPro;
using ConfigPage = Footlong.VendOS.ConfiguR.ConfiguR;

[BepInPlugin(Id, "Conventional Dispenser Ammo", "1.2.0")]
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

    // The small rounds, below .32.
    static readonly HashSet<string> small = new HashSet<string>(StringComparer.Ordinal)
    {
        Root + "22Short_LRN", Root + "22LR_StandardVelocity40grLRN", Root + "22WMR_FMJ_40gr"
    };

    public enum Kind { Off, Standard, Everything }
    static ConfigEntry<Kind> kind;
    static TMP_Text label;
    internal static bool On => kind.Value != Kind.Off;
    static bool Gives(string id) => kind.Value == Kind.Everything ? choices.Contains(id) : kind.Value == Kind.Standard && small.Contains(id);

    static void AddPage(ConfigPage page)
    {
        if (page.PortTabs.ContainsKey(Id)) return;
        page.PortAddPage(Id, "Dispenser ammo");
        var button = page.PortAddRow(Id, page.PortSettingButtonPrefab);
        label = button.GetComponentInChildren<TMP_Text>(true);
        button.onClick.AddListener(() => kind.Value = (Kind)(((int)kind.Value + 1) % 3));
        Name();
    }

    static void Name()
    {
        if (label) label.text = "Conventional ammo: " + (kind.Value == Kind.Off ? "off" : kind.Value == Kind.Standard ? "standard (.22s)" : "everything");
    }

    void OnDestroy() => ConfigPage.PortPagesRequested -= AddPage;

    void Awake()
    {
        kind = Config.Bind("General", "Conventional ammo", Kind.Everything,
            "Off: the game's own frangible rounds and speed. Standard: conventional .22 Short, .22 LR and .22 WMR, frangible for everything larger. Everything: the plainest conventional round of every caliber. Standard and Everything also fill three times faster.");
        kind.SettingChanged += (sender, change) => Name();
        ConfigPage.PortPagesRequested += AddPage;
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
                if (!round || !round.Item || !Gives(round.Item.RefId.RefId)) continue;
                __1 = round;
                __result = true;
                return false;
            }
            return true; // Preserve vanilla behavior for unrecognized modded calibers.
        }
    }

    // Avoid a second random substitution after the selected ammo is displayed.
    // The terminal gets its own chances back right after.
    [HarmonyPatch]
    static class Swaps
    {
        static readonly AccessTools.FieldRef<TippyTerminal, float> good = AccessTools.FieldRefAccess<TippyTerminal, float>("chaffWeatherGoodRoundChance"),
            bad = AccessTools.FieldRefAccess<TippyTerminal, float>("chaffWeatherBadRoundChance");
        static readonly System.Reflection.FieldInfo selected = AccessTools.Field(typeof(TippyTerminal), "selectedLoadable");

        static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(TippyTerminal), "SpawnRoundForSelectedLoadable");
            yield return AccessTools.Method(typeof(TippyTerminal), "LoadRoundInSelectedLoadable");
        }

        static void Prefix(TippyTerminal __instance, out (float good, float bad)? __state)
        {
            __state = null;
            if (!On) return;
            var loadable = selected.GetValue(__instance);
            var round = loadable == null ? null : Traverse.Create(loadable).Property("SelectedRoundItem").GetValue<ItemRoundDef>();
            if (!round || !round.Item || !Gives(round.Item.RefId.RefId)) return;
            __state = (good(__instance), bad(__instance));
            good(__instance) = bad(__instance) = 0f;
        }

        static void Finalizer(TippyTerminal __instance, (float good, float bad)? __state)
        {
            if (!(__state is { } own)) return;
            good(__instance) = own.good;
            bad(__instance) = own.bad;
        }
    }
}
