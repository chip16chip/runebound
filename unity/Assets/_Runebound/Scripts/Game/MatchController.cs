using System;
using System.Collections.Generic;
using System.Linq;
using Runebound.AR;
using Runebound.Gameplay;
using Runebound.Net;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Runebound.Game
{
    /// <summary>
    /// Day 2 offline game loop: menu, roles, difficulty, free drawing with CNN recognition,
    /// attacker summons against the bot, HUD and win/lose. UI is built at runtime so the scene
    /// only needs references to the AR placement controller, classifier and arena view.
    /// Day 3 adds online matches over the room server (defender authoritative, attacker mirror)
    /// and saves every finished match through the backend.
    /// </summary>
    public sealed partial class MatchController : MonoBehaviour
    {
        public ArenaPlacementController placement;
        public RuneClassifier classifier;
        public ArenaView view;

        readonly GameConfig config = new GameConfig();
        readonly System.Random random = new System.Random();
        readonly List<List<Vector2>> screenStrokes = new List<List<Vector2>>();
        readonly List<List<Vec2>> drawing = new List<List<Vec2>>();
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        GameSession session;
        bool inMatch, menuOpen = true, multi, drawingActive, wasReady;
        int pick;
        Font font;
        Canvas canvas;
        CanvasScaler scaler;
        RectTransform safeRoot;
        StrokeGraphic strokeGraphic;
        Text stats, status, prediction, log, energy, multiLabel, pauseLabel, endTitle, endBody;
        Image hpFill;
        Button fireButton, resumeButton, pauseButton;
        Text menuNote;
        RawImage preview;
        Texture2D previewTexture;
        GameObject menuPanel, bookPanel, endPanel, defenderPanel, attackerPanel;
        readonly List<(Image image, Role role)> roleButtons = new List<(Image, Role)>();
        readonly List<(Image image, Difficulty difficulty)> difficultyButtons = new List<(Image, Difficulty)>();
        readonly List<(Image image, int tier)> pickButtons = new List<(Image, int)>();
        readonly List<(Image image, bool online)> modeButtons = new List<(Image, bool)>();
        // Day 3 online
        const string RecognizedColor = "#ffe3a1", FreeColor = "#77dfea";
        bool online, waiting;
        /// <summary>The opponent left a running online match, so this player won by forfeit.</summary>
        bool forfeitWin;
        GameObject leavePanel;
        bool OnlineMatchRunning => inMatch && session != null && session.Config.Remote && !session.Ended && !session.Paused;
        MultiplayerLink link;
        float stateClock, matchSeconds;
        InputField serverInput, roomInput;
        Text waitingText, waitingButtonLabel, runsText;
        GameObject waitingPanel, runsPanel, onlineFields, onlineActions, difficultyRow, copyCodeButton;
        bool findingRoom;
        static bool Development => Application.isEditor || Debug.isDebugBuild;
        /// <summary>Day 4: the room server on Render (Docker), reachable from any network. Local ws:// stays for development.</summary>
        const string CloudServer = "wss://runebound-server.onrender.com/";
        /// <summary>New key on Day 4, so phones that saved the Day 3 USB address (ws://127.0.0.1:8000) start on the cloud server.</summary>
        const string ServerKey = "runebound.server.day4";
        int screenWidth, screenHeight;
        Rect safeArea;
        RuneAudio sound;
        Text soundLabel, musicLabel, muteLabel;

        // Palette from the HTML prototype: night blue #080e1d, rune teal #68e1db, gold #ffd68a.
        static readonly Color PanelColor = new Color(0.03f, 0.055f, 0.115f, 0.88f);
        static readonly Color ButtonColor = new Color(0.1f, 0.16f, 0.3f, 1f);
        static readonly Color ActiveColor = new Color(0.12f, 0.52f, 0.55f, 1f);
        static readonly Color Rune = new Color(0.41f, 0.88f, 0.86f);
        static readonly Color Edge = new Color(0.41f, 0.88f, 0.86f, 0.28f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.54f);
        static readonly Color Teal = new Color(0.49f, 0.9f, 0.84f);

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            sound = gameObject.AddComponent<RuneAudio>();
            if (view != null) view.sound = sound;
            BuildUI();
            if (placement != null) placement.statusText = status;
            pick = GameRules.Picks[0];
            RefreshChoices();
            ShowMenu(true);
            StartCoroutine(RunReporter.FlushPending()); // matches that could not be saved last time
            StartMatchProbeIfRequested();
        }

        void Update()
        {
            if (screenWidth != Screen.width || screenHeight != Screen.height || safeArea != Screen.safeArea) ApplyLayout();
            // Calm loop in the menu, livelier one in a match; quieter while paused or on the end and leave boxes.
            sound.SetMusic(menuOpen || !inMatch ? RuneAudio.Music.Menu : RuneAudio.Music.Match,
                endPanel.activeSelf || leavePanel.activeSelf || (session != null && session.Paused));
            view.viewCamera = ActiveCamera();
            var ready = placement == null || placement.IsPlaced;
            link?.Pump();
            if (inMatch && session != null)
            {
                // An online match is real time for both players: it keeps running behind the menu or before the arena is placed.
                var running = session.Config.Remote ? !session.Ended : ready && !menuOpen && !session.Ended;
                if (running) session.Tick(Time.deltaTime);
                if (running) matchSeconds += Time.deltaTime;
                if (running && session.Config.Remote && session.Config.Role == Role.Defender && link != null)
                {
                    stateClock -= Time.deltaTime;
                    if (stateClock <= 0) { stateClock = 0.1f; link.SendState(session); } // reference: state at 10 Hz
                }
                view.Render(session, running && !session.Paused ? Time.deltaTime : 0);
                HandlePointer(ready && wasReady && running && !session.Paused);
                UpdateHud();
            }
            wasReady = ready;
        }

        Camera ActiveCamera()
        {
            if (placement == null) return Camera.main;
            return placement.IsAR && placement.origin != null ? placement.origin.Camera : placement.fallbackCamera;
        }

        // ---------------------------------------------------------------- match flow

        void StartMatch()
        {
            if (online) { _ = StartOnline(); return; }
            BeginSession(false);
        }

        void BeginSession(bool remote)
        {
            session = new GameSession(new GameConfig { Role = config.Role, Difficulty = config.Difficulty, Remote = remote }, random.NextDouble);
            matchSeconds = 0; stateClock = 0; forfeitWin = false;
            if (remote && link != null)
            {
                if (config.Role == Role.Defender) session.ShotFired += p => link.SendShot(p, p.Recognized ? RecognizedColor : FreeColor);
            }
            session.WaveStarted += wave =>
            {
                var bosses = GameRules.BossCount(wave, session.Mod);
                SetLog($"Màn {wave}: cổng hồi {GameRules.WaveHeal:F0} HP." + (bosses > 0 ? $" Cuối màn có {bosses} quái khủng!" : ""));
                sound.Play(RuneAudio.Sfx.Wave);
            };
            session.GateHit += m => Debug.Log($"[Runebound.Game] gate_hit tier={m.Tier} boss={m.Boss} wave={session.Wave} hp={session.Hp:F0}");
            session.MonsterKilled += m => { if (m.Boss) Debug.Log($"[Runebound.Game] boss_killed tier={m.Tier} wave={session.Wave}"); };
            session.Finished += OnFinished;
            view.Clear();
            ClearDrawing();
            inMatch = true;
            endPanel.SetActive(false);
            defenderPanel.SetActive(config.Role == Role.Defender);
            attackerPanel.SetActive(config.Role == Role.Attacker);
            pauseLabel.text = "Tạm dừng";
            pauseButton.gameObject.SetActive(!remote); // a real-time match cannot be paused
            prediction.text = "Chưa có hình vẽ";
            SetLog(config.Role == Role.Defender ? "Vẽ lên màn hình rồi thả tay để bắn chính hình vừa vẽ." : "Chọn quái rồi chạm vào nửa xa của sân để thả.");
            ShowMenu(false);
            Debug.Log($"[Runebound.Game] match_start role={config.Role} difficulty={config.Difficulty} ar={placement != null && placement.IsAR} online={remote} room={(remote ? link?.Room : "-")}");
        }

        // ---------------------------------------------------------------- online

        async System.Threading.Tasks.Task StartOnline()
        {
            if (waiting) return;
            await LeaveRoom();
            var server = serverInput.text.Trim();
            var room = roomInput.text.Trim().ToUpperInvariant();
            roomInput.text = room;
            PlayerPrefs.SetString(ServerKey, server); PlayerPrefs.SetString("runebound.room", room); PlayerPrefs.Save();
            Application.runInBackground = true;
            link = new MultiplayerLink();
            var current = link;
            link.Ready += () => { if (link != current) return; waiting = false; copyCodeButton.SetActive(false); waitingPanel.SetActive(false); BeginSession(true); };
            var roleName = config.Role == Role.Defender ? "Người chống quái" : "Người thả quái";
            link.Full += () => { if (link == current) StopWaiting($"Phòng {room} đã có {roleName}. Chọn vai còn lại hoặc đổi mã phòng.", true); };
            link.OtherLeft += () => { if (link == current) OpponentLeft(); };
            link.Failed += reason => { if (link == current) OnlineStopped("Mất kết nối server (" + reason + ")."); };
            link.SpawnReceived += (tier, x, y) => { if (session != null && session.Config.Remote) session.RemoteSpawn(tier, x, y); };
            link.StateReceived += (hp, score, left, monsters) => session?.ApplyRemoteState(hp, score, left, monsters);
            link.ShotReceived += (shape, color, x, y) => session?.RemoteShot(shape, x, y, color == RecognizedColor);
            link.EndReceived += win => { if (session != null && session.Config.Mirror) session.RemoteEnd(win); };
            waiting = true;
            waitingButtonLabel.text = "Hủy";
            waitingText.text = $"Đang kết nối phòng {room}...";
            waitingPanel.SetActive(true);
            try
            {
                await link.Connect(server, room, config.Role == Role.Defender ? "def" : "att", Development);
                if (link == current && waiting)
                {
                    // Day 4: the code is the invitation, so show it large with a copy button.
                    waitingText.text = $"Mã phòng\n<size=54><b>{room}</b></size>\nGửi mã này cho đối thủ: Online → nhập mã → Vào bằng mã.\nĐang chờ {(config.Role == Role.Defender ? "người thả quái" : "người chống quái")}...";
                    copyCodeButton.SetActive(true);
                }
            }
            catch (Exception error)
            {
                if (link == current) StopWaiting("Không kết nối được: " + error.Message, true);
            }
        }

        /// <summary>Stop waiting for the opponent. With notice, the message stays in the waiting box until the player closes it.</summary>
        void StopWaiting(string message, bool notice = false)
        {
            waiting = false;
            copyCodeButton.SetActive(false);
            waitingPanel.SetActive(notice);
            if (notice) { waitingText.text = message; waitingButtonLabel.text = "Đóng"; }
            SetMenuNote(message);
            _ = LeaveRoom();
        }

        /// <summary>
        /// The opponent left a running match (Leave button, Home, app closed, or their connection died and the server
        /// noticed). The match cannot go on, so the player still in the room wins by forfeit and saves the result;
        /// the attacker saves too in this case, because the defender who normally saves is gone.
        /// </summary>
        void OpponentLeft()
        {
            if (!OnlineMatchRunning) { OnlineStopped("Đối thủ đã rời phòng."); return; }
            forfeitWin = true;
            Debug.Log($"[Runebound.Game] opponent_left role={session.Config.Role} forfeit_win=true seconds={matchSeconds:F1}");
            session.Finish(session.Config.Role == Role.Defender);
            _ = LeaveRoom();
        }

        /// <summary>
        /// The local player leaves a running online match (Leave button or the app goes to the background): a loss here,
        /// and the server tells the opponent, who wins by forfeit. This side does not save; the opponent does.
        /// </summary>
        System.Threading.Tasks.Task ForfeitMatch(string reason)
        {
            leavePanel.SetActive(false);
            if (!OnlineMatchRunning) return LeaveRoom();
            session.Paused = true;
            ClearDrawing();
            endTitle.text = "BẠN THUA";
            endBody.text = "Bạn đã rời trận online nên bị xử thua. Đối thủ được tính thắng.";
            sound.Play(RuneAudio.Sfx.Lose);
            endPanel.SetActive(true);
            Debug.Log($"[Runebound.Game] match_forfeit role={session.Config.Role} reason={reason} seconds={matchSeconds:F1}");
            return LeaveRoom();
        }

        void OnApplicationPause(bool paused)
        {
            // Android Home / app switch: a real-time match cannot wait, so leaving the app is leaving the match.
            if (paused && OnlineMatchRunning) _ = ForfeitMatch("app_paused");
        }

        /// <summary>Lost the server itself (not the opponent): nobody can tell who won, so stop without a result.</summary>
        void OnlineStopped(string message)
        {
            if (waiting) { StopWaiting(message); return; }
            if (session == null || session.Ended || !session.Config.Remote) { _ = LeaveRoom(); return; }
            session.Paused = true;
            inMatch = true;
            ClearDrawing();
            endTitle.text = "TRẬN DỪNG";
            endBody.text = message + " Kết quả không được tính.";
            endPanel.SetActive(true);
            Debug.Log($"[Runebound.Game] match_stopped reason={message}");
            _ = LeaveRoom();
        }

        async System.Threading.Tasks.Task LeaveRoom()
        {
            var previous = link; link = null;
            if (previous != null) await previous.Leave();
        }

        void CancelWaiting() { StopWaiting("Đã hủy chờ đối thủ."); }

        /// <summary>Day 4: a fresh code for this player's chosen role; the opponent joins with it and gets the other role.</summary>
        void CreateRoom()
        {
            if (waiting || findingRoom) return;
            roomInput.text = RoomCodes.Generate(random.NextDouble);
            Debug.Log($"[Runebound.Game] room_created room={roomInput.text} role={config.Role}");
            _ = StartOnline();
        }

        /// <summary>Day 4: join a room someone already opened; the role is whichever one is still free.</summary>
        void JoinByCode()
        {
            if (waiting || findingRoom) return;
            var room = RoomCodes.Normalize(roomInput.text);
            roomInput.text = room;
            if (room.Length == 0) { SetMenuNote("Nhập mã phòng đối thủ gửi cho bạn."); return; }
            string httpBase;
            try { httpBase = RunReporter.HttpBase(serverInput.text, Development); }
            catch (Exception error) { SetMenuNote("Địa chỉ server không hợp lệ: " + error.Message); return; }
            findingRoom = true;
            SetMenuNote($"Đang tìm phòng {room}...");
            StartCoroutine(RunReporter.FindRoom(httpBase, room, (free, error) =>
            {
                findingRoom = false;
                if (error != null)
                {
                    SetMenuNote(error);
                    waitingText.text = error; waitingButtonLabel.text = "Đóng"; copyCodeButton.SetActive(false); waitingPanel.SetActive(true);
                    return;
                }
                config.Role = free == "def" ? Role.Defender : Role.Attacker;
                RefreshChoices();
                Debug.Log($"[Runebound.Game] room_join room={room} role={config.Role}");
                _ = StartOnline();
            }));
        }

        void SaveRun()
        {
            if (session == null) return;
            // Multiplayer: only the authoritative defender saves, so each match is stored once.
            // Exception: a forfeit win, where the defender is the one who left.
            if (session.Config.Remote && session.Config.Role != Role.Defender && !forfeitWin) return;
            string httpBase;
            try { httpBase = RunReporter.HttpBase(serverInput.text, Development); }
            catch (Exception error) { Debug.LogWarning("[Runebound.Net] run_save_skipped " + error.Message); return; }
            var run = new RunRecord
            {
                Room = session.Config.Remote ? link?.Room ?? roomInput.text.Trim().ToUpperInvariant() : null,
                Multiplayer = session.Config.Remote,
                DefenderWon = session.DefenderWon,
                Score = session.Score,
                Wave = session.Config.Duel ? 1 : session.Wave,
                GateHp = Mathf.Clamp(Mathf.RoundToInt(session.Hp), 0, 100),
                DurationSeconds = matchSeconds,
            };
            StartCoroutine(RunReporter.Save(httpBase, run, message => { if (endPanel.activeSelf) endBody.text += "\n" + message; }));
        }

        void ShowRuns()
        {
            runsPanel.SetActive(true);
            runsText.text = "Đang tải...";
            string httpBase;
            try { httpBase = RunReporter.HttpBase(serverInput.text, Development); }
            catch (Exception error) { runsText.text = "Địa chỉ server không hợp lệ: " + error.Message; return; }
            StartCoroutine(RunReporter.Latest(httpBase, (lines, error) =>
                runsText.text = error ?? (lines.Count == 0 ? "Chưa có trận nào." : string.Join("\n", lines))));
        }

        void SetMenuNote(string message) { if (menuNote != null) menuNote.text = message; SetLog(message); }

        void OnFinished(bool defenderWon)
        {
            ClearDrawing();
            string title, body;
            if (session.Config.Duel)
            {
                title = session.PlayerWon ? "BẠN THẮNG!" : "BẠN THUA";
                body = defenderWon ? "Người chống quái giữ được cổng." : "Cổng đã thất thủ, người thả quái thắng.";
            }
            else
            {
                title = defenderWon ? "CHIẾN THẮNG!" : "CỔNG THÀNH THẤT THỦ";
                body = defenderWon ? $"Bạn đã vượt qua 10 màn! Tổng điểm: {session.Score}." : $"Bạn đã trụ đến màn {session.Wave}. Tổng điểm: {session.Score}.";
            }
            if (forfeitWin) body = "Đối thủ đã rời trận, bạn được xử thắng.";
            leavePanel.SetActive(false);
            sound.Play(session.PlayerWon ? RuneAudio.Sfx.Win : RuneAudio.Sfx.Lose);
            if (defenderWon) sound.Play(RuneAudio.Sfx.CheerBig); // the campus crowd is on the defenders' side
            endTitle.text = title;
            endBody.text = body;
            endPanel.SetActive(true);
            Debug.Log($"[Runebound.Game] match_end role={session.Config.Role} defender_won={defenderWon} player_won={session.PlayerWon} wave={session.Wave} score={session.Score} hp={Mathf.Max(0, session.Hp):F0} online={session.Config.Remote} forfeit={forfeitWin} seconds={matchSeconds:F1}");
            if (session.Config.Remote && session.Config.Role == Role.Defender && link != null)
            {
                link.SendState(session);
                link.SendEnd(defenderWon);
            }
            SaveRun();
        }

        void TogglePause()
        {
            if (session == null || session.Ended || session.Config.Remote) return;
            session.Paused = !session.Paused;
            pauseLabel.text = session.Paused ? "Tiếp tục" : "Tạm dừng";
            if (session.Paused) ClearDrawing();
        }

        void ShowMenu(bool open)
        {
            menuOpen = open;
            menuPanel.SetActive(open);
            bookPanel.SetActive(false);
            resumeButton.gameObject.SetActive(inMatch && session != null && !session.Ended);
            if (open) ClearDrawing();
        }

        void BackToMenu()
        {
            endPanel.SetActive(false);
            if (session != null && (session.Ended || (session.Config.Remote && session.Paused))) { inMatch = false; view.Clear(); _ = LeaveRoom(); }
            ShowMenu(true);
        }

        void Rematch()
        {
            if (session != null && session.Config.Remote) { endPanel.SetActive(false); inMatch = false; view.Clear(); }
            StartMatch();
        }

        // ---------------------------------------------------------------- input

        void HandlePointer(bool allowInput)
        {
            if (!ReadPointer(out var pressed, out var held, out var released, out var position)) return;
            if (!allowInput)
            {
                if (drawingActive) { drawingActive = false; RefreshStrokes(); }
                return;
            }
            if (pressed && OverUI(position)) return;
            if (session.Config.Role == Role.Attacker)
            {
                if (pressed) SummonAt(position);
                return;
            }
            if (pressed)
            {
                drawingActive = true;
                screenStrokes.Add(new List<Vector2> { ToCanvas(position) });
                drawing.Add(new List<Vec2> { ToDrawing(position) });
                RefreshStrokes();
            }
            else if (drawingActive && held)
            {
                var last = drawing[drawing.Count - 1];
                var point = ToDrawing(position);
                var previous = last[last.Count - 1];
                if (Mathf.Abs(point.X - previous.X) + Mathf.Abs(point.Y - previous.Y) > 3 && Hypot(point, previous) > 3)
                {
                    last.Add(point);
                    screenStrokes[screenStrokes.Count - 1].Add(ToCanvas(position));
                    RefreshStrokes();
                }
            }
            else if (drawingActive && released)
            {
                drawingActive = false;
                if (!multi) Fire();
            }
        }

        static float Hypot(Vec2 a, Vec2 b) => Mathf.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        static bool ReadPointer(out bool pressed, out bool held, out bool released, out Vector2 position)
        {
            var touch = Touchscreen.current;
            if (touch != null && (touch.primaryTouch.press.isPressed || touch.primaryTouch.press.wasReleasedThisFrame))
            {
                pressed = touch.primaryTouch.press.wasPressedThisFrame;
                held = touch.primaryTouch.press.isPressed;
                released = touch.primaryTouch.press.wasReleasedThisFrame;
                position = touch.primaryTouch.position.ReadValue();
                return true;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                pressed = mouse.leftButton.wasPressedThisFrame;
                held = mouse.leftButton.isPressed;
                released = mouse.leftButton.wasReleasedThisFrame;
                position = mouse.position.ReadValue();
                return true;
            }
            pressed = held = released = false;
            position = default;
            return false;
        }

        bool OverUI(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
            return uiHits.Count > 0;
        }

        Vector2 ToCanvas(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(strokeGraphic.rectTransform, screen, null, out var local);
            return local;
        }

        static Vec2 ToDrawing(Vector2 screen) => new Vec2(screen.x, Screen.height - screen.y);

        void RefreshStrokes()
        {
            strokeGraphic.SetStrokes(screenStrokes);
            if (drawing.Count > 0) SetLog($"Độ phức tạp: {Mathf.RoundToInt(GameRules.Complexity(drawing) * 100)}%");
        }

        void ClearDrawing()
        {
            drawingActive = false;
            screenStrokes.Clear();
            drawing.Clear();
            if (strokeGraphic != null) strokeGraphic.SetStrokes(screenStrokes);
        }

        void Fire()
        {
            if (session == null || session.Ended || drawing.Count == 0) return;
            var points = drawing.Sum(s => s.Count);
            if (points < GameRules.MinShotPoints) { SetLog("Nét vẽ quá ngắn, hãy vẽ dài hơn."); ClearDrawing(); return; }
            var pixels = StrokeRasterizer.Rasterize(drawing);
            var guess = classifier != null ? classifier.Classify(pixels) : RunePrediction.Missing;
            var result = session.Fire(drawing, guess.Index, guess.Probability);
            if (result.Status == FireStatus.Fired) sound.Play(result.Recognized ? RuneAudio.Sfx.ShotRune : RuneAudio.Sfx.ShotFree); // at once, before the recognition text
            ShowPreview(pixels);
            var label = guess.Index >= 0 ? GameRules.Runes[guess.Index].Name : "-";
            var recognition = !guess.Available ? "Thiếu model AI: hình tự do"
                : result.Recognized ? $"Nhận diện: {label} ({guess.Probability:P0})"
                : GameRules.IsRecognized(guess.Index, guess.Probability) ? $"Nét quá đơn giản (AI đoán {label} {guess.Probability:P0}): vẽ đủ hình mới được thưởng"
                : $"Hình tự do (AI đoán {label} {guess.Probability:P0} < 70%)";
            prediction.text = $"{recognition}\n{result.Damage} sát thương · độ phức tạp {Mathf.RoundToInt(result.Complexity * 100)}%";
            SetLog(result.Status == FireStatus.Fired ? "Đã phóng chính hình bạn vừa vẽ!" : result.Status == FireStatus.NoTarget ? "Chưa có quái để bắn." : "Không bắn được lúc này.");
            Debug.Log($"[Runebound.Game] shot status={result.Status} label={(guess.Index >= 0 ? GameRules.Runes[guess.Index].Id : "none")} probability={guess.Probability:F4} recognized={result.Recognized} damage={result.Damage} complexity={result.Complexity:F3} strokes={drawing.Count} points={points}");
            ClearDrawing();
        }

        void SummonAt(Vector2 screen)
        {
            var cam = ActiveCamera();
            if (cam == null || view.arena == null) return;
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(view.arena.up, view.arena.position);
            if (!plane.Raycast(ray, out var distance)) return;
            var field = view.ToField(view.arena.InverseTransformPoint(ray.GetPoint(distance)));
            if (field.x < -0.05f || field.x > 1.05f || field.y < -0.2f || field.y > 1.1f) { SetLog("Chạm vào trong sân để thả quái."); return; }
            SummonField(pick, field.x, field.y);
        }

        /// <summary>Summon at a field position (touch, or the Day 3 match probe); online it is also sent to the room.</summary>
        bool SummonField(int tier, float x, float y)
        {
            var name = GameRules.Monsters[tier].Name;
            if (session.Summon(tier, x, y))
            {
                if (session.Config.Mirror && link != null) { var p = GameRules.ClampSummon(tier, x, y); link.SendSpawn(tier, p.X, p.Y); }
                SetLog("Đã thả " + name);
                sound.Play(RuneAudio.Sfx.Summon);
                Debug.Log($"[Runebound.Game] summon tier={tier} x={x:F2} y={Mathf.Min(y, GameRules.MaxSummonYFor(tier)):F2} energy={session.Energy:F1}");
                return true;
            }
            SetLog("Chưa đủ năng lượng cho " + name);
            return false;
        }

        void ShowPreview(float[] pixels)
        {
            if (previewTexture == null) { previewTexture = new Texture2D(28, 28, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; preview.texture = previewTexture; preview.color = Color.white; }
            var colors = new Color32[784];
            for (var y = 0; y < 28; y++)
                for (var x = 0; x < 28; x++)
                {
                    var v = (byte)Mathf.RoundToInt(pixels[y * 28 + x] * 255);
                    colors[(27 - y) * 28 + x] = new Color32(v, v, v, 255);
                }
            previewTexture.SetPixels32(colors);
            previewTexture.Apply();
        }

        // ---------------------------------------------------------------- HUD

        void UpdateHud()
        {
            var hp = Mathf.Max(0, Mathf.RoundToInt(session.Hp));
            stats.text = session.Config.Duel
                ? (session.Config.Remote ? $"Online {link?.Room}   " : "") + $"Còn {Mathf.CeilToInt(session.TimeLeft)}s   Điểm {session.Score}   Quái {session.Monsters.Count}   Cổng {hp}"
                : $"Màn {session.Wave}/10   Điểm {session.Score}   Quái còn {session.Remaining}   Cổng {hp}";
            hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(session.Hp / 100f), 1);
            // Gate HP bar colour only: green when safe, orange, then red below 30%.
            hpFill.color = session.Hp > 60 ? new Color(0.45f, 0.88f, 0.66f) : session.Hp > 30 ? new Color(1f, 0.7f, 0.38f) : new Color(1f, 0.38f, 0.42f);
            energy.text = $"Năng lượng {Mathf.FloorToInt(session.Energy)}/10";
            if (placement != null && !placement.IsPlaced && !menuOpen && !session.Ended) SetLog("Đặt sân trước: quét mặt phẳng rồi chạm để đặt, hoặc chọn Sân 3D.");
        }

        void SetLog(string message) { if (log != null) log.text = message; }

        void RefreshChoices()
        {
            foreach (var (image, role) in roleButtons) image.color = role == config.Role ? ActiveColor : ButtonColor;
            foreach (var (image, difficulty) in difficultyButtons) image.color = difficulty == config.Difficulty ? ActiveColor : ButtonColor;
            foreach (var (image, tier) in pickButtons) image.color = tier == pick ? ActiveColor : ButtonColor;
            foreach (var (image, isOnline) in modeButtons) image.color = isOnline == online ? ActiveColor : ButtonColor;
            if (onlineFields != null) onlineFields.SetActive(online);
            if (onlineActions != null) onlineActions.SetActive(online);
            if (difficultyRow != null) difficultyRow.SetActive(!online);
        }

        // ---------------------------------------------------------------- UI construction

        void BuildUI()
        {
            var canvasGo = new GameObject("Game Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280);

            var strokeGo = new GameObject("Strokes", typeof(RectTransform), typeof(StrokeGraphic));
            strokeGo.transform.SetParent(canvas.transform, false);
            Stretch(strokeGo.GetComponent<RectTransform>());
            strokeGraphic = strokeGo.GetComponent<StrokeGraphic>();
            strokeGraphic.color = Rune;
            strokeGraphic.thickness = 9f; // display only: the AI reads the raw points in `drawing`
            strokeGraphic.raycastTarget = false;
            var glow = strokeGo.AddComponent<Outline>(); // soft halo around the drawn rune
            glow.effectColor = new Color(Rune.r, Rune.g, Rune.b, 0.3f);
            glow.effectDistance = new Vector2(3, -3);

            safeRoot = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
            safeRoot.SetParent(canvas.transform, false);
            Stretch(safeRoot);

            // Top HUD
            var top = Panel(safeRoot, "Top HUD", new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -176), new Vector2(-8, -8));
            stats = Label(top, "Stats", "RUNEBOUND", 24, TextAnchor.MiddleLeft, Gold);
            stats.fontStyle = FontStyle.Bold;
            var statsGlow = stats.gameObject.AddComponent<Outline>();
            statsGlow.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.22f);
            statsGlow.effectDistance = new Vector2(2, -2);
            Place(stats.rectTransform, 0, 1, -8, -44, 12, -12);
            var hpBack = Panel(top, "HP", new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -58), new Vector2(-12, -48));
            hpBack.GetComponent<Image>().color = new Color(0.23f, 0.18f, 0.28f);
            hpFill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            hpFill.transform.SetParent(hpBack, false);
            Stretch(hpFill.rectTransform);
            hpFill.color = new Color(1f, 0.45f, 0.45f);
            hpFill.raycastTarget = false;
            var actions = new (string label, Action action)[]
            {
                // In a running online match the Menu button asks to leave (a forfeit) instead of opening the menu behind a live match.
                ("Menu", () => { if (OnlineMatchRunning) { leavePanel.SetActive(true); return; } if (session != null && !session.Ended && !session.Paused) TogglePause(); ShowMenu(true); }),
                ("Tạm dừng", TogglePause),
                ("AR", () => placement?.UseAR()),
                ("Đặt lại", () => placement?.ResetPlacement()),
                ("Sân 3D", () => placement?.UseFallback()),
            };
            for (var i = 0; i < actions.Length; i++)
            {
                var b = MakeButton(top, actions[i].label, actions[i].action, 20);
                Place((RectTransform)b.transform, i / 5f, (i + 1) / 5f, -66, -114, 4, -4);
                if (i == 1) { pauseLabel = b.GetComponentInChildren<Text>(); pauseButton = b; }
            }
            status = Label(top, "AR Status", "Đang khởi tạo...", 17, TextAnchor.MiddleLeft, new Color(0.75f, 0.83f, 0.93f));
            Place(status.rectTransform, 0, 1, -118, -166, 12, -12);

            // Defender panel
            defenderPanel = Panel(safeRoot, "Defender Panel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 8), new Vector2(-8, 196)).gameObject;
            var dp = (RectTransform)defenderPanel.transform;
            prediction = Label(dp, "Prediction", "Chưa có hình vẽ", 19, TextAnchor.UpperLeft, Teal);
            Place(prediction.rectTransform, 0, 1, -8, -60, 12, -150);
            log = Label(dp, "Log", "", 17, TextAnchor.UpperLeft, new Color(0.64f, 0.85f, 0.86f));
            Place(log.rectTransform, 0, 1, -62, -110, 12, -150);
            var multiButton = MakeButton(dp, "Ghép nét: TẮT", ToggleMulti, 18);
            Place((RectTransform)multiButton.transform, 0, 0.27f, -122, -178, 8, -4);
            multiLabel = multiButton.GetComponentInChildren<Text>();
            fireButton = MakeButton(dp, "BẮN HÌNH", Fire, 20);
            Place((RectTransform)fireButton.transform, 0.27f, 0.52f, -122, -178, 4, -4);
            fireButton.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.65f);
            fireButton.gameObject.SetActive(false);
            var clear = MakeButton(dp, "Xóa nét", () => { ClearDrawing(); SetLog("Đã xóa nét."); }, 18);
            Place((RectTransform)clear.transform, 0.52f, 0.77f, -122, -178, 4, -4);
            preview = new GameObject("Input 28x28", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            preview.transform.SetParent(dp, false);
            var pr = preview.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(1, 1); pr.pivot = new Vector2(1, 1);
            pr.anchoredPosition = new Vector2(-10, -10); pr.sizeDelta = new Vector2(128, 128);
            preview.color = Color.black;
            preview.raycastTarget = false;
            var previewLabel = Label(dp, "Preview Label", "Ảnh AI 28×28", 14, TextAnchor.MiddleCenter, new Color(0.7f, 0.78f, 0.9f));
            previewLabel.rectTransform.anchorMin = previewLabel.rectTransform.anchorMax = new Vector2(1, 1);
            previewLabel.rectTransform.pivot = new Vector2(1, 1);
            previewLabel.rectTransform.anchoredPosition = new Vector2(-10, -142); previewLabel.rectTransform.sizeDelta = new Vector2(128, 30);

            // Attacker panel
            attackerPanel = Panel(safeRoot, "Attacker Panel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 8), new Vector2(-8, 196)).gameObject;
            var ap = (RectTransform)attackerPanel.transform;
            var title = Label(ap, "Title", "CHÚA QUỶ: chọn quái rồi chạm vào sân", 19, TextAnchor.MiddleLeft, new Color(1f, 0.61f, 0.56f));
            Place(title.rectTransform, 0, 0.7f, -6, -44, 12, -4);
            energy = Label(ap, "Energy", "Năng lượng 10/10", 20, TextAnchor.MiddleRight, Gold);
            Place(energy.rectTransform, 0.6f, 1, -6, -44, 4, -12);
            var attLog = Label(ap, "Log", "", 16, TextAnchor.MiddleLeft, new Color(0.64f, 0.85f, 0.86f));
            Place(attLog.rectTransform, 0, 1, -46, -80, 12, -12);
            for (var i = 0; i < GameRules.Picks.Length; i++)
            {
                var tier = GameRules.Picks[i];
                var b = MakeButton(ap, $"{GameRules.Monsters[tier].Name}\nNăng lượng {GameRules.Cost(tier)}", () => { pick = tier; RefreshChoices(); }, 16);
                Place((RectTransform)b.transform, i / 5f, (i + 1) / 5f, -86, -180, 4, -4);
                pickButtons.Add((b.GetComponent<Image>(), tier));
            }
            attackerPanel.SetActive(false);
            // Defender and attacker share the log line; point the log at whichever panel is active.
            var defenderLog = log;
            attackerPanel.AddComponent<PanelHook>().onEnable = () => log = attLog;
            defenderPanel.AddComponent<PanelHook>().onEnable = () => log = defenderLog;

            BuildMenu();
            BuildEnd();
            ApplyLayout();
        }

        void BuildMenu()
        {
            menuPanel = Panel(safeRoot, "Menu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            menuPanel.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 0.97f);
            var column = Column(menuPanel.transform, 620);
            Header(column, "RUNEBOUND", 58, Gold);
            Header(column, "SKETCH DEFENSE · Vẽ nên phép thuật của riêng bạn", 20, new Color(0.68f, 0.75f, 0.85f));
            Header(column, "Vai của bạn", 20, Teal);
            var roles = Row(column);
            roleButtons.Add((MakeButton(roles, "Người chống quái", () => { config.Role = Role.Defender; RefreshChoices(); }, 20).GetComponent<Image>(), Role.Defender));
            roleButtons.Add((MakeButton(roles, "Người thả quái", () => { config.Role = Role.Attacker; RefreshChoices(); }, 20).GetComponent<Image>(), Role.Attacker));
            Header(column, "Chế độ", 20, Teal);
            var modes = Row(column);
            modeButtons.Add((MakeButton(modes, "Offline (bot)", () => { online = false; RefreshChoices(); }, 20).GetComponent<Image>(), false));
            modeButtons.Add((MakeButton(modes, "Online 2 người", () => { online = true; RefreshChoices(); }, 20).GetComponent<Image>(), true));
            var fields = Row(column);
            onlineFields = fields.gameObject;
            serverInput = MakeInput(fields, PlayerPrefs.GetString(ServerKey, CloudServer), "Server wss://...");
            roomInput = MakeInput(fields, PlayerPrefs.GetString("runebound.room", "ROOM1"), "Mã phòng");
            roomInput.characterLimit = 12;
            var roomActions = Row(column);
            onlineActions = roomActions.gameObject;
            MakeButton(roomActions, "Tạo phòng (vai đang chọn)", CreateRoom, 19).GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.65f);
            MakeButton(roomActions, "Vào bằng mã", JoinByCode, 19).GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.65f);
            var difficultyBlock = new GameObject("Difficulty Block", typeof(RectTransform), typeof(VerticalLayoutGroup));
            difficultyBlock.transform.SetParent(column, false);
            var blockLayout = difficultyBlock.GetComponent<VerticalLayoutGroup>();
            blockLayout.spacing = 10; blockLayout.childControlWidth = blockLayout.childControlHeight = true; blockLayout.childForceExpandHeight = false;
            difficultyRow = difficultyBlock;
            Header(difficultyBlock.transform, "Độ khó của bot", 20, Teal);
            var difficulties = Row(difficultyBlock.transform);
            difficultyButtons.Add((MakeButton(difficulties, "Dễ", () => { config.Difficulty = Difficulty.Easy; RefreshChoices(); }, 20).GetComponent<Image>(), Difficulty.Easy));
            difficultyButtons.Add((MakeButton(difficulties, "Khó", () => { config.Difficulty = Difficulty.Hard; RefreshChoices(); }, 20).GetComponent<Image>(), Difficulty.Hard));
            menuNote = Header(column, "Online: một máy bấm Tạo phòng rồi gửi mã, máy kia nhập mã và bấm Vào bằng mã. Không cần chung Wi-Fi.", 16, new Color(0.68f, 0.75f, 0.85f));
            var actions = Row(column);
            resumeButton = MakeButton(actions, "Tiếp tục", () => { ShowMenu(false); if (session != null && session.Paused) TogglePause(); }, 22);
            MakeButton(actions, "Vào trận mới", StartMatch, 22).GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.65f);
            var extras = Row(column);
            MakeButton(extras, "Sách phép thuật", () => { bookPanel.SetActive(true); }, 20);
            MakeButton(extras, "Trận gần đây", ShowRuns, 20);
            // Sound and music switches share the extras row so the menu keeps its height in landscape.
            soundLabel = MakeButton(extras, "Âm: BẬT", () => { sound.SetSound(!sound.SoundOn); RefreshSoundLabels(); }, 20).GetComponentInChildren<Text>();
            musicLabel = MakeButton(extras, "Nhạc: BẬT", () => { sound.SetMusicOn(!sound.MusicOn); RefreshSoundLabels(); }, 20).GetComponentInChildren<Text>();

            runsPanel = Panel(safeRoot, "Runs", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            runsPanel.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 1f); // opaque: the menu must not show through
            var runsColumn = Column(runsPanel.transform, 680);
            Header(runsColumn, "20 trận gần đây (server)", 32, Gold);
            runsText = Header(runsColumn, "", 17, new Color(0.85f, 0.9f, 0.97f));
            var runsBack = Row(runsColumn);
            runsBack.GetComponent<LayoutElement>().flexibleHeight = 0; // keep the button at row height when the list is short
            MakeButton(runsBack, "Quay lại", () => runsPanel.SetActive(false), 20);
            runsPanel.SetActive(false);

            waitingPanel = Panel(safeRoot, "Waiting", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-310, -190), new Vector2(310, 190)).gameObject;
            waitingPanel.GetComponent<Image>().color = new Color(0.06f, 0.1f, 0.2f, 0.98f);
            var waitColumn = Column(waitingPanel.transform, 560);
            waitingText = Header(waitColumn, "", 22, new Color(0.85f, 0.9f, 0.97f));
            var waitRow = Row(waitColumn);
            var copyButton = MakeButton(waitRow, "Sao chép mã", () =>
            {
                GUIUtility.systemCopyBuffer = link?.Room ?? roomInput.text;
                SetMenuNote("Đã sao chép mã phòng " + GUIUtility.systemCopyBuffer + ".");
            }, 20);
            copyCodeButton = copyButton.gameObject;
            copyCodeButton.SetActive(false);
            var waitingButton = MakeButton(waitRow, "Hủy", () => { if (waiting) CancelWaiting(); else waitingPanel.SetActive(false); }, 20);
            waitingButtonLabel = waitingButton.GetComponentInChildren<Text>();
            waitingPanel.SetActive(false);

            leavePanel = Panel(safeRoot, "Leave", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330, -150), new Vector2(330, 150)).gameObject;
            leavePanel.GetComponent<Image>().color = new Color(0.06f, 0.1f, 0.2f, 0.98f);
            var leaveColumn = Column(leavePanel.transform, 620);
            Header(leaveColumn, "Rời trận online?", 28, Gold);
            Header(leaveColumn, "Trận vẫn đang chạy. Nếu rời, bạn bị xử thua và đối thủ được tính thắng.", 18, new Color(0.85f, 0.9f, 0.97f));
            var leaveRow = Row(leaveColumn);
            MakeButton(leaveRow, "Ở lại", () => leavePanel.SetActive(false), 20);
            MakeButton(leaveRow, "Rời trận", () => { _ = ForfeitMatch("button"); }, 20).GetComponent<Image>().color = new Color(0.62f, 0.22f, 0.22f);
            // An online match cannot open the menu, so this box carries a mute switch for both sound and music.
            muteLabel = MakeButton(leaveRow, "Tắt tiếng", () =>
            {
                var on = !(sound.SoundOn || sound.MusicOn);
                sound.SetSound(on); sound.SetMusicOn(on);
                RefreshSoundLabels();
            }, 20).GetComponentInChildren<Text>();
            leavePanel.SetActive(false);

            BuildBook();
            RefreshSoundLabels();
        }

        void RefreshSoundLabels()
        {
            soundLabel.text = "Âm: " + (sound.SoundOn ? "BẬT" : "TẮT");
            musicLabel.text = "Nhạc: " + (sound.MusicOn ? "BẬT" : "TẮT");
            muteLabel.text = sound.SoundOn || sound.MusicOn ? "Tắt tiếng" : "Bật tiếng";
        }

        void BuildEnd()
        {
            endPanel = Panel(safeRoot, "End", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -170), new Vector2(300, 170)).gameObject;
            endPanel.GetComponent<Image>().color = new Color(0.06f, 0.1f, 0.2f, 0.97f);
            var column = Column(endPanel.transform, 560);
            endTitle = Header(column, "", 40, Gold);
            endBody = Header(column, "", 20, new Color(0.8f, 0.86f, 0.95f));
            var row = Row(column);
            MakeButton(row, "Chơi lại", Rematch, 22).GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.65f);
            MakeButton(row, "Về menu", BackToMenu, 22);
            endPanel.SetActive(false);
        }

        void ToggleMulti()
        {
            multi = !multi;
            multiLabel.text = "Ghép nét: " + (multi ? "BẬT" : "TẮT");
            fireButton.gameObject.SetActive(multi);
            if (!multi && drawing.Count > 0) Fire();
        }

        void ApplyLayout()
        {
            screenWidth = Screen.width; screenHeight = Screen.height; safeArea = Screen.safeArea;
            if (screenWidth <= 0 || screenHeight <= 0) return;
            var landscape = screenWidth > screenHeight;
            scaler.referenceResolution = landscape ? new Vector2(1280, 720) : new Vector2(720, 1280);
            scaler.matchWidthOrHeight = landscape ? 1 : 0;
            safeRoot.anchorMin = new Vector2(safeArea.xMin / screenWidth, safeArea.yMin / screenHeight);
            safeRoot.anchorMax = new Vector2(safeArea.xMax / screenWidth, safeArea.yMax / screenHeight);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
            Debug.Log($"[Runebound.Game] layout={screenWidth}x{screenHeight} safe={safeArea} landscape={landscape}");
        }

        // ---------------------------------------------------------------- UI helpers

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>Horizontal anchors as fractions, vertical offsets from the parent's top edge.</summary>
        static void Place(RectTransform rect, float xMin, float xMax, float top, float bottom, float left, float right)
        {
            rect.anchorMin = new Vector2(xMin, 1); rect.anchorMax = new Vector2(xMax, 1); rect.pivot = new Vector2(0.5f, 1);
            rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(right, top);
        }

        RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            go.GetComponent<Image>().color = PanelColor;
            var edge = go.AddComponent<Outline>(); // thin rune-coloured border; raycasting is unchanged
            edge.effectColor = Edge;
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            return rect;
        }

        Text Label(Transform parent, string name, string value, int size, TextAnchor anchor, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = font; text.fontSize = size; text.text = value; text.color = color; text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 11; text.resizeTextMaxSize = size;
            return text;
        }

        Button MakeButton(Transform parent, string label, Action action, int size)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonColor;
            go.GetComponent<LayoutElement>().preferredHeight = 58;
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => action());
            var border = go.AddComponent<Outline>();
            border.effectColor = new Color(Rune.r, Rune.g, Rune.b, 0.35f);
            border.effectDistance = new Vector2(1.5f, -1.5f);
            var text = Label(go.transform, "Label", label, size, TextAnchor.MiddleCenter, Color.white);
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(4, 2); text.rectTransform.offsetMax = new Vector2(-4, -2);
            return button;
        }

        InputField MakeInput(Transform parent, string value, string placeholder)
        {
            var go = new GameObject("Input " + placeholder, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.22f, 1f);
            go.GetComponent<LayoutElement>().preferredHeight = 58;
            var text = Label(go.transform, "Text", "", 18, TextAnchor.MiddleLeft, Color.white);
            text.supportRichText = false; text.resizeTextForBestFit = false;
            Stretch(text.rectTransform); text.rectTransform.offsetMin = new Vector2(10, 2); text.rectTransform.offsetMax = new Vector2(-10, -2);
            var hint = Label(go.transform, "Placeholder", placeholder, 18, TextAnchor.MiddleLeft, new Color(0.6f, 0.66f, 0.76f));
            hint.resizeTextForBestFit = false;
            Stretch(hint.rectTransform); hint.rectTransform.offsetMin = new Vector2(10, 2); hint.rectTransform.offsetMax = new Vector2(-10, -2);
            var input = go.GetComponent<InputField>();
            input.textComponent = text; input.placeholder = hint; input.lineType = InputField.LineType.SingleLine;
            input.text = value;
            return input;
        }

        Transform Column(Transform parent, float width)
        {
            var go = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0); rect.anchorMax = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(width, -24);
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 10; layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            return go.transform;
        }

        Transform Row(Transform parent)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 58;
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            return go.transform;
        }

        Text Header(Transform parent, string value, int size, Color color)
        {
            var text = Label(parent, "Header", value, size, TextAnchor.MiddleCenter, color);
            text.resizeTextForBestFit = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        void OnDestroy()
        {
            if (previewTexture != null) Destroy(previewTexture);
            link?.Dispose();
        }

        void OnApplicationQuit() { link?.Dispose(); }
    }

    /// <summary>Tiny helper that runs a callback when a panel becomes active.</summary>
    public sealed class PanelHook : MonoBehaviour
    {
        public Action onEnable;
        void OnEnable() { onEnable?.Invoke(); }
    }
}
