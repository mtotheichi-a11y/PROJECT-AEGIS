using System.Collections.Generic;
using UnityEngine;

namespace AegisWorld
{
    /// <summary>
    /// AEGIS-Sound-System: CC0-Clips aus Resources/AEGIS_Audio, AudioSource-Pool,
    /// Lautstaerke + Mute (PlayerPrefs), Musik-/Ambiente-Loops, Schritte.
    /// Quellen/Lizenzen: docs/ASSET_QUELLEN_DE.md. Keine Gameplay-Aenderung,
    /// fehlende Clips werden still uebersprungen (Fallback: alte Treffertoene).
    /// </summary>
    public static class AegisAudio
    {
        public enum Sfx
        {
            Shot, ShotHeavy, TeamShot, Hit, Kill, Explosion, Reload, EmptyClick,
            Ability, Heal, Special, Hurt, UiClick, UiConfirm, UiBack,
            StepConcrete, StepSnow, StepGrass, Victory, Defeat
        }

        private static readonly Dictionary<Sfx, string[]> Files = new Dictionary<Sfx, string[]>
        {
            { Sfx.Shot,         new[] { "shot_1", "shot_2" } },
            { Sfx.ShotHeavy,    new[] { "shot_heavy" } },
            { Sfx.TeamShot,     new[] { "shot_2", "shot_1" } },
            { Sfx.Hit,          new[] { "hit_metal_1", "hit_metal_2", "hit_generic" } },
            { Sfx.Kill,         new[] { "kill_impact", "hit_metal_2" } },
            { Sfx.Explosion,    new[] { "explosion", "explosion_distant" } },
            { Sfx.Reload,       new[] { "reload_click", "reload_metal" } },
            { Sfx.EmptyClick,   new[] { "empty_click" } },
            { Sfx.Ability,      new[] { "ability", "ability_alt" } },
            { Sfx.Heal,         new[] { "heal" } },
            { Sfx.Special,      new[] { "special", "explosion_distant" } },
            { Sfx.Hurt,         new[] { "hurt", "hit_generic" } },
            { Sfx.UiClick,      new[] { "ui_click_1", "ui_click_2", "ui_click_3" } },
            { Sfx.UiConfirm,    new[] { "ui_confirm" } },
            { Sfx.UiBack,       new[] { "ui_back" } },
            { Sfx.StepConcrete, new[] { "step_concrete_1", "step_concrete_2", "step_concrete_3" } },
            { Sfx.StepSnow,     new[] { "step_snow_1", "step_snow_2", "step_snow_3" } },
            { Sfx.StepGrass,    new[] { "step_grass_1", "step_grass_2" } },
            { Sfx.Victory,      new[] { "victory_jingle" } },
            { Sfx.Defeat,       new[] { "defeat_jingle" } },
        };

        private static GameObject host;
        private static readonly List<AudioSource> pool = new List<AudioSource>();
        private static AudioSource musicSource, ambienceSource, driveSource;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static float stepTimer;
        private static string ambienceName = "";

        public static bool Muted
        {
            get => PlayerPrefs.GetInt("aegis_audio_mute", 0) == 1;
            set { PlayerPrefs.SetInt("aegis_audio_mute", value ? 1 : 0); ApplyVolumes(); }
        }

        /// <summary>Gesamtlautstaerke 0..1 (Optionen-Slider).</summary>
        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat("aegis_audio_volume", .8f));
            set { PlayerPrefs.SetFloat("aegis_audio_volume", Mathf.Clamp01(value)); ApplyVolumes(); }
        }

        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat("aegis_music_volume", .45f));
            set { PlayerPrefs.SetFloat("aegis_music_volume", Mathf.Clamp01(value)); ApplyVolumes(); }
        }

        private static void Ensure()
        {
            if (host) return;
            host = new GameObject("AEGIS Audio");
            Object.DontDestroyOnLoad(host);
            for (int i = 0; i < 12; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f;
                pool.Add(s);
            }
            musicSource = LoopSource();
            ambienceSource = LoopSource();
            driveSource = LoopSource();
            ApplyVolumes();
        }

        private static AudioSource LoopSource()
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.loop = true;
            return s;
        }

        private static void ApplyVolumes()
        {
            if (!host) return;
            float v = Muted ? 0f : Volume;
            if (musicSource) musicSource.volume = v * MusicVolume;
            if (ambienceSource) ambienceSource.volume = v * .5f;
            if (driveSource) driveSource.volume = v * .35f;
        }

        private static AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var clip)) return clip;
            clip = Resources.Load<AudioClip>("AEGIS_Audio/" + name);
            clips[name] = clip;
            return clip;
        }

        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (Muted || Volume <= 0f) return;
            if (!Files.TryGetValue(sfx, out var names) || names.Length == 0) return;
            Ensure();
            var clip = Clip(names[Random.Range(0, names.Length)]);
            if (!clip) return;
            foreach (var source in pool)
            {
                if (source.isPlaying) continue;
                source.pitch = pitch * Random.Range(.96f, 1.04f);
                source.PlayOneShot(clip, Mathf.Clamp01(volume) * Volume);
                return;
            }
            // Pool voll: aelteste Quelle wiederverwenden statt Sound zu verlieren.
            pool[0].pitch = pitch;
            pool[0].PlayOneShot(clip, Mathf.Clamp01(volume) * Volume);
        }

        public static void UiClick() => Play(Sfx.UiClick, .55f);

        /// <summary>Schritte im Takt; surface: 0 Beton, 1 Schnee, 2 Gras.</summary>
        public static void Steps(float delta, bool moving, int surface = 0, float interval = .38f)
        {
            if (!moving) { stepTimer = 0f; return; }
            stepTimer -= delta;
            if (stepTimer > 0f) return;
            stepTimer = interval;
            Play(surface == 1 ? Sfx.StepSnow : surface == 2 ? Sfx.StepGrass : Sfx.StepConcrete, .5f);
        }

        /// <summary>Musik-Loop (Resources/AEGIS_Audio/music_loop), leer = stoppen.</summary>
        public static void Music(bool on)
        {
            Ensure();
            if (!on) { musicSource.Stop(); return; }
            var clip = Clip("music_loop");
            if (!clip || (musicSource.isPlaying && musicSource.clip == clip)) return;
            musicSource.clip = clip;
            ApplyVolumes();
            musicSource.Play();
        }

        /// <summary>Ambiente: "rain", "wind" oder "" (aus).</summary>
        public static void Ambience(string name)
        {
            // Stop requests must never recreate audio sources during scene teardown.
            if (string.IsNullOrEmpty(name))
            {
                ambienceName = "";
                if (ambienceSource && ambienceSource.isPlaying) ambienceSource.Stop();
                return;
            }
            Ensure();
            if (ambienceName == name && ambienceSource.isPlaying) return;
            ambienceName = name;
            var clip = Clip("ambience_" + ambienceName);
            if (!clip) { ambienceSource.Stop(); return; }
            ambienceSource.clip = clip;
            ApplyVolumes();
            ambienceSource.Play();
        }

        /// <summary>Nordpass: Wind-/Fahrgeraeusch, Staerke 0..1 folgt Tempo.</summary>
        public static void Drive(float strength)
        {
            if (strength <= .02f) { if (driveSource && driveSource.isPlaying) driveSource.Stop(); return; }
            Ensure();
            var clip = Clip("ambience_wind");
            if (!clip) return;
            if (!driveSource.isPlaying) { driveSource.clip = clip; driveSource.Play(); }
            driveSource.pitch = .8f + strength * .7f;
            driveSource.volume = (Muted ? 0f : Volume) * (.08f + strength * .3f);
        }
    }
}
