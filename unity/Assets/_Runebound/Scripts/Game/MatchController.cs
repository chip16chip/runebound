using System;
using System.Collections.Generic;
using System.Linq;
using Runebound.AR;
using Runebound.Gameplay;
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
    /// </summary>
    public sealed class MatchController : MonoBehaviour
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
        Text stats, status, prediction, log, energy, multiLabel, pauseLabel, endTitle, endBody, bookText;
        Image hpFill;
        Button fireButton, resumeButton;
        RawImage preview;
        Texture2D previewTexture;
        GameObject menuPanel, bookPanel, endPanel, defenderPanel, attackerPanel;
        readonly List<(Image image, Role role)> roleButtons = new List<(Image, Role)>();
        readonly List<(Image image, Difficulty difficulty)> difficultyButtons = new List<(Image, Difficulty)>();
        readonly List<(Image image, int tier)> pickButtons = new List<(Image, int)>();
        int screenWidth, screenHeight;
        Rect safeArea;

        static readonly Color PanelColor = new Color(0.04f, 0.07f, 0.14f, 0.9f);
        static readonly Color ButtonColor = new Color(0.11f, 0.17f, 0.3f, 1f);
        static readonly Color ActiveColor = new Color(0.14f, 0.45f, 0.5f, 1f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.54f);
        static readonly Color Teal = new Color(0.49f, 0.9f, 0.84f);

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
            if (placement != null) placement.statusText = status;
            pick = GameRules.Picks[0];
            RefreshChoices();
            ShowMenu(true);
        }

        void Update()
        {
            if (screenWidth != Screen.width || screenHeight != Screen.height || safeArea != Screen.safeArea) ApplyLayout();
            view.viewCamera = ActiveCamera();
            var ready = placement == null || placement.IsPlaced;
            if (inMatch && session != null)
            {
                var running = ready && !menuOpen && !session.Ended;
                if (running) session.Tick(Time.deltaTime);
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
            session = new GameSession(new GameConfig { Role = config.Role, Difficulty = config.Difficulty }, random.NextDouble);
            session.WaveStarted += wave =>
            {
                var bosses = GameRules.BossCount(wave, session.Mod);
                SetLog($"Màn {wave}: cổng hồi {GameRules.WaveHeal:F0} HP." + (bosses > 0 ? $" Cuối màn có {bosses} quái khủng!" : ""));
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
            prediction.text = "Chưa có hình vẽ";
            SetLog(config.Role == Role.Defender ? "Vẽ lên màn hình rồi thả tay để bắn chính hình vừa vẽ." : "Chọn quái rồi chạm vào nửa xa của sân để thả.");
            ShowMenu(false);
            Debug.Log($"[Runebound.Game] match_start role={config.Role} difficulty={config.Difficulty} ar={placement != null && placement.IsAR}");
        }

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
            endTitle.text = title;
            endBody.text = body;
            endPanel.SetActive(true);
            Debug.Log($"[Runebound.Game] match_end role={session.Config.Role} defender_won={defenderWon} player_won={session.PlayerWon} wave={session.Wave} score={session.Score} hp={Mathf.Max(0, session.Hp):F0}");
        }

        void TogglePause()
        {
            if (session == null || session.Ended) return;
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
            if (session != null && session.Ended) { inMatch = false; view.Clear(); }
            ShowMenu(true);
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
            var name = GameRules.Monsters[pick].Name;
            if (session.Summon(pick, field.x, field.y))
            {
                SetLog("Đã thả " + name);
                Debug.Log($"[Runebound.Game] summon tier={pick} x={field.x:F2} y={Mathf.Min(field.y, GameRules.MaxSummonYFor(pick)):F2} energy={session.Energy:F1}");
            }
            else SetLog("Chưa đủ năng lượng cho " + name);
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
                ? $"Còn {Mathf.CeilToInt(session.TimeLeft)}s   Điểm {session.Score}   Quái {session.Monsters.Count}   Cổng {hp}"
                : $"Màn {session.Wave}/10   Điểm {session.Score}   Quái còn {session.Remaining}   Cổng {hp}";
            hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(session.Hp / 100f), 1);
            energy.text = $"Năng lượng {Mathf.FloorToInt(session.Energy)}/10";
            if (placement != null && !placement.IsPlaced && !menuOpen && !session.Ended) SetLog("Đặt sân trước: quét mặt phẳng rồi chạm để đặt, hoặc chọn Sân 3D.");
        }

        void SetLog(string message) { if (log != null) log.text = message; }

        void RefreshChoices()
        {
            foreach (var (image, role) in roleButtons) image.color = role == config.Role ? ActiveColor : ButtonColor;
            foreach (var (image, difficulty) in difficultyButtons) image.color = difficulty == config.Difficulty ? ActiveColor : ButtonColor;
            foreach (var (image, tier) in pickButtons) image.color = tier == pick ? ActiveColor : ButtonColor;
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
            strokeGraphic.color = new Color(0.49f, 0.93f, 0.94f);
            strokeGraphic.raycastTarget = false;

            safeRoot = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
            safeRoot.SetParent(canvas.transform, false);
            Stretch(safeRoot);

            // Top HUD
            var top = Panel(safeRoot, "Top HUD", new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -176), new Vector2(-8, -8));
            stats = Label(top, "Stats", "RUNEBOUND", 24, TextAnchor.MiddleLeft, Gold);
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
                ("Menu", () => { if (session != null && !session.Ended && !session.Paused) TogglePause(); ShowMenu(true); }),
                ("Tạm dừng", TogglePause),
                ("AR", () => placement?.UseAR()),
                ("Đặt lại", () => placement?.ResetPlacement()),
                ("Sân 3D", () => placement?.UseFallback()),
            };
            for (var i = 0; i < actions.Length; i++)
            {
                var b = MakeButton(top, actions[i].label, actions[i].action, 20);
                Place((RectTransform)b.transform, i / 5f, (i + 1) / 5f, -66, -114, 4, -4);
                if (i == 1) pauseLabel = b.GetComponentInChildren<Text>();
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
            Header(column, "Độ khó của bot", 20, Teal);
            var difficulties = Row(column);
            difficultyButtons.Add((MakeButton(difficulties, "Dễ", () => { config.Difficulty = Difficulty.Easy; RefreshChoices(); }, 20).GetComponent<Image>(), Difficulty.Easy));
            difficultyButtons.Add((MakeButton(difficulties, "Khó", () => { config.Difficulty = Difficulty.Hard; RefreshChoices(); }, 20).GetComponent<Image>(), Difficulty.Hard));
            Header(column, "Chế độ: Offline đấu với bot. Multiplayer 2 người sẽ được ghép vào trận ở bước sau.", 16, new Color(0.68f, 0.75f, 0.85f));
            var actions = Row(column);
            resumeButton = MakeButton(actions, "Tiếp tục", () => { ShowMenu(false); if (session != null && session.Paused) TogglePause(); }, 22);
            MakeButton(actions, "Vào trận mới", StartMatch, 22).GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.65f);
            var extras = Row(column);
            MakeButton(extras, "Sách phép thuật", () => { bookPanel.SetActive(true); }, 20);

            bookPanel = Panel(safeRoot, "Book", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            bookPanel.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 0.98f);
            var bookColumn = Column(bookPanel.transform, 640);
            Header(bookColumn, "Sách phép thuật", 36, Gold);
            var lines = string.Join("\n", GameRules.Runes.Select(r => $"{r.Name}: độ khó {r.Level}/5"));
            bookText = Header(bookColumn, lines, 22, new Color(0.85f, 0.9f, 0.97f));
            Header(bookColumn,
                "Vẽ bất kỳ hình nào cũng gây sát thương. Hình phức tạp mạnh hơn; AI nhận ra một trong sáu mẫu với độ tin cậy từ 70% sẽ cộng thêm thưởng theo độ khó của mẫu. "
                + "Quái đi tới cổng sẽ trừ máu cổng. Vượt 10 màn để thắng.\nNgười thả quái: tiêu năng lượng để thả quái, bot sẽ bắn chặn; quái càng to càng phải thả xa cổng. Giữ cổng tới hết 120 giây thì bên chống thắng.",
                17, new Color(0.75f, 0.83f, 0.93f));
            MakeButton(Row(bookColumn), "Quay lại", () => bookPanel.SetActive(false), 20);
            bookPanel.SetActive(false);
        }

        void BuildEnd()
        {
            endPanel = Panel(safeRoot, "End", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -170), new Vector2(300, 170)).gameObject;
            endPanel.GetComponent<Image>().color = new Color(0.06f, 0.1f, 0.2f, 0.97f);
            var column = Column(endPanel.transform, 560);
            endTitle = Header(column, "", 40, Gold);
            endBody = Header(column, "", 20, new Color(0.8f, 0.86f, 0.95f));
            var row = Row(column);
            MakeButton(row, "Chơi lại", StartMatch, 22).GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.65f);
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
            var text = Label(go.transform, "Label", label, size, TextAnchor.MiddleCenter, Color.white);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(4, 2); text.rectTransform.offsetMax = new Vector2(-4, -2);
            return button;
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
        }
    }

    /// <summary>Tiny helper that runs a callback when a panel becomes active.</summary>
    public sealed class PanelHook : MonoBehaviour
    {
        public Action onEnable;
        void OnEnable() { onEnable?.Invoke(); }
    }
}
