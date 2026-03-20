using HarmonyLib;
using Multiplayer.API;
using RimWorld;
using System;
using System.Reflection;
using Verse;

namespace Multiplayer.Compat
{
    /// <summary>Nice Inventory Tab by Andromeda</summary>
    /// <see href="https://steamcommunity.com/sharedfiles/filedetails/?id=3609897594&searchtext=nice+inventory"/>

    [MpCompatFor("Andromeda.NiceInventoryTab")]
    class NiceInventoryTab
    {
        private static Type commandUtilityType;

        public NiceInventoryTab(ModContentPack mod)
        {
            commandUtilityType = AccessTools.TypeByName("NiceInventoryTab.CommandUtility");

            foreach (var methodName in new[] { "CommandWear", "CommandRemoveToInventory", "CommandWearFromInventory", "CommandDrop", "CommandEquipWeaponFromInventory", "CommandMoveWeaponToInventory" })
            {
                var method = AccessTools.DeclaredMethod(commandUtilityType, methodName);
                if (method != null)
                    MP.RegisterSyncMethod(method).SetContext(SyncContext.MapSelected);
            }

            var checkExtraInfo = AccessTools.Method("NiceInventoryTab.InfoWidget:CheckExtraInfo");
            if (checkExtraInfo != null)
                MpCompat.harmony.Patch(checkExtraInfo, finalizer: new HarmonyMethod(typeof(NiceInventoryTab), nameof(SuppressCheckExtraInfoNRE)));
        }

        static Exception SuppressCheckExtraInfoNRE(Exception __exception)
            => __exception is NullReferenceException ? null : __exception;
    }
}