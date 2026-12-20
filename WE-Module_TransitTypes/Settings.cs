﻿using System.Collections.Generic;
using Colossal;
using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.Settings;

[FileLocation("ModsSettings/" + nameof(StationEntranceVisuals) + "/" + nameof(StationEntranceVisuals))]
[SettingsUIGroupOrder(MainTab, DeveloperTab)]
[SettingsUIShowGroupName(MainTab, DeveloperTab)]
public class Settings(IMod mod) : ModSetting(mod)
{
    public const string MainTab = "Main";
    
    public const string DeveloperTab = "Developer";

    private const string GeneralSettingsGroup = "GeneralSettings";

    private const string DeveloperSettingsGroup = "DeveloperSettings";
    
    [SettingsUISection(DeveloperTab, DeveloperSettingsGroup)]
    public int SubwayLines { get; set; } = 6;
    
    [SettingsUISection(DeveloperTab, DeveloperSettingsGroup)]
    public int TrainLines { get; set; } = 6;

    public override void SetDefaults()
    {
        
    }
    
    public enum LineDisplayNameOptions
    {
        Custom,
        WriteEverywhere,
        Generated,
    }

    public void Unload()
    {

    }
}