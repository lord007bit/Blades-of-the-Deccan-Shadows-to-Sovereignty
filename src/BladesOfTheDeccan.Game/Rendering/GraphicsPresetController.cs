namespace BladesOfTheDeccan.Game.Rendering;

using Godot;

public partial class GraphicsPresetController : Node
{
    [Export]
    public GraphicsQuality Quality { get; set; } = GraphicsQuality.Medium;

    [Export]
    public bool TextureStreamingEnabled { get; set; } = true;

    public GraphicsQuality AppliedQuality { get; private set; }

    public bool AppliedTextureStreaming { get; private set; }

    private OptionButton? _presetSelector;

    public override void _Ready()
    {
        BuildControls();
        ApplyPreset();
    }

    public void SetQuality(GraphicsQuality quality)
    {
        Quality = quality;
        _presetSelector?.Select((int)quality);
        ApplyPreset();
    }

    public void ApplyPreset()
    {
        AppliedQuality = Quality;
        AppliedTextureStreaming = TextureStreamingEnabled;
        if (!IsInsideTree())
        {
            return;
        }

        Viewport viewport = GetViewport();
        viewport.Scaling3DScale = Quality switch
        {
            GraphicsQuality.Low => 0.5f,
            GraphicsQuality.Medium => 0.75f,
            GraphicsQuality.High => 1.0f,
            GraphicsQuality.Ultra => 1.0f,
            _ => 0.75f,
        };
        viewport.PositionalShadowAtlasSize = Quality switch
        {
            GraphicsQuality.Low => 1024,
            GraphicsQuality.Medium => 2048,
            GraphicsQuality.High => 4096,
            GraphicsQuality.Ultra => 8192,
            _ => 2048,
        };
    }

    private void BuildControls()
    {
        var controls = new CanvasLayer { Name = "GraphicsControls", Layer = 5 };
        _presetSelector = new OptionButton
        {
            Name = "GraphicsPresetSelector",
            Position = new Vector2(1450.0f, 24.0f),
            CustomMinimumSize = new Vector2(300.0f, 40.0f),
        };
        _presetSelector.AddItem("Low", (int)GraphicsQuality.Low);
        _presetSelector.AddItem("Medium", (int)GraphicsQuality.Medium);
        _presetSelector.AddItem("High", (int)GraphicsQuality.High);
        _presetSelector.AddItem("Ultra", (int)GraphicsQuality.Ultra);
        _presetSelector.Select((int)Quality);
        _presetSelector.ItemSelected += (index) => SetQuality((GraphicsQuality)(int)index);

        var quitButton = new Button
        {
            Name = "QuitButton",
            Text = "Quit",
            Position = new Vector2(1450.0f, 72.0f),
            CustomMinimumSize = new Vector2(300.0f, 40.0f),
        };
        quitButton.Pressed += OnQuitPressed;
        controls.AddChild(_presetSelector);
        controls.AddChild(quitButton);
        AddChild(controls);
    }

    private void OnQuitPressed() => GetTree().Quit();
}
