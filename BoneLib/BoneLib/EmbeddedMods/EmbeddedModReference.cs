using System;
using System.Reflection;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace BoneLib.EmbeddedMods
{
    internal class EmbeddedModReference
    {
        internal string Name { get; private set; }
        internal byte[] AssemblyBytes { get; private set; }

        private Assembly _loadedAssembly;
        internal EmbeddedMod EmbeddedMod { get; private set; }
        
        internal EmbeddedModReference(string Name, byte[] ModAssembly)
        {
            this.Name = Name;
            AssemblyBytes = ModAssembly;
        }

        /// <summary>
        /// Loads the assembly and registers it's EmbeddedMod and MonoBehaviours
        /// </summary>
        /// <returns>The loaded assembly</returns>
        internal Assembly LoadAssembly()
        {
            if(_loadedAssembly != null) return _loadedAssembly;

            _loadedAssembly = Assembly.Load(AssemblyBytes);

            foreach (Type type in _loadedAssembly.GetTypes())
            {
                if (type.IsSubclassOf(typeof(MonoBehaviour)))
                {
                    if (type.BaseType.IsSubclassOf(typeof(MonoBehaviour)))
                        ClassInjector.RegisterTypeInIl2Cpp(type.BaseType);

                    ClassInjector.RegisterTypeInIl2Cpp(type);
                }
                else if(EmbeddedMod == null && type.IsSubclassOf(typeof(EmbeddedMod)))
                {
                    EmbeddedMod = (EmbeddedMod)Activator.CreateInstance(type);
                    EmbeddedModController.RegisterMod(EmbeddedMod);
                }
            }

            return _loadedAssembly;
        }

        /// <summary>
        /// Returns true if the hash of the given assembly present in the Approved Assemblies
        /// </summary>
        internal bool IsAllowed()
        {
            return Preferences.approvedAssemblies.entry.Value.Contains(AssemblyBytes.GetHashCode());
        }

        public override int GetHashCode()
        {
            return AssemblyBytes.GetHashCode();
        }
    }
}