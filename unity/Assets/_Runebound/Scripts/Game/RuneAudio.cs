using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Runebound.Game
{
    /// <summary>
    /// Game sound, audio only: a small pool of 2D AudioSources for effects and two for music (to cross-fade menu and match
    /// loops). Clips are synthesized once on a worker thread at start-up (RuneAudio.Synth.cs) and turned into AudioClips on
    /// the main thread when ready; sounds asked for before that are simply skipped. Overlap is capped: at most SameLimit
    /// copies of one sound, a minimum gap per sound, and the oldest voice is reused when all are busy. Sound and music can
    /// be switched off separately; the choice is saved in PlayerPrefs.
    /// </summary>
    public sealed partial class RuneAudio : MonoBehaviour
    {
        public enum Sfx { ShotFree, ShotRune, Hit, HitRune, Kill, BossKill, Gate, Win, Lose, CheerSmall, CheerBig, Summon, Wave }
        public enum Music { None, Menu, Match }

        public const int Voices = 8, SameLimit = 3;
        const string SoundKey = "runebound.sound", MusicKey = "runebound.music";
        const float MusicVolume = 0.22f, DuckLevel = 0.4f, FadeSeconds = 0.6f;
        //                                    ShotF ShotR Hit   HitR  Kill  Boss  Gate  Win   Lose  Cheer CheerB Summ  Wave
        static readonly float[] Volume = { 0.5f, 0.55f, 0.45f, 0.5f, 0.55f, 0.7f, 0.6f, 0.7f, 0.6f, 0.3f, 0.55f, 0.45f, 0.45f };
        static readonly float[] MinGap = { 0.03f, 0.03f, 0.04f, 0.04f, 0.05f, 0.05f, 0.12f, 0.5f, 0.5f, 2f, 0.5f, 0.05f, 0.5f };

        Task<float[][]> effectsBaking, musicBaking;
        long effectsMilliseconds, musicMilliseconds;
        AudioClip[] clips;
        AudioClip menuClip, matchClip;
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly int[] voiceSound = new int[Voices];
        readonly float[] voiceStart = new float[Voices];
        readonly bool[] busy = new bool[Voices];
        readonly float[] lastPlayed = new float[SfxCount];
        readonly AudioSource[] tracks = new AudioSource[2];
        readonly Music[] trackMusic = new Music[2];
        int current;
        Music wanted = Music.None;
        bool ducked;

        public bool SoundOn { get; private set; } = true;
        public bool MusicOn { get; private set; } = true;
        public bool Ready => clips != null;

        void Awake()
        {
            SoundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;
            MusicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;
            for (var i = 0; i < Voices; i++) voices[i] = NewSource(128);
            for (var i = 0; i < tracks.Length; i++) { tracks[i] = NewSource(32); tracks[i].loop = true; }
            for (var i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -10;
            // Two worker threads: effects are ready in a few tens of ms, the music loops a little later.
            effectsBaking = Task.Run(() => { var w = Stopwatch.StartNew(); var baked = BakeEffects(); effectsMilliseconds = w.ElapsedMilliseconds; return baked; });
            musicBaking = Task.Run(() => { var w = Stopwatch.StartNew(); var baked = BakeMusic(); musicMilliseconds = w.ElapsedMilliseconds; return baked; });
        }

        AudioSource NewSource(int priority)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0; // 2D: the AR arena is a small table, positional sound would not help
            source.priority = priority;
            source.dopplerLevel = 0;
            return source;
        }

        void Update()
        {
            if (effectsBaking != null && effectsBaking.IsCompleted) MakeEffectClips();
            if (musicBaking != null && musicBaking.IsCompleted) MakeMusicClips();
            UpdateMusic(Time.unscaledDeltaTime);
        }

        void MakeEffectClips()
        {
            var task = effectsBaking;
            effectsBaking = null;
            if (task.IsFaulted) { Debug.LogWarning("[Runebound.Audio] synth_failed effects " + task.Exception?.GetBaseException().Message); return; }
            var baked = task.Result;
            var made = new AudioClip[SfxCount];
            long samples = 0;
            for (var i = 0; i < SfxCount; i++) { made[i] = Clip(((Sfx)i).ToString(), baked[i]); samples += baked[i].Length; }
            clips = made;
            Debug.Log($"[Runebound.Audio] effects_ready clips={SfxCount} samples={samples} pcm_mb={samples * 4 / 1048576.0:F2} synth_ms={effectsMilliseconds} dsp_buffer={AudioSettings.GetConfiguration().dspBufferSize} output_hz={AudioSettings.outputSampleRate}");
        }

        void MakeMusicClips()
        {
            var task = musicBaking;
            musicBaking = null;
            if (task.IsFaulted) { Debug.LogWarning("[Runebound.Audio] synth_failed music " + task.Exception?.GetBaseException().Message); return; }
            var baked = task.Result;
            menuClip = Clip("Music menu", baked[0]);
            matchClip = Clip("Music match", baked[1]);
            var samples = baked[0].Length + baked[1].Length;
            Debug.Log($"[Runebound.Audio] music_ready samples={samples} pcm_mb={samples * 4 / 1048576.0:F2} synth_ms={musicMilliseconds}");
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create("Rune " + name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Plays an effect; volume scales the sound's own level, pitch is the playback rate (1 = as built).</summary>
        public void Play(Sfx sound, float volume = 1, float pitch = 1)
        {
            if (!SoundOn || clips == null) return;
            var id = (int)sound;
            var now = Time.unscaledTime;
            if (now - lastPlayed[id] < MinGap[id]) return;
            lastPlayed[id] = now;
            for (var i = 0; i < Voices; i++) busy[i] = voices[i].isPlaying;
            var v = ChooseVoice(busy, voiceSound, voiceStart, id, SameLimit);
            var source = voices[v];
            source.Stop();
            source.clip = clips[id];
            source.volume = Mathf.Clamp01(Volume[id] * volume);
            source.pitch = pitch;
            source.Play();
            voiceSound[v] = id;
            voiceStart[v] = now;
        }

        /// <summary>
        /// Voice for a new sound: past the per-sound limit it replaces the oldest copy of that sound; otherwise a free voice,
        /// or else the oldest voice of all. Pure, so EditMode tests can check it.
        /// </summary>
        public static int ChooseVoice(bool[] busy, int[] sound, float[] start, int wanted, int sameLimit)
        {
            int same = 0, oldestSame = -1, free = -1, oldest = -1;
            for (var i = 0; i < busy.Length; i++)
            {
                if (!busy[i]) { if (free < 0) free = i; continue; }
                if (sound[i] == wanted)
                {
                    same++;
                    if (oldestSame < 0 || start[i] < start[oldestSame]) oldestSame = i;
                }
                if (oldest < 0 || start[i] < start[oldest]) oldest = i;
            }
            if (same >= sameLimit) return oldestSame;
            if (free >= 0) return free;
            return oldest;
        }

        /// <summary>Which loop should play; duck lowers it (pause, end screen). Cheap, so it can be called every frame.</summary>
        public void SetMusic(Music music, bool duck)
        {
            wanted = music;
            ducked = duck;
        }

        void UpdateMusic(float dt)
        {
            if (menuClip == null) return;
            if (trackMusic[current] != wanted)
            {
                current = 1 - current; // the old track fades out while the new one fades in
                trackMusic[current] = wanted;
                var track = tracks[current];
                track.Stop();
                track.clip = wanted == Music.Menu ? menuClip : wanted == Music.Match ? matchClip : null;
                track.volume = 0;
            }
            for (var i = 0; i < tracks.Length; i++)
            {
                var track = tracks[i];
                var target = i == current && MusicOn && wanted != Music.None ? MusicVolume * (ducked ? DuckLevel : 1) : 0;
                track.volume = Mathf.MoveTowards(track.volume, target, MusicVolume * dt / FadeSeconds);
                if (target > 0 && !track.isPlaying && track.clip != null) track.Play();
                else if (target <= 0 && track.volume <= 0 && track.isPlaying) track.Stop();
            }
        }

        public void SetSound(bool on)
        {
            SoundOn = on;
            PlayerPrefs.SetInt(SoundKey, on ? 1 : 0);
            PlayerPrefs.Save();
            if (!on) foreach (var v in voices) v.Stop();
        }

        public void SetMusicOn(bool on)
        {
            MusicOn = on;
            PlayerPrefs.SetInt(MusicKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        void OnDestroy()
        {
            if (clips != null) foreach (var clip in clips) Destroy(clip);
            if (menuClip != null) Destroy(menuClip);
            if (matchClip != null) Destroy(matchClip);
        }
    }
}
