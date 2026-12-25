using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Jhatpat
{
    [Serializable]
    public class MediaDialogueEntry
    {
        public string id;
        public string title;
        public string category;
        public string file;
        public string voice;
        public string text;
    }

    [Serializable]
    public class MediaMusicEntry
    {
        public string id;
        public string title;
        public string file;
        public bool loop;
    }

    [Serializable]
    public class MediaSfxEntry
    {
        public string id;
        public string file;
    }

    [Serializable]
    public class MediaPackManifest
    {
        public string packName;
        public string version;
        public MediaDialogueEntry[] dialogues;
        public MediaMusicEntry[] music;
        public MediaSfxEntry[] sfx;
    }

    /// <summary>
    /// Dynamically loads and plays all original WAV dialogues, music tracks, and SFX
    /// from Assets/StreamingAssets/MediaPack/ with automatic music ducking, anti-spam cooldown,
    /// and graceful fallback if any file is absent.
    /// </summary>
    public class JhatpatMediaPackLoader : MonoBehaviour
    {
        private AudioSource _musicSource;
        private AudioSource _dialogueSource;
        private AudioSource _sfxSource;

        private MediaPackManifest _manifest;
        private readonly Dictionary<string, AudioClip> _dialogues = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AudioClip> _music = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AudioClip> _sfx = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

        private bool _soundEnabled = true;
        private bool _musicEnabled = true;
        private bool _paused = false;

        private string _activeMusicId;
        private string _pendingMusicId;
        private bool _pendingMusicLoop = true;

        private float _musicBaseVol = 0.42f;
        private float _musicDuckVol = 0.16f;
        private float _dialogueGuardUntil = 0f;

        public bool IsReady { get; private set; }
        public int LoadedDialoguesCount => _dialogues.Count;
        public int LoadedMusicCount => _music.Count;
        public int LoadedSfxCount => _sfx.Count;
        public int FailedCount { get; private set; }
        public string LastError { get; private set; }
        public bool IsPlayingMusic => _musicSource != null && _musicSource.isPlaying && _soundEnabled && _musicEnabled;
        public bool IsPlayingDialogue => _dialogueSource != null && _dialogueSource.isPlaying;

        public IReadOnlyList<MediaDialogueEntry> Dialogues =>
            _manifest != null && _manifest.dialogues != null
                ? (IReadOnlyList<MediaDialogueEntry>)_manifest.dialogues
                : Array.Empty<MediaDialogueEntry>();

        private void Awake()
        {
            _musicSource = CreateChannel("MusicChannel", true, _musicBaseVol);
            _dialogueSource = CreateChannel("DialogueChannel", false, 1f);
            _sfxSource = CreateChannel("SfxChannel", false, 0.85f);
        }

        private void Start()
        {
            StartCoroutine(LoadAllRoutine());
        }

        private AudioSource CreateChannel(string childName, bool loop, float vol)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.volume = vol;
            return src;
        }

        private static string BuildMediaUri(string relativePath)
        {
            string root = Application.streamingAssetsPath;
            string cleanRel = relativePath.Replace('\\', '/').TrimStart('/');
            if (root.Contains("://"))
                return root.TrimEnd('/') + "/MediaPack/" + cleanRel;

            string fullPath = Path.Combine(root, "MediaPack", cleanRel.Replace('/', Path.DirectorySeparatorChar));
            return new Uri(fullPath).AbsoluteUri;
        }

        private IEnumerator LoadAllRoutine()
        {
            string manifestUri = BuildMediaUri("manifest.json");
            using (var req = UnityWebRequest.Get(manifestUri))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    LastError = $"MediaPack manifest load failed ({manifestUri}): {req.error}";
                    IsReady = true;
                    yield break;
                }

                try
                {
                    _manifest = JsonUtility.FromJson<MediaPackManifest>(req.downloadHandler.text);
                }
                catch (Exception ex)
                {
                    LastError = "MediaPack manifest JSON parse error: " + ex.Message;
                    IsReady = true;
                    yield break;
                }
            }

            if (_manifest == null)
            {
                IsReady = true;
                yield break;
            }

            // Load music tracks first so menu/race BGM starts immediately
            if (_manifest.music != null)
            {
                foreach (var entry in _manifest.music)
                {
                    yield return LoadClipRoutine(entry.id, entry.file, _music);
                    if (!string.IsNullOrEmpty(_pendingMusicId) &&
                        string.Equals(_pendingMusicId, entry.id, StringComparison.OrdinalIgnoreCase))
                    {
                        StartPendingMusicIfPossible();
                    }
                }
            }

            if (_manifest.sfx != null)
            {
                foreach (var entry in _manifest.sfx)
                    yield return LoadClipRoutine(entry.id, entry.file, _sfx);
            }

            if (_manifest.dialogues != null)
            {
                foreach (var entry in _manifest.dialogues)
                    yield return LoadClipRoutine(entry.id, entry.file, _dialogues);
            }

            IsReady = true;
            StartPendingMusicIfPossible();
        }

        private IEnumerator LoadClipRoutine(string id, string relativeFile, Dictionary<string, AudioClip> target)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(relativeFile)) yield break;
            string uri = BuildMediaUri(relativeFile);
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.WAV))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    FailedCount++;
                    LastError = $"Failed loading {relativeFile}: {req.error}";
                    yield break;
                }

                var clip = DownloadHandlerAudioClip.GetContent(req);
                if (clip != null && clip.length > 0.01f)
                {
                    clip.name = id;
                    target[id] = clip;
                }
                else
                {
                    FailedCount++;
                    LastError = $"Empty audio clip for {relativeFile}";
                }
            }
        }

        private void Update()
        {
            if (_musicSource == null) return;
            float targetVol = (!_soundEnabled || !_musicEnabled)
                ? 0f
                : (IsPlayingDialogue ? _musicDuckVol : _musicBaseVol);
            _musicSource.volume = Mathf.MoveTowards(_musicSource.volume, targetVol, Time.unscaledDeltaTime * 1.6f);
        }

        public void SetSound(bool on)
        {
            _soundEnabled = on;
            if (!on)
            {
                if (_dialogueSource != null) _dialogueSource.Stop();
                if (_sfxSource != null) _sfxSource.Stop();
                if (_musicSource != null) _musicSource.volume = 0f;
            }
            else
            {
                StartPendingMusicIfPossible();
            }
        }

        public void SetMusicEnabled(bool on)
        {
            _musicEnabled = on;
            if (!on)
            {
                if (_musicSource != null) _musicSource.Stop();
                _activeMusicId = null;
            }
            else
            {
                StartPendingMusicIfPossible();
            }
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (_musicSource != null)
            {
                if (paused) _musicSource.Pause();
                else if (_soundEnabled && _musicEnabled && _musicSource.clip != null) _musicSource.UnPause();
            }
            if (_dialogueSource != null)
            {
                if (paused) _dialogueSource.Pause();
                else if (_soundEnabled && _dialogueSource.clip != null) _dialogueSource.UnPause();
            }
        }

        public void PlayMusic(string id, bool loop = true)
        {
            _pendingMusicId = id;
            _pendingMusicLoop = loop;
            StartPendingMusicIfPossible();
        }

        private void StartPendingMusicIfPossible()
        {
            if (string.IsNullOrEmpty(_pendingMusicId) || _musicSource == null) return;
            if (!_soundEnabled || !_musicEnabled || _paused) return;
            if (!_music.TryGetValue(_pendingMusicId, out var clip) || clip == null) return;

            if (_musicSource.isPlaying && string.Equals(_activeMusicId, _pendingMusicId, StringComparison.OrdinalIgnoreCase))
                return;

            _activeMusicId = _pendingMusicId;
            _musicSource.clip = clip;
            _musicSource.loop = _pendingMusicLoop;
            _musicSource.volume = IsPlayingDialogue ? _musicDuckVol : _musicBaseVol;
            _musicSource.Play();
        }

        public void StopMusic()
        {
            _pendingMusicId = null;
            _activeMusicId = null;
            if (_musicSource != null) _musicSource.Stop();
        }

        public bool PlaySfx(string id, float volumeScale = 1f)
        {
            if (!_soundEnabled || _sfxSource == null || string.IsNullOrEmpty(id)) return false;
            if (!_sfx.TryGetValue(id, out var clip) || clip == null) return false;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
            return true;
        }

        public bool PlayDialogue(string id, bool forceInterrupt = false)
        {
            if (!_soundEnabled || _dialogueSource == null || string.IsNullOrEmpty(id)) return false;
            if (!_dialogues.TryGetValue(id, out var clip) || clip == null) return false;

            if (!forceInterrupt && (_dialogueSource.isPlaying || Time.unscaledTime < _dialogueGuardUntil))
                return false;

            _dialogueSource.Stop();
            _dialogueSource.clip = clip;
            _dialogueSource.volume = 1f;
            _dialogueSource.Play();
            _dialogueGuardUntil = Time.unscaledTime + 1.0f;
            return true;
        }

        public void StopDialogue()
        {
            if (_dialogueSource != null) _dialogueSource.Stop();
            _dialogueGuardUntil = 0f;
        }

        public bool HasDialogue(string id) => !string.IsNullOrEmpty(id) && _dialogues.ContainsKey(id);
        public bool HasMusic(string id) => !string.IsNullOrEmpty(id) && _music.ContainsKey(id);
        public bool HasSfx(string id) => !string.IsNullOrEmpty(id) && _sfx.ContainsKey(id);
    }
}
