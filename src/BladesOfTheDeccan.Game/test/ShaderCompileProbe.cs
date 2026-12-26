namespace BladesOfTheDeccan.Game.Tests;

using Godot;

/// <summary>Loads shipping shaders in a dedicated headless Godot process.</summary>
public partial class ShaderCompileProbe : Node
{
    public override void _Ready()
    {
        string[] paths =
        {
            "res://shaders/monsoon_wet_stone.gdshader",
            "res://shaders/rain_sheen.gdshader",
            "res://shaders/vat_crowd.gdshader",
            "res://shaders/bhagwa_banner_wind.gdshader",
        };
        foreach (string path in paths)
        {
            Shader? shader = GD.Load<Shader>(path);
            if (shader is null)
            {
                GD.PushError($"Unable to compile shader: {path}");
                GetTree().Quit(1);
                return;
            }

            _ = shader.GetShaderUniformList();
        }

        GD.Print("Monsoon, rain-sheen, VAT crowd, and Bhagwa banner shaders loaded in headless Godot.");
        GetTree().Quit(0);
    }
}
