using ExileCore2.Shared.Attributes;
using ExileCore2.Shared.Interfaces;
using ExileCore2.Shared.Nodes;
using System.Drawing;

namespace TempleCharges;

public class TempleChargesSettings : ISettings
{
    //Mandatory setting to allow enabling/disabling your plugin
    public ToggleNode Enable { get; set; } = new ToggleNode(false);
    [Menu("Show Hint", "Show a hint when 6 of your current crystals can be traded in and converted to a set of rooms.\nYou can store 6 addtional charges this way for a total of 66.")]
    public ToggleNode ShowActive { get; set; } = new ToggleNode(true);
    public RangeNode<int> PositionX { get; set; } = new RangeNode<int>(1800, 0, 10000);
    public RangeNode<int> PositionY { get; set; } = new RangeNode<int>(100, 0, 10000);
    [Menu("Background", "Background color (use alpha for transparency).")]
    public ColorNode BackgroundColor { get; set; } = new ColorNode() { Value = Color.FromArgb(128, 0, 0, 0)};

    [Menu("Title Color", "Color for the 'Temple Crystals' title.")]
    public ColorNode TitleColor { get; set; } = new ColorNode() { Value = Color.White };

    [Menu("Amount Color", "Base color for the crystal amount.")]
    public ColorNode AmountColor { get; set; } = new ColorNode() { Value = Color.White };

    [Menu("Use Status Colors", "If enabled, amount color will turn Green when you can Turn in and Red when full.")]
    public ToggleNode UseStatusColors { get; set; } = new ToggleNode(true);

    [Menu("Turn In Color", "Amount color when Turn In is available.")]
    public ColorNode TurnInColor { get; set; } = new ColorNode() { Value = Color.Green };

    [Menu("Full Color", "Amount color when crystals are full.")]
    public ColorNode FullColor { get; set; } = new ColorNode() { Value = Color.Red };

    [Menu("Show Crystals/Hour", "Show estimated crystals per hour for the current area.")]
    public ToggleNode ShowCrystalsPerHour { get; set; } = new ToggleNode(true);

    [Menu("Show Time To First Gain", "Show how long it took in this area until you gained crystals (first gain only).")]
    public ToggleNode ShowTimeToFirstGain { get; set; } = new ToggleNode(true);

    [Menu("Show Time in Map", "Show how long you've been in the current area (resets on area change).")]
    public ToggleNode ShowTimeInMap { get; set; } = new ToggleNode(true);

    [Menu("Show Last Gain", "Always show the last crystal gain value (persists across zones and restarts).")]
    public ToggleNode ShowLastGain { get; set; } = new ToggleNode(true);

    [Menu("Last Gain (Persistent)", "Persisted last gain value. Do not edit unless you really want to.")]
    public RangeNode<int> LastGainPersisted { get; set; } = new RangeNode<int>(0, 0, 10);

    public ToggleNode Debug { get; set; } = new ToggleNode(false);
}