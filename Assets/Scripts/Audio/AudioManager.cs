using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Alchemy.Inspector;
using Game.Core;

namespace Game.Audio
{
    [DefaultExecutionOrder(-250)]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Title("Configuration")]
        [SerializeField] private AudioCatalog _catalog;
        [SerializeField] private AudioMixer _mixer;
        [SerializeField] private string _musicMixerParam = "MusicVolume";
        [SerializeField] private string _sfxMixerParam = "SfxVolume";

        [Title("Audio Sources")]
        [SerializeField] private AudioSource _musicA;
        [SerializeField] private AudioSource _musicB;
        [SerializeField] private List<AudioSource> _sfxPool = new();

        [Title("Pool Settings")]
        [SerializeField, Range(0f, 0.2f)] private float _pitchVariation = 0.05f;
        [SerializeField, Min(0.05f)] private float _musicCrossfadeDuration = 0.75f;

        private readonly Dictionary<AudioClip, float> _lastPlayedTime = new();
        private int _sfxPoolIndex;

        private bool _usingMusicA = true;
        private float _fadeTimer;
        private bool _isFading;

        private float _musicVolume = 0.7f;
        private float _sfxVolume = 0.8f;
        private bool _mixerMusicApplied;
        private bool _mixerSfxApplied;

        public AudioCatalog Catalog => _catalog;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeSources();
            ApplyVolumes(MetaSaveManager.MusicVolume, MetaSaveManager.SfxVolume);
        }

        private void Start()
        {
            ApplyVolumes(MetaSaveManager.MusicVolume, MetaSaveManager.SfxVolume);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!_isFading) return;

            _fadeTimer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.01f, _musicCrossfadeDuration));

            AudioSource incoming = _usingMusicA ? _musicA : _musicB;
            AudioSource outgoing = _usingMusicA ? _musicB : _musicA;

            float targetVol = _mixerMusicApplied ? 1f : _musicVolume;
            incoming.volume = Mathf.Lerp(0f, targetVol, t);
            outgoing.volume = Mathf.Lerp(targetVol, 0f, t);

            if (t >= 1f)
            {
                outgoing.Stop();
                _isFading = false;
            }
        }

        public void SetCatalog(AudioCatalog catalog)
        {
            _catalog = catalog;
        }

        public void ApplyVolumes(float musicVolume, float sfxVolume)
        {
            _musicVolume = Mathf.Clamp01(musicVolume);
            _sfxVolume = Mathf.Clamp01(sfxVolume);
            AudioListener.volume = 1f;

            _mixerMusicApplied = _mixer != null && _mixer.SetFloat(_musicMixerParam, LinearToDecibels(_musicVolume));
            _mixerSfxApplied = _mixer != null && _mixer.SetFloat(_sfxMixerParam, LinearToDecibels(_sfxVolume));

            if (!_isFading)
            {
                AudioSource active = _usingMusicA ? _musicA : _musicB;
                if (active != null)
                {
                    active.volume = _mixerMusicApplied ? 1f : _musicVolume;
                }
            }
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null) return;

            AudioSource current = _usingMusicA ? _musicA : _musicB;
            if (current.isPlaying && current.clip == clip) return;

            bool hadPlaying = current.isPlaying;
            _usingMusicA = !_usingMusicA;
            AudioSource next = _usingMusicA ? _musicA : _musicB;
            next.clip = clip;

            float targetVol = _mixerMusicApplied ? 1f : _musicVolume;
            if (!hadPlaying || _musicCrossfadeDuration <= 0.01f)
            {
                next.volume = targetVol;
                next.Play();
                _isFading = false;
            }
            else
            {
                next.volume = 0f;
                next.Play();
                _fadeTimer = 0f;
                _isFading = true;
            }
        }

        public void PlaySFX(AudioClip clip, float volumeScale = 1f, bool randomizePitch = true)
        {
            if (clip == null || _sfxPool.Count == 0) return;

            float minInterval = _catalog != null ? _catalog.MinRepeatInterval : 0.05f;
            float now = Time.unscaledTime;
            if (_lastPlayedTime.TryGetValue(clip, out float lastTime) && now - lastTime < minInterval)
            {
                return;
            }
            _lastPlayedTime[clip] = now;

            AudioSource src = _sfxPool[_sfxPoolIndex];
            _sfxPoolIndex = (_sfxPoolIndex + 1) % _sfxPool.Count;

            src.pitch = randomizePitch ? 1f + Random.Range(-_pitchVariation, _pitchVariation) : 1f;
            float channelVol = _mixerSfxApplied ? 1f : _sfxVolume;
            src.PlayOneShot(clip, Mathf.Clamp01(volumeScale) * channelVol);
        }

        public void PlayUI(AudioClip clip, float volumeScale = 1f)
        {
            PlaySFX(clip, volumeScale, randomizePitch: false);
        }

        private void InitializeSources()
        {
            if (_mixer != null)
            {
                var musicGroups = _mixer.FindMatchingGroups("Music");
                if (musicGroups.Length > 0)
                {
                    _musicA.outputAudioMixerGroup = musicGroups[0];
                    _musicB.outputAudioMixerGroup = musicGroups[0];
                }

                var sfxGroups = _mixer.FindMatchingGroups("SFX");
                if (sfxGroups.Length > 0)
                {
                    AudioMixerGroup sfxGroup = sfxGroups[0];
                    for (int i = 0; i < _sfxPool.Count; i++)
                    {
                        _sfxPool[i].outputAudioMixerGroup = sfxGroup;
                    }
                }
            }
        }

        private static float LinearToDecibels(float linear)
        {
            return Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;
        }
    }
}
