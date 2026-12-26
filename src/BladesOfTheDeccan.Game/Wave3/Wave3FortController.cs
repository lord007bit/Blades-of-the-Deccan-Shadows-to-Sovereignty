namespace BladesOfTheDeccan.Game.Wave3;

using System;
using BladesOfTheDeccan.Core.Audio;
using BladesOfTheDeccan.Core.Input;
using BladesOfTheDeccan.Core.Stealth;
using BladesOfTheDeccan.Core.Traversal;
using BladesOfTheDeccan.Game.Combat;
using BladesOfTheDeccan.Game.Rendering;
using BladesOfTheDeccan.Game.UI;
using Godot;
using NumericsVector3 = System.Numerics.Vector3;

/// <summary>Runs the playable Wave 3 fort vertical slice and its Wave 2 combat handoff.</summary>
public partial class Wave3FortController : Node3D
{
    private const int PlayerMashalId = 1000;
    private const int PlayerSourceId = 1;
    private readonly AcousticBus _acoustics = new(rainAmbientNoise: 0.35f);
    private readonly MashalStateMachine _mashal = new();
    private readonly bool[] _routeCompleted = new bool[FortRouteCatalog.Count];
    private FortSceneBuilder? _builder;
    private SparringCourtyardController? _courtyard;
    private CombatCameraController? _cameraController;
    private StealthLightingController? _lighting;
    private FortGuardController? _guards;
    private FortTraversalController? _traversal;
    private FortHud? _hud;
    private GraphicsPresetController? _graphics;
    private Camera3D? _camera;
    private CharacterBody3D? _player;
    private OmniLight3D? _playerLight;
    private Node3D? _playerFlame;
    private readonly System.Collections.Generic.List<FortTorch> _torches = new();
    private FortRouteDefinition _route = FortRouteCatalog.Get(0);
    private int _routeIndex;
    private int _checkpointIndex;
    private int _takedownCount;
    private float _footstepRemaining;
    private float _hudRemaining;
    private float _cameraYaw;
    private float _cameraPitch = 0.25f;
    private float _playerExposure;
    private bool _combatActive;
    private bool _monsoonEnabled = true;
    private bool _objectiveReached;
    private PhysicsRayQueryParameters3D? _cameraRay;
    private PhysicsIntersectRayResult3D? _cameraRayResult;

    /// <summary>Gets the active route identifier.</summary>
    public FortRouteId RouteId => _route.Id;

    /// <summary>Gets the active route index.</summary>
    public int RouteIndex => _routeIndex;

    /// <summary>Gets the active checkpoint index.</summary>
    public int CheckpointIndex => _checkpointIndex;

    /// <summary>Gets whether Wave 2 combat currently owns the player.</summary>
    public bool CombatActive => _combatActive;

    /// <summary>Gets whether monsoon rain and wet-stone rendering are enabled.</summary>
    public bool MonsoonEnabled => _monsoonEnabled;

    /// <summary>Gets whether the carried mashal is lit.</summary>
    public bool MashalLit => _mashal.IsLit;

    /// <summary>Gets the latest analytical player exposure.</summary>
    public float PlayerExposure => _playerExposure;

    /// <summary>Gets the number of completed Wagh Nakh takedowns.</summary>
    public int TakedownCount => _takedownCount;

    /// <summary>Gets whether the shared courtyard objective has been reached.</summary>
    public bool ObjectiveReached => _objectiveReached;

    /// <summary>Gets whether native Terrain3D initialized successfully.</summary>
    public bool NativeTerrainAvailable => _builder?.Terrain.UsesNativeTerrain == true;

    /// <summary>Gets the current contextual prompt.</summary>
    public string CurrentPrompt => _hud?.PromptText ?? string.Empty;

    public override void _Ready()
    {
        CombatInputMap.EnsureInstalled();
        _builder = new FortSceneBuilder(this);
        _builder.Build();
        _lighting = new StealthLightingController { Name = "StealthLighting" };
        AddChild(_lighting);
        _lighting.SetDirectional(LightSourceKind.Moon, new Vector3(-0.4f, 0.8f, -0.3f), 0.35f);
        _camera = new Camera3D
        {
            Name = "GreyboxCamera",
            Current = true,
            Fov = 65.0f,
            Near = 0.05f,
            Far = 180.0f,
        };
        AddChild(_camera);
        _cameraRay = new PhysicsRayQueryParameters3D { CollisionMask = 4 };
        _cameraRayResult = new PhysicsIntersectRayResult3D();

        _courtyard = new SparringCourtyardController
        {
            Name = "SparringCourtyardController",
            Root = this,
            SimulationEnabled = false,
        };
        AddChild(_courtyard);
        _player = _courtyard.Player ?? throw new InvalidOperationException("Wave 2 did not create the shared player.");
        _cameraController = _courtyard.GetNodeOrNull<CombatCameraController>("CombatCameraController");
        if (_cameraController is not null)
        {
            _cameraController.Enabled = false;
        }

        _courtyard.SimulationEnabled = false;
        _courtyard.SetUiVisible(false);
        _courtyard.SetCombatantsVisible(false);
        _courtyard.SetPlayerSpawn(_route.Start, Vector3.Zero);
        _traversal = new FortTraversalController(_player);
        _guards = new FortGuardController(this, _player, _lighting, _acoustics);
        BuildMashal();
        AddWorldTorch(101, new Vector3(0.0f, 2.8f, 9.0f));
        AddWorldTorch(102, new Vector3(14.0f, 0.8f, 10.0f));
        BuildHud();
        ResetRoute();
    }

    public override void _ExitTree()
    {
        if (_hud is not null)
        {
            _hud.ResetRequested = null;
            _hud.CheckpointRequested = null;
            _hud.RouteNextRequested = null;
        }

        _cameraRay?.Dispose();
        _cameraRayResult?.Dispose();
        _cameraRay = null;
        _cameraRayResult = null;
        _builder?.Dispose();
        _builder = null;
        _acoustics.Clear();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_combatActive || _controlsOpen())
        {
            return;
        }

        if (@event is InputEventMouseMotion motion)
        {
            _cameraYaw -= motion.Relative.X * 0.003f;
            _cameraPitch = Math.Clamp(_cameraPitch + (motion.Relative.Y * 0.002f), -0.15f, 1.05f);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float step = (float)delta;
        if (_player is null || _courtyard is null || _guards is null || _traversal is null)
        {
            return;
        }

        if (ReadGlobalActions())
        {
            return;
        }

        if (_combatActive)
        {
            UpdatePlayerLight();
            return;
        }

        if (_traversal.IsTraversing)
        {
            _traversal.Update(step);
            UpdatePlayerLight();
            UpdateCamera(step);
            UpdateHud(step);
            return;
        }

        if (HandleStealthActions())
        {
            UpdatePlayerLight();
            UpdateHud(step);
            return;
        }

        MovePlayer(step);
        _guards.Update(step);
        if (AnyGuardAlerted())
        {
            BeginCombat();
            return;
        }

        UpdatePlayerLight();
        UpdateCamera(step);
        CheckObjective();
        UpdateHud(step);
    }

    /// <summary>Selects one of the three routes and resets to its start.</summary>
    public void SelectRoute(int index)
    {
        _routeIndex = Math.Clamp(index, 0, FortRouteCatalog.Count - 1);
        _route = FortRouteCatalog.Get(_routeIndex);
        _checkpointIndex = 0;
        ResetRoute();
    }

    /// <summary>Resets the active route, guards, traversal, and combat handoff.</summary>
    public void ResetRoute()
    {
        _checkpointIndex = 0;
        if (_courtyard is not null)
        {
            _courtyard.SimulationEnabled = false;
            _courtyard.ResetEncounter();
            _courtyard.SetCombatantsVisible(false);
            _courtyard.SetUiVisible(false);
            _courtyard.SetPlayerSpawn(_route.Start, Vector3.Zero);
        }

        _combatActive = false;
        _objectiveReached = false;
        _traversal?.Cancel();
        _guards?.Reset();
        _guards?.SetActive(true);
        if (_cameraController is not null)
        {
            _cameraController.Enabled = false;
            _cameraController.Target = null;
        }

        if (_camera is not null)
        {
            _camera.Current = true;
        }

        _hud?.SetCombatVisible(false);
        Input.MouseMode = Input.MouseModeEnum.Captured;
        UpdateRouteHud();
        UpdateHud(0.0f);
    }

    /// <summary>Advances to the next reset/checkpoint shortcut for the active route.</summary>
    public void AdvanceCheckpoint()
    {
        if (_route.Checkpoints.Length == 0)
        {
            return;
        }

        if (_combatActive)
        {
            ResetRoute();
        }

        _checkpointIndex = (_checkpointIndex + 1) % _route.Checkpoints.Length;
        _traversal?.Cancel();
        _guards?.Reset();
        _courtyard?.MovePlayerTo(_route.Checkpoints[_checkpointIndex]);
        _objectiveReached = false;
        UpdateRouteHud();
        UpdateHud(0.0f);
    }

    /// <summary>Toggles monsoon rain, wet-stone shading, and acoustic attenuation.</summary>
    public void ToggleMonsoon()
    {
        _monsoonEnabled = !_monsoonEnabled;
        if (_builder is not null)
        {
            _builder.Rain.Visible = _monsoonEnabled;
            float wetness = _monsoonEnabled ? 0.65f : 0.08f;
            float rain = _monsoonEnabled ? 0.55f : 0.05f;
            _builder.WetStone.SetShaderParameter("wetness", wetness);
            _builder.WetStone.SetShaderParameter("rain_intensity", rain);
        }

        _acoustics.RainAmbientNoise = _monsoonEnabled ? 0.35f : 0.05f;
        _lighting?.SetDirectional(LightSourceKind.Moon, new Vector3(-0.4f, 0.8f, -0.3f), _monsoonEnabled ? 0.35f : 0.55f);
        UpdateHud(0.0f);
    }

    /// <summary>Applies one of the existing Low–Ultra graphics presets.</summary>
    public void SetGraphicsQuality(GraphicsQuality quality) => _graphics?.SetQuality(quality);

    /// <summary>Gets one guard's state for SceneTree and stealth-route tests.</summary>
    public GuardPerceptionState GetGuardState(int index) =>
        _guards?.GetState(index) ?? GuardPerceptionState.Unaware;

    /// <summary>Gets whether a route has reached the inner courtyard.</summary>
    public bool IsRouteCompleted(int index) => index >= 0 && index < _routeCompleted.Length && _routeCompleted[index];

    private bool ReadGlobalActions()
    {
        if (Input.IsActionJustPressed(Action(CombatInputAction.ResetRoute)))
        {
            ResetRoute();
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.RouteCheckpoint)))
        {
            AdvanceCheckpoint();
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.RouteNext)))
        {
            SelectRoute((_routeIndex + 1) % FortRouteCatalog.Count);
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.ToggleMonsoon)))
        {
            ToggleMonsoon();
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.ControlsReference)))
        {
            bool visible = _hud?.ToggleControls() == true;
            Input.MouseMode = visible ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
            return true;
        }

        return false;
    }

    private bool HandleStealthActions()
    {
        if (Input.IsActionJustPressed(Action(CombatInputAction.Takedown)) && TryNearestTakedown())
        {
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.ExtinguishMashal)))
        {
            ToggleNearestMashal();
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.Climb)) && _traversal?.TryStartClimb() == true)
        {
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.Mantle)) && _traversal?.TryStartMantle() == true)
        {
            return true;
        }

        if (Input.IsActionJustPressed(Action(CombatInputAction.Interact)))
        {
            if (TryNearestTakedown() || _traversal?.TryStartClimb() == true || _traversal?.TryStartMantle() == true)
            {
                return true;
            }

            ToggleNearestMashal();
            return true;
        }

        if (IsAttackPressed())
        {
            BeginCombat();
            return true;
        }

        return false;
    }

    private void MovePlayer(float delta)
    {
        if (_player is null || _camera is null)
        {
            return;
        }

        Vector2 input = Input.GetVector(
            Action(CombatInputAction.MoveLeft),
            Action(CombatInputAction.MoveRight),
            Action(CombatInputAction.MoveForward),
            Action(CombatInputAction.MoveBackward)
        );
        Vector3 forward = -_camera.GlobalTransform.Basis.Z;
        forward.Y = 0.0f;
        forward = forward.LengthSquared() > 0.001f ? forward.Normalized() : Vector3.Forward;
        Vector3 right = _camera.GlobalTransform.Basis.X;
        right.Y = 0.0f;
        right = right.LengthSquared() > 0.001f ? right.Normalized() : Vector3.Right;
        Vector3 direction = (right * input.X) + (forward * -input.Y);
        if (direction.LengthSquared() > 1.0f)
        {
            direction = direction.Normalized();
        }

        float verticalVelocity = _player.IsOnFloor() ? 0.0f : _player.Velocity.Y - (9.8f * delta);
        _player.Velocity = new Vector3(direction.X * 2.4f, verticalVelocity, direction.Z * 2.4f);
        _player.MoveAndSlide();
        if (direction.LengthSquared() > 0.01f && _player.IsOnFloor())
        {
            _footstepRemaining -= delta;
            if (_footstepRemaining <= 0.0f)
            {
                _acoustics.Publish(AcousticEvent.Footstep(PlayerSourceId, ToCore(_player.GlobalPosition), 0.22f));
                _footstepRemaining = 0.48f;
            }
        }
        else
        {
            _footstepRemaining = 0.0f;
        }
    }

    private void UpdateCamera(float delta)
    {
        if (_camera is null || _player is null || _combatActive)
        {
            return;
        }

        Vector2 stick = Input.GetVector(
            Action(CombatInputAction.CameraLeft),
            Action(CombatInputAction.CameraRight),
            Action(CombatInputAction.CameraUp),
            Action(CombatInputAction.CameraDown)
        );
        _cameraYaw -= stick.X * delta * 2.0f;
        _cameraPitch = Math.Clamp(_cameraPitch + (stick.Y * delta * 1.5f), -0.15f, 1.05f);
        Vector3 focus = _player.GlobalPosition + new Vector3(0.0f, 1.3f, 0.0f);
        float distance = 6.0f;
        Vector3 desired = focus + new Vector3(
            MathF.Sin(_cameraYaw) * distance,
            2.0f + (MathF.Sin(_cameraPitch) * 3.0f),
            MathF.Cos(_cameraYaw) * distance
        );
        if (_cameraRay is not null && _cameraRayResult is not null && IsInsideTree())
        {
            _cameraRay.From = focus;
            _cameraRay.To = desired;
            if (GetWorld3D().DirectSpaceState.IntersectRayInto(_cameraRay, _cameraRayResult))
            {
                desired = _cameraRayResult.Position + ((focus - _cameraRayResult.Position).Normalized() * 0.15f);
            }
        }

        _camera.GlobalPosition = desired;
        _camera.LookAt(focus, Vector3.Up);
    }

    private void BuildHud()
    {
        _hud = new FortHud { Name = "FortHud" };
        AddChild(_hud);
        _hud.ResetRequested = OnResetRequested;
        _hud.CheckpointRequested = OnCheckpointRequested;
        _hud.RouteNextRequested = OnRouteNextRequested;
        _graphics = new GraphicsPresetController { Name = "GraphicsPresetController" };
        AddChild(_graphics);
        AddChild(new F3TelemetryOverlay { Name = "F3TelemetryOverlay" });
    }

    private void BuildMashal()
    {
        if (_player is null || _lighting is null)
        {
            return;
        }

        _mashal.Light();
        Node3D? visual = InstantiateProp("Mashal");
        if (visual is not null)
        {
            visual.Name = "CarriedMashal";
            visual.Position = new Vector3(0.45f, 0.9f, -0.25f);
            visual.Scale = new Vector3(0.45f, 0.45f, 0.45f);
            _player.AddChild(visual);
            _playerFlame = visual.FindChild("MashalFlame", true, false) as Node3D;
        }

        _playerLight = new OmniLight3D
        {
            Name = "PlayerMashalLight",
            OmniRange = 7.0f,
            OmniAttenuation = 1.5f,
            LightEnergy = 0.8f,
            ShadowEnabled = true,
        };
        _lighting.AddChild(_playerLight);
        _lighting.RegisterTorch(PlayerMashalId, _playerLight, 1.5f);
    }

    private void AddWorldTorch(int id, Vector3 position)
    {
        if (_lighting is null)
        {
            return;
        }

        Node3D? visual = InstantiateProp("Mashal");
        if (visual is not null)
        {
            visual.Name = $"WorldMashal_{id}";
            visual.Position = position;
            visual.Scale = new Vector3(0.6f, 0.6f, 0.6f);
            AddChild(visual);
        }

        var light = new OmniLight3D
        {
            Name = $"WorldMashalLight_{id}",
            Position = position + new Vector3(0.0f, 1.0f, 0.0f),
            OmniRange = 6.0f,
            OmniAttenuation = 1.4f,
            LightEnergy = 0.75f,
            ShadowEnabled = true,
        };
        _lighting.AddChild(light);
        _lighting.RegisterTorch(id, light, 1.4f);
        _torches.Add(new FortTorch(id, position, light, visual?.FindChild("MashalFlame", true, false) as Node3D));
    }

    private static Node3D? InstantiateProp(string propName)
    {
        PackedScene? props = GD.Load<PackedScene>("res://assets/blockout/wave3_stealth_props.glb");
        Node? source = props?.Instantiate();
        if (source is null)
        {
            return null;
        }

        try
        {
            return source.FindChild(propName, true, false)?.Duplicate() as Node3D;
        }
        finally
        {
            source.Free();
        }
    }

    private void UpdatePlayerLight()
    {
        if (_player is null || _playerLight is null || _lighting is null)
        {
            return;
        }

        _playerLight.Position = _player.Position + new Vector3(0.0f, 1.4f, 0.0f);
        if (_mashal.IsLit)
        {
            _lighting.SetTorch(PlayerMashalId, _playerLight.Position, 7.0f, 1.5f, 0.8f, true);
        }
    }

    /// <summary>Toggles the carried mashal or extinguishes a nearby world torch.</summary>
    public void ToggleNearestMashal()
    {
        if (_player is null)
        {
            return;
        }

        FortTorch? nearest = null;
        float nearestDistance = 2.0f;
        foreach (FortTorch torch in _torches)
        {
            if (!torch.Lit)
            {
                continue;
            }

            float distance = (_player.GlobalPosition - torch.Position).Length();
            if (distance <= nearestDistance)
            {
                nearest = torch;
                nearestDistance = distance;
            }
        }

        if (nearest is not null)
        {
            ExtinguishWorldTorch(nearest);
            return;
        }

        if (_mashal.IsLit)
        {
            _mashal.Extinguish();
            _lighting?.RemoveTorch(PlayerMashalId);
            if (_playerLight is not null)
            {
                _playerLight.Visible = false;
            }

            if (_playerFlame is not null)
            {
                _playerFlame.Visible = false;
            }

            _acoustics.Publish(AcousticEvent.TorchExtinguished(PlayerMashalId, ToCore(_player.GlobalPosition), 0.65f));
        }
        else
        {
            _mashal.Light();
            if (_playerLight is not null)
            {
                _playerLight.Visible = true;
            }

            if (_playerFlame is not null)
            {
                _playerFlame.Visible = true;
            }

            UpdatePlayerLight();
        }
    }

    private void ExtinguishWorldTorch(FortTorch torch)
    {
        torch.Lit = false;
        _lighting?.RemoveTorch(torch.Id);
        torch.Light.Visible = false;
        if (torch.Flame is not null)
        {
            torch.Flame.Visible = false;
        }

        _acoustics.Publish(AcousticEvent.TorchExtinguished(torch.Id, ToCore(torch.Position), 0.65f));
    }

    /// <summary>Attempts the nearest contextual Wagh Nakh takedown.</summary>
    public bool TryNearestTakedown()
    {
        if (_player is null || _guards is null)
        {
            return false;
        }

        int nearest = -1;
        float nearestDistance = 2.4f;
        for (int index = 0; index < _guards.Count; index++)
        {
            if (_guards.IsDisabled(index))
            {
                continue;
            }

            float distance = (_player.GlobalPosition - _guards.GetBody(index).GlobalPosition).Length();
            if (distance <= nearestDistance)
            {
                nearest = index;
                nearestDistance = distance;
            }
        }

        if (nearest < 0 || !_guards.TryTakedown(nearest, _player.GlobalPosition))
        {
            return false;
        }

        _takedownCount++;
        _acoustics.Publish(AcousticEvent.Footstep(PlayerSourceId, ToCore(_player.GlobalPosition), 0.12f));
        _hud?.SetPrompt("Wagh Nakh takedown complete — guard removed silently.");
        return true;
    }

    private bool AnyGuardAlerted()
    {
        if (_guards is null)
        {
            return false;
        }

        for (int index = 0; index < _guards.Count; index++)
        {
            if (!_guards.IsDisabled(index) && _guards.GetState(index) == GuardPerceptionState.Alerted)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Hands the shared player and active enemy over to Wave 2 combat.</summary>
    public void BeginCombat()
    {
        if (_combatActive || _courtyard is null || _player is null || _guards is null)
        {
            return;
        }

        _combatActive = true;
        _guards.SetActive(false);
        _courtyard.SetPlayerSpawn(_player.GlobalPosition, _player.Rotation);
        _courtyard.ResetEncounter();
        CharacterBody3D enemy = _courtyard.GetEnemyBody(0);
        Vector3 forward = -_player.GlobalTransform.Basis.Z;
        forward.Y = 0.0f;
        if (forward.LengthSquared() < 0.001f)
        {
            forward = Vector3.Forward;
        }

        _courtyard.SetEnemySpawn(0, _player.Position + (forward.Normalized() * 2.0f));
        _courtyard.SimulationEnabled = true;
        _courtyard.SetUiVisible(true);
        if (_cameraController is not null)
        {
            _cameraController.Enabled = true;
            _cameraController.Target = enemy;
        }

        if (_camera is not null)
        {
            _camera.Current = true;
        }

        _hud?.SetCombatVisible(true);
        _acoustics.Publish(AcousticEvent.SwordClash(PlayerSourceId, ToCore(_player.GlobalPosition), 0.8f));
    }

    private void CheckObjective()
    {
        if (_player is null)
        {
            return;
        }

        Vector3 offset = _player.GlobalPosition - Vector3.Zero;
        offset.Y = 0.0f;
        if (offset.Length() <= 2.5f && MathF.Abs(_player.GlobalPosition.Y) <= 0.8f)
        {
            _objectiveReached = true;
            _routeCompleted[_routeIndex] = true;
        }
    }

    private void UpdateRouteHud()
    {
        _hud?.SetRoute(_route.Name, _route.Description, _checkpointIndex, _route.Checkpoints.Length);
    }

    private void UpdateHud(float delta)
    {
        _hudRemaining -= delta;
        if (_hudRemaining > 0.0f || _hud is null || _player is null || _lighting is null)
        {
            return;
        }

        _hudRemaining = 0.10f;
        _playerExposure = _lighting.Registry.CalculateExposure(
            ToCore(_player.GlobalPosition + new Vector3(0.0f, 1.0f, 0.0f)),
            NumericsVector3.UnitY,
            _lighting
        );
        int unaware = 0;
        int suspicious = 0;
        int alerted = 0;
        if (_guards is not null)
        {
            for (int index = 0; index < _guards.Count; index++)
            {
                if (_guards.IsDisabled(index))
                {
                    continue;
                }

                switch (_guards.GetState(index))
                {
                    case GuardPerceptionState.Unaware:
                        unaware++;
                        break;
                    case GuardPerceptionState.Suspicious:
                        suspicious++;
                        break;
                    case GuardPerceptionState.Alerted:
                        alerted++;
                        break;
                    default:
                        throw new InvalidOperationException("Unknown guard perception state.");
                }
            }
        }

        _hud.SetStealth(_mashal.IsLit ? "LIT" : "OUT", _playerExposure, unaware, suspicious, alerted, _monsoonEnabled);
        if (!_combatActive)
        {
            _hud.SetPrompt(GetContextPrompt());
        }

        UpdateRouteHud();
    }

    private string GetContextPrompt()
    {
        if (_objectiveReached)
        {
            return "OBJECTIVE REACHED — inner courtyard secured. I resets this route; N selects another.";
        }

        if (_player is not null && _guards is not null)
        {
            for (int index = 0; index < _guards.Count; index++)
            {
                if (!_guards.IsDisabled(index)
                    && (_player.GlobalPosition - _guards.GetBody(index).GlobalPosition).Length() <= 2.4f)
                {
                    return _guards.GetState(index) == GuardPerceptionState.Alerted
                        ? "Guard alerted — attack to enter Wave 2 combat, or I to reset."
                        : "L  Wagh Nakh takedown (behind or elevated ledge)";
                }
            }
        }

        string climb = _traversal?.GetClimbPrompt() ?? string.Empty;
        if (climb.Length > 0)
        {
            return climb;
        }

        string mantle = _traversal?.GetMantlePrompt() ?? string.Empty;
        if (mantle.Length > 0)
        {
            return mantle;
        }

        if (_player is not null)
        {
            foreach (FortTorch torch in _torches)
            {
                if (torch.Lit && (_player.GlobalPosition - torch.Position).Length() <= 2.0f)
                {
                    return "U  Extinguish nearby mashal — guards will investigate the sound";
                }
            }
        }

        return $"{_route.Name}: {_route.Description}  |  Y controls | F3 telemetry";
    }

    private static bool IsAttackPressed() =>
        Input.IsActionJustPressed(Action(CombatInputAction.AttackLeft))
        || Input.IsActionJustPressed(Action(CombatInputAction.AttackRight))
        || Input.IsActionJustPressed(Action(CombatInputAction.AttackOverhead))
        || Input.IsActionJustPressed(Action(CombatInputAction.AttackThrust));

    private bool _controlsOpen() => _hud?.ControlsVisible == true;

    private static StringName Action(CombatInputAction action) => CombatInputMap.ActionName(action);

    private static NumericsVector3 ToCore(Vector3 value) => new(value.X, value.Y, value.Z);

    private void OnResetRequested() => ResetRoute();

    private void OnCheckpointRequested() => AdvanceCheckpoint();

    private void OnRouteNextRequested() => SelectRoute((_routeIndex + 1) % FortRouteCatalog.Count);

    private sealed class FortTorch
    {
        public FortTorch(int id, Vector3 position, OmniLight3D light, Node3D? flame)
        {
            Id = id;
            Position = position;
            Light = light;
            Flame = flame;
            Lit = true;
        }

        public int Id { get; }

        public Vector3 Position { get; }

        public OmniLight3D Light { get; }

        public Node3D? Flame { get; }

        public bool Lit { get; set; }
    }
}
