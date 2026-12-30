using HardWinterCamp.Simulation;
using UnityEngine;

namespace HardWinterCamp.Presentation
{
    /// <summary>
    /// Procedural audio engine: wind bed, fire crackle, sparse ambient music loop,
    /// soft UI click, and story/chapter chime. All clips synthesized in code at startup.
    /// Playtest/auto mode defaults to muted and never writes to PlayerPrefs.
    /// </summary>
    public sealed class CampAudioEngine : MonoBehaviour
    {
        const string PrefMaster = "hwc.audio.master";
        const string PrefMusic = "hwc.audio.music";
        const string PrefSfx = "hwc.audio.sfx";
        const string PrefMuted = "hwc.audio.muted";

        readonly AudioSettingsState _settings = new AudioSettingsState();
        AudioSource _windSource;
        AudioSource _fireSource;
        AudioSource _musicSource;
        AudioSource _sfxSource;

        AudioClip _windClip;
        AudioClip _fireClip;
        AudioClip _musicClip;
        AudioClip _clickClip;
        AudioClip _chimeClip;
        AudioClip _unlockClip;
        AudioClip _lossClip;

        bool _initialized;

        public AudioSettingsState Settings
        {
            get { return _settings; }
        }

        void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            LoadSettings();

            _windClip = MakeClip("HWC_Wind", AudioSynth.GenerateWindLoop(6f, 101));
            _fireClip = MakeClip("HWC_Fire", AudioSynth.GenerateFireLoop(5f, 202));
            _musicClip = MakeClip("HWC_Music", AudioSynth.GenerateMusicLoop(16f));
            _clickClip = MakeClip("HWC_Click", AudioSynth.GenerateUiClick());
            _chimeClip = MakeClip("HWC_Chime", AudioSynth.GenerateStoryChime());
            _unlockClip = MakeClip("HWC_EndingUnlock", AudioSynth.GenerateEndingUnlock());
            _lossClip = MakeClip("HWC_LossTone", AudioSynth.GenerateLossTone());

            _windSource = CreateLoopSource(_windClip);
            _fireSource = CreateLoopSource(_fireClip);
            _musicSource = CreateLoopSource(_musicClip);

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 1f;

            ApplyImmediateMute();
        }

        void OnDestroy()
        {
            DestroyClip(ref _windClip);
            DestroyClip(ref _fireClip);
            DestroyClip(ref _musicClip);
            DestroyClip(ref _clickClip);
            DestroyClip(ref _chimeClip);
            DestroyClip(ref _unlockClip);
            DestroyClip(ref _lossClip);
        }

        void LoadSettings()
        {
            if (PlaytestLaunch.AutoEnabled)
            {
                _settings.MasterVolume = 0.75f;
                _settings.MusicVolume = 0.55f;
                _settings.SfxVolume = 0.75f;
                _settings.Muted = true;
                return;
            }

            _settings.MasterVolume = PlayerPrefs.GetFloat(PrefMaster, 0.75f);
            _settings.MusicVolume = PlayerPrefs.GetFloat(PrefMusic, 0.55f);
            _settings.SfxVolume = PlayerPrefs.GetFloat(PrefSfx, 0.75f);
            _settings.Muted = PlayerPrefs.GetInt(PrefMuted, 0) != 0;
            _settings.Clamp();
        }

        public void SaveSettings()
        {
            _settings.Clamp();
            ApplyImmediateMute();
            if (PlaytestLaunch.AutoEnabled)
            {
                return;
            }
            PlayerPrefs.SetFloat(PrefMaster, _settings.MasterVolume);
            PlayerPrefs.SetFloat(PrefMusic, _settings.MusicVolume);
            PlayerPrefs.SetFloat(PrefSfx, _settings.SfxVolume);
            PlayerPrefs.SetInt(PrefMuted, _settings.Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void ResetDefaults()
        {
            _settings.MasterVolume = 0.75f;
            _settings.MusicVolume = 0.55f;
            _settings.SfxVolume = 0.75f;
            _settings.Muted = PlaytestLaunch.AutoEnabled;
            SaveSettings();
        }

        public void UpdateMix(GameState state, bool onMenu, bool inColdOpen, float deltaTime)
        {
            if (!_initialized) return;
            AmbientMixTarget target = CampAudioModel.ComputeMix(state, onMenu, inColdOpen);
            float sfxGain = _settings.EffectiveSfxGain();
            float musicGain = _settings.EffectiveMusicGain();
            float rate = Mathf.Clamp01(deltaTime * 2.5f);
            if (rate <= 0f) rate = 0.05f;

            _windSource.volume = Mathf.Lerp(_windSource.volume, target.WindGain * sfxGain, rate);
            _windSource.pitch = Mathf.Lerp(_windSource.pitch, target.WindPitch, rate);
            _fireSource.volume = Mathf.Lerp(_fireSource.volume, target.FireGain * sfxGain, rate);
            _musicSource.volume = Mathf.Lerp(_musicSource.volume, target.MusicGain * musicGain, rate);
        }

        public void PlayClick()
        {
            if (!_initialized || _clickClip == null) return;
            float gain = _settings.EffectiveSfxGain();
            if (gain <= 0.001f) return;
            _sfxSource.PlayOneShot(_clickClip, gain * 0.55f);
        }

        public void PlayStoryChime()
        {
            if (!_initialized || _chimeClip == null) return;
            float gain = _settings.EffectiveSfxGain();
            if (gain <= 0.001f) return;
            _sfxSource.PlayOneShot(_chimeClip, gain * 0.50f);
        }

        public void PlayEndingUnlock()
        {
            if (!_initialized || _unlockClip == null) return;
            float gain = _settings.EffectiveSfxGain();
            if (gain <= 0.001f) return;
            _sfxSource.PlayOneShot(_unlockClip, gain * 0.45f);
        }

        public void PlayLossTone()
        {
            if (!_initialized || _lossClip == null) return;
            float gain = _settings.EffectiveSfxGain();
            if (gain <= 0.001f) return;
            _sfxSource.PlayOneShot(_lossClip, gain * 0.40f);
        }

        void ApplyImmediateMute()
        {
            if (_settings.Muted)
            {
                if (_windSource != null) _windSource.volume = 0f;
                if (_fireSource != null) _fireSource.volume = 0f;
                if (_musicSource != null) _musicSource.volume = 0f;
            }
        }

        AudioSource CreateLoopSource(AudioClip clip)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.Play();
            return src;
        }

        static AudioClip MakeClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, AudioSynth.SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void DestroyClip(ref AudioClip clip)
        {
            if (clip != null)
            {
                Destroy(clip);
                clip = null;
            }
        }
    }
}
