namespace BladesOfTheDeccan.Game.Combat;

using System;
using BladesOfTheDeccan.Core.Camera;
using BladesOfTheDeccan.Core.Input;
using Godot;

/// <summary>Applies the Pure C# combat camera rig to a Godot Camera3D.</summary>
public partial class CombatCameraController : Node3D
{
    private readonly CombatCameraRig _rig = new();
    private StringName[] _actionNames = Array.Empty<StringName>();
    private PhysicsRayQueryParameters3D? _rayParameters;
    private PhysicsIntersectRayResult3D? _rayResult;
    private Camera3D? _camera;
    private Vector2 _mouseLook;
    private float _impactRemaining;

    /// <summary>Gets or sets the player whose focus point is orbited.</summary>
    public Node3D? Player { get; set; }

    /// <summary>Gets or sets the optional lock-on target.</summary>
    public Node3D? Target { get; set; }

    /// <summary>Gets or sets the Godot camera applied by this controller.</summary>
    public Camera3D? Camera
    {
        get => _camera;
        set => _camera = value;
    }

    /// <summary>Gets or sets whether this controller drives the camera.</summary>
    public bool Enabled { get; set; } = true;

    public override void _Ready()
    {
        CombatInputMap.EnsureInstalled();
        CombatInputAction[] actions = Enum.GetValues<CombatInputAction>();
        _actionNames = new StringName[actions.Length];
        foreach (CombatInputAction action in actions)
        {
            _actionNames[(int)action] = new StringName(CombatInputMap.ActionName(action));
        }

        _rayParameters = new PhysicsRayQueryParameters3D { CollisionMask = 4 };
        _rayResult = new PhysicsIntersectRayResult3D();
        if (_camera is null)
        {
            _camera = new Camera3D
            {
                Name = "GreyboxCamera",
                Current = true,
                Fov = 65.0f,
                Near = 0.05f,
                Far = 100.0f,
            };
            AddChild(_camera);
        }

        _camera.Current = Enabled;
        Input.MouseMode = Enabled
            ? Input.MouseModeEnum.Captured
            : Input.MouseModeEnum.Visible;
    }

    public override void _ExitTree()
    {
        _rayParameters?.Dispose();
        _rayResult?.Dispose();
        _rayParameters = null;
        _rayResult = null;
        foreach (StringName actionName in _actionNames)
        {
            actionName.Dispose();
        }

        _actionNames = Array.Empty<StringName>();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Enabled)
        {
            return;
        }

        if (@event is InputEventMouseMotion motion)
        {
            _mouseLook += motion.ScreenRelative;
        }
    }

    /// <summary>Adds a subtle, decaying impact offset without changing combat timing.</summary>
    public void PulseHitstop()
    {
        _impactRemaining = 0.12f;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Enabled || _camera is null || _rayParameters is null || _rayResult is null || Player is null)
        {
            return;
        }

        Vector2 stickLook = Input.GetVector(
            ActionName(CombatInputAction.CameraLeft),
            ActionName(CombatInputAction.CameraRight),
            ActionName(CombatInputAction.CameraUp),
            ActionName(CombatInputAction.CameraDown)
        );
        Vector2 look = _mouseLook + stickLook;
        _mouseLook = Vector2.Zero;
        bool hasTarget = Target is not null && GodotObject.IsInstanceValid(Target);
        Vector3 playerPosition = Player.GlobalPosition;
        Vector3 targetPosition = hasTarget ? Target!.GlobalPosition : Vector3.Zero;
        CombatCameraPose pose = _rig.Update(new CombatCameraInput(
            new System.Numerics.Vector2(look.X, look.Y),
            new System.Numerics.Vector3(playerPosition.X, playerPosition.Y, playerPosition.Z),
            new System.Numerics.Vector3(targetPosition.X, targetPosition.Y, targetPosition.Z),
            hasTarget,
            Input.IsActionJustPressed(ActionName(CombatInputAction.LockOn)),
            (float)delta,
            0.0025f
        ));

        Vector3 focus = playerPosition + new Vector3(0.0f, 1.25f, 0.0f);
        Vector3 desiredPosition = ToGodot(pose.Position);
        _rayParameters.From = focus;
        _rayParameters.To = desiredPosition;
        bool hit = GetWorld3D().DirectSpaceState.IntersectRayInto(_rayParameters, _rayResult);
        if (hit)
        {
            float desiredDistance = MathF.Max(0.001f, (desiredPosition - focus).Length());
            float safeDistance = MathF.Max(0.0f, (ToCore(_rayResult.Position) - ToCore(focus)).Length());
            _rig.SetDistanceScale(safeDistance / desiredDistance);
            pose = _rig.Update(new CombatCameraInput(
                System.Numerics.Vector2.Zero,
                ToCore(playerPosition),
                ToCore(targetPosition),
                hasTarget,
                false,
                0.0f,
                0.0025f
            ));
            desiredPosition = ToGodot(pose.Position);
        }
        else
        {
            _rig.SetDistanceScale(1.0f);
        }

        ApplyCameraPose(desiredPosition, ToGodot(pose.Forward), (float)delta);
    }

    private void ApplyCameraPose(Vector3 desiredPosition, Vector3 forward, float delta)
    {
        if (_camera is null)
        {
            return;
        }

        Vector3 cameraPosition = desiredPosition;
        if (_impactRemaining > 0.0f)
        {
            _impactRemaining = MathF.Max(0.0f, _impactRemaining - delta);
            float strength = _impactRemaining / 0.12f;
            cameraPosition += new Vector3(0.0f, 0.035f * strength, 0.0f);
        }

        _camera.GlobalPosition = cameraPosition;
        _camera.LookAt(cameraPosition + forward, Vector3.Up);
    }

    private StringName ActionName(CombatInputAction action) => _actionNames[(int)action];

    private static System.Numerics.Vector3 ToCore(Vector3 value) =>
        new(value.X, value.Y, value.Z);

    private static Vector3 ToGodot(System.Numerics.Vector3 value) =>
        new(value.X, value.Y, value.Z);
}
