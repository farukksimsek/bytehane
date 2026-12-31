using System.Collections.Generic;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Efekt havuzu, müzik ve ortam sesi. Sesler AudioLibrary'den kimliğiyle çalınır.</summary>
    public class AudioManager : GameSystem
    {
        readonly List<AudioSource> pool = new(); AudioSource music, ambience, fan; int next; readonly Dictionary<string, float> lastPlay = new(); AudioLibrary lib;

        public override void Init()
        {
            lib = GameDatabase.Load().audio; if (pool.Count == 0) { for (int i = 0; i < 12; i++) pool.Add(Source(false)); music = Source(true); ambience = Source(true); fan = Source(true); }
            GameEvents.Sound -= Play; GameEvents.Sound += Play; GameSettings.Changed -= Volumes; GameSettings.Changed += Volumes; Loop(music, "muzik"); Loop(ambience, "ambiyans"); Loop(fan, "fan_dongu"); Volumes();
        }
        void OnDestroy() { GameEvents.Sound -= Play; GameSettings.Changed -= Volumes; }
        AudioSource Source(bool loop) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = loop; a.spatialBlend = 0; return a; }
        void Loop(AudioSource a, string id) { var e = lib ? lib.Find(id) : null; if (e == null || !e.clip) return; a.clip = e.clip; a.volume = 0; a.Play(); }
        void Volumes() => AudioListener.volume = GameSettings.Master;

        public void Play(string id)
        {
            var e = lib ? lib.Find(id) : null; if (e == null || !e.clip) return; if (lastPlay.TryGetValue(id, out var t) && Time.unscaledTime - t < .045f) return; lastPlay[id] = Time.unscaledTime;
            var s = pool[next++ % pool.Count]; s.pitch = Random.Range(.96f, 1.04f); s.PlayOneShot(e.clip, e.volume * GameSettings.Sfx);
        }

        void Update()
        {
            if (!music) return; float k = Time.unscaledDeltaTime * .6f; bool shop = Game.State != null && Game.Manager; float Vol(string id) => lib && lib.Find(id) is { } e ? e.volume : 0;
            music.volume = Mathf.MoveTowards(music.volume, Vol("muzik") * GameSettings.Music, k); ambience.volume = Mathf.MoveTowards(ambience.volume, shop && Game.State.open && !Game.Manager.InStation ? Vol("ambiyans") * GameSettings.Sfx : 0, k);
            var bench = shop ? (Game.Repairs && Game.Repairs.Bench ? Game.Repairs.Bench : Game.Builder ? Game.Builder.Bench : null) : null; fan.volume = Mathf.MoveTowards(fan.volume, bench && bench.Powered ? Vol("fan_dongu") * GameSettings.Sfx : 0, k * 1.5f);
        }
    }
}
