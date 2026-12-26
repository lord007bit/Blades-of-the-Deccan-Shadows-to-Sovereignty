namespace BladesOfTheDeccan.Game.Combat;

using System;
using System.Globalization;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Input;
using BladesOfTheDeccan.Game.Data;
using Godot;

/// <summary>Builds and runs the Wave 2A procedural sparring courtyard.</summary>
public partial class SparringCourtyardController : Node
{
    private const int EnemyCount = 3;
    private const float EnemyMaxHealth = 100.0f;
    private const float EnemyMaxPosture = 100.0f;

    private CharacterBody3D? _player;
    private CharacterBody3D[] _enemies = Array.Empty<CharacterBody3D>();
    private ulong[] _enemyIds = Array.Empty<ulong>();
    private float[] _enemyHealth = Array.Empty<float>();
    private float[] _enemyPosture = Array.Empty<float>();
    private int[] _enemyPhase = Array.Empty<int>();
    private int[] _enemyMove = Array.Empty<int>();
    private float[] _enemyTimer = Array.Empty<float>();
    private bool[] _enemyHitDone = Array.Empty<bool>();
    private readonly AttackMoveContract[] _attackMoves = new AttackMoveContract[5];
    private readonly AttackMoveContract[] _blockMoves = new AttackMoveContract[5];
    private readonly AttackMoveContract[] _enemyMoves = new AttackMoveContract[5];
    private WeaponContract _weapon;
    private CombatStateMachine? _combat;
    private CombatInputController? _input;
    private CombatPhysicsSweep? _sweep;
    private Label? _statusLabel;
    private Label? _telegraphLabel;
    private Label? _guardLabel;
    private Button? _remapButton;
    private bool _awaitingRemap;
    private float _uiRemaining;

    /// <summary>Gets or sets the scene root that owns the procedural blockouts.</summary>
    public Node3D? Root { get; set; }

    public override void _Ready()
    {
        if (Root is null)
        {
            throw new InvalidOperationException("SparringCourtyardController requires a scene root.");
        }

        _input = new CombatInputController { Name = "CombatInputController" };
        AddChild(_input);
        BuildCombatants();
        LoadLoadout();
        BuildCamera();
        _sweep = new CombatPhysicsSweep();
        BuildUi();
    }

    public override void _ExitTree()
    {
        if (_remapButton is not null)
        {
            _remapButton.Pressed -= OnRemapPressed;
        }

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
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_combat is null || _input is null || _player is null || _sweep is null)
        {
            return;
        }

        float step = (float)delta;
        CombatInputState input = _input.CurrentState;
        _combat.SetMovement(input.Move, step);
        if (input.StreamlinedGuardPressed)
        {
            _combat.SetStreamlinedGuard(!_combat.Snapshot.StreamlinedGuard);
        }

        if (input.AttackPressed && input.AttackDirection != CombatDirection.None)
        {
            _combat.TryAttack(_attackMoves[(int)input.AttackDirection]);
        }

        if (input.ParryPressed)
        {
            _combat.TryParry();
        }

        if (input.BlockHeld && input.BlockDirection != CombatDirection.None)
        {
            _combat.TryBlock(_blockMoves[(int)input.BlockDirection], true);
        }
        else
        {
            _combat.SetBlock(CombatDirection.None, false);
        }

        MovePlayer(input.Move, step);
        _combat.Tick(step);
        UpdateEnemies(step);
        if (_combat.CanActiveHit)
        {
            SweepActiveHit();
        }
    }

    public override void _Process(double delta)
    {
        _uiRemaining -= delta;
        if (_uiRemaining > 0.0 || _combat is null)
        {
            return;
        }

        _uiRemaining = 0.10;
        CombatSnapshot snapshot = _combat.Snapshot;
        if (_statusLabel is not null)
        {
            _statusLabel.Text = "HP "
                + snapshot.Health.ToString("0", CultureInfo.InvariantCulture)
                + " | Posture "
                + snapshot.Posture.ToString("0", CultureInfo.InvariantCulture)
                + " | "
                + snapshot.Phase;
        }

        if (_guardLabel is not null)
        {
            _guardLabel.Text = snapshot.StreamlinedGuard
                ? "Streamlined Guard: ON — timing parries"
                : "Streamlined Guard: OFF — four-way block";
        }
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
        var weaponVisual = new MeshInstance3D
        {
            Name = "WeaponBlockout",
            Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.07f, 0.85f) },
            Position = new Vector3(0.35f, 0.90f, -0.35f),
            RotationDegrees = new Vector3(0.0f, 0.0f, -25.0f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.8f, 0.85f) },
        };
        _player.AddChild(weaponVisual);

        Vector3[] positions =
        {
            new Vector3(0.0f, 0.0f, -0.90f),
            new Vector3(1.40f, 0.0f, -1.80f),
            new Vector3(-1.40f, 0.0f, -1.80f),
        };
        _enemies = new CharacterBody3D[EnemyCount];
        _enemyIds = new ulong[EnemyCount];
        _enemyHealth = new float[EnemyCount];
        _enemyPosture = new float[EnemyCount];
        _enemyPhase = new int[EnemyCount];
        _enemyMove = new int[EnemyCount];
        _enemyTimer = new float[EnemyCount];
        _enemyHitDone = new bool[EnemyCount];
        for (int index = 0; index < EnemyCount; index++)
        {
            _enemies[index] = BuildCombatant(
                $"EnemyBlockout{index + 1}",
                positions[index],
                2,
                5,
                new Color(0.85f, 0.30f, 0.20f)
            );
            _enemyIds[index] = _enemies[index].GetInstanceId();
            _enemyHealth[index] = EnemyMaxHealth;
            _enemyTimer[index] = 1.0f + (index * 0.35f);
        }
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
        body.AddChild(new MeshInstance3D
        {
            Name = "Visual",
            Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.8f },
            Position = new Vector3(0.0f, 0.90f, 0.0f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color },
        });
        body.AddChild(new CollisionShape3D
        {
            Name = "Collision",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.8f },
            Position = new Vector3(0.0f, 0.90f, 0.0f),
        });
        Root.AddChild(body);
        return body;
    }

    private void LoadLoadout()
    {
        WeaponData weaponData = LoadResource<WeaponData>(
            "res://Data/Resources/weapon_talwar_dhaal.tres"
        );
        _weapon = DataResourceMapper.ToContract(weaponData);
        string[] directions = { "left", "right", "overhead", "thrust" };
        for (int index = 0; index < directions.Length; index++)
        {
            string direction = directions[index];
            _attackMoves[index + 1] = LoadMove($"attack_talwar_dhaal_{direction}.tres");
            _blockMoves[index + 1] = LoadMove($"block_talwar_dhaal_{direction}.tres");
            _enemyMoves[index] = _attackMoves[index + 1];
        }

        _enemyMoves[4] = LoadMove("attack_khanda_overhead.tres");
        _combat = new CombatStateMachine(_weapon);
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

        var cameraController = new CombatCameraController
        {
            Name = "CombatCameraController",
            Player = _player,
            Target = _enemies.Length > 0 ? _enemies[0] : null,
            Camera = camera,
        };
        AddChild(cameraController);
    }

    private void BuildUi()
    {
        var ui = new CanvasLayer { Name = "CombatUi", Layer = 6 };
        _statusLabel = NewLabel("CombatStatus", new Vector2(24.0f, 76.0f));
        _telegraphLabel = NewLabel("TelegraphStatus", new Vector2(24.0f, 112.0f));
        _telegraphLabel.Text = "Telegraph: waiting";
        _guardLabel = NewLabel("GuardStatus", new Vector2(24.0f, 148.0f));
        _guardLabel.Text = "Streamlined Guard: OFF — four-way block";
        _remapButton = new Button
        {
            Name = "RemapGamepadAttack",
            Text = "Remap gamepad left attack",
            Position = new Vector2(24.0f, 184.0f),
            CustomMinimumSize = new Vector2(330.0f, 40.0f),
        };
        _remapButton.Pressed += OnRemapPressed;
        ui.AddChild(_statusLabel);
        ui.AddChild(_telegraphLabel);
        ui.AddChild(_guardLabel);
        ui.AddChild(_remapButton);
        AddChild(ui);
    }

    private Label NewLabel(string name, Vector2 position)
    {
        var label = new Label
        {
            Name = name,
            Position = position,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        return label;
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

    private void UpdateEnemies(float delta)
    {
        if (_combat is null)
        {
            return;
        }

        for (int index = 0; index < _enemies.Length; index++)
        {
            if (_enemyHealth[index] <= 0.0f)
            {
                continue;
            }

            _enemyTimer[index] -= delta;
            int phase = _enemyPhase[index];
            if (phase == 0 && _enemyTimer[index] <= 0.0f)
            {
                _enemyMove[index] = (_enemyMove[index] + 1) % _enemyMoves.Length;
                _enemyPhase[index] = 1;
                _enemyTimer[index] = _enemyMoves[_enemyMove[index]].WindupSeconds;
                ShowTelegraph(_enemyMoves[_enemyMove[index]]);
            }
            else if (phase == 1 && _enemyTimer[index] <= 0.0f)
            {
                _enemyPhase[index] = 2;
                _enemyTimer[index] = _enemyMoves[_enemyMove[index]].ActiveSeconds;
                _enemyHitDone[index] = false;
            }

            if (_enemyPhase[index] == 2)
            {
                AttackMoveContract move = _enemyMoves[_enemyMove[index]];
                if (!_enemyHitDone[index])
                {
                    CombatResolution resolution = _combat.ResolveIncomingAttack(
                        move,
                        18.0f * move.DamageMultiplier,
                        12.0f * move.PostureMultiplier
                    );
                    _enemyHitDone[index] = true;
                    if (resolution.AttackerPostureDamage > 0.0f)
                    {
                        _enemyPosture[index] = MathF.Min(
                            EnemyMaxPosture,
                            _enemyPosture[index] + resolution.AttackerPostureDamage
                        );
                    }
                }

                if (_enemyTimer[index] <= 0.0f)
                {
                    _enemyPhase[index] = 3;
                    _enemyTimer[index] = move.RecoverySeconds;
                }
            }
            else if (_enemyPhase[index] == 3 && _enemyTimer[index] <= 0.0f)
            {
                _enemyPhase[index] = 0;
                _enemyTimer[index] = 1.5f + (index * 0.25f);
            }
        }
    }

    private void ShowTelegraph(AttackMoveContract move)
    {
        if (_telegraphLabel is null || _combat is null)
        {
            return;
        }

        CombatTelegraph telegraph = _combat.GetTelegraph(move);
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
    }

    private void SweepActiveHit()
    {
        if (_combat is null || _player is null || _sweep is null)
        {
            return;
        }

        Vector3 center = _player.GlobalPosition
            + (Vector3.Forward * (_weapon.ReachMeters * 0.75f))
            + new Vector3(0.0f, 0.90f, 0.0f);
        int count = _sweep.Query(_player.GetWorld3D().DirectSpaceState, center, 0.35f);
        for (int intersection = 0; intersection < count; intersection++)
        {
            ulong targetId = _sweep.GetTargetId(intersection);
            int enemyIndex = FindEnemy(targetId);
            if (enemyIndex < 0)
            {
                continue;
            }

            float distance = MathF.Max(
                0.0f,
                (_enemies[enemyIndex].GlobalPosition - _player.GlobalPosition).Length() - 0.35f
            );
            CombatHitResult hit = _combat.TryResolveOutgoingHit(targetId, distance);
            if (hit.Outcome != CombatOutcome.Hit)
            {
                continue;
            }

            _enemyHealth[enemyIndex] = MathF.Max(0.0f, _enemyHealth[enemyIndex] - hit.Damage);
            _enemyPosture[enemyIndex] = MathF.Min(
                EnemyMaxPosture,
                _enemyPosture[enemyIndex] + hit.PostureDamage
            );
            if (_enemyHealth[enemyIndex] <= 0.0f)
            {
                _enemies[enemyIndex].Visible = false;
                _enemies[enemyIndex].CollisionLayer = 0;
            }
            else if (_enemyPosture[enemyIndex] >= EnemyMaxPosture)
            {
                _enemyPosture[enemyIndex] = 0.0f;
                _enemyPhase[enemyIndex] = 3;
                _enemyTimer[enemyIndex] = 1.5f;
            }
        }
    }

    private int FindEnemy(ulong targetId)
    {
        for (int index = 0; index < _enemyIds.Length; index++)
        {
            if (_enemyIds[index] == targetId)
            {
                return index;
            }
        }

        return -1;
    }

    private void OnRemapPressed()
    {
        _awaitingRemap = true;
        if (_remapButton is not null)
        {
            _remapButton.Text = "Press a gamepad button…";
        }
    }

    private static AttackMoveContract LoadMove(string filename)
    {
        AttackMoveData data = LoadResource<AttackMoveData>($"res://Data/Resources/{filename}");
        return DataResourceMapper.ToContract(data);
    }

    private static T LoadResource<T>(string path)
        where T : Resource =>
        GD.Load<T>(path) ?? throw new InvalidOperationException($"Unable to load combat resource: {path}");
}
