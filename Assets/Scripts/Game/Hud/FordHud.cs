using System;
using HoldTheFord.Game.Towers;
using UnityEngine;
using UnityEngine.UIElements;

namespace HoldTheFord.Game.Hud
{
    /// <summary>
    /// The on-screen HUD: gold, lives and wave always visible; a button per tower and
    /// the start-wave button; short messages; the price above the placement ghost;
    /// the win and lose panel with restart (design/game-brief.md, "Features"). It
    /// shows what it is told and reports button presses as events; it holds no game
    /// state. Port of src/ui/hud.gd, built in UI Toolkit from code.
    /// </summary>
    public sealed class FordHud : MonoBehaviour
    {
        private static readonly Color PanelBg = new Color(0.1f, 0.12f, 0.16f, 0.82f);
        /// <summary>USS class of every HUD button: colours and hover in Assets/UI/HudButtons.uss.</summary>
        public const string ButtonClass = "hud-button";
        private static readonly Color GoldColor = new Color(1f, 0.84f, 0.3f);
        private static readonly Color LivesColor = new Color(1f, 0.55f, 0.5f);
        private static readonly Color WaveColor = new Color(0.75f, 0.88f, 1f);
        private static readonly Color PriceOk = new Color(1f, 0.9f, 0.4f);
        private static readonly Color PriceBad = new Color(1f, 0.4f, 0.35f);
        private const float MessageHold = 2.5f;
        private const float MessageFade = 0.6f;

        /// <summary>A tower button was pressed.</summary>
        public event Action<TowerKind> OnTowerPressed;
        /// <summary>The start-wave button was pressed.</summary>
        public event Action OnStartWavePressed;
        /// <summary>The end panel's restart button was pressed.</summary>
        public event Action OnRestartPressed;

        private UIDocument _document;
        private VisualElement _root;
        private Label _gold;
        private Label _lives;
        private Label _wave;
        private readonly Button[] _towers = new Button[3];
        private Button _start;
        private Label _message;
        private Label _price;
        private VisualElement _endPanel;
        private Label _endTitle;
        private Label _endText;
        private float _messageAge = float.MaxValue;
        private bool _ended;

        /// <summary>Builds the HUD on a panel using <paramref name="panelSettings"/>.</summary>
        public void Setup(PanelSettings panelSettings)
        {
            // Set the panel while inactive so the document attaches once, with it.
            gameObject.SetActive(false);
            _document = gameObject.AddComponent<UIDocument>();
            _document.panelSettings = panelSettings;
            gameObject.SetActive(true);
            _root = _document.rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1;

            var stats = Row(28);
            _gold = AddLabel(stats, GoldColor, 26);
            _lives = AddLabel(stats, LivesColor, 26);
            _wave = AddLabel(stats, WaveColor, 26);
            var top = Panel(stats, 14);
            top.style.position = Position.Absolute;
            top.style.left = 16;
            top.style.top = 16;
            _root.Add(top);

            var bar = Row(16);
            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                var k = kind;
                _towers[(int)kind] = AddButton(bar, "", () => OnTowerPressed?.Invoke(k));
            }
            _start = AddButton(bar, HudText.StartWave, () => OnStartWavePressed?.Invoke());
            var bottom = Panel(bar, 14);
            var bottomHolder = FullWidthStrip(bottom);
            bottomHolder.style.bottom = 16;
            _root.Add(bottomHolder);

            _message = new Label();
            Text(_message, Color.white, 30);
            _message.style.unityTextOutlineWidth = 1.2f;
            _message.style.unityTextOutlineColor = new Color(0, 0, 0, 0.8f);
            _message.style.unityTextAlign = TextAnchor.MiddleCenter;
            _message.style.opacity = 0;
            _message.pickingMode = PickingMode.Ignore;
            var messageHolder = FullWidthStrip(_message);
            messageHolder.style.top = 90;
            _root.Add(messageHolder);

            _price = new Label();
            Text(_price, PriceOk, 30);
            _price.style.unityTextOutlineWidth = 1.2f;
            _price.style.unityTextOutlineColor = new Color(0, 0, 0, 0.85f);
            _price.style.position = Position.Absolute;
            _price.style.display = DisplayStyle.None;
            _price.pickingMode = PickingMode.Ignore;
            _root.Add(_price);

            var endBox = new VisualElement();
            endBox.style.alignItems = Align.Center;
            _endTitle = AddLabel(endBox, Color.white, 44);
            _endText = AddLabel(endBox, new Color(0.9f, 0.9f, 0.9f), 24);
            _endText.style.marginTop = 14;
            _endText.style.marginBottom = 14;
            AddButton(endBox, HudText.PlayAgain, () => OnRestartPressed?.Invoke());
            _endPanel = Panel(endBox, 36);
            var endHolder = new VisualElement { pickingMode = PickingMode.Ignore };
            endHolder.style.position = Position.Absolute;
            endHolder.style.left = 0;
            endHolder.style.right = 0;
            endHolder.style.top = 0;
            endHolder.style.bottom = 0;
            endHolder.style.alignItems = Align.Center;
            endHolder.style.justifyContent = Justify.Center;
            endHolder.Add(_endPanel);
            _endPanel.style.display = DisplayStyle.None;
            _root.Add(endHolder);
        }

        /// <summary>Shows the gold total; each tower button greys out when it cannot be paid.</summary>
        public void SetGold(int gold, int archerCost, int stoneCost, int frostCost)
        {
            _gold.text = HudText.Gold(gold);
            SetTower(TowerKind.Archer, gold, archerCost);
            SetTower(TowerKind.Stone, gold, stoneCost);
            SetTower(TowerKind.Frost, gold, frostCost);
        }

        /// <summary>Shows the lives remaining.</summary>
        public void SetLives(int lives) => _lives.text = HudText.Lives(lives);

        /// <summary>Shows wave <paramref name="current"/> of <paramref name="total"/>.</summary>
        public void SetWave(int current, int total) => _wave.text = HudText.Wave(current, total);

        /// <summary>Enables or disables the start-wave button.</summary>
        public void SetStartEnabled(bool enabled) => _start.SetEnabled(enabled && !_ended);

        /// <summary>Shows <paramref name="text"/> at the top centre for a few seconds.</summary>
        public void ShowMessage(string text)
        {
            _message.text = text;
            _messageAge = 0f;
            _message.style.opacity = 1f;
        }

        /// <summary>
        /// Shows the price of the tower being placed above <paramref name="world"/>, gold
        /// when <paramref name="affordable"/>, red otherwise.
        /// </summary>
        public void ShowPrice(int cost, bool affordable, Vector3 world, Camera viewer)
        {
            var panel = _root.panel;
            if (panel == null)
                return;
            var at = RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, viewer);
            _price.text = HudText.Price(cost);
            _price.style.color = affordable ? PriceOk : PriceBad;
            _price.style.display = DisplayStyle.Flex;
            // Centre the label on the point; its size is known after the first layout.
            var size = _price.layout.size;
            var w = float.IsNaN(size.x) ? 0f : size.x;
            var h = float.IsNaN(size.y) ? 0f : size.y;
            _price.style.left = at.x - w * 0.5f;
            _price.style.top = at.y - h * 0.5f;
        }

        /// <summary>Hides the placement price.</summary>
        public void HidePrice() => _price.style.display = DisplayStyle.None;

        /// <summary>Shows the end panel: a win when <paramref name="won"/>, else a loss, with <paramref name="text"/>.</summary>
        public void ShowEnd(bool won, string text)
        {
            _ended = true;
            _endTitle.text = HudText.EndTitle(won);
            _endTitle.style.color = won ? new Color(1f, 0.86f, 0.35f) : new Color(1f, 0.45f, 0.4f);
            _endText.text = text;
            _endPanel.style.display = DisplayStyle.Flex;
            foreach (var button in _towers)
                button.SetEnabled(false);
            _start.SetEnabled(false);
            HidePrice();
        }

        /// <summary>
        /// True when the screen point <paramref name="screen"/> (pixels, origin bottom-left,
        /// as the Input System reports it) is over a HUD element that takes clicks.
        /// </summary>
        public bool IsOverHud(Vector2 screen)
        {
            var panel = _root?.panel;
            if (panel == null)
                return false;
            var flipped = new Vector2(screen.x, Screen.height - screen.y);
            var picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, flipped));
            return picked != null && picked != _root;
        }

        /// <summary>
        /// The screen position (pixels, origin bottom-left) of the centre of bottom-bar
        /// button <paramref name="index"/>: 0-2 the towers, 3 start wave. For the
        /// --hover screenshot option.
        /// </summary>
        public Vector2 BarButtonScreenCentre(int index)
        {
            var button = index < 3 ? _towers[index] : _start;
            var centre = button.worldBound.center;
            var scale = Screen.width / Mathf.Max(_root.worldBound.width, 1f);
            return new Vector2(centre.x * scale, Screen.height - centre.y * scale);
        }

        private void Update()
        {
            if (_messageAge > MessageHold + MessageFade)
                return;
            _messageAge += Time.deltaTime;
            var fade = Mathf.Clamp01((_messageAge - MessageHold) / MessageFade);
            _message.style.opacity = 1f - fade;
        }

        private void SetTower(TowerKind kind, int gold, int cost)
        {
            var button = _towers[(int)kind];
            button.text = HudText.TowerButton(kind, cost);
            button.SetEnabled(HudText.TowerEnabled(gold, cost, _ended));
        }

        private static VisualElement Row(float gap)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.userData = gap;
            return row;
        }

        private static Label AddLabel(VisualElement parent, Color color, int size)
        {
            var label = new Label();
            Text(label, color, size);
            if (parent.userData is float gap && parent.childCount > 0)
                label.style.marginLeft = gap;
            parent.Add(label);
            return label;
        }

        private static Button AddButton(VisualElement parent, string text, Action onClick)
        {
            var button = new Button(onClick) { text = text, focusable = false };
            Text(button, new Color(0.92f, 0.92f, 0.95f), 22);
            button.style.minWidth = 200;
            button.style.height = 52;
            // Background, border and hover come from the stylesheet: an inline
            // background would override the :hover rule.
            button.AddToClassList(ButtonClass);
            button.style.marginLeft = parent.userData is float gap && parent.childCount > 0 ? gap : 0;
            button.style.marginRight = 0;
            button.style.marginTop = 0;
            button.style.marginBottom = 0;
            button.style.paddingLeft = 12;
            button.style.paddingRight = 12;
            parent.Add(button);
            return button;
        }

        private static void Text(TextElement element, Color color, int size)
        {
            element.style.color = color;
            element.style.fontSize = size;
            element.style.unityTextAlign = TextAnchor.MiddleCenter;
        }

        private static VisualElement Panel(VisualElement content, float padding)
        {
            var panel = new VisualElement();
            panel.style.backgroundColor = PanelBg;
            Round(panel, 10);
            panel.style.paddingLeft = padding;
            panel.style.paddingRight = padding;
            panel.style.paddingTop = padding;
            panel.style.paddingBottom = padding;
            panel.Add(content);
            return panel;
        }

        // A full-width strip that centres its child horizontally and lets clicks
        // through everywhere but the child.
        private static VisualElement FullWidthStrip(VisualElement child)
        {
            var strip = new VisualElement { pickingMode = PickingMode.Ignore };
            strip.style.position = Position.Absolute;
            strip.style.left = 0;
            strip.style.right = 0;
            strip.style.alignItems = Align.Center;
            strip.Add(child);
            return strip;
        }

        private static void Round(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = radius;
            element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = radius;
            element.style.borderBottomRightRadius = radius;
        }

    }
}
