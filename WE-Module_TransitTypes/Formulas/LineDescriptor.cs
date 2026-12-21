using System;
using Game.Prefabs;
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
}