using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Plays sounds for game events. Clips are assigned in the Audio Library asset.</summary>
    public class AudioManager : MonoBehaviour
    {
        private const string SoundKey = "volume.sound", MusicKey = "volume.music";

        [SerializeField] private AudioLibrary library;
        [SerializeField] private AudioSource musicSource;
        [Tooltip("Used in turns so that sounds can overlap with different pitches.")]
        [SerializeField] private AudioSource[] soundSources;

        private readonly Dictionary<SoundId, AudioLibrary.Entry> entries = new Dictionary<SoundId, AudioLibrary.Entry>();
        private readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();
        private int nextSource;
        private AudioSource layerSource;
        private float layerTarget;
        private float soundVolume, musicVolume;

        public float SoundVolume
        {
            get => soundVolume;
            set
            {
                soundVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SoundKey, soundVolume);
            }
        }

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, musicVolume);
                if (library == null) return;
                musicSource.volume = musicVolume * library.musicVolume;
                if (layerSource != null && layerTarget <= 0) layerSource.volume = 0;
            }
        }

        /// <summary>Loads the library and starts the music. Other games can call Play themselves after this.</summary>
        public void Setup()
        {
            soundVolume = PlayerPrefs.GetFloat(SoundKey, 0.8f);
            MusicVolume = PlayerPrefs.GetFloat(MusicKey, 0.6f);
            UIButtonFeedback.Clicked += PlayClick;
            if (library == null) return;

            foreach (AudioLibrary.Entry entry in library.sounds) entries[entry.sound] = entry;
            if (library.music != null)
            {
                musicSource.clip = library.music;
                musicSource.loop = true;
                if (library.musicLayer != null)
                {
                    layerSource = musicSource.gameObject.AddComponent<AudioSource>();
                    layerSource.clip = library.musicLayer;
                    layerSource.loop = true;
                    layerSource.volume = 0;
                    // Both begin at the same sample.
                    double start = AudioSettings.dspTime + 0.1;
                    musicSource.PlayScheduled(start);
                    layerSource.PlayScheduled(start);
                }
                else musicSource.Play();
            }
        }

        /// <summary>How loud the exciting layer of the music becomes, from 0 to 1.</summary>
        public void SetIntensity(float value) => layerTarget = value;

        private void Update()
        {
            if (layerSource != null) layerSource.volume = Mathf.MoveTowards(layerSource.volume, layerTarget * musicVolume * library.musicVolume, Time.unscaledDeltaTime * 0.4f);
        }

        public void Initialize(GameEvents events)
        {
            Setup();
            if (library == null) return;

            events.OnBugTapped += (_, __) => Play(SoundId.BugTap);
            events.OnBugKilled += info => Play(info.frog != null ? SoundId.BugEaten : SoundId.BugDeath);
            events.OnRewardReceived += result => Play(result.reward != null && result.reward.showPopup ? SoundId.Reward : SoundId.CoinEarned);
            events.OnFrogAttacked += _ => Play(SoundId.TongueAttack);
            events.OnHeroPowerUsed += _ => Play(SoundId.FrogPurchased);
            events.OnPerkUnlocked += (_, __) => Play(SoundId.Reward);
            events.OnMainFrogUpgraded += _ => Play(SoundId.StageUp);
            events.OnFrogFlung += _ => Play(SoundId.TongueAttack);
            events.OnFrogBatted += _ => Play(SoundId.BugTap);
            events.OnSwarmAdapted += (_, __) => Play(SoundId.FrogDeath);
            events.OnStageStarted += (_, __) => Play(SoundId.StageUp);
            events.OnFrogPurchased += _ => Play(SoundId.FrogPurchased);
            events.OnFrogDied += _ => Play(SoundId.FrogDeath);
            events.OnUpgradePurchased += (_, __) => Play(SoundId.UpgradePurchased);
        }

        private void OnDestroy() => UIButtonFeedback.Clicked -= PlayClick;

        private void PlayClick() => Play(SoundId.ButtonClick);

        public void Play(SoundId sound)
        {
            if (soundVolume <= 0 || soundSources.Length == 0) return;
            if (!entries.TryGetValue(sound, out AudioLibrary.Entry entry) || entry.clips == null || entry.clips.Length == 0) return;
            AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sound, out float last) && now - last < entry.minimumGap) return;
            lastPlayed[sound] = now;

            AudioSource source = soundSources[nextSource];
            nextSource = (nextSource + 1) % soundSources.Length;
            source.pitch = 1 + Random.Range(-entry.pitchVariation, entry.pitchVariation);
            source.PlayOneShot(clip, entry.volume * soundVolume);
        }
    }
}
