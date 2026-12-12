using Runebound.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Runebound.Game
{
    /// <summary>
    /// The spell book page: one card per rune with its sample drawing (the same template the probe and the
    /// summon shapes use), a gold dot where the stroke starts, the name and a 5-pip difficulty bar. Display only.
    /// </summary>
    public sealed partial class MatchController
    {
        const float BookCardWidth = 200, BookCardHeight = 172, BookSketch = 100;

        void BuildBook()
        {
            bookPanel = Panel(safeRoot, "Book", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            bookPanel.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 0.98f);
            var bookColumn = Column(bookPanel.transform, 640);
            Header(bookColumn, "Sách phép thuật", 36, Gold);
            Header(bookColumn, "Vẽ theo mẫu, bắt đầu từ chấm vàng. Mẫu càng khó, thưởng càng lớn.", 17, Teal);

            var grid = new GameObject("Rune Grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
            grid.transform.SetParent(bookColumn, false);
            var layout = grid.GetComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(BookCardWidth, BookCardHeight);
            layout.spacing = new Vector2(12, 12);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.UpperCenter;
            var rows = (GameRules.Runes.Length + 2) / 3;
            grid.GetComponent<LayoutElement>().preferredHeight = rows * BookCardHeight + (rows - 1) * 12;
            foreach (var rune in GameRules.Runes) RuneCard(grid.transform, rune);

            Header(bookColumn,
                "Vẽ bất kỳ hình nào cũng gây sát thương. Hình phức tạp mạnh hơn; AI nhận ra một trong sáu mẫu với độ tin cậy từ 70% sẽ cộng thêm thưởng theo độ khó của mẫu. "
                + "Quái đi tới cổng sẽ trừ máu cổng. Vượt 10 màn để thắng.\nNgười thả quái: tiêu năng lượng để thả quái, bot sẽ bắn chặn; quái càng to càng phải thả xa cổng. Giữ cổng tới hết 120 giây thì bên chống thắng.\nOnline: hai người chơi thật cùng mã phòng; bên chống thay cho bot.",
                16, new Color(0.75f, 0.83f, 0.93f));
            MakeButton(Row(bookColumn), "Quay lại", () => bookPanel.SetActive(false), 20);
            bookPanel.SetActive(false);
        }

        void RuneCard(Transform parent, RuneKind rune)
        {
            var card = Panel(parent, "Rune " + rune.Id, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            card.GetComponent<Image>().color = new Color(0.06f, 0.1f, 0.2f, 1f);

            // Sample drawing: template points are 0..1 with y down; the graphic draws around its centre with y up.
            var sketch = new GameObject("Sample", typeof(RectTransform), typeof(StrokeGraphic)).GetComponent<RectTransform>();
            sketch.SetParent(card, false);
            sketch.anchorMin = sketch.anchorMax = new Vector2(0.5f, 1);
            sketch.sizeDelta = new Vector2(BookSketch + 8, BookSketch + 8);
            sketch.anchoredPosition = new Vector2(0, -8 - (BookSketch + 8) / 2);
            var points = new System.Collections.Generic.List<Vector2>();
            foreach (var p in rune.Template) points.Add(new Vector2((p.X - 0.5f) * BookSketch, (0.5f - p.Y) * BookSketch));
            var graphic = sketch.GetComponent<StrokeGraphic>();
            graphic.color = Rune;
            graphic.thickness = 5f;
            graphic.raycastTarget = false;
            graphic.SetStrokes(new[] { points });
            var glow = sketch.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(Rune.r, Rune.g, Rune.b, 0.3f);
            glow.effectDistance = new Vector2(2, -2);

            var start = new GameObject("Start", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            start.SetParent(sketch, false);
            start.sizeDelta = new Vector2(12, 12);
            start.anchoredPosition = points[0];
            start.localRotation = Quaternion.Euler(0, 0, 45);
            var startImage = start.GetComponent<Image>();
            startImage.color = Gold; startImage.raycastTarget = false;

            var title = Label(card, "Name", rune.Name, 20, TextAnchor.MiddleCenter, Gold);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, 0, 1, -120, -144, 4, -4);
            var level = Label(card, "Level", "Độ khó", 14, TextAnchor.MiddleRight, new Color(0.75f, 0.83f, 0.93f));
            Place(level.rectTransform, 0, 0.5f, -148, -168, 4, 0);
            for (var i = 0; i < 5; i++)
            {
                var pip = new GameObject("Pip", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                pip.SetParent(card, false);
                pip.anchorMin = pip.anchorMax = new Vector2(0.5f, 1);
                pip.sizeDelta = new Vector2(12, 10);
                pip.anchoredPosition = new Vector2(14 + i * 16, -158);
                var image = pip.GetComponent<Image>();
                image.color = i < rune.Level ? Gold : new Color(0.2f, 0.26f, 0.4f);
                image.raycastTarget = false;
            }
        }
    }
}
