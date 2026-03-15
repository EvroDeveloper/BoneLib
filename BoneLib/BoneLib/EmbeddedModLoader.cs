using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Il2CppInterop.Runtime.Injection;
using Il2CppSLZ.Marrow.Warehouse;
using UnityEngine;

namespace BoneLib
{
    public static class EmbeddedModLoader
    {
        private static readonly string embeddedAssemblyFileName = "ModAssembly.bytes.bundle"; // I believe it has to be named .bundle in order to be downloaded from mod.io
        
        private static Func<Pallet, bool> shouldLoadEmbeddedModsRule;

        /// <summary>
        /// Register any safety measures to not load assemblies from pallets in certain cases. Example: Disable in fusion servers to prevent autodownloading/hackers
        /// </summary>
        public static void RegisterLoadRule(Func<Pallet, bool> loadRule)
        {
            shouldLoadEmbeddedModsRule += loadRule;
        }

        /// <summary>
        /// Unregisters a Load Rule
        /// </summary>
        public static void UnregisterLoadRule(Func<Pallet, bool> loadRule)
        {
            shouldLoadEmbeddedModsRule -= loadRule;
        }

        private static bool IsLoadingAllowed(Pallet pallet)
        {
            foreach(Func<Pallet, bool> rule in shouldLoadEmbeddedModsRule.GetInvocationList())
            {
                if(!rule(pallet))
                    return false;
            }
            return true;
        }

        internal static void OnPalletLoaded(Pallet pallet)
        {
            if (!AssetWarehouse.Instance.TryGetPalletManifest(pallet.Barcode, out var manifest)) return; // Pallet has no manifest, cant find folder path
            
            string modAssemblyPath = Path.Combine(Path.GetDirectoryName(manifest.PalletPath), embeddedAssemblyFileName);

            if(File.Exists(modAssemblyPath))
            {
                if(IsLoadingAllowed(pallet))
                {
                    byte[] assemblyBytes = File.ReadAllBytes(modAssemblyPath);
                    LoadAssemblyFromMod(assemblyBytes, pallet.Title);
                }
            }
        }

        /// <summary>
        /// Loads the assembly from bytes, logs a warning, registers the monobehaviours, and starts the embedded mod controller
        /// </summary>
        private static void LoadAssemblyFromMod(byte[] bytes, string modName)
        {
            Assembly assembly = Assembly.Load(bytes);
            
            string message = $"[NOTICE] {modName} contains executable code";
            ModConsole.Msg(ConsoleColor.DarkYellow, message);

            RegisterMonoBehavioursInAssembly(assembly);

            Type[] types = assembly.GetTypes().Where(x => x.IsSubclassOf(typeof(EmbeddedMod))).ToArray();
            if (types.Length > 0)
            {
                Type embeddedModType = types[0];
                EmbeddedMod instance = (EmbeddedMod)Activator.CreateInstance(embeddedModType);
                EmbeddedModController.RegisterMod(instance);
            }
        }

        /// <summary>
        /// Registers the MonoBehaviours from a given Assembly
        /// </summary>
        private static void RegisterMonoBehavioursInAssembly(Assembly assembly)
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsSubclassOf(typeof(MonoBehaviour)))
                {
                    if (type.BaseType.IsSubclassOf(typeof(MonoBehaviour)))
                        ClassInjector.RegisterTypeInIl2Cpp(type.BaseType);

                    ClassInjector.RegisterTypeInIl2Cpp(type);
                }
            }
        }
    }
}