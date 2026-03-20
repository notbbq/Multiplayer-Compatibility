using HarmonyLib;
using Multiplayer.API;
using RimWorld;
using System;
using System.Reflection;
using Verse;
using System.Linq;

namespace Multiplayer.Compat

{
    /// <summary>Combat Extended by CETeam</summary>
    /// <see href="https://steamcommunity.com/sharedfiles/filedetails/?id=1631756268"/>
    [MpCompatFor("CETeam.CombatExtended")]
    class CombatExtended
    {
        //types we need
        private static Type compAmmoUserType, compFireModes, loadout, loadoutSlot, loadoutManagerType;

        //fields/methods accessors
        private static FieldInfo loadoutLabelField;
        private static MethodInfo getLoadoutByLabelMethod;
        private static PropertyInfo loadoutsProperty, ownSlotsProperty;

        public CombatExtended(ModContentPack mod)
        {
            compAmmoUserType = AccessTools.TypeByName("CombatExtended.CompAmmoUser");
            compFireModes = AccessTools.TypeByName("CombatExtended.CompFireModes");
            loadout = AccessTools.TypeByName("CombatExtended.Loadout");
            loadoutSlot = AccessTools.TypeByName("CombatExtended.LoadoutSlot");
            loadoutManagerType = AccessTools.TypeByName("CombatExtended.LoadoutManager");
            loadoutLabelField = AccessTools.Field(loadout, "label");
            getLoadoutByLabelMethod = AccessTools.Method(loadoutManagerType, "GetLoadoutByLabel");
            ownSlotsProperty = AccessTools.Property(loadout, "OwnSlots");
            loadoutsProperty = AccessTools.Property(loadoutManagerType, "Loadouts");
            var iTabInventoryType = AccessTools.TypeByName("CombatExtended.ITab_Inventory");


            //manually registering his old sync workers since register all doesn't do his sync workers
            //refer https://github.com/CombatExtended-Continued/CombatExtended/blob/Development/Source/MultiplayerCompat/MultiplayerCompat/MultiplayerCompat.cs"
            MP.RegisterSyncWorker<ThingComp>(SyncCompAmmoUser, compAmmoUserType);
            MP.RegisterSyncWorker<ThingComp>(SyncCompFireModes, compFireModes);
            MP.RegisterSyncWorker<Object>(SyncLoadout, loadout);
            MP.RegisterSyncWorker<Object>(SyncLoadoutSlot, loadoutSlot);
            MP.RegisterSyncWorker<ITab>(SyncITab_Inventory, iTabInventoryType, shouldConstruct: true);
        }

        static void SyncCompAmmoUser(SyncWorker sync, ref ThingComp comp)
        {
            //this one was easy at least! it's calling the weapon after which it will identify if CompAmmoUser is being referenced in any synced action
            //ex: ammo switching, reloading, etc
            Thing parent = comp?.parent;
            sync.Bind(ref parent);
            if (!sync.isWriting)
            {
                comp = (parent as ThingWithComps)?.AllComps.FirstOrDefault(c => c.GetType() == compAmmoUserType);
            }
        }
        static void SyncCompFireModes(SyncWorker sync, ref ThingComp comp)
        {
            //We are doing the same as above basically just with CompFireModes, they have their own syncmethod (THANK U)
            Thing parent = comp?.parent;
            sync.Bind(ref parent);
            if (!sync.isWriting)
            {
                comp = (parent as ThingWithComps)?.AllComps.FirstOrDefault(c => c.GetType() == compFireModes);
            }
        }
        static void SyncLoadout(SyncWorker sync, ref Object loadout)
        {
            //we couldn't use his unique id because it's a private value
            //we used his label on the loadout instead to register loadouts
            string label = null;
            if (sync.isWriting)
                label = (string)loadoutLabelField.GetValue(loadout);
            sync.Bind(ref label);
            if (!sync.isWriting)
            {
                loadout = getLoadoutByLabelMethod.Invoke(null, new object[] { label });
            }
        }
        static void SyncLoadoutSlot(SyncWorker sync, ref object slot)
        {
            var loadouts = loadoutsProperty.GetValue(null) as System.Collections.IList;
            object owningLoadout = null;
            string label = null;
            int index = -1;

            if (sync.isWriting)
            {
                foreach (var l in loadouts)
                {
                    var ownSlots = ownSlotsProperty.GetValue(l) as System.Collections.IList;
                    int i = ownSlots.IndexOf(slot);
                    if (i >= 0)
                    {
                        owningLoadout = l;
                        index = i;
                        break;
                    }
                }
                label = owningLoadout != null ? (string)loadoutLabelField.GetValue(owningLoadout) : null;
            }
            sync.Bind(ref label);
            sync.Bind(ref index);
            if (!sync.isWriting)
            {
                owningLoadout = getLoadoutByLabelMethod.Invoke(null, new object[] { label });
                var ownSlots = ownSlotsProperty.GetValue(owningLoadout) as System.Collections.IList;
                slot = ownSlots[index];
            }
        }

        static void SyncITab_Inventory(SyncWorker sync, ref ITab inventory)
        {
            //he just cared about should construct:true so leave blank just for method calling
        }
    }
}
