using System.Collections.Generic;
using Travia.Core;
using UnityEngine;

namespace Travia
{
    /// <summary>Sound effects and music.</summary>
    public sealed class Sound : MonoBehaviour
    {
        AudioSource _fx, _bent, _music; readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(); PlayerData _d; float _level = .5f; string _tune;
        void Awake() { gameObject.AddComponent<AudioListener>(); _fx = gameObject.AddComponent<AudioSource>(); _bent = gameObject.AddComponent<AudioSource>(); _bent.playOnAwake = false; _music = gameObject.AddComponent<AudioSource>(); _music.loop = true; _music.volume = 0; _fx.playOnAwake = _music.playOnAwake = false; foreach (var n in new[] { "tap", "correct", "wrong", "win", "buy" }) { var c = Clip(n); if (c != null) c.LoadAudioData(); /* so that the first one is not late */ } }
        // When headphones come or go, Unity on Android starts its sound again and forgets what was playing.
        void OnEnable() => AudioSettings.OnAudioConfigurationChanged += NewDevice; void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= NewDevice;
        void NewDevice(bool changed) { if (_d != null && _d.music && _music.clip != null) _music.Play(); }
        public void Set(PlayerData d) { _d = d; if (!d.music) _music.Pause(); else if (_tune != null && !_music.isPlaying) _music.Play(); }
        AudioClip Clip(string n) { if (!_clips.TryGetValue(n, out var c)) _clips[n] = c = Resources.Load<AudioClip>("Audio/" + n); return c; }
        public void Play(string n, float volume = .7f, float pitch = 1) { if (_d == null || !_d.sound) return; var c = Clip(n); if (c == null) return; var s = pitch == 1 ? _fx : _bent; if (s == _bent) s.pitch = pitch; s.PlayOneShot(c, volume); /* its own source, so that other sounds are not bent */ }
        /// <summary>Changes the tune. Quieter while somebody reads a question.</summary>
        public void Music(string tune, float level) { _level = level; if (_tune == tune) return; _tune = tune; _music.clip = Clip(tune); if (_music.clip != null && _d.music) _music.Play(); }
        void Update() { if (_d != null) _music.volume = Mathf.MoveTowards(_music.volume, _d.music ? _level : 0, Time.unscaledDeltaTime * .5f); }
    }
}
