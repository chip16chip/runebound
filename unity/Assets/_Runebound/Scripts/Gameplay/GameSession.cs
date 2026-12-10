using System;
using System.Collections.Generic;
using System.Linq;

namespace Runebound.Gameplay
{
    public sealed class GameConfig
    {
        public Role Role = Role.Defender;
        public Difficulty Difficulty = Difficulty.Easy;
        /// <summary>
        /// Day 3 multiplayer: the other side is a real player over the room server, so there is no bot.
        /// The defender simulates and is authoritative; the attacker mirrors the defender's state messages.
        /// </summary>
        public bool Remote;
        /// <summary>120 s duel rules: offline vs the bot (reference cfg.role === 'att') or any multiplayer match.</summary>
        public bool Duel => Role == Role.Attacker || Remote;
        /// <summary>Attacker in multiplayer: no local simulation, monsters/shots/end come from the defender.</summary>
        public bool Mirror => Remote && Role == Role.Attacker;
    }

    /// <summary>One monster of a reference state message: [id,type,x,y,hp,maxHp,speed].</summary>
    public readonly struct RemoteMonster
    {
        public readonly int Id, Tier; public readonly float X, Y, Hp, MaxHp, Speed;
        public RemoteMonster(int id, int tier, float x, float y, float hp, float maxHp, float speed)
        { Id = id; Tier = tier; X = x; Y = y; Hp = hp; MaxHp = maxHp; Speed = speed; }
    }

    public sealed class Monster
    {
        public int Id; public int Tier; public float X, Y, Hp, MaxHp, Speed, Wiggle;
        /// <summary>Unit walking direction in field units; (0, 1) is straight toward the gate.</summary>
        public float DirX, DirY = 1;
        /// <summary>Boss of the Hard boss rush: more HP, slower, bigger gate damage.</summary>
        public bool Boss;
        public bool Alive => Hp > 0;
    }

    public sealed class Projectile
    {
        public int Id; public Monster Target; public float TargetX, TargetY, Age; public int Damage;
        public Vec2[][] Shape; public bool Recognized; public bool Done;
        public float Progress => Math.Min(1f, Age / GameRules.ProjectileLife);
    }

    public enum FireStatus { Fired, TooShort, NoTarget, NotAllowed }

    public readonly struct FireResult
    {
        public readonly FireStatus Status; public readonly int Damage; public readonly float Complexity; public readonly bool Recognized;
        public FireResult(FireStatus status, int damage = 0, float complexity = 0, bool recognized = false)
        { Status = status; Damage = damage; Complexity = complexity; Recognized = recognized; }
    }

    /// <summary>Single-player simulation of the reference game loop, independent of Unity.</summary>
    public sealed class GameSession
    {
        readonly Func<double> random;
        readonly List<Monster> monsters = new List<Monster>();
        readonly List<Projectile> projectiles = new List<Projectile>();
        int nextId;
        float spawnClock, clock, botClock = 2f;

        public GameConfig Config { get; }
        public Modifiers Mod { get; }
        public int Wave { get; private set; } = 1;
        public int Score { get; private set; }
        public float Hp { get; private set; } = 100;
        public int Spawned { get; private set; }
        public int Killed { get; private set; }
        public float TimeLeft { get; private set; } = GameRules.DuelSeconds;
        public float Energy { get; private set; } = GameRules.MaxEnergy;
        public bool Paused { get; set; }
        public bool Ended { get; private set; }
        /// <summary>True when the defender side won (reference end.win).</summary>
        public bool DefenderWon { get; private set; }
        public bool PlayerWon => Config.Role == Role.Defender ? DefenderWon : !DefenderWon;
        public IReadOnlyList<Monster> Monsters => monsters;
        public IReadOnlyList<Projectile> Projectiles => projectiles;
        public int Remaining => Config.Duel ? monsters.Count : Math.Max(0, GameRules.TotalSpawns(Wave, Mod) - Killed);

        public event Action<Monster> MonsterKilled;
        public event Action<Monster> GateHit;
        public event Action<int> WaveStarted;
        public event Action<bool> Finished;
        /// <summary>Raised for every defender projectile (player or bot); multiplayer sends it as a shot message.</summary>
        public event Action<Projectile> ShotFired;

        public GameSession(GameConfig config, Func<double> random01)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            random = random01 ?? throw new ArgumentNullException(nameof(random01));
            Mod = GameRules.Mod(config.Duel, config.Difficulty);
        }

        public void Tick(float dt)
        {
            if (Paused || Ended || dt <= 0) return;
            dt = Math.Min(0.05f, dt);
            clock += dt;
            if (Config.Mirror) { MirrorTick(dt); return; }
            if (Config.Duel)
            {
                TimeLeft = Math.Max(0, TimeLeft - dt);
                Energy = Math.Min(GameRules.MaxEnergy, Energy + dt * GameRules.EnergyPerSecond);
                if (!Config.Remote) BotDefend(dt);
            }
            else
            {
                spawnClock -= dt;
                if (Spawned < GameRules.TotalSpawns(Wave, Mod) && spawnClock <= 0)
                {
                    if (Mod.VariedSpawns)
                    {
                        var normal = GameRules.SpawnCount(Wave, Mod);
                        var boss = Spawned >= normal;
                        var tier = boss ? GameRules.BossTier(Spawned - normal) : GameRules.VariedSpawnTier(Wave, random());
                        double side = random(), along = random(), depth = random(), target = random();
                        // Bosses always march in from the far edge so the player sees them coming.
                        var p = boss ? GameRules.VariedSpawn(0, along, 0, target) : GameRules.VariedSpawn(side, along, depth, target);
                        AddMonster(tier, p.X, p.Y, p.TargetX, boss);
                    }
                    else AddMonster(GameRules.SpawnTier(Wave, random()), 0.1f + (float)random() * 0.8f, GameRules.SpawnY);
                    Spawned++;
                    spawnClock = GameRules.SpawnGap(Wave, Mod) * (Spawned > GameRules.SpawnCount(Wave, Mod) ? GameRules.BossGapMultiplier : 1);
                }
            }

            foreach (var m in monsters)
            {
                m.Y += m.Speed * m.DirY * dt;
                m.X += m.Speed * m.DirX * dt + (float)Math.Sin(clock * 1.5 + m.Wiggle) * dt * 8 / GameRules.ReferenceHeight;
                if (m.Y > GameRules.GateY && m.Alive)
                {
                    Hp -= GameRules.GateDamage(Config.Duel, m.Tier, m.Boss);
                    m.Hp = 0;
                    GateHit?.Invoke(m);
                    if (Hp <= 0) { Finish(false); return; }
                }
            }

            foreach (var p in projectiles)
            {
                p.Age += dt;
                if (p.Age < GameRules.ProjectileLife) continue;
                if (p.Target.Alive)
                {
                    p.Target.Hp -= p.Damage;
                    if (!p.Target.Alive)
                    {
                        Killed++;
                        Score += GameRules.KillScore(Wave);
                        MonsterKilled?.Invoke(p.Target);
                    }
                }
                p.Done = true;
            }
            projectiles.RemoveAll(p => p.Done);
            monsters.RemoveAll(m => !m.Alive);

            if (Config.Duel)
            {
                if (Hp <= 0) Finish(false);
                else if (TimeLeft <= 0) Finish(true);
            }
            else if (Spawned >= GameRules.TotalSpawns(Wave, Mod) && monsters.Count == 0) NextWave();
        }

        /// <summary>Defender shot from the player's strokes. runeIndex/probability come from the CNN (-1 if unavailable).</summary>
        public FireResult Fire(IReadOnlyList<IReadOnlyList<Vec2>> strokes, int runeIndex, float probability)
        {
            if (Ended || Paused || Config.Role != Role.Defender) return new FireResult(FireStatus.NotAllowed);
            var points = strokes?.Sum(s => s.Count) ?? 0;
            if (points < GameRules.MinShotPoints) return new FireResult(FireStatus.TooShort);
            var complexity = GameRules.Complexity(strokes);
            var recognized = GameRules.IsRecognized(runeIndex, probability, complexity);
            var damage = GameRules.Damage(complexity, runeIndex, probability);
            var target = FrontMonster(float.MinValue);
            if (target == null) return new FireResult(FireStatus.NoTarget, damage, complexity, recognized);
            Shoot(target, GameRules.NormalizeStrokes(strokes), damage, recognized);
            return new FireResult(FireStatus.Fired, damage, complexity, recognized);
        }

        /// <summary>Attacker summon (reference summon). x/y are normalized; y is clamped to the top 45 %.</summary>
        public bool Summon(int tier, float x, float y)
        {
            if (Ended || Paused || Config.Role != Role.Attacker || Array.IndexOf(GameRules.Picks, tier) < 0) return false;
            var cost = GameRules.Cost(tier);
            if (!GameRules.CanAffordSummon(Energy, tier, Config.Mirror)) return false;
            Energy -= cost;
            var p = GameRules.ClampSummon(tier, x, y);
            // In multiplayer the summon goes to the defender; it comes back in the next state message.
            if (!Config.Mirror) AddMonster(tier, p.X, p.Y);
            return true;
        }

        /// <summary>Multiplayer defender: a monster the remote attacker summoned (already energy-checked by the server).</summary>
        public bool RemoteSpawn(int tier, float x, float y)
        {
            if (Ended || !Config.Remote || Config.Role != Role.Defender || Array.IndexOf(GameRules.Picks, tier) < 0) return false;
            var p = GameRules.ClampSummon(tier, x, y);
            AddMonster(tier, p.X, p.Y);
            return true;
        }

        /// <summary>Multiplayer defender: the reference state payload (gate HP, score, seconds left, live monsters).</summary>
        public List<RemoteMonster> RemoteMonsters()
        {
            var list = new List<RemoteMonster>(monsters.Count);
            foreach (var m in monsters)
                if (m.Alive)
                    list.Add(new RemoteMonster(m.Id, m.Tier, Clamp01(m.X), Clamp01(m.Y), Math.Max(0, Math.Min(m.Hp, m.MaxHp)), m.MaxHp, m.Speed));
            return list;
        }

        /// <summary>Multiplayer attacker: replace the mirror with the defender's latest state, keeping monster objects by id.</summary>
        public void ApplyRemoteState(float hp, int score, float left, IReadOnlyList<RemoteMonster> state)
        {
            if (!Config.Mirror || Ended) return;
            Hp = Math.Max(0, Math.Min(100, hp)); Score = score; TimeLeft = Math.Max(0, Math.Min(GameRules.DuelSeconds, left));
            var byId = new Dictionary<int, Monster>();
            foreach (var m in monsters) byId[m.Id] = m;
            monsters.Clear();
            foreach (var r in state)
            {
                if (r.Tier < 0 || r.Tier >= GameRules.Monsters.Length) continue;
                if (!byId.TryGetValue(r.Id, out var m)) m = new Monster { Id = r.Id, Tier = r.Tier, Wiggle = (float)random() * 10 };
                m.Tier = r.Tier; m.X = r.X; m.Y = r.Y; m.MaxHp = r.MaxHp; m.Hp = Math.Max(0.001f, r.Hp); m.Speed = r.Speed;
                monsters.Add(m);
            }
        }

        /// <summary>Multiplayer attacker: show a defender shot flying to (x, y). Damage is decided by the defender only.</summary>
        public void RemoteShot(Vec2[][] shape, float x, float y, bool recognized)
        {
            if (!Config.Mirror || Ended) return;
            projectiles.Add(new Projectile { Id = ++nextId, Target = null, TargetX = x, TargetY = y, Damage = 0, Shape = shape, Recognized = recognized });
        }

        /// <summary>Multiplayer attacker: the defender's end message (win = defender won).</summary>
        public void RemoteEnd(bool defenderWon) => Finish(defenderWon);

        void MirrorTick(float dt)
        {
            TimeLeft = Math.Max(0, TimeLeft - dt);
            Energy = Math.Min(GameRules.MaxEnergy, Energy + dt * GameRules.EnergyPerSecond);
            // Extrapolate between 10 Hz states so monsters keep walking smoothly.
            foreach (var m in monsters) m.Y = Math.Min(GameRules.GateY, m.Y + m.Speed * dt);
            foreach (var p in projectiles) { p.Age += dt; if (p.Age >= GameRules.ProjectileLife) p.Done = true; }
            projectiles.RemoveAll(p => p.Done);
        }

        static float Clamp01(float v) => Math.Max(0, Math.Min(1, v));

        public void Finish(bool defenderWon)
        {
            if (Ended) return;
            Ended = true;
            DefenderWon = defenderWon;
            Finished?.Invoke(defenderWon);
        }

        void BotDefend(float dt)
        {
            botClock -= dt;
            if (botClock > 0) return;
            var hard = Config.Difficulty == Difficulty.Hard;
            botClock = hard ? GameRules.BotIntervalHard : GameRules.BotIntervalEasy;
            var target = FrontMonster(0.12f);
            if (target == null) { botClock = 0.2f; return; }
            var rune = GameRules.Runes[Math.Min(GameRules.Runes.Length - 1, (int)(random() * GameRules.Runes.Length))];
            var shape = new[] { rune.Template.Select(p => new Vec2(p.X - 0.5f, p.Y - 0.5f)).ToArray() };
            Shoot(target, shape, hard ? GameRules.BotDamageHard : GameRules.BotDamageEasy, hard);
        }

        Monster FrontMonster(float minY) => monsters.Where(m => m.Alive && m.Y > minY).OrderByDescending(m => m.Y).FirstOrDefault();

        void Shoot(Monster target, Vec2[][] shape, int damage, bool recognized)
        {
            var projectile = new Projectile { Id = ++nextId, Target = target, TargetX = target.X, TargetY = target.Y, Damage = damage, Shape = shape, Recognized = recognized };
            projectiles.Add(projectile);
            ShotFired?.Invoke(projectile);
        }

        void AddMonster(int tier, float x, float y, float? targetX = null, bool boss = false)
        {
            var hp = GameRules.MonsterHp(tier, Wave, Config.Duel, Mod) * (boss ? GameRules.BossHp : 1);
            var speed = GameRules.MonsterSpeed(tier, Wave, Config.Duel, Mod) * (boss ? GameRules.BossSpeed : 1);
            var m = new Monster { Id = ++nextId, Tier = tier, Boss = boss, X = x, Y = y, Hp = hp, MaxHp = hp, Speed = speed, Wiggle = (float)random() * 10 };
            if (targetX.HasValue)
            {
                double dx = targetX.Value - x, dy = GameRules.GateY - y, len = Math.Sqrt(dx * dx + dy * dy);
                if (len > 1e-4) { m.DirX = (float)(dx / len); m.DirY = (float)(dy / len); }
            }
            monsters.Add(m);
        }

        void NextWave()
        {
            if (Wave >= GameRules.Waves) { Finish(true); return; }
            Wave++;
            Spawned = 0;
            Killed = 0;
            spawnClock = 1.2f;
            Hp = Math.Min(100, Hp + GameRules.WaveHeal);
            WaveStarted?.Invoke(Wave);
        }
    }
}
