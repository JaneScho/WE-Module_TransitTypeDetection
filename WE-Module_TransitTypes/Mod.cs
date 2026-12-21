using System;
using System.Collections.Generic;
using HarmonyLib;
using System.Linq;
using System.Reflection;
using Colossal.Core;
using Colossal.IO.AssetDatabase;
using Game;
using Game.Modding;
using WE_Module_TransitTypes.BridgeWE;

namespace WE_Module_TransitTypes
{
    public class Mod : IMod
    {
        public static readonly BindingFlags allFlags = BindingFlags.Public | BindingFlags.NonPublic |
                                                       BindingFlags.Instance | BindingFlags.Static |
                                                       BindingFlags.DeclaredOnly | BindingFlags.GetField |
                                                       BindingFlags.GetProperty;

        public static Settings m_Setting;

        public void OnLoad(UpdateSystem updateSystem)
        {
            m_Setting = new Settings(this);
            m_Setting.RegisterInOptionsUI();
            AssetDatabase.global.LoadSettings(nameof(WE_Module_TransitTypes), m_Setting, new Settings(this));

            MainThreadDispatcher.RegisterUpdater(DoPatches);
        }

        private bool DoPatches()
        {
            try
            {
                if (AppDomain.CurrentDomain.GetAssemblies()
                        .SingleOrDefault(assembly => assembly.GetName().Name == "BelzontWE") is Assembly weAssembly)
                {
                    var exportedTypes = weAssembly.ExportedTypes;
                    foreach (var (type, sourceClassName) in new List<(Type, string)>()
                             {
                                 (typeof(WERouteFn), "WERouteFn"),
                             })
                    {
                        var targetType = exportedTypes.First(x => x.Name == sourceClassName);
                        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
                        {
                            var srcMethod = targetType.GetMethod(method.Name, allFlags, null,
                                method.GetParameters().Select(x => x.ParameterType).ToArray(), null);
                            if (srcMethod != null)
                            {
                                Harmony.ReversePatch(srcMethod, new HarmonyMethod(method));
                            }
                        }
                    }
                }
                else
                {
                    throw new Exception("No WE Found!");
                }
            }
            catch
            {
                return false;
            }

            return true;
        }

        public void OnDispose()
        {
        }
    }
}