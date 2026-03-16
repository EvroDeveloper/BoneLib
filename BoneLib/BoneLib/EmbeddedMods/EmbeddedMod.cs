namespace BoneLib.EmbeddedMods
{
    public abstract class EmbeddedMod
    {
        public virtual void OnAssemblyLoaded() { }
        public virtual void OnLevelLoaded(LevelInfo info) { }
        public virtual void OnUpdate() { }
        public virtual void OnLateUpdate() { }
        public virtual void OnFixedUpdate() { }
        public virtual void OnApplicationQuit() { }
    }
}