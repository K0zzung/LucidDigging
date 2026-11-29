using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

[DefaultExecutionOrder(-300)]
public sealed class GameSettingsController : MonoBehaviour
{
    public const float DefaultAudioVolume = .5f;
    public const string BrightnessKey = "Settings.Brightness";
    public const string MasterKey = "Settings.MasterVolume";
    public const string MusicKey = "Settings.BGMVolume";
    public const string EffectsKey = "Settings.SFXVolume";
    [SerializeField] private Volume brightnessVolume;
    [SerializeField] private Slider brightnessSlider, masterSlider, bgmSlider, sfxSlider;
    [SerializeField] private TMP_Text brightnessValue, masterValue, bgmValue, sfxValue;
    private ColorAdjustments adjustments;
    private bool dirty;
    private float saveAfter;
    public float Brightness { get; private set; }
    public float Master { get; private set; }
    public float Music { get; private set; }
    public float Effects { get; private set; }

    private void Awake() {
        Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(BrightnessKey, 1f), .5f, 1.3f);
        Master = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, DefaultAudioVolume));
        Music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, DefaultAudioVolume));
        Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, DefaultAudioVolume));
        if (brightnessVolume != null && brightnessVolume.sharedProfile != null)
            brightnessVolume.profile.TryGet(out adjustments);
        if(brightnessSlider!=null)brightnessSlider.onValueChanged.AddListener(SetBrightness);
        if(masterSlider!=null)masterSlider.onValueChanged.AddListener(SetMaster);
        if(bgmSlider!=null)bgmSlider.onValueChanged.AddListener(SetMusic);
        if(sfxSlider!=null)sfxSlider.onValueChanged.AddListener(SetEffects);
        ApplyBrightness(); AudioListener.volume = Master; RefreshUI();
    }
    private void Start() { ApplyAudio(); }
    private void Update() { if (dirty && Time.unscaledTime >= saveAfter) Save(); }
    private void Changed() { dirty = true; saveAfter = Time.unscaledTime + .35f; }
    public void SetBrightness(float value) {
        Brightness = Mathf.Clamp(value, .5f, 1.3f); ApplyBrightness(); RefreshUI(); Changed();
    }
    public void SetMaster(float value) {
        Master = Mathf.Clamp01(value); ApplyAudio(); RefreshUI(); Changed();
    }
    public void SetMusic(float value) {
        Music = Mathf.Clamp01(value); ApplyAudio(); RefreshUI(); Changed();
    }
    public void SetEffects(float value) {
        Effects = Mathf.Clamp01(value); ApplyAudio(); RefreshUI(); Changed();
    }
    private void ApplyBrightness() {
        if (adjustments == null) return;
        adjustments.postExposure.overrideState = true;
        adjustments.postExposure.value = Mathf.Log(Brightness, 2f);
    }
    private void ApplyAudio() {
        AudioListener.volume = Master;
        if (AudioManager.Instance != null) AudioManager.Instance.ApplyUserAudioLevels(Music, Effects);
    }
    private void RefreshUI() {
        if(brightnessSlider!=null)brightnessSlider.SetValueWithoutNotify(Brightness);
        if(masterSlider!=null)masterSlider.SetValueWithoutNotify(Master);
        if(bgmSlider!=null)bgmSlider.SetValueWithoutNotify(Music);
        if(sfxSlider!=null)sfxSlider.SetValueWithoutNotify(Effects);
        if(brightnessValue!=null)brightnessValue.SetText("{0}%", Mathf.RoundToInt(Brightness * 100f));
        if(masterValue!=null)masterValue.SetText("{0}%", Mathf.RoundToInt(Master * 100f));
        if(bgmValue!=null)bgmValue.SetText("{0}%", Mathf.RoundToInt(Music * 100f));
        if(sfxValue!=null)sfxValue.SetText("{0}%", Mathf.RoundToInt(Effects * 100f));
    }
    public void Save() {
        if (!dirty) return;
        PlayerPrefs.SetFloat(BrightnessKey, Brightness); PlayerPrefs.SetFloat(MasterKey, Master);
        PlayerPrefs.SetFloat(MusicKey, Music); PlayerPrefs.SetFloat(EffectsKey, Effects);
        PlayerPrefs.Save(); dirty = false;
    }
    private void OnApplicationPause(bool paused) { if (paused) Save(); }
    private void OnApplicationQuit() { Save(); }
    private void OnDisable() { Save(); }
    private void OnDestroy() {
        if (brightnessSlider != null) brightnessSlider.onValueChanged.RemoveListener(SetBrightness);
        if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(SetMaster);
        if (bgmSlider != null) bgmSlider.onValueChanged.RemoveListener(SetMusic);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(SetEffects);
    }
}
