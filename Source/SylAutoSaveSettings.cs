namespace Celeste.Mod.AutoSave;

public class SylAutoSaveSettings : EverestModuleSettings {
    public bool SaveOnSpawnUpdate { get; set; } = true;
    
    public bool SaveOnRoomLoad { get; set; } = true;

    public bool SaveOnRespawn { get; set; } = false;
    
    public bool SaveOnPause { get; set; } = false;

    [SettingSubHeader("SYL_AUTOSAVE_SUBHEADER_AUTOSAVE")]
    
    [SettingRange(min: 0, max: 720)]
    [SettingSubText(description: "SYL_AUTOSAVE_DESC_SAVE_EVERY")]
    public int SaveEvery { get; set; } = 36;

    [SettingSubText(description: "SYL_AUTOSAVE_DESC_RESPAWN_AVOID_GAMEPLAY")]
    public bool AvoidDuringGameplay { get; set; } = true;
    
    [SettingSubText(description: "SYL_AUTOSAVE_DESC_NO_GOLD")]
    public bool DontSaveWithGolden { get; set; } = false;
    
    [SettingSubHeader("SYL_AUTOSAVE_SUBHEADER_OTHER")]
    [SettingSubText(description: "SYL_AUTOSAVE_DESC_SAVE_SETTINGS")]
    public bool SaveSettings { get; set; } = false;
    
    [SettingRange(min: 0, max: 720)]
    [SettingSubText(description: "SYL_AUTOSAVE_DESC_MIN_TIME")]
    public int MinimumTime { get; set; } = 24;
    
    [SettingSubText(description: "SYL_AUTOSAVE_DESC_SHOW_QUICKSAVE")]
    public bool ShowQuicksaveButton { get; set; } = true;

    [SettingSubText(description: "SYL_AUTOSAVE_DESC_RESPAWN_AVOID_GAMEPLAY")]
    public bool AvoidRespawnSaveDuringGameplay { get; set; } = true;
    
    public ButtonBinding SaveProgressBind { get; set; }
}