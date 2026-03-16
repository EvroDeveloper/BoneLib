using BoneLib.BoneMenu;
using BoneLib.MonoBehaviours;
using BoneLib.Notifications;
using BoneLib.RandomShit;
using BoneLib.EmbeddedMods;
using Il2CppInterop.Runtime.Injection;
using Il2CppSLZ.Marrow.Audio;
using Il2CppSLZ.Marrow.Warehouse;
using MelonLoader;

namespace BoneLib
{
    public static class BuildInfo
    {
        public const string Name = "BoneLib"; // Name of the Mod.  (MUST BE SET)
        public const string Author = "The BONELAB Modding Community"; // Author of the Mod.  (Set as null if none)
        public const string Company = "The BONELAB Modding Community"; // Company that made the Mod.  (Set as null if none)
        public const string Version = "3.1.4"; // Version of the Mod.  (MUST BE SET)
        public const string DownloadLink = "https://thunderstore.io/c/bonelab/p/bonelib/BoneLib"; // Download Link for the Mod.  (Set as null if none)
    }

    internal class Main : MelonMod
    {
        public override void OnInitializeMelon()
        {
            ModConsole.Setup(LoggerInstance);
            Preferences.Setup();

            Hooking.SetHarmony(HarmonyInstance);
            Hooking.InitHooks();

            MenuBootstrap.InitializeBundles();

            Menu.Initialize();

            DefaultMenu.CreateDefaultElements();

            NotifAssets.SetupBundles();

            Hooking.OnLevelLoaded += OnLevelLoaded;
            Hooking.OnUIRigCreated += OnUIRigCreated;
            Hooking.OnPalletLoaded += OnPalletLoaded;

            ClassInjector.RegisterTypeInIl2Cpp<PopupBox>();

            //PopupBoxManager.StartCoroutines();

            ModConsole.Msg("BoneLib loaded");
        }

        public override void OnUpdate()
        {
            if (Player.ControllerRig != null && !Player.ControllerRig.quickmenuEnabled)
            {
                Player.ControllerRig.quickmenuEnabled = true;
            }

            Notifier.OnUpdate();

            EmbeddedModController.OnUpdate();
        }

        public override void OnLateUpdate()
        {
            EmbeddedModController.OnLateUpdate();
        }

        public override void OnFixedUpdate()
        {
            EmbeddedModController.OnFixedUpdate();
        }

        public override void OnApplicationQuit()
        {
            EmbeddedModController.OnApplicationQuit();
        }

        private void OnLevelLoaded(LevelInfo info)
        {
            PopupBoxManager.CreateBaseAd();

            EmbeddedModController.OnLevelLoaded(info); // Dunno if this should be put here or if it should be added to the hook
        }

        private void OnUIRigCreated()
        {
            MenuBootstrap.InitializeReferences();
            Audio.Initialize();
        }

        private void OnPalletLoaded(Pallet pallet)
        {
            EmbeddedModLoader.OnPalletLoaded(pallet);
        }
    }
}
