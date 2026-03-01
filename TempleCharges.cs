//Temple Charges edited by Strafeous


using ExileCore2;
using ExileCore2.PoEMemory.Elements;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Numerics;

namespace TempleCharges;

public class TempleCharges : BaseSettingsPlugin<TempleChargesSettings>
{
    private bool _initialized = false;
    private TempleConsolePanel _templePanel;

    private int _chargesCount;
    private int _maxCharges;
    private int _previousChargesCount = -1;
    private int _recentlyGained;
    private bool _chargesFull;
    private bool _areaIsTemple;
    private bool _canGrabRooms;

    private Stopwatch _notificationTimer = new Stopwatch();
    private Stopwatch _panelMissingLogThrottle = new Stopwatch();

    // Per-area tracking
    private Stopwatch _areaTimer = new Stopwatch();
    private Stopwatch _timeToFirstGainTimer = new Stopwatch();
    private bool _hasFirstGain;
    private TimeSpan _timeToFirstGain;
    private int _areaStartCharges = -1;

    private string _output;
    private string _line2;
    private string _line3;

    public override bool Initialise() {
        _initialized = true;
        if (!_panelMissingLogThrottle.IsRunning)
            _panelMissingLogThrottle.Start();
        return true;
    }

    public override void AreaChange(AreaInstance area) {
        //_templePanel = GameController.IngameState.IngameUi.TempleConsolePanel; // temp fix - grab panel by index
        _templePanel = GameController.IngameState.IngameUi.Children[58].AsObject<TempleConsolePanel>();
        _areaIsTemple = area.Area.Id.Equals("IncursionTemple");

        // Reset per-area trackers
        _areaStartCharges = -1;
        _areaTimer.Restart();
        _timeToFirstGainTimer.Restart();
        _hasFirstGain = false;
        _timeToFirstGain = TimeSpan.Zero;
    }

    public override void Tick() {
        if (!_initialized) {
            Initialise();
        }
        if (_templePanel == null) {
            if (_panelMissingLogThrottle.ElapsedMilliseconds > 2000) {
                _panelMissingLogThrottle.Restart();
                DebugWindow.LogError("TempleCharges: Unable to find temple console panel!");
            }
            return;
        }

        _output = "Temple Crystals: ";
        var chargesText = string.Empty;

        try {
            var rawString = _templePanel.Children[8].Children[1].Children[0].Text;
            LogDebug($"Raw string: {rawString}");
            chargesText = rawString.Split(' ').LastOrDefault();
            LogDebug($"Charges text: {chargesText}");
        } catch (Exception ex) {
            _output += "N/A (Open Temple Console)";
            LogDebug($"Exception getting charges text: {ex.Message}");
            return;
        }

        var charges = chargesText.Split('/');

        if (_previousChargesCount >= 0) {
            _previousChargesCount = _chargesCount;
        }
        
        try {
            _chargesCount = int.Parse(charges[0]);
            _maxCharges = int.Parse(charges[1]);
        } catch (Exception ex) {
            LogDebug($"Exception parsing charges: {ex.Message}");
        }

        // Establish per-area baseline once we have valid data
        if (_areaStartCharges < 0) {
            _areaStartCharges = _chargesCount;
        }

        if (_previousChargesCount < 0) {
            _previousChargesCount = _chargesCount;
        }

        _chargesFull = charges.Length > 1 && _chargesCount >= _maxCharges;

        try {
            _canGrabRooms = _templePanel.Children[9].Children[2].ChildCount <= 0 &&
                 _chargesCount >= 6 &&
                !(_templePanel.Children[8].Children[0].Children[0].Text.Contains("close temple") ||
                    _areaIsTemple);
        } catch (Exception ex) {
            LogDebug($"Exception getting room cards: {ex.Message}");
        }

        _output += $"{_chargesCount}/{_maxCharges}{(Settings.ShowActive && _canGrabRooms ? $" (Turn in)" : string.Empty)}";
        
        if (_previousChargesCount < _chargesCount) {
            _recentlyGained = _chargesCount - _previousChargesCount;
            if (_recentlyGained > 0 && _recentlyGained <= 10)
                Settings.LastGainPersisted.Value = _recentlyGained;
            _notificationTimer.Restart();

            if (!_hasFirstGain) {
                _hasFirstGain = true;
                _timeToFirstGain = _timeToFirstGainTimer.Elapsed;
            }
        }

        // Build extra lines (kept separate so Render can color title/amount differently)
        _line2 = string.Empty;
        _line3 = string.Empty;

        if (_notificationTimer.IsRunning && _notificationTimer.ElapsedMilliseconds < 10000) {
            _line2 = $"Recently gained: {_recentlyGained}";
        } else if (Settings.ShowLastGain && Settings.LastGainPersisted.Value > 0) {
            _line2 = $"Last gain: {Settings.LastGainPersisted.Value}";
        }

        if (Settings.ShowCrystalsPerHour && _areaStartCharges >= 0 && _areaTimer.IsRunning) {
            var elapsedHours = _areaTimer.Elapsed.TotalHours;
            if (elapsedHours > 0.0) {
                var gained = _chargesCount - _areaStartCharges;
                var rate = gained / Math.Max(elapsedHours, 0.000001);
                _line3 = $"Crystals/hr: {rate:0.0}";
            }
        }

        if (Settings.ShowTimeInMap) {
            var t = _areaTimer.Elapsed;
            var s = (t.TotalHours >= 1)
                ? $"{(int)t.TotalHours:D2}:{t.Minutes:D2}:{t.Seconds:D2}"
                : $"{t.Minutes:D2}:{t.Seconds:D2}";

            // Prefer line3, otherwise line2 if free
            if (string.IsNullOrEmpty(_line3)) _line3 = $"Time in map: {s}";
            else if (string.IsNullOrEmpty(_line2)) _line2 = $"Time in map: {s}";
        }

    }

    public override void Render() {
        if (GameController.IngameState.IngameUi.FullscreenPanels.Any(x => x.IsVisible)
        || GameController.IngameState.IngameUi.LargePanels.Any(x => x.IsVisible)
        || GameController.IngameState.IngameUi.OpenLeftPanel.IsVisible
        || GameController.IngameState.IngameUi.OpenRightPanel.IsVisible) {
            return;
        }
        
        if (_notificationTimer.IsRunning && _notificationTimer.ElapsedMilliseconds >= 10000) {
            _notificationTimer.Reset();
        }

        // Colors
        var titleColor = Settings.TitleColor;
        var amountColor = Settings.AmountColor;
        if (Settings.UseStatusColors) {
            if (_chargesFull) amountColor = Settings.FullColor;
            else if (_canGrabRooms) amountColor = Settings.TurnInColor;
        }

        // Split line 1 into segments so we can color title vs amount
        const string title = "Temple Crystals: ";
        var amount = _output.StartsWith(title) ? _output.Substring(title.Length) : _output;

        // Measure text
        var titleSize = Graphics.MeasureText(title);
        var amountSize = Graphics.MeasureText(amount);
        float lineHeight = Math.Max(titleSize.Y, amountSize.Y);

        float line1Width = titleSize.X + amountSize.X;
        float boxWidth = line1Width;

        int extraLines = 0;
        float line2Width = 0;
        float line3Width = 0;

        if (!string.IsNullOrEmpty(_line2)) {
            line2Width = Graphics.MeasureText(_line2).X;
            boxWidth = Math.Max(boxWidth, line2Width);
            extraLines++;
        }
        if (!string.IsNullOrEmpty(_line3)) {
            line3Width = Graphics.MeasureText(_line3).X;
            boxWidth = Math.Max(boxWidth, line3Width);
            extraLines++;
        }

        float height = lineHeight * (1 + extraLines);

        // Background box (alpha controls transparency)
        Graphics.DrawBox(
            new ExileCore2.Shared.RectangleF(Settings.PositionX - 6, Settings.PositionY - 2, boxWidth + 12, height + 6),
            Settings.BackgroundColor);

        // Center line 1 inside the box
        float line1X = Settings.PositionX + (boxWidth - line1Width) / 2f;
        Graphics.DrawText(title, new Vector2(line1X, Settings.PositionY), titleColor);
        Graphics.DrawText(amount, new Vector2(line1X + titleSize.X, Settings.PositionY), amountColor);

        // Line 2 / 3 centered
        float y = Settings.PositionY + lineHeight;
        if (!string.IsNullOrEmpty(_line2)) {
            float x2 = Settings.PositionX + (boxWidth - line2Width) / 2f;
            Graphics.DrawText(_line2, new Vector2(x2, y), amountColor);
            y += lineHeight;
        }
        if (!string.IsNullOrEmpty(_line3)) {
            float x3 = Settings.PositionX + (boxWidth - line3Width) / 2f;
            Graphics.DrawText(_line3, new Vector2(x3, y), amountColor);
        }
    }


    private void LogDebug(string msg) {
        if (Settings.Debug) {
            DebugWindow.LogMsg(msg);
        }
    }
}