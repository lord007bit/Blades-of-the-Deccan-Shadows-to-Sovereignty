namespace BladesOfTheDeccan.Core.Combat;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>Fixed-capacity Tier A Mardani Khel combat with shared attack tokens.</summary>
public sealed class SiegeCombatPool
{
    /// <summary>Maximum number of full-combat Tier A fighters.</summary>
    public const int Capacity = 20;

    private const int WeaponCount = 4;
    private const int DirectionCount = 4;
    private const float MoveSpeed = 2.2f;
    private const ulong DuelistIdPrefix = 0x5345474500000000UL;

    private readonly AttackTokenCoordinator _tokens;
    private readonly CombatStateMachine[] _combat = new CombatStateMachine[Capacity];
    private readonly DuelistAI[] _ai = new DuelistAI[Capacity];
    private readonly WeaponContract[] _weapons = new WeaponContract[WeaponCount];
    private readonly AttackMoveContract[][] _attacks = new AttackMoveContract[WeaponCount][];
    private readonly AttackMoveContract[][] _blocks = new AttackMoveContract[WeaponCount][];
    private readonly AttackMoveContract[] _currentMoves = new AttackMoveContract[Capacity];
    private readonly Vector3[] _positions = new Vector3[Capacity];
    private readonly bool[] _active = new bool[Capacity];
    private readonly bool[] _hasCurrentMove = new bool[Capacity];
    private readonly int[] _weaponIndices = new int[Capacity];
    private bool _streamlinedGuard;

    /// <summary>Creates a fixed pool using four built-in weapon loadouts.</summary>
    /// <param name="tokens">Shared coordinator also used by the courtyard combatants.</param>
    public SiegeCombatPool(AttackTokenCoordinator tokens)
    {
        _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
        CreateDefaultLoadout();
        for (int index = 0; index < Capacity; index++)
        {
            CreateCombatant(index, index % WeaponCount);
        }
    }

    /// <summary>Gets one combatant's value-type combat snapshot.</summary>
    /// <param name="index">Zero-based Tier A pool index.</param>
    /// <returns>The current combat snapshot.</returns>
    public CombatSnapshot GetSnapshot(int index)
    {
        ValidateIndex(index);
        return _combat[index].Snapshot;
    }

    /// <summary>Gets one combatant's current simulated position.</summary>
    /// <param name="index">Zero-based Tier A pool index.</param>
    /// <returns>World-space position in metres.</returns>
    public Vector3 GetPosition(int index)
    {
        ValidateIndex(index);
        return _positions[index];
    }

    /// <summary>Resets health, AI, movement, current moves, and shared token ownership.</summary>
    public void Reset()
    {
        for (int index = 0; index < Capacity; index++)
        {
            _ai[index].Reset();
            _combat[index].Reset();
            _positions[index] = Vector3.Zero;
            _active[index] = false;
            _currentMoves[index] = default;
            _hasCurrentMove[index] = false;
        }
    }

    /// <summary>Enables or disables Streamlined Guard for every pooled combatant.</summary>
    /// <param name="enabled">True selects timing parries instead of directional blocks.</param>
    public void SetStreamlinedGuard(bool enabled)
    {
        _streamlinedGuard = enabled;
        for (int index = 0; index < Capacity; index++)
        {
            _combat[index].SetStreamlinedGuard(enabled);
        }
    }

    /// <summary>Selects one of the four weapon loadouts for the fixed Tier A pool.</summary>
    /// <param name="weaponIndex">Zero-based weapon index from zero through three.</param>
    public void SetWeaponLoadout(int weaponIndex)
    {
        if ((uint)weaponIndex >= WeaponCount)
        {
            throw new ArgumentOutOfRangeException(nameof(weaponIndex));
        }

        for (int index = 0; index < Capacity; index++)
        {
            _ai[index].ReleaseToken();
            CreateCombatant(index, weaponIndex);
        }
    }

    /// <summary>Advances deterministic Tier A combat using caller-owned fixed arrays.</summary>
    /// <param name="deltaSeconds">Non-negative simulation step.</param>
    /// <param name="positions">One current position per Tier A slot.</param>
    /// <param name="active">Whether each slot currently belongs to Tier A.</param>
    public void Update(float deltaSeconds, ReadOnlySpan<Vector3> positions, ReadOnlySpan<bool> active)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        if (positions.Length < Capacity || active.Length < Capacity)
        {
            throw new ArgumentException("One position and active flag are required per Tier A slot.", nameof(positions));
        }

        positions.CopyTo(_positions);
        active.CopyTo(_active);
        UpdateCommands(deltaSeconds);
        TickCombat(deltaSeconds);
        ResolveHits();
    }

    private void UpdateCommands(float deltaSeconds)
    {
        for (int index = 0; index < Capacity; index++)
        {
            if (!_active[index])
            {
                DeactivateCombatant(index);
                continue;
            }

            if (_combat[index].Snapshot.Phase == CombatPhase.Defeated)
            {
                _ai[index].ReleaseToken();
                continue;
            }

            int target = FindTarget(index);
            if (target < 0)
            {
                _ai[index].ReleaseToken();
                continue;
            }

            Vector3 offset = _positions[target] - _positions[index];
            offset.Y = 0.0f;
            float distance = offset.Length();
            Vector2 toward = distance > 0.0001f
                ? new Vector2(offset.X / distance, offset.Z / distance)
                : Vector2.Zero;
            DuelistCommand command = _ai[index].Update(new DuelistAIInput(
                DuelistId(index),
                _combat[index].Snapshot,
                _combat[target].Snapshot,
                toward,
                distance,
                deltaSeconds,
                true
            ));
            ApplyCommand(index, command, deltaSeconds);
        }
    }

    private void TickCombat(float deltaSeconds)
    {
        for (int index = 0; index < Capacity; index++)
        {
            if (_active[index])
            {
                _combat[index].Tick(deltaSeconds);
            }
        }
    }

    private void ResolveHits()
    {
        for (int index = 0; index < Capacity; index++)
        {
            if (_active[index])
            {
                ResolveHit(index);
            }
        }
    }

    private void DeactivateCombatant(int index)
    {
        _ai[index].Reset();
        _combat[index].Reset();
        _currentMoves[index] = default;
        _hasCurrentMove[index] = false;
    }

    private void ApplyCommand(int index, DuelistCommand command, float deltaSeconds)
    {
        int weapon = _weaponIndices[index];
        switch (command.Action)
        {
            case DuelistAction.Attack:
                if (command.MoveIndex >= 0 && command.MoveIndex < DirectionCount
                    && _combat[index].TryAttack(_attacks[weapon][command.MoveIndex]))
                {
                    _currentMoves[index] = _attacks[weapon][command.MoveIndex];
                    _hasCurrentMove[index] = true;
                }
                else
                {
                    _ai[index].ReleaseToken();
                }
                break;
            case DuelistAction.Block:
                if (command.MoveIndex >= 0 && command.MoveIndex < DirectionCount)
                {
                    _combat[index].TryBlock(_blocks[weapon][command.MoveIndex], true);
                }
                break;
            case DuelistAction.ReleaseBlock:
                _combat[index].SetBlock(CombatDirection.None, false);
                break;
            case DuelistAction.Move:
                Vector3 direction = new(command.MoveX, 0.0f, command.MoveY);
                if (direction.LengthSquared() > 0.0001f)
                {
                    _positions[index] += Vector3.Normalize(direction) * (MoveSpeed * deltaSeconds);
                }

                _combat[index].SetMovement(new Vector2(command.MoveX, command.MoveY), deltaSeconds);
                break;
            default:
                _combat[index].SetMovement(Vector2.Zero, deltaSeconds);
                break;
        }
    }

    private void ResolveHit(int index)
    {
        if (!_hasCurrentMove[index] || !_combat[index].CanActiveHit
            || _combat[index].Health <= 0.0f
            || _combat[index].Snapshot.Phase == CombatPhase.Defeated)
        {
            return;
        }

        int target = FindTarget(index);
        if (target < 0)
        {
            return;
        }

        float distance = Vector3.Distance(_positions[index], _positions[target]);
        CombatHitResult hit = _combat[index].TryResolveOutgoingHit(DuelistId(target), distance);
        if (hit.Outcome == CombatOutcome.Hit)
        {
            _combat[target].ResolveIncomingAttack(_currentMoves[index], hit.Damage, hit.PostureDamage);
        }
    }

    private int FindTarget(int index)
    {
        int best = -1;
        float bestDistance = float.MaxValue;
        int team = index % 2;
        for (int candidate = 0; candidate < Capacity; candidate++)
        {
            if (candidate == index || !_active[candidate] || candidate % 2 == team
                || _combat[candidate].Health <= 0.0f
                || _combat[candidate].Snapshot.Phase == CombatPhase.Defeated)
            {
                continue;
            }

            float distance = Vector3.DistanceSquared(_positions[index], _positions[candidate]);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    private void CreateCombatant(int index, int weaponIndex)
    {
        _weaponIndices[index] = weaponIndex;
        _combat[index] = new CombatStateMachine(_weapons[weaponIndex]);
        _combat[index].SetStreamlinedGuard(_streamlinedGuard);
        _ai[index] = new DuelistAI(_attacks[weaponIndex], _blocks[weaponIndex], _tokens);
        _currentMoves[index] = default;
        _hasCurrentMove[index] = false;
    }

    private void CreateDefaultLoadout()
    {
        string[] ids = { "talwar", "khanda", "firangi", "dandpatta" };
        float[] damage = { 18.0f, 22.0f, 15.0f, 20.0f };
        float[] reach = { 1.65f, 1.80f, 2.10f, 1.55f };
        for (int weapon = 0; weapon < WeaponCount; weapon++)
        {
            _weapons[weapon] = new WeaponContract(ids[weapon], damage[weapon], reach[weapon], 0.20f, 0.10f, 0.30f, 12.0f);
            _attacks[weapon] = new AttackMoveContract[DirectionCount];
            _blocks[weapon] = new AttackMoveContract[DirectionCount];
            for (int direction = 0; direction < DirectionCount; direction++)
            {
                CombatDirection kind = (CombatDirection)(direction + 1);
                _attacks[weapon][direction] = new AttackMoveContract(
                    ids[weapon] + "_attack_" + direction,
                    kind,
                    1.0f,
                    1.0f,
                    true,
                    true
                );
                _blocks[weapon][direction] = new AttackMoveContract(
                    ids[weapon] + "_block_" + direction,
                    kind,
                    1.0f,
                    1.0f,
                    true,
                    true
                )
                {
                    IsBlock = true,
                };
            }
        }
    }

    private static ulong DuelistId(int index) => DuelistIdPrefix + (ulong)(uint)(index + 1);

    private static void ValidateIndex(int index)
    {
        if ((uint)index >= Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }
}
