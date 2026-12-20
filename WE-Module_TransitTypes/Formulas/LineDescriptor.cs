using System;
using Game.Prefabs;
using WE_Module_TransitTypes.System;
using Unity.Entities;

namespace WE_Module_TransitTypes.Formulas;

public record struct LineDescriptor(
    Entity Entity,
    TransportType TransportType,
    bool IsCargo,
    bool IsPassenger,
    string Acronym,
    int Number,
    string SmallName,
    UnityEngine.Color Color)
{

    public string GetDisplayName()
    {
        return TransitTypesSettingSystem.Instance.LineDisplayName switch
        {
            Settings.LineDisplayNameOptions.Custom => SmallName,
            Settings.LineDisplayNameOptions.WriteEverywhere => Acronym,
            Settings.LineDisplayNameOptions.Generated => Number.ToString(),
            _ => SmallName
        };
    }
    
    public string GetOrderingIndex()
    {
        return TransitTypesSettingSystem.Instance.LineDisplayName switch
        {
            Settings.LineDisplayNameOptions.Custom => SmallName,
            Settings.LineDisplayNameOptions.WriteEverywhere => Acronym,
            Settings.LineDisplayNameOptions.Generated => Number.ToString(),
            _ => SmallName
        };
    }
}