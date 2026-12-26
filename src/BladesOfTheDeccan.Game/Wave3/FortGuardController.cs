namespace BladesOfTheDeccan.Game.Wave3;

using System;
using BladesOfTheDeccan.Core.Audio;
using BladesOfTheDeccan.Core.Stealth;
using BladesOfTheDeccan.Game.Combat;
using BladesOfTheDeccan.Game.Rendering;
using Godot;
using NumericsVector3 = System.Numerics.Vector3;

/// <summary>Godot adapter for patrolling, perceiving, investigating, and alarming guards.</summary>
public sealed class FortGuardController
{
    private const int AcousticCapacity = 16;
    // Core perception uses an opaque scene-local ID, not a Godot instance handle.
    private const int PlayerTargetId = 1;
    private readonly Node3D _root;
    private readonly CharacterBody3D _player;
    private readonly StealthLightingController _lighting;
    private readonly AcousticBus _acoustics;
    private readonly CharacterBody3D[] _bodies;
    private readonly GuardPerceptionAgent[] _agents;
    private readonly GuardPerceptionSystem _perception;
    private readonly Vector3[][] _patrols;
    private readonly Vector3[] _spawns;
    private readonly Vector3[] _spawnRotations;
    private readonly int[] _patrolIndices;
    private readonly bool[] _disabled;
    private readonly GuardPerceptionInput[] _inputs;
    private readonly AcousticEvent[] _acousticEvents = new AcousticEvent[AcousticCapacity];
    private readonly WaghNakhSystem _takedowns = new();
    private bool _active = true;

    /// <summary>Creates three guards with fixed patrol routes.</summary>
    public FortGuardController(
        Node3D root,
        CharacterBody3D player,
        StealthLightingController lighting,
        AcousticBus acoustics
    )
    {
        _root = root ?? throw new ArgumentNullException(nameof(root));
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
        _acoustics = acoustics ?? throw new ArgumentNullException(nameof(acoustics));
        _bodies = new CharacterBody3D[3];
        _agents = new GuardPerceptionAgent[3];
        _patrols = new[]
        {
            new[] { new Vector3(0.0f, 0.0f, 6.0f), new Vector3(4.0f, 0.0f, 6.0f), new Vector3(4.0f, 0.0f, 2.0f), new Vector3(0.0f, 0.0f, 2.0f) },
            new[] { new Vector3(-6.0f, 0.0f, 4.0f), new Vector3(-6.0f, 0.0f, -4.0f), new Vector3(-2.0f, 0.0f, -4.0f) },
            new[] { new Vector3(8.0f, -1.2f, 4.0f), new Vector3(12.0f, -1.2f, 4.0f), new Vector3(12.0f, -1.2f, 8.0f) },
        };
        _spawns = new[] { _patrols[0][0], _patrols[1][0], _patrols[2][0] };
        _spawnRotations = new[] { new Vector3(0.0f, 180.0f, 0.0f), Vector3.Zero, new Vector3(0.0f, -90.0f, 0.0f) };
        _patrolIndices = new int[3];
        _disabled = new bool[3];
        _inputs = new GuardPerceptionInput[3];
        Vector3[] forwards =
        {
            new Vector3(0.0f, 0.0f, 1.0f),
            new Vector3(0.0f, 0.0f, -1.0f),
            new Vector3(-1.0f, 0.0f, 0.0f),
        };
        for (int index = 0; index < _bodies.Length; index++)
        {
            _bodies[index] = BuildBody(index, _spawns[index], _spawnRotations[index]);
            _agents[index] = new GuardPerceptionAgent(
                index + 1,
                ToCore(_spawns[index]),
                ToCore(forwards[index]),
                sightRange: index == 2 ? 12.0f : 18.0f,
                coneDegrees: 70.0f,
                suspicionThreshold: 0.25f,
                alertThreshold: 0.75f,
                investigationSeconds: 4.0f
            );
        }

        _perception = new GuardPerceptionSystem(_agents);
    }

    /// <summary>Gets the number of guards in the encounter.</summary>
    public int Count => _agents.Length;

    /// <summary>Gets one guard body for contextual interaction and tests.</summary>
    public CharacterBody3D GetBody(int index) => _bodies[index];

    /// <summary>Gets one guard's current three-stage perception state.</summary>
    public GuardPerceptionState GetState(int index) => _agents[index].State;

    /// <summary>Gets whether a takedown has removed this guard from play.</summary>
    public bool IsDisabled(int index) => _disabled[index];

    /// <summary>Enables or disables the complete stealth guard group.</summary>
    public void SetActive(bool active)
    {
        _active = active;
        for (int index = 0; index < _bodies.Length; index++)
        {
            _bodies[index].Visible = active && !_disabled[index];
            _bodies[index].CollisionLayer = active && !_disabled[index] ? 2U : 0U;
        }
    }

    /// <summary>Resets patrols, perception, takedowns, and physical positions.</summary>
    public void Reset()
    {
        for (int index = 0; index < _bodies.Length; index++)
        {
            _agents[index].Reset();
            _agents[index].SetPose(
                ToCore(_spawns[index]),
                ToCore(-Basis.FromEuler(_spawnRotations[index] * (MathF.PI / 180.0f)).Z)
            );
            _patrolIndices[index] = 0;
            _disabled[index] = false;
            _bodies[index].Position = _spawns[index];
            _bodies[index].RotationDegrees = _spawnRotations[index];
            _bodies[index].Velocity = Vector3.Zero;
            _bodies[index].Visible = _active;
            _bodies[index].CollisionLayer = _active ? 2U : 0U;
        }
    }

    /// <summary>Updates sight, alarms, acoustics, investigation, and patrol movement.</summary>
    public void Update(float delta)
    {
        if (!_active || delta <= 0.0f)
        {
            return;
        }

        Vector3 target = _player.GlobalPosition + new Vector3(0.0f, 1.0f, 0.0f);
        float exposure = _lighting.Registry.CalculateExposure(ToCore(target), NumericsVector3.UnitY, _lighting);
        for (int index = 0; index < _agents.Length; index++)
        {
            _inputs[index] = new GuardPerceptionInput(
                PlayerTargetId,
                ToCore(target),
                exposure,
                delta,
                !_disabled[index]
            );
        }

        _perception.Update(_inputs, _lighting);
        for (int index = 0; index < _agents.Length; index++)
        {
            if (_disabled[index])
            {
                continue;
            }

            int eventCount = _acoustics.Query(ToCore(_bodies[index].GlobalPosition), 18.0f, _acousticEvents);
            for (int eventIndex = 0; eventIndex < eventCount; eventIndex++)
            {
                AcousticEvent eventData = _acousticEvents[eventIndex];
                if (eventData.Loudness < 0.08f)
                {
                    continue;
                }

                if (eventData.Kind == AcousticEventKind.SwordClash && eventData.Loudness >= 0.55f)
                {
                    _agents[index].Alert(ToGodot(eventData.Position));
                }
                else
                {
                    _agents[index].Investigate(ToGodot(eventData.Position));
                }
            }

            MoveGuard(index, delta);
        }
    }

    /// <summary>Attempts a behind-target or elevated-ledge Wagh Nakh takedown.</summary>
    public bool TryTakedown(int index, Vector3 attackerPosition)
    {
        if (!_active || index < 0 || index >= _agents.Length || _disabled[index])
        {
            return false;
        }

        CharacterBody3D body = _bodies[index];
        GuardPerceptionAgent agent = _agents[index];
        Vector3 targetForward = -body.GlobalTransform.Basis.Z;
        bool ledgeVantage = attackerPosition.Y > body.GlobalPosition.Y + 0.75f;
        float reach = ledgeVantage ? 2.4f : 1.6f;
        WaghNakhResolution result = _takedowns.TryResolve(
            agent.Id,
            ToCore(attackerPosition),
            ToCore(body.GlobalPosition),
            ToCore(targetForward),
            agent.State,
            reach,
            ledgeVantage
        );
        if (!result.Resolved)
        {
            return false;
        }

        _disabled[index] = true;
        body.Visible = false;
        body.CollisionLayer = 0;
        body.Velocity = Vector3.Zero;
        return true;
    }

    private CharacterBody3D BuildBody(int index, Vector3 position, Vector3 rotation)
    {
        var body = new CharacterBody3D
        {
            Name = $"StealthGuard{index + 1}",
            Position = position,
            RotationDegrees = rotation,
            CollisionLayer = 2,
            CollisionMask = 6,
            FloorSnapLength = 0.5f,
        };
        body.AddChild(new ProceduralHumanoidRig
        {
            Name = "Rig",
            Tint = index == 2 ? new Color(0.65f, 0.42f, 0.22f) : new Color(0.72f, 0.25f, 0.18f),
        });
        body.AddChild(new CollisionShape3D
        {
            Name = "Collision",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.8f },
            Position = new Vector3(0.0f, 0.9f, 0.0f),
        });
        _root.AddChild(body);
        return body;
    }

    private void MoveGuard(int index, float delta)
    {
        CharacterBody3D body = _bodies[index];
        GuardPerceptionAgent agent = _agents[index];
        bool investigating = agent.State != GuardPerceptionState.Unaware && agent.InvestigationRemaining > 0.0f;
        Vector3 destination = investigating
            ? agent.LastKnownPosition
            : _patrols[index][_patrolIndices[index]];
        Vector3 offset = destination - body.GlobalPosition;
        offset.Y = 0.0f;
        float distance = offset.Length();
        if (!investigating && distance <= 0.35f)
        {
            _patrolIndices[index] = (_patrolIndices[index] + 1) % _patrols[index].Length;
            destination = _patrols[index][_patrolIndices[index]];
            offset = destination - body.GlobalPosition;
            offset.Y = 0.0f;
            distance = offset.Length();
        }

        Vector3 horizontalVelocity = Vector3.Zero;
        if (distance > 0.20f)
        {
            Vector3 direction = offset / distance;
            body.LookAt(body.GlobalPosition + direction, Vector3.Up);
            float speed = agent.State == GuardPerceptionState.Alerted
                ? 2.8f
                : agent.State == GuardPerceptionState.Suspicious ? 1.8f : 1.1f;
            horizontalVelocity = direction * speed;
        }

        float verticalVelocity = body.IsOnFloor() ? 0.0f : body.Velocity.Y - (9.8f * delta);
        body.Velocity = new Vector3(horizontalVelocity.X, verticalVelocity, horizontalVelocity.Z);
        body.MoveAndSlide();
        agent.SetPose(ToCore(body.GlobalPosition), ToCore(-body.GlobalTransform.Basis.Z));
    }

    private static NumericsVector3 ToCore(Vector3 value) => new(value.X, value.Y, value.Z);

    private static Vector3 ToGodot(NumericsVector3 value) => new(value.X, value.Y, value.Z);
}
