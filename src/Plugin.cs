using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Clickable;
using SuperFantasyKingdom.Spawner;
using UnityEngine;

namespace OneMoreDawn
{
    [BepInPlugin(Id, "One More Dawn", "0.1.5")]
    [BepInDependency("sfk.visitorcalendar", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "gkj.onemoredawn";
        private const string Build = "0.8.070";
        private const string AssemblyHash = "B17E8A5530632393B24F582350366ED55475F34FFB197B0B394EA179480354C5";
        private Harmony patches;
        internal static ManualLogSource Log { get; private set; }

        private void Awake()
        {
            try
            {
                using var native = File.OpenRead(typeof(DaytimeManager).Assembly.Location);
                using var sha = SHA256.Create();
                string observedHash = BitConverter.ToString(sha.ComputeHash(native)).Replace("-", "");
                if (Application.version != Build || observedHash != AssemblyHash)
                {
                    Logger.LogWarning($"One More Dawn supports the verified {Build} game assembly. Hooks are inactive for {Application.version} ({observedHash}).");
                    return;
                }
                Native.Bind();
                BossChests.Bind();
                Settings.Bind(Config);
                Log = Logger;
                patches = new Harmony(Id);
                patches.PatchAll(typeof(Plugin).Assembly);
                Calendar.BindVisitorCalendar(patches);
                Logger.LogInfo($"One More Dawn active on {Build}.");
            }
            catch (Exception error)
            {
                patches?.UnpatchSelf();
                Logger.LogError("One More Dawn could not bind the native game hooks. " + error);
            }
        }

        private void OnDestroy()
        {
            patches?.UnpatchSelf();
            Log = null;
        }
    }

    internal static class Native
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        internal static FieldInfo Remaining;
        internal static FieldInfo Overtime;
        internal static FieldInfo OraclePositions;
        internal static MethodInfo StartBoss;
        internal static MethodInfo SetWaveQuota;

        internal static void Bind()
        {
            Remaining = Field<MonsterSpawner, int>("m_MonstersToSpawn");
            Overtime = Field<DaytimeManager, bool>("m_Overtime");
            OraclePositions = Field<Oracle, Vector3[]>("positions");
            StartBoss = VoidMethod<BossSpawner>("OnDayStart", typeof(int));
            SetWaveQuota = VoidMethod<MonsterSpawner>("SetMonstersToSpawn");
        }

        private static MethodInfo VoidMethod<Owner>(string name, params Type[] arguments)
        {
            var method = typeof(Owner).GetMethod(name, PrivateInstance, null, arguments, null);
            if (method?.ReturnType != typeof(void))
                throw new InvalidOperationException($"Unexpected method {typeof(Owner).Name}.{name}.");
            return method;
        }

        private static FieldInfo Field<Owner, Value>(string name)
        {
            var field = typeof(Owner).GetField(name, PrivateInstance);
            if (field?.FieldType != typeof(Value))
                throw new InvalidOperationException($"Unexpected field {typeof(Owner).Name}.{name}.");
            return field;
        }
    }
}
