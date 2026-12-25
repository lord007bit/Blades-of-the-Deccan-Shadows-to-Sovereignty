namespace BladesOfTheDeccan.Game.UI;

using System;
using System.Globalization;
using System.Text;
using Godot;

public partial class F3TelemetryOverlay : CanvasLayer
{
    private readonly StringBuilder _text = new(512);
    private Label? _label;
    private double _updateRemaining;
    private long _lastGcBytes;

    public int TierACount { get; set; }

    public int TierBCount { get; set; }

    public int TierCCount { get; set; }

    public float? GpuFrameMilliseconds { get; set; }

    public override void _Ready()
    {
        Layer = 10;
        var panel = new PanelContainer
        {
            Position = new Vector2(12.0f, 12.0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(panel);
        _label = new Label
        {
            Text = "F3 telemetry",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddChild(_label);
        Visible = false;
        _lastGcBytes = GC.GetAllocatedBytesForCurrentThread();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key
            && key.Pressed
            && !key.Echo
            && key.Keycode == Key.F3)
        {
            Visible = !Visible;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible || _label is null)
        {
            return;
        }

        _updateRemaining -= delta;
        if (_updateRemaining > 0.0)
        {
            return;
        }

        _updateRemaining = 0.25;
        long gcNow = GC.GetAllocatedBytesForCurrentThread();
        long gcDelta = gcNow - _lastGcBytes;
        _lastGcBytes = gcNow;

        _text.Clear();
        _text.Append("FPS: ").Append(Engine.GetFramesPerSecond().ToString("0.0", CultureInfo.InvariantCulture)).AppendLine();
        _text.Append("CPU frame ms: ").Append((Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0).ToString("0.00", CultureInfo.InvariantCulture)).AppendLine();
        _text.Append("CPU physics ms: ").Append((Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0).ToString("0.00", CultureInfo.InvariantCulture)).AppendLine();
        _text.Append("GPU ms: ").Append(GpuFrameMilliseconds.HasValue ? GpuFrameMilliseconds.Value.ToString("0.00", CultureInfo.InvariantCulture) : "n/a (Windows profiler)").AppendLine();
        _text.Append("Draw calls: ").Append(Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame).ToString("0", CultureInfo.InvariantCulture)).AppendLine();
        _text.Append("Triangles: ").Append(Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame).ToString("0", CultureInfo.InvariantCulture)).AppendLine();
        _text.Append("VRAM MB: ").Append((Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture)).AppendLine();
        _text.Append("Tier A/B/C: ").Append(TierACount.ToString(CultureInfo.InvariantCulture)).Append('/').Append(TierBCount.ToString(CultureInfo.InvariantCulture)).Append('/').Append(TierCCount.ToString(CultureInfo.InvariantCulture)).AppendLine();
        _text.Append("GC delta B/update: ").Append(gcDelta.ToString(CultureInfo.InvariantCulture));
        _label.Text = _text.ToString();
    }
}
