namespace BladesOfTheDeccan.Game.Rendering;

using Godot;

public enum GraphicsQuality
{
    Low,
    Medium,
    High,
    Ultra,
}

public partial class GraphicsPresetController : Node
{
    [Export]
    public GraphicsQuality Quality { get; set; } = GraphicsQuality.Medium;

    [Export]
    public bool TextureStreamingEnabled { get; set; } = true;

    public GraphicsQuality AppliedQuality { get; private set; }

    public bool AppliedTextureStreaming { get; private set; }

    public override void _Ready() => ApplyPreset();

    public void ApplyPreset()
    {
        // Rendering-server wiring is intentionally deferred to the graphics/Wave 7 work.
        AppliedQuality = Quality;
        AppliedTextureStreaming = TextureStreamingEnabled;
    }
}
