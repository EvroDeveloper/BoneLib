using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BoneLib.BoneMenu;
using BoneLib.Notifications;
using Il2CppInterop.Runtime.Injection;
using Il2CppSLZ.Marrow.Warehouse;
using MelonLoader;
using MelonLoader.TinyJSON;
using UnityEngine;

namespace BoneLib.EmbeddedMods
{
    internal static class EmbeddedModLoader
    {
        private static readonly string embeddedAssemblyFileName = "ModAssembly.bytes.bundle"; // I believe it has to be named .bundle in order to be downloaded from mod.io
        
        private static List<EmbeddedModReference> loadedMods = new List<EmbeddedModReference>();
        private static List<EmbeddedModReference> unaprovedMods = new List<EmbeddedModReference>();

        private static Page embeddedModsPage;

        internal static void OnPalletLoaded(Pallet pallet)
        {
            if (!AssetWarehouse.Instance.TryGetPalletManifest(pallet.Barcode, out var manifest)) return; // Pallet has no manifest, cant find folder path
            
            string modAssemblyPath = Path.Combine(Path.GetDirectoryName(manifest.PalletPath), embeddedAssemblyFileName);

            if(File.Exists(modAssemblyPath))
            {
                byte[] assemblyBytes = File.ReadAllBytes(modAssemblyPath);
                TryLoadEmbeddedMod(new EmbeddedModReference(pallet.Title, assemblyBytes));
            }
        }

        /// <summary>
        /// Attempts to load an Embedded Mod if it is approved. If not, quarantine it.
        /// </summary>
        private static void TryLoadEmbeddedMod(EmbeddedModReference embeddedMod)
        {
            if(embeddedMod.IsAllowed())
                LoadAssemblyFromMod(embeddedMod);
            else
                QuarantineAssembly(embeddedMod);
        }

        /// <summary>
        /// Sends the Embedded Mod to a list where it can be manually approved by the user in BoneMenu
        /// </summary>
        private static void QuarantineAssembly(EmbeddedModReference embeddedMod)
        {
            Notifier.Send(new Notification()
            {
                Title = "Embedded Code Mod",
                Message = $"SDK Mod \"{embeddedMod.Name}\" contains a code mod. Allow it in BoneMenu/BoneLib/Embedded Code Mods", // macos type shit hehe
                ShowTitleOnPopup = true,
                Type = NotificationType.Information,
            });
            
            unaprovedMods.Add(embeddedMod);
            UpdateBoneMenuPage();
        }

        /// <summary>
        /// Loads the assembly from bytes, logs a warning, registers the monobehaviours, and starts the embedded mod controller
        /// </summary>
        private static void LoadAssemblyFromMod(EmbeddedModReference embeddedMod)
        {
            Assembly assembly = embeddedMod.LoadAssembly();
            
            ModConsole.Msg(ConsoleColor.DarkYellow, $"[NOTICE] {embeddedMod.Name} contains executable code");

            loadedMods.Add(embeddedMod);
            UpdateBoneMenuPage();
        }

        /// <summary>
        /// Adds a given Embedded Mod from the Approved Assemblies
        /// </summary>
        private static void AllowMod(EmbeddedModReference embeddedMod)
        {
            Preferences.approvedAssemblies.entry.Value.Add(embeddedMod.GetHashCode());
            MelonPreferences.Save();
        }

        /// <summary>
        /// Removes a given Embedded Mod from the Approved Assemblies
        /// </summary>
        private static void DisallowMod(EmbeddedModReference embeddedMod)
        {
            Preferences.approvedAssemblies.entry.Value.Remove(embeddedMod.GetHashCode());
            MelonPreferences.Save();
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

        /// <summary>
        /// Updates the Embedded Code Mods page in BoneMenu.
        /// </summary>
        private static void UpdateBoneMenuPage()
        {
            if(embeddedModsPage != null)
            {
                Page.Root.GetChildPage("BoneLib").RemovePage(embeddedModsPage);
            }
            embeddedModsPage = Page.Root.GetChildPage("BoneLib").CreatePage("Embedded Code Mods", Color.white);

            Page loadedModsPage = embeddedModsPage.CreatePage("Loaded Mods", Color.white);
            foreach(EmbeddedModReference embeddedMod in loadedMods)
            {
                Page embedModPage = loadedModsPage.CreatePage(embeddedMod.Name, Color.white);
                embedModPage.CreateFunction("Remove from Allowed Mods", Color.red, () => { Menu.OpenPage(Page.Root); DisallowMod(embeddedMod); });
            }
            
            if(unaprovedMods.Count != 0)
            {
                Page asylum = embeddedModsPage.CreatePage("Awaiting Approval", Color.yellow);
                foreach(EmbeddedModReference embeddedMod in unaprovedMods)
                {
                    Page embedModPage = loadedModsPage.CreatePage(embeddedMod.Name, Color.white);
                    embedModPage.CreateFunction("Approve Mod", Color.green, () => { Menu.OpenPage(Page.Root); AllowMod(embeddedMod); });
                }
            }
        }
    }
}