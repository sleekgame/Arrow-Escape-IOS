using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowPuzzle
{
    public class SoundManager : MonoBehaviour
    {
        #region Classes

        [System.Serializable]
        private class SoundInfo
        {
            public string id = string.Empty;
            public AudioClip audioClip;
            public SoundType type = SoundType.SoundEffect;
            public bool playAndLoopOnStart;

            [Range(0, 1)] public float clipVolume = 1;
        }

        private class PlayingSound
        {
            public SoundInfo SoundInfo;
            public AudioSource AudioSource;
        }

        #endregion

        #region Enums

        public enum SoundType
        {
            SoundEffect,
            Music
        }

        #endregion

        #region Inspector Variables

        [SerializeField] private List<SoundInfo> soundInfos;

        #endregion

        #region Member Variables
        internal static SoundManager Inst;
        private readonly List<PlayingSound> _playingAudioSources = new();
        private readonly List<PlayingSound> _loopingAudioSources = new();

        #endregion

        #region Properties

        internal static bool IsMusicOn
        {
            get => PlayerPrefs.GetInt("Music", 1) == 1;
            set => PlayerPrefs.SetInt("Music", value ? 1 : 0);
        }

        internal static bool IsSoundOn
        {
            get => PlayerPrefs.GetInt("Sound", 1) == 1;
            set => PlayerPrefs.SetInt("Sound", value ? 1 : 0);
        }

        internal static bool IsVibrationOn
        {
            get => PlayerPrefs.GetInt("Vibration", 1) == 1;
            set => PlayerPrefs.SetInt("Vibration", value ? 1 : 0);
        }

        #endregion

        #region Unity Methods
        private void Awake()
        {
            Inst = this;
        }

        private void Start()
        {
            foreach (var soundInfo in soundInfos.Where(soundInfo => soundInfo.playAndLoopOnStart))
            {
                Play(soundInfo.id, true);
            }
            Play("BackgroundMusic", true);

            Vibration.Init();
        }

        private void Update()
        {
            for (var i = 0; i < _playingAudioSources.Count; i++)
            {
                var audioSource = _playingAudioSources[i].AudioSource;
                if (audioSource.isPlaying) continue;
                Destroy(audioSource.gameObject);
                _playingAudioSources.RemoveAt(i);
                i--;
            }
        }

        #endregion

        #region Public Methods

        public void Play(string id, bool loop = false, float playDelay = 0)
        {
            if (id == string.Empty) return;

            var soundInfo = GetSoundInfo(id);
            if (soundInfo == null) return;
            if ((soundInfo.type == SoundType.Music && !IsMusicOn) ||
                (soundInfo.type == SoundType.SoundEffect && !IsSoundOn)) return;

            var audioSource = CreateAudioSource(id);

            audioSource.clip = soundInfo.audioClip;
            audioSource.loop = loop;
            audioSource.time = 0;
            audioSource.volume = soundInfo.clipVolume;

            if (playDelay > 0) audioSource.PlayDelayed(playDelay);
            else audioSource.Play();

            var playingSound = new PlayingSound
            {
                SoundInfo = soundInfo,
                AudioSource = audioSource
            };

            if (loop) _loopingAudioSources.Add(playingSound);
            else _playingAudioSources.Add(playingSound);
        }

        internal void StopBrainrotPropSound()
        {
            for (var i = 0; i < _playingAudioSources.Count; i++)
            {
                var playingSound = _playingAudioSources[i];
                if (!playingSound.SoundInfo.id.Contains("_")) continue;
                playingSound.AudioSource.Stop();
                Destroy(playingSound.AudioSource.gameObject);
                _playingAudioSources.RemoveAt(i);
                break;
            }
        }

        internal void Stop(string id)
        {
            StopAllSounds(id, _playingAudioSources);
            StopAllSounds(id, _loopingAudioSources);
        }

        internal void Stop(SoundType type)
        {
            StopAllSounds(type, _playingAudioSources);
            StopAllSounds(type, _loopingAudioSources);
        }

        internal void SetSoundTypeOnOff(SoundType type, bool isOn)
        {
            switch (type)
            {
                case SoundType.SoundEffect:

                    if (isOn == IsSoundOn)
                    {
                        return;
                    }

                    IsSoundOn = isOn;

                    break;
                case SoundType.Music:

                    if (isOn == IsMusicOn)
                    {
                        return;
                    }

                    IsMusicOn = isOn;

                    break;
                default:
                    return;
            }

            if (!isOn) Stop(type);
            else PlayAtStart(type);
        }

        internal void PlayMusic(bool play)
        {
            if (!play)
            {
                if (IsMusicOn) Stop(SoundType.Music);
            }
            else if (IsMusicOn && _loopingAudioSources.Count == 0) PlayAtStart(SoundType.Music);
        }

        internal void MediumVibrate()
        {
            if (!IsVibrationOn)
                return;

#if UNITY_ANDROID
            Vibration.VibrateAndroid(50);
#elif UNITY_IOS
        Vibration.VibrateIOS(NotificationFeedbackStyle.Warning);
#endif
        }

        internal void ToggleSound()
        {
            IsSoundOn = !IsSoundOn;
            if (!IsSoundOn) Stop(SoundType.SoundEffect);
        }

        internal void ToggleMusic()
        {
            IsMusicOn = !IsMusicOn;
            // if (GameManager.activeScreen == GameManager.Screens.GamePlay)
            {
                if (IsMusicOn) Play("BackgroundMusic", true);
                else Stop("BackgroundMusic");
            }
        }

        internal void ToggleVibration()
        {
            IsVibrationOn = !IsVibrationOn;
        }

        #endregion

        #region Private Methods

        private void PlayAtStart(SoundType type)
        {
            foreach (var soundInfo in soundInfos.Where(soundInfo => soundInfo.type == type && soundInfo.playAndLoopOnStart))
            {
                Play(soundInfo.id, true);
            }
        }

        private static void StopAllSounds(string id, List<PlayingSound> playingSounds)
        {
            for (var i = 0; i < playingSounds.Count; i++)
            {
                var playingSound = playingSounds[i];
                if (id != playingSound.SoundInfo.id) continue;
                playingSound.AudioSource.Stop();
                Destroy(playingSound.AudioSource.gameObject);
                playingSounds.RemoveAt(i);
                i--;
            }
        }

        private static void StopAllSounds(SoundType type, List<PlayingSound> playingSounds)
        {
            for (var i = 0; i < playingSounds.Count; i++)
            {
                var playingSound = playingSounds[i];

                if (type != playingSound.SoundInfo.type) continue;
                playingSound.AudioSource.Stop();
                Destroy(playingSound.AudioSource.gameObject);
                playingSounds.RemoveAt(i);
                i--;
            }
        }

        private SoundInfo GetSoundInfo(string id)
        {
            return soundInfos.FirstOrDefault(t => id == t.id);
        }

        private AudioSource CreateAudioSource(string id)
        {
            var obj = new GameObject("sound_" + id);
            obj.transform.SetParent(transform);
            return obj.AddComponent<AudioSource>();
        }

        internal bool Is_Playing_Music(string soundName)
        {
            return _loopingAudioSources.Find(x => x.SoundInfo.id == soundName).AudioSource.isPlaying;
        }

        #endregion
    }
}