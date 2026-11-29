using UnityEngine;

// Keep existing mixer routing/snapshots and multiply the existing BGM fade envelope.
public partial class AudioManager
{
    [Header("BGM base loudness")]
    [SerializeField, Range(0f,1f)] private float bgmBaseGain = .4f;
    private float bgmFade = 1f, userBgm = 1f;
    private float originalSfxVolume = 1f, originalUiVolume = 1f;
    private void CaptureUserAudioDefaults() {
        if (sfxSource != null) originalSfxVolume = sfxSource.volume;
        if (uiSource != null) originalUiVolume = uiSource.volume;
    }
    private void SetBgmFade(float value) {
        bgmFade = Mathf.Clamp01(value);
        if (bgmSource != null) bgmSource.volume = bgmVolume * bgmBaseGain * userBgm * bgmFade;
    }
    public void ApplyUserAudioLevels(float music, float effects) {
        userBgm = Mathf.Clamp01(music);
        SetBgmFade(bgmFade);
        if (sfxSource != null) sfxSource.volume = originalSfxVolume * Mathf.Clamp01(effects);
        if (uiSource != null) uiSource.volume = originalUiVolume * Mathf.Clamp01(effects);
    }
}
