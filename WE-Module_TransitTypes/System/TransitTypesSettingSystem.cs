namespace WE_Module_TransitTypes.System;

public class TransitTypesSettingSystem
{
    public static TransitTypesSettingSystem Instance { get; private set; }
    public Settings.LineDisplayNameOptions LineDisplayName { get; set; } = Settings.LineDisplayNameOptions.Custom;
    
}