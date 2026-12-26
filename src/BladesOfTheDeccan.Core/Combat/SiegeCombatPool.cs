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
    private readonly Vector3[] _velocities = new Vector3[Capacity];
    private readonly Vector3[] _headings = new Vector3[Capacity];
    private readonly int[] _slotFighterIds = new int[Capacity];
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
            _slotFighterIds[index] = -1;
            _headings[index] = -Vector3.UnitZ;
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

    /// <summary>Gets the current pose for a stable crowd fighter ID.</summary>
    /// <param name="fighterId">Stable pooled crowd identifier.</param>
    /// <param name="position">Current world-space position.</param>
    /// <param name="velocity">Current planar velocity.</param>
    /// <param name="heading">Current non-zero facing direction.</param>
    /// <returns>True when the fighter currently owns a Tier A combat slot.</returns>
    public bool TryGetFighterPose(
        int fighterId,
        out Vector3 position,
        out Vector3 velocity,
        out Vector3 heading
    )
    {
        int slot = FindSlot(fighterId);
        if (slot < 0)
        {
            position = Vector3.Zero;
            velocity = Vector3.Zero;
            heading = -Vector3.UnitZ;
            return false;
        }

        position = _positions[slot];
        velocity = _velocities[slot];
        heading = _headings[slot];
        return true;
    }

    /// <summary>Resets health, AI, movement, current moves, and pool-owned token ownership.</summary>
    public void Reset()
    {
        for (int index = 0; index < Capacity; index++)
        {
            _ai[index].Reset();
            _combat[index].Reset();
            _positions[index] = Vector3.Zero;
            _velocities[index] = Vector3.Zero;
            _headings[index] = -Vector3.UnitZ;
            _slotFighterIds[index] = -1;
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

    /// <summary>Selects one of the four built-in weapon loadouts for the fixed Tier A pool.</summary>
    /// <param name="weaponIndex">Zero-based weapon index from zero through three.</param>
    public void SetWeaponLoadout(int weaponIndex)
    {
        ValidateWeaponIndex(weaponIndex);
        ApplyWeaponLoadout(weaponIndex);
    }

    /// <summary>Selects a weapon loadout supplied by the engine adapter.</summary>
    /// <param name="weaponIndex">Zero-based loadout slot from zero through three.</param>
    /// <param name="weapon">Data-driven weapon statistics.</param>
    /// <param name="attacks">Four directional attack contracts.</param>
    /// <param name="blocks">Four directional guard contracts.</param>
    public void SetWeaponLoadout(
        int weaponIndex,
        WeaponContract weapon,
        ReadOnlySpan<AttackMoveContract> attacks,
        ReadOnlySpan<AttackMoveContract> blocks
    )
    {
        ValidateWeaponIndex(weaponIndex);
        if (attacks.Length != DirectionCount || blocks.Length != DirectionCount)
        {
            throw new ArgumentException("Four attack and four guard contracts are required.", nameof(attacks));
        }

        _weapons[weaponIndex] = weapon;
        attacks.CopyTo(_attacks[weaponIndex]);
        blocks.CopyTo(_blocks[weaponIndex]);
        ApplyWeaponLoadout(weaponIndex);
    }

    /// <summary>Advances deterministic Tier A combat using caller-owned fixed arrays.</summary>
    /// <param name="deltaSeconds">Non-negative simulation step.</param>
    /// <param name="positions">Current positions indexed by stable pooled fighter ID.</param>
    /// <param name="active">Whether each indexed fighter currently belongs to Tier A.</param>
    public void Update(float deltaSeconds, ReadOnlySpan<Vector3> positions, ReadOnlySpan<bool> active)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        if (positions.Length < Capacity || positions.Length != active.Length)
        {
            throw new ArgumentException("Position and active arrays must have equal pooled-fighter lengths.", nameof(positions));
        }

        BindSlots(positions, active);
        UpdateCommands(deltaSeconds);
        TickCombat(deltaSeconds);
        ResolveHits();
    }

    private void BindSlots(ReadOnlySpan<Vector3> positions, ReadOnlySpan<bool> active)
    {
        ReleaseMissingSlots(active);
        for (int fighterId = 0; fighterId < active.Length; fighterId++)
        {
            if (!active[fighterId] || FindSlot(fighterId) >= 0)
            {
                continue;
            }

            int slot = FindFreeSlot();
            if (slot < 0)
            {
                break;
            }

            BindSlot(slot, fighterId, positions[fighterId]);
        }

        for (int slot = 0; slot < Capacity; slot++)
        {
            if (_active[slot])
            {
                _positions[slot] = positions[_slotFighterIds[slot]];
            }
        }
    }

    private void ReleaseMissingSlots(ReadOnlySpan<bool> active)
    {
        for (int slot = 0; slot < Capacity; slot++)
        {
            int fighterId = _slotFighterIds[slot];
            if (!_active[slot])
            {
                continue;
            }

            if ((uint)fighterId >= (uint)active.Length || !active[fighterId])
            {
                DeactivateCombatant(slot);
                _slotFighterIds[slot] = -1;
                _active[slot] = false;
            }
        }
    }

    private void BindSlot(int slot, int fighterId, Vector3 position)
    {
        _ai[slot].Reset();
        _combat[slot].Reset();
        _slotFighterIds[slot] = fighterId;
        _active[slot] = true;
        _positions[slot] = position;
        _velocities[slot] = Vector3.Zero;
        _headings[slot] = -Vector3.UnitZ;
        _currentMoves[slot] = default;
        _hasCurrentMove[slot] = false;
    }

    private int FindFreeSlot()
    {
        for (int slot = 0; slot < Capacity; slot++)
        {
            if (!_active[slot])
            {
                return slot;
            }
        }

        return -1;
    }

    private int FindSlot(int fighterId)
    {
        for (int slot = 0; slot < Capacity; slot++)
        {
            if (_active[slot] && _slotFighterIds[slot] == fighterId)
            {
                return slot;
            }
        }

        return -1;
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

            _velocities[index] = Vector3.Zero;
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
            if (distance > 0.0001f)
            {
                _headings[index] = offset / distance;
            }

            DuelistCommand command = _ai[index].Update(new DuelistAIInput(
                DuelistId(_slotFighterIds[index]),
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
        _velocities[index] = Vector3.Zero;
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
            case DuelistAction.Parry:
                _combat[index].TryParry();
                break;
            case DuelistAction.Move:
                Vector3 direction = new(command.MoveX, 0.0f, command.MoveY);
                if (direction.LengthSquared() > 0.0001f)
                {
                    Vector3 normalized = Vector3.Normalize(direction);
                    _velocities[index] = normalized * MoveSpeed;
                    _positions[index] += normalized * (MoveSpeed * deltaSeconds);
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
        CombatHitResult hit = _combat[index].TryResolveOutgoingHit(
            DuelistId(_slotFighterIds[target]),
            distance
        );
        if (hit.Outcome == CombatOutcome.Hit)
        {
            CombatResolution resolution = _combat[target].ResolveIncomingAttack(
                _currentMoves[index],
                hit.Damage,
                hit.PostureDamage
            );
            if (resolution.Outcome == CombatOutcome.Parried)
            {
                _combat[index].ApplyPostureDamage(resolution.AttackerPostureDamage);
            }
        }
    }

    private int FindTarget(int index)
    {
        int best = -1;
        float bestDistance = float.MaxValue;
        int team = _slotFighterIds[index] % 2;
        for (int candidate = 0; candidate < Capacity; candidate++)
        {
            if (candidate == index || !_active[candidate]
                || _slotFighterIds[candidate] % 2 == team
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

    private void ApplyWeaponLoadout(int weaponIndex)
    {
        for (int index = 0; index < Capacity; index++)
        {
            _ai[index].ReleaseToken();
            CreateCombatant(index, weaponIndex);
        }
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

    private static void ValidateWeaponIndex(int weaponIndex)
    {
        if ((uint)weaponIndex >= WeaponCount)
        {
            throw new ArgumentOutOfRangeException(nameof(weaponIndex));
        }
    }

    private static void ValidateIndex(int index)
    {
        if ((uint)index >= Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }
}
