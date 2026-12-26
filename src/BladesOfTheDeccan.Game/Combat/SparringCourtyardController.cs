namespace BladesOfTheDeccan.Game.Combat;

using System;
using System.Globalization;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Input;
using BladesOfTheDeccan.Game.Data;
using BladesOfTheDeccan.Game.UI;
using Godot;

/// <summary>Builds and runs the Wave 2B procedural sparring courtyard.</summary>
public partial class SparringCourtyardController : Node3D
{
    private const int MaxEnemyCount = 3;
    private const int WeaponCount = 4;

    private CharacterBody3D? _player;
    private ProceduralHumanoidRig? _playerRig;
    private CharacterBody3D[] _enemies = Array.Empty<CharacterBody3D>();
    private DuelistController[] _duelists = Array.Empty<DuelistController>();
    private readonly AttackMoveContract[] _attackMoves = new AttackMoveContract[4];
    private readonly AttackMoveContract[] _blockMoves = new AttackMoveContract[4];
    private readonly AttackMoveContract[] _enemyAttacks = new AttackMoveContract[5];
    private readonly AttackTokenCoordinator _tokens = new(1);
    private WeaponContract _weapon;
    private CombatStateMachine? _combat;
    private CombatInputController? _input;
    private CombatPhysicsSweep? _sweep;
    private CombatCameraController? _cameraController;
    private Label? _statusLabel;
    private Label? _telegraphLabel;
    private Label? _guardLabel;
    private Label? _modeLabel;
    private CombatHud? _combatHud;
    private CanvasLayer? _uiLayer;
    private Button? _remapButton;
    private Button? _guardButton;
    private Button? _mode1Button;
    private Button? _mode3Button;
    private Button? _resetButton;
    private Button? _targetButton;
    private OptionButton? _weaponSelector;
    private bool _awaitingRemap;
    private double _uiRemaining;
    private int _activeEnemyCount = 1;
    private int _lockedTargetIndex;
    private int _weaponIndex;
    private AttackMoveContract _playerMove;
    private bool _hasPlayerMove;
    private Vector3 _playerSpawn;
    private Vector3 _playerSpawnRotation;
    private float _lastPlayerHitstop;

    /// <summary>Gets or sets the scene root that owns the procedural blockouts.</summary>
    public Node3D? Root { get; set; }

    /// <summary>Gets or sets whether Wave 2 simulation and movement are active.</summary>
    public bool SimulationEnabled { get; set; } = true;

    /// <summary>Gets the shared player body for the Wave 3 adapter.</summary>
    public CharacterBody3D? Player => _player;

    /// <summary>Gets the active enemy count for encounter tests and HUD.</summary>
    public int ActiveEnemyCount => _activeEnemyCount;

    /// <summary>Gets the selected weapon index.</summary>
    public int WeaponIndex => _weaponIndex;

    /// <summary>Gets the active data-driven weapon contract.</summary>
    public WeaponContract CurrentWeapon => _weapon;

    /// <summary>Gets the active directional attack contracts.</summary>
    public ReadOnlySpan<AttackMoveContract> CurrentAttackMoves => _attackMoves;

    /// <summary>Gets the active directional guard contracts.</summary>
    public ReadOnlySpan<AttackMoveContract> CurrentBlockMoves => _blockMoves;

    /// <summary>Gets the player combat snapshot for HUD and lifecycle tests.</summary>
    public CombatSnapshot PlayerSnapshot => _combat?.Snapshot ?? default;

    /// <summary>Gets the number of currently owned group attack tokens.</summary>
    public int ActiveTokenCount => _tokens.HolderCount;

    /// <summary>Gets the shared attack-token coordinator used by player and enemy combat.</summary>
    public AttackTokenCoordinator AttackTokens => _tokens;

    /// <summary>Returns one enemy body for scene adapters and lifecycle tests.</summary>
    /// <param name="index">Zero-based enemy index.</param>
    public CharacterBody3D GetEnemyBody(int index)
    {
        if (index < 0 || index >= _enemies.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return _enemies[index];
    }

    /// <summary>Moves one enemy and updates its encounter respawn transform.</summary>
    /// <param name="index">Zero-based enemy index.</param>
    /// <param name="position">New enemy position in world metres.</param>
    public void SetEnemySpawn(int index, Vector3 position)
    {
        if (index < 0 || index >= _enemies.Length || _duelists[index] is null)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        _duelists[index].SetSpawn(position, _enemies[index].Rotation);
    }

    /// <summary>Moves the shared player and updates the encounter respawn point.</summary>
    /// <param name="position">New player position in world metres.</param>
    /// <param name="rotation">New player rotation.</param>
    public void SetPlayerSpawn(Vector3 position, Vector3 rotation)
    {
        _playerSpawn = position;
        _playerSpawnRotation = rotation;
        if (_player is not null)
        {
            _player.Position = position;
            _player.Rotation = rotation;
            _player.Velocity = Vector3.Zero;
        }
    }

    /// <summary>Moves the shared player without changing the encounter respawn point.</summary>
    /// <param name="position">New player position in world metres.</param>
    public void MovePlayerTo(Vector3 position)
    {
        if (_player is not null)
        {
            _player.Position = position;
            _player.Velocity = Vector3.Zero;
        }
    }

    /// <summary>Shows or hides the Wave 2 combat UI without destroying it.</summary>
    /// <param name="visible">Whether combat controls are visible.</param>
    public void SetUiVisible(bool visible)
    {
        if (_uiLayer is not null)
        {
            _uiLayer.Visible = visible;
        }
    }

    /// <summary>Shows or hides all Wave 2 enemy blockouts.</summary>
    /// <param name="visible">Whether enemy bodies are visible.</param>
    public void SetCombatantsVisible(bool visible)
    {
        foreach (CharacterBody3D enemy in _enemies)
        {
            enemy.Visible = visible;
            enemy.CollisionLayer = visible ? 2U : 0U;
        }
    }

    /// <summary>Gets the current lock-on target index for HUD and control tests.</summary>
    public int LockedTargetIndex => _lockedTargetIndex;

    /// <summary>Gets one enemy snapshot without allocating a collection.</summary>
    /// <param name="index">Zero-based active enemy index.</param>
    /// <returns>The enemy combat snapshot.</returns>
    public CombatSnapshot GetEnemySnapshot(int index)
    {
        if (index < 0 || index >= _activeEnemyCount || index >= _duelists.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return _duelists[index].Snapshot;
    }

    public override void _Ready()
    {
        if (Root is null)
        {
            throw new InvalidOperationException("SparringCourtyardController requires a scene root.");
        }

        _input = new CombatInputController { Name = "CombatInputController" };
        AddChild(_input);
        BuildCombatants();
        LoadLoadout(0);
        BuildCamera();
        _sweep = new CombatPhysicsSweep();
        BuildUi();
        SetEncounterMode(1);
    }

    public override void _ExitTree()
    {
        if (_remapButton is not null)
        {
            _remapButton.Pressed -= OnRemapPressed;
        }

        if (_guardButton is not null)
        {
            _guardButton.Pressed -= OnGuardPressed;
        }

        if (_weaponSelector is not null)
        {
            _weaponSelector.ItemSelected -= OnWeaponSelected;
        }

        if (_mode1Button is not null)
        {
            _mode1Button.Pressed -= On1v1Pressed;
        }

        if (_mode3Button is not null)
        {
            _mode3Button.Pressed -= On1v3Pressed;
        }

        if (_resetButton is not null)
        {
            _resetButton.Pressed -= OnResetPressed;
        }

        if (_targetButton is not null)
        {
            _targetButton.Pressed -= OnTargetNextPressed;
        }

        _tokens.Clear();
        _sweep?.Dispose();
        _sweep = null;
        _combat = null;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_awaitingRemap && @event is InputEventJoypadButton button && button.Pressed)
        {
            CombatInputMap.Remap(InputBinding.Button(
                CombatInputAction.AttackLeft,
                (int)button.ButtonIndex
            ));
            _awaitingRemap = false;
            if (_remapButton is not null)
            {
                _remapButton.Text = "Gamepad left attack remapped";
            }

            GetViewport().SetInputAsHandled();
            return;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!SimulationEnabled || _combat is null || _input is null || _player is null || _sweep is null)
        {
            return;
        }

        float step = (float)delta;
        CombatInputState input = _input.CurrentState;
        if (HandleCourtyardInput(input))
        {
            return;
        }

        if (input.TargetNextPressed)
        {
            CycleTarget();
        }

        FaceLockedTarget();
        _combat.SetMovement(input.Move, step);
        if (input.StreamlinedGuardPressed)
        {
            ToggleStreamlinedGuard();
        }

        if (input.AttackPressed && input.AttackDirection != CombatDirection.None)
        {
            TryPlayerAttack(input.AttackDirection);
        }

        if (input.ParryPressed)
        {
            _combat.TryParry();
        }

        if (input.BlockHeld && input.BlockDirection != CombatDirection.None)
        {
            TryPlayerBlock(input.BlockDirection);
        }
        else
        {
            _combat.SetBlock(CombatDirection.None, false);
        }

        MovePlayer(input.Move, step);
        _combat.Tick(step);
        _playerRig?.SetAttackVisual(_combat.Snapshot, _hasPlayerMove);
        TickDuelists(step);
        if (_combat.CanActiveHit)
        {
            SweepActiveHit();
        }

        float hitstop = _combat.Snapshot.HitstopRemainingSeconds;
        if (hitstop > 0.0f && _lastPlayerHitstop <= 0.0f)
        {
            _cameraController?.PulseHitstop();
        }

        _lastPlayerHitstop = hitstop;
    }

    private bool HandleCourtyardInput(CombatInputState input)
    {
        if (input.Encounter1v1Pressed)
        {
            SetEncounterMode(1);
            return true;
        }

        if (input.Encounter1v3Pressed)
        {
            SetEncounterMode(3);
            return true;
        }

        if (input.EncounterResetPressed)
        {
            ResetEncounter();
            return true;
        }

        if (input.WeaponNextPressed)
        {
            SelectWeapon((_weaponIndex + 1) % WeaponCount);
            return true;
        }

        return false;
    }

    public override void _Process(double delta)
    {
        if (!SimulationEnabled)
        {
            return;
        }

        _uiRemaining -= delta;
        if (_uiRemaining > 0.0 || _combat is null)
        {
            return;
        }

        _uiRemaining = 0.10;
        UpdateHud();
    }

    /// <summary>Switches between one and three active duelists and resets the encounter.</summary>
    public void SetEncounterMode(int enemyCount)
    {
        _activeEnemyCount = Math.Clamp(enemyCount, 1, MaxEnemyCount);
        ResetEncounter();
    }

    /// <summary>Resets health, positions, AI timers, hitstop, and attack tokens.</summary>
    public void ResetEncounter()
    {
        _tokens.Clear();
        _lastPlayerHitstop = 0.0f;
        _combat?.Reset();
        _playerMove = default;
        _hasPlayerMove = false;
        _playerRig?.ResetPose();
        if (_player is not null)
        {
            _player.Position = _playerSpawn;
            _player.Rotation = _playerSpawnRotation;
            _player.Velocity = Vector3.Zero;
        }

        for (int index = 0; index < _duelists.Length; index++)
        {
            _duelists[index].Reset();
            bool active = index < _activeEnemyCount;
            _enemies[index].Visible = active;
            _enemies[index].CollisionLayer = active ? 2U : 0U;
        }

        _lockedTargetIndex = 0;
        UpdateCameraTarget();
        _uiRemaining = 0.0;
    }

    /// <summary>Selects one of the four data-driven weapon loadouts.</summary>
    public void SelectWeapon(int weaponIndex)
    {
        _weaponIndex = Math.Clamp(weaponIndex, 0, WeaponCount - 1);
        LoadLoadout(_weaponIndex);
        ResetEncounter();
    }

    /// <summary>Advances the camera's lock-on target within the active group.</summary>
    public void CycleTarget()
    {
        if (_activeEnemyCount <= 1)
        {
            return;
        }

        _lockedTargetIndex = (_lockedTargetIndex + 1) % _activeEnemyCount;
        UpdateCameraTarget();
    }

    private void BuildCombatants()
    {
        if (Root is null)
        {
            return;
        }

        _player = BuildCombatant(
            "PlayerBlockout",
            Vector3.Zero,
            1,
            6,
            new Color(0.25f, 0.65f, 0.95f)
        );
        _playerSpawn = _player.Position;
        _playerSpawnRotation = _player.Rotation;
        _playerRig = _player.GetNodeOrNull<ProceduralHumanoidRig>("Rig");
        AddPlayerWeaponVisual();
        Vector3[] positions =
        {
            new Vector3(0.0f, 0.0f, -0.90f),
            new Vector3(1.40f, 0.0f, -1.80f),
            new Vector3(-1.40f, 0.0f, -1.80f),
        };
        _enemies = new CharacterBody3D[MaxEnemyCount];
        _duelists = new DuelistController[MaxEnemyCount];
        for (int index = 0; index < MaxEnemyCount; index++)
        {
            _enemies[index] = BuildCombatant(
                $"EnemyBlockout{index + 1}",
                positions[index],
                2,
                7,
                new Color(0.85f, 0.30f, 0.20f)
            );
        }
    }

    private void AddPlayerWeaponVisual()
    {
        if (_player is null)
        {
            return;
        }

        _player.AddChild(new Marker3D
        {
            Name = "WeaponBlockout",
            Position = new Vector3(0.35f, 0.90f, -0.35f),
        });
    }

    private CharacterBody3D BuildCombatant(
        string name,
        Vector3 position,
        uint collisionLayer,
        uint collisionMask,
        Color color
    )
    {
        if (Root is null)
        {
            throw new InvalidOperationException("Scene root is required.");
        }

        var body = new CharacterBody3D
        {
            Name = name,
            Position = position,
            CollisionLayer = collisionLayer,
            CollisionMask = collisionMask,
        };
        body.AddChild(new ProceduralHumanoidRig { Name = "Rig", Tint = color });
        body.AddChild(new CollisionShape3D
        {
            Name = "Collision",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.8f },
            Position = new Vector3(0.0f, 0.90f, 0.0f),
        });
        Root.AddChild(body);
        return body;
    }

    private void LoadLoadout(int weaponIndex)
    {
        _tokens.Clear();
        string weaponId = WeaponId(weaponIndex);
        WeaponData weaponData = LoadResource<WeaponData>($"res://Data/Resources/weapon_{weaponId}.tres");
        _weapon = DataResourceMapper.ToContract(weaponData);
        string[] directions = { "left", "right", "overhead", "thrust" };
        for (int index = 0; index < directions.Length; index++)
        {
            string direction = directions[index];
            _attackMoves[index] = LoadMove($"attack_{weaponId}_{direction}.tres");
            _blockMoves[index] = LoadMove($"block_{weaponId}_{direction}.tres");
            _enemyAttacks[index] = _attackMoves[index];
        }

        _enemyAttacks[4] = LoadMove("attack_khanda_overhead.tres");
        _combat = new CombatStateMachine(_weapon);
        ConfigureDuelists();
        if (_weaponSelector is not null)
        {
            _weaponSelector.Select(weaponIndex);
        }
    }

    private void ConfigureDuelists()
    {
        for (int index = 0; index < _enemies.Length; index++)
        {
            if (_duelists[index] is null)
            {
                _duelists[index] = new DuelistController { Name = $"Duelist{index + 1}" };
                _enemies[index].AddChild(_duelists[index]);
            }

            _duelists[index].Configure(
                _enemies[index],
                _player ?? throw new InvalidOperationException("Player is required."),
                _weapon,
                _enemyAttacks,
                _blockMoves,
                _tokens
            );
        }
    }

    private void BuildCamera()
    {
        if (Root is null)
        {
            return;
        }

        Camera3D? camera = Root.GetNodeOrNull<Camera3D>("GreyboxCamera");
        if (camera is null)
        {
            camera = new Camera3D { Name = "GreyboxCamera", Current = true };
            Root.AddChild(camera);
        }

        _cameraController = new CombatCameraController
        {
            Name = "CombatCameraController",
            Player = _player,
            Target = _enemies.Length > 0 ? _enemies[0] : null,
            Camera = camera,
        };
        AddChild(_cameraController);
    }

    private void BuildUi()
    {
        var ui = new CanvasLayer { Name = "CombatUi", Layer = 6 };
        _uiLayer = ui;
        _statusLabel = NewLabel("CombatStatus", new Vector2(24.0f, 76.0f));
        _telegraphLabel = NewLabel("TelegraphStatus", new Vector2(24.0f, 112.0f));
        _telegraphLabel.Text = "Telegraph: waiting";
        _guardLabel = NewLabel("GuardStatus", new Vector2(24.0f, 148.0f));
        _modeLabel = NewLabel("EncounterStatus", new Vector2(24.0f, 184.0f));
        _combatHud = new CombatHud();
        ui.AddChild(_combatHud);
        ui.AddChild(_statusLabel);
        ui.AddChild(_telegraphLabel);
        ui.AddChild(_guardLabel);
        ui.AddChild(_modeLabel);
        _mode1Button = BuildEncounterControls(ui);
        AddChild(ui);
    }

    private Button BuildEncounterControls(CanvasLayer ui)
    {
        _guardButton = new Button
        {
            Name = "StreamlinedGuardButton",
            Text = "Streamlined Guard: OFF",
            Position = new Vector2(24.0f, 220.0f),
            CustomMinimumSize = new Vector2(250.0f, 36.0f),
        };
        _guardButton.Pressed += OnGuardPressed;
        _remapButton = new Button
        {
            Name = "RemapGamepadAttack",
            Text = "Remap gamepad left attack",
            Position = new Vector2(24.0f, 264.0f),
            CustomMinimumSize = new Vector2(280.0f, 36.0f),
        };
        _remapButton.Pressed += OnRemapPressed;
        _weaponSelector = new OptionButton
        {
            Name = "WeaponSelector",
            Position = new Vector2(24.0f, 308.0f),
            CustomMinimumSize = new Vector2(280.0f, 36.0f),
        };
        for (int index = 0; index < WeaponCount; index++)
        {
            _weaponSelector.AddItem(WeaponName(index), index);
        }

        _weaponSelector.ItemSelected += OnWeaponSelected;
        _mode1Button = NewButton("Mode1v1", "1v1", new Vector2(330.0f, 184.0f));
        _mode1Button.Pressed += On1v1Pressed;
        _mode3Button = NewButton("Mode1v3", "1v3", new Vector2(330.0f, 228.0f));
        _mode3Button.Pressed += On1v3Pressed;
        _resetButton = NewButton("ResetEncounter", "Reset", new Vector2(330.0f, 272.0f));
        _resetButton.Pressed += OnResetPressed;
        _targetButton = NewButton("NextTarget", "Next target", new Vector2(330.0f, 316.0f));
        _targetButton.Pressed += OnTargetNextPressed;
        ui.AddChild(_guardButton);
        ui.AddChild(_remapButton);
        ui.AddChild(_weaponSelector);
        ui.AddChild(_mode1Button);
        ui.AddChild(_mode3Button);
        ui.AddChild(_resetButton);
        ui.AddChild(_targetButton);
        return _mode1Button;
    }

    private static Button NewButton(string name, string text, Vector2 position)
    {
        return new Button
        {
            Name = name,
            Text = text,
            Position = position,
            CustomMinimumSize = new Vector2(150.0f, 36.0f),
        };
    }

    private static Label NewLabel(string name, Vector2 position)
    {
        return new Label
        {
            Name = name,
            Position = position,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    private void TickDuelists(float step)
    {
        if (_combat is null)
        {
            return;
        }

        for (int index = 0; index < _activeEnemyCount; index++)
        {
            _duelists[index].Tick(step, _combat);
        }
    }

    private void TryPlayerAttack(CombatDirection direction)
    {
        int index = (int)direction - 1;
        if (_combat is null || index < 0 || index >= _attackMoves.Length)
        {
            return;
        }

        AttackMoveContract move = _attackMoves[index];
        if (_combat.TryAttack(move))
        {
            _playerMove = move;
            _hasPlayerMove = true;
        }
    }

    private void TryPlayerBlock(CombatDirection direction)
    {
        int index = (int)direction - 1;
        if (_combat is not null && index >= 0 && index < _blockMoves.Length)
        {
            _combat.TryBlock(_blockMoves[index], true);
        }
    }

    private void FaceLockedTarget()
    {
        if (_player is null || _lockedTargetIndex >= _activeEnemyCount || _enemies.Length == 0)
        {
            return;
        }

        Node3D target = _enemies[_lockedTargetIndex];
        Vector3 offset = target.GlobalPosition - _player.GlobalPosition;
        offset.Y = 0.0f;
        if (offset.LengthSquared() > 0.0001f)
        {
            _player.LookAt(target.GlobalPosition, Vector3.Up);
        }
    }

    private void MovePlayer(System.Numerics.Vector2 input, float delta)
    {
        if (_player is null)
        {
            return;
        }

        var direction = new Vector3(input.X, 0.0f, input.Y);
        float length = direction.Length();
        if (length > 1.0f)
        {
            direction /= length;
        }

        float verticalVelocity = _player.IsOnFloor() ? 0.0f : _player.Velocity.Y - (9.8f * delta);
        _player.Velocity = new Vector3(direction.X * 3.2f, verticalVelocity, direction.Z * 3.2f);
        _player.MoveAndSlide();
    }

    private void SweepActiveHit()
    {
        if (_combat is null || _player is null || _sweep is null || !_hasPlayerMove)
        {
            return;
        }

        Vector3 forward = (_player.GlobalTransform.Basis * Vector3.Forward).Normalized();
        Vector3 center = _player.GlobalPosition
            + (forward * (_weapon.ReachMeters * 0.75f))
            + new Vector3(0.0f, 0.90f, 0.0f);
        int count = _sweep.Query(_player.GetWorld3D().DirectSpaceState, center, 0.35f);
        for (int intersection = 0; intersection < count; intersection++)
        {
            ResolveSweepIntersection(_sweep.GetTargetId(intersection));
        }
    }

    private void ResolveSweepIntersection(ulong targetId)
    {
        if (_combat is null)
        {
            return;
        }

        int enemyIndex = FindEnemy(targetId);
        if (enemyIndex < 0 || enemyIndex >= _activeEnemyCount || _player is null)
        {
            return;
        }

        float distance = MathF.Max(
            0.0f,
            (_enemies[enemyIndex].GlobalPosition - _player.GlobalPosition).Length() - 0.35f
        );
        CombatHitResult hit = _combat.TryResolveOutgoingHit(targetId, distance);
        if (hit.Outcome != CombatOutcome.Hit || _duelists[enemyIndex].Combat is not { } targetCombat)
        {
            return;
        }

        CombatResolution resolution = targetCombat.ResolveIncomingAttack(
            _playerMove,
            hit.Damage,
            hit.PostureDamage
        );
        if (resolution.Outcome == CombatOutcome.Parried)
        {
            _combat.ApplyPostureDamage(resolution.AttackerPostureDamage);
        }
    }

    private int FindEnemy(ulong targetId)
    {
        for (int index = 0; index < _duelists.Length; index++)
        {
            if (_duelists[index].Id == targetId)
            {
                return index;
            }
        }

        return -1;
    }

    private void UpdateHud()
    {
        if (_combat is null)
        {
            return;
        }

        CombatSnapshot snapshot = _combat.Snapshot;
        if (_statusLabel is not null)
        {
            _statusLabel.Text = "HP "
                + snapshot.Health.ToString("0", CultureInfo.InvariantCulture)
                + " | Posture "
                + snapshot.Posture.ToString("0", CultureInfo.InvariantCulture)
                + " | " + snapshot.Phase;
        }

        if (_guardLabel is not null)
        {
            _guardLabel.Text = snapshot.StreamlinedGuard
                ? "Streamlined Guard: ON — timing parries"
                : "Streamlined Guard: OFF — four-way block";
        }

        if (_guardButton is not null)
        {
            _guardButton.Text = snapshot.StreamlinedGuard
                ? "Streamlined Guard: ON"
                : "Streamlined Guard: OFF";
        }

        if (_modeLabel is not null)
        {
            _modeLabel.Text = $"Mode: 1v{_activeEnemyCount} | Weapon: {WeaponName(_weaponIndex)}";
        }

        UpdateTelegraphHud();
        UpdateCombatHud(snapshot);
    }

    private void UpdateCombatHud(CombatSnapshot playerSnapshot)
    {
        if (_combatHud is null || _duelists.Length == 0)
        {
            return;
        }

        int targetIndex = Math.Clamp(_lockedTargetIndex, 0, _activeEnemyCount - 1);
        CombatSnapshot targetSnapshot = _duelists[targetIndex].Snapshot;
        DuelistController target = _duelists[targetIndex];
        _combatHud.UpdateState(
            playerSnapshot,
            targetSnapshot,
            target.Telegraph,
            target.HasTelegraph,
            _combat?.Snapshot.HitstopRemainingSeconds ?? 0.0f
        );
    }

    private void UpdateTelegraphHud()
    {
        if (_telegraphLabel is null)
        {
            return;
        }

        for (int index = 0; index < _activeEnemyCount; index++)
        {
            DuelistController duelist = _duelists[index];
            if (!duelist.HasTelegraph)
            {
                continue;
            }

            CombatTelegraph telegraph = duelist.Telegraph;
            _telegraphLabel.Text = telegraph.Kind switch
            {
                TelegraphKind.GoldParryable => "Telegraph: GOLD — parryable",
                TelegraphKind.RedUnblockable => "Telegraph: RED — unblockable",
                _ => "Telegraph: blockable",
            };
            _telegraphLabel.AddThemeColorOverride(
                "font_color",
                telegraph.Kind == TelegraphKind.RedUnblockable
                    ? new Color(1.0f, 0.15f, 0.10f)
                    : new Color(1.0f, 0.78f, 0.12f)
            );
            return;
        }

        _telegraphLabel.Text = "Telegraph: waiting";
        _telegraphLabel.AddThemeColorOverride("font_color", Colors.White);
    }

    /// <summary>Toggles the existing Streamlined Guard accessibility mode.</summary>
    public void ToggleStreamlinedGuard()
    {
        if (_combat is not null)
        {
            _combat.SetStreamlinedGuard(!_combat.Snapshot.StreamlinedGuard);
            _uiRemaining = 0.0;
        }
    }

    private void UpdateCameraTarget()
    {
        if (_cameraController is null || _enemies.Length == 0)
        {
            return;
        }

        _cameraController.Target = _lockedTargetIndex < _activeEnemyCount
            ? _enemies[_lockedTargetIndex]
            : _enemies[0];
    }

    private void OnRemapPressed()
    {
        _awaitingRemap = true;
        if (_remapButton is not null)
        {
            _remapButton.Text = "Press a gamepad button…";
        }
    }

    private void OnGuardPressed() => ToggleStreamlinedGuard();

    private void On1v1Pressed() => SetEncounterMode(1);

    private void On1v3Pressed() => SetEncounterMode(3);

    private void OnResetPressed() => ResetEncounter();

    private void OnTargetNextPressed() => CycleTarget();

    private void OnWeaponSelected(long index) => SelectWeapon((int)index);

    private static AttackMoveContract LoadMove(string filename)
    {
        AttackMoveData data = LoadResource<AttackMoveData>($"res://Data/Resources/{filename}");
        return DataResourceMapper.ToContract(data);
    }

    private static T LoadResource<T>(string path)
        where T : Resource =>
        GD.Load<T>(path) ?? throw new InvalidOperationException($"Unable to load combat resource: {path}");

    private static string WeaponId(int index) => index switch
    {
        0 => "talwar_dhaal",
        1 => "dandpatta",
        2 => "firangi",
        3 => "khanda",
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };

    private static string WeaponName(int index) => index switch
    {
        0 => "Talwar + Dhaal",
        1 => "Dandpatta",
        2 => "Firangi",
        3 => "Khanda",
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };
}
