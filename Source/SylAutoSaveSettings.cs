namespace Celeste.Mod.AutoSave;

public class SylAutoSaveSettings : EverestModuleSettings {
    public bool SaveOnSpawnUpdate { get; set; } = true;
    
    public bool SaveOnRoomLoad { get; set; } = true;

    public bool SaveOnRespawn { get; set; } = false;
    
    public bool SaveOnPause { get; set; } = false;

    [SettingSubHeader("SYL_AUTOSAVE_SUBHEADER_AUTOSAVE")]
    [SettingRange(min: 0, max: 720)]
    [SettingSubText(description: "syl_autosave_desc_saveEvery")]
    public int SaveEvery { get; set; } = 36;

    [SettingSubText(description: "syl_autosave_desc_avoidGameplay")]
    public bool AvoidDuringGameplay { get; set; } = true;
    
    [SettingSubHeader("SYL_AUTOSAVE_SUBHEADER_OTHER")]
    [SettingSubText(description: "syl_autosave_desc_saveSettings")]
    public bool SaveSettings { get; set; } = false;
    
    [SettingRange(min: 0, max: 720)]
    [SettingSubText(description: "syl_autosave_desc_mintime")]
    public int MinimumTime { get; set; } = 24;
    
    [SettingSubText(description: "syl_autosave_desc_showQuicksave")]
    public bool ShowQuicksaveButton { get; set; } = true;

    [SettingSubText(description: "syl_autosave_desc_respawnAvoidGameplay")]
    public bool AvoidRespawnSaveDuringGameplay { get; set; } = true;
    
    public ButtonBinding SaveProgressBind { get; set; }
}