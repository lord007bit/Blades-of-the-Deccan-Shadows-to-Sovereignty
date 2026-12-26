namespace BladesOfTheDeccan.Core.Crowd;

using System;
using System.Numerics;

/// <summary>
/// Deterministic concentric crowd with preallocated A/B/C storage, pooled reserves,
/// reusable visual buffers, and hysteresis-guarded Tier A promotion/demotion.
/// </summary>
public sealed class ConcentricCrowdEngine
{
    /// <summary>Hard maximum number of full-AI Tier A fighters.</summary>
    public const int TierALimit = 20;

    /// <summary>Minimum supported deterministic Tier B fighter count.</summary>
    public const int TierBMinimum = 100;

    /// <summary>Seconds between distant Tier C battalion updates (2 Hz).</summary>
    public const float TierCUpdateIntervalSeconds = 0.5f;

    private const int LaneCount = 8;
    private const float PromoteDistance = 24.0f;
    private const float DemoteDistance = 34.0f;
    private const float SiegePromoteDistance = 18.0f;
    private const float SiegeDemoteDistance = 22.0f;
    private const float PromoteHoldSeconds = 0.75f;
    private const float DemoteHoldSeconds = 1.25f;
    private const float ReserveDistance = 55.0f;
    private const float DespawnDistance = 140.0f;
    private const float SiegeDespawnDistance = 150.0f;
    private const float LaneBlendSeconds = 1.5f;
    private const float ArrowFlightSeconds = 0.8f;
    private const int MaxArrows = 64;
    private const int MaxBanners = 64;

    private readonly CrowdFighter[] _fighters;
    private readonly float[] _promotionTime;
    private readonly float[] _demotionTime;
    private readonly float[] _clipTime;
    private readonly float[] _laneTime;
    private readonly CrowdBannerVisual[] _banners;
    private readonly CrowdArrowVisual[] _arrows;
    private readonly int _tierACapacity;
    private readonly int _tierBCapacity;
    private readonly int _tierCCapacity;
    private readonly int _initialTierACount;
    private readonly int _initialTierBCount;
    private readonly bool _useSiegeBands;
    private readonly float _promoteDistance;
    private readonly float _demoteDistance;
    private readonly float _despawnDistance;
    private int _tierACount;
    private int _tierACountAtTickStart;
    private int _tierBCount;
    private int _tierCCount;
    private int _reserveCount;
    private int _promotionCount;
    private int _demotionCount;
    private int _bannerCount;
    private float _visualTime;
    private float _tierCUpdateAccumulator;
    private ulong _tickCount;

    /// <summary>Creates a crowd with all buffers allocated up front.</summary>
    /// <param name="configuration">Fixed tier capacities and initial active counts.</param>
    public ConcentricCrowdEngine(CrowdConfiguration? configuration = null)
    {
        CrowdConfiguration config = configuration ?? CrowdConfiguration.Default();
        ValidateConfiguration(config);
        _tierACapacity = config.TierACapacity;
        _tierBCapacity = config.TierBCapacity;
        _tierCCapacity = config.TierCCapacity;
        _initialTierACount = config.InitialTierACount;
        _initialTierBCount = config.InitialTierBCount;
        _useSiegeBands = config.UseSiegeBands;
        _promoteDistance = _useSiegeBands ? SiegePromoteDistance : PromoteDistance;
        _demoteDistance = _useSiegeBands ? SiegeDemoteDistance : DemoteDistance;
        _despawnDistance = _useSiegeBands ? SiegeDespawnDistance : DespawnDistance;
        int capacity = checked(config.TierACapacity + config.TierBCapacity + config.TierCCapacity);
        _fighters = new CrowdFighter[capacity];
        _promotionTime = new float[capacity];
        _demotionTime = new float[capacity];
        _clipTime = new float[capacity];
        _laneTime = new float[capacity];
        _banners = new CrowdBannerVisual[Math.Min(MaxBanners, capacity)];
        _arrows = new CrowdArrowVisual[MaxArrows];
        _tierCUpdateAccumulator = TierCUpdateIntervalSeconds;

        int initialActiveCount = config.InitialTierACount + config.InitialTierBCount;
        for (int index = 0; index < capacity; index++)
        {
            _fighters[index] = new CrowdFighter(
                index,
                BattlefieldTier.TierC,
                InitialPosition(index, initialActiveCount, config.InitialTierACount),
                Vector3.Zero,
                HeadingFor(index),
                index % LaneCount,
                CrowdClipPhase.Reserve,
                0,
                index % 3 == 0 ? Saffron() : Vector4.One,
                false
            );
        }

        int next = 0;
        for (int index = 0; index < config.InitialTierACount; index++, next++)
        {
            ActivateInitial(next, BattlefieldTier.TierA);
        }

        for (int index = 0; index < config.InitialTierBCount; index++, next++)
        {
            ActivateInitial(next, BattlefieldTier.TierB);
        }

        Recount();
        RebuildVisuals();
    }

    /// <summary>Gets the total fixed pooled slot count.</summary>
    public int Capacity => _fighters.Length;

    /// <summary>Gets a value-type snapshot without allocating.</summary>
    public CrowdSnapshot Snapshot => new(
        _tierACount,
        _tierBCount,
        _tierCCount,
        _reserveCount,
        _promotionCount,
        _demotionCount,
        _tickCount
    );

    /// <summary>Restores the configured initial pool without allocating or replacing storage.</summary>
    public void Reset()
    {
        int initialActiveCount = _initialTierACount + _initialTierBCount;
        for (int index = 0; index < _fighters.Length; index++)
        {
            _fighters[index] = new CrowdFighter(
                index,
                BattlefieldTier.TierC,
                InitialPosition(index, initialActiveCount, _initialTierACount),
                Vector3.Zero,
                HeadingFor(index),
                index % LaneCount,
                CrowdClipPhase.Reserve,
                0,
                index % 3 == 0 ? Saffron() : Vector4.One,
                false
            );
        }

        Array.Clear(_promotionTime);
        Array.Clear(_demotionTime);
        Array.Clear(_clipTime);
        Array.Clear(_laneTime);
        Array.Clear(_banners);
        Array.Clear(_arrows);
        _tierACount = 0;
        _tierBCount = 0;
        _tierCCount = 0;
        _reserveCount = _fighters.Length;
        _promotionCount = 0;
        _demotionCount = 0;
        _bannerCount = 0;
        _visualTime = 0.0f;
        _tierCUpdateAccumulator = TierCUpdateIntervalSeconds;
        _tickCount = 0;
        for (int index = 0; index < _initialTierACount; index++)
        {
            ActivateInitial(index, BattlefieldTier.TierA);
        }

        for (int index = _initialTierACount; index < initialActiveCount; index++)
        {
            ActivateInitial(index, BattlefieldTier.TierB);
        }

        Recount();
        RebuildVisuals();
    }

    /// <summary>Activates one inactive pooled slot in a requested tier.</summary>
    /// <param name="fighterId">Stable pooled fighter identifier.</param>
    /// <param name="tier">Requested active battlefield tier.</param>
    /// <param name="position">Initial world-space position in metres.</param>
    /// <returns>True when an existing reserve slot was activated.</returns>
    public bool Activate(int fighterId, BattlefieldTier tier, Vector3 position)
    {
        ValidateId(fighterId);
        ValidateVector(position, nameof(position));
        if (!Enum.IsDefined(tier))
        {
            throw new ArgumentOutOfRangeException(nameof(tier));
        }

        CrowdFighter fighter = _fighters[fighterId];
        if (fighter.IsActive || TierCount(tier) >= TierCapacity(tier))
        {
            return false;
        }

        _fighters[fighterId] = fighter with
        {
            Tier = tier,
            Position = position,
            Velocity = Vector3.Zero,
            Heading = HeadingFor(fighterId),
            ClipPhase = tier == BattlefieldTier.TierA ? CrowdClipPhase.Combat : CrowdClipPhase.Idle,
            ClipFrame = 0,
            IsActive = true,
        };
        _promotionTime[fighterId] = 0.0f;
        _demotionTime[fighterId] = 0.0f;
        _clipTime[fighterId] = 0.0f;
        _laneTime[fighterId] = 0.0f;
        Recount();
        RebuildVisuals();
        return true;
    }

    /// <summary>Gets reusable fighter storage in stable pooled-index order.</summary>
    public ReadOnlySpan<CrowdFighter> Fighters => _fighters;

    /// <summary>Gets reusable banner visual contracts.</summary>
    public ReadOnlySpan<CrowdBannerVisual> Banners => _banners.AsSpan(0, _bannerCount);

    /// <summary>Gets the fixed pooled arrow visual contracts.</summary>
    public ReadOnlySpan<CrowdArrowVisual> Arrows => _arrows;

    /// <summary>Gets the inner focus position used for concentric tier decisions.</summary>
    public Vector3 FocusPosition { get; private set; }

    /// <summary>Gets one stable pooled fighter value.</summary>
    /// <param name="fighterId">Zero-based pooled fighter identifier.</param>
    /// <returns>The current fighter value.</returns>
    public CrowdFighter GetFighter(int fighterId)
    {
        ValidateId(fighterId);
        return _fighters[fighterId];
    }

    /// <summary>Updates a fighter pose from a pure simulation or Godot adapter.</summary>
    /// <param name="fighterId">Stable pooled fighter identifier.</param>
    /// <param name="position">New world-space position.</param>
    /// <param name="velocity">New world-space velocity.</param>
    /// <param name="heading">New non-zero facing direction.</param>
    public void SetFighterPose(
        int fighterId,
        Vector3 position,
        Vector3 velocity,
        Vector3 heading
    )
    {
        ValidateId(fighterId);
        ValidateVector(position, nameof(position));
        ValidateVector(velocity, nameof(velocity));
        ValidateVector(heading, nameof(heading));
        if (!IsFinite(heading) || heading.LengthSquared() <= 0.000001f)
        {
            throw new ArgumentException("Heading must be non-zero.", nameof(heading));
        }

        CrowdFighter fighter = _fighters[fighterId];
        if (!fighter.IsActive)
        {
            throw new InvalidOperationException("Reserve slots must be activated before posing.");
        }

        _fighters[fighterId] = fighter with
        {
            Position = position,
            Velocity = velocity,
            Heading = Vector3.Normalize(heading),
        };
    }

    /// <summary>Sets a fighter's VAT clip phase and frame without changing its tier.</summary>
    /// <param name="fighterId">Stable pooled fighter identifier.</param>
    /// <param name="phase">Requested clip phase.</param>
    /// <param name="frame">Zero-based frame within the clip.</param>
    public void SetFighterClip(int fighterId, CrowdClipPhase phase, int frame)
    {
        ValidateId(fighterId);
        if (!Enum.IsDefined(phase) || frame < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frame));
        }

        CrowdFighter fighter = _fighters[fighterId];
        if (!fighter.IsActive)
        {
            throw new InvalidOperationException("Reserve slots must be activated before setting clips.");
        }

        _fighters[fighterId] = fighter with { ClipPhase = phase, ClipFrame = frame };
        _clipTime[fighterId] = 0.0f;
    }

    /// <summary>Advances deterministic combat, clips, lanes, reserves, and tier hysteresis.</summary>
    /// <param name="deltaSeconds">Non-negative fixed simulation step.</param>
    /// <param name="focusPosition">Current full-AI focus in world metres.</param>
    public void Tick(float deltaSeconds, Vector3 focusPosition)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        ValidateVector(focusPosition, nameof(focusPosition));
        FocusPosition = focusPosition;
        _tickCount++;
        _promotionCount = 0;
        _demotionCount = 0;
        _tierACountAtTickStart = _tierACount;
        bool updateTierC = AdvanceTierCClock(deltaSeconds);
        for (int index = 0; index < _fighters.Length; index++)
        {
            CrowdFighter fighter = _fighters[index];
            if (updateTierC || !fighter.IsActive || fighter.Tier != BattlefieldTier.TierC)
            {
                TickFighter(index, deltaSeconds);
            }
        }

        UpdateArrows(deltaSeconds);
        Recount();
        _visualTime += deltaSeconds;
        if (_visualTime >= 0.10f)
        {
            _visualTime = 0.0f;
            RebuildVisuals();
        }
    }

    private bool AdvanceTierCClock(float deltaSeconds)
    {
        _tierCUpdateAccumulator += deltaSeconds;
        if (_tierCUpdateAccumulator < TierCUpdateIntervalSeconds)
        {
            return false;
        }

        _tierCUpdateAccumulator = 0.0f;
        return true;
    }

    private void TickFighter(int index, float deltaSeconds)
    {
        CrowdFighter fighter = _fighters[index];
        if (!fighter.IsActive)
        {
            return;
        }

        float distance = Vector3.Distance(fighter.Position, FocusPosition);
        switch (fighter.Tier)
        {
            case BattlefieldTier.TierA:
                TickTierA(index, ref fighter, deltaSeconds);
                break;
            case BattlefieldTier.TierB:
                TickTierB(index, ref fighter, deltaSeconds, distance);
                break;
            case BattlefieldTier.TierC:
                TickTierC(index, ref fighter, deltaSeconds, distance);
                break;
            default:
                throw new InvalidOperationException("Unknown battlefield tier.");
        }

        _fighters[index] = fighter;
    }

    private void TickTierA(int index, ref CrowdFighter fighter, float deltaSeconds)
    {
        UpdateTierA(ref fighter, deltaSeconds);
        float distance = Vector3.Distance(fighter.Position, FocusPosition);
        if (distance < _demoteDistance)
        {
            _demotionTime[index] = 0.0f;
            return;
        }

        _demotionTime[index] += deltaSeconds;
        if (_demotionTime[index] >= DemoteHoldSeconds)
        {
            BattlefieldTier previous = fighter.Tier;
            if (_tierBCount < _tierBCapacity)
            {
                ChangeTier(ref fighter, BattlefieldTier.TierB);
            }
            else if (_tierCCount < _tierCCapacity)
            {
                ChangeTier(ref fighter, BattlefieldTier.TierC);
            }
            else
            {
                _demotionTime[index] = 0.0f;
            }

            if (fighter.Tier != previous)
            {
                _demotionCount++;
            }
        }
    }

    private void TickTierB(int index, ref CrowdFighter fighter, float deltaSeconds, float distance)
    {
        UpdateTierB(ref fighter, deltaSeconds, index, distance);
        distance = Vector3.Distance(fighter.Position, FocusPosition);
        if (_useSiegeBands && distance > ReserveDistance)
        {
            _promotionTime[index] = 0.0f;
            _demotionTime[index] += deltaSeconds;
            if (_demotionTime[index] >= DemoteHoldSeconds && _tierCCount < _tierCCapacity)
            {
                ChangeTier(ref fighter, BattlefieldTier.TierC);
            }
            else if (_tierCCount >= _tierCCapacity)
            {
                _demotionTime[index] = 0.0f;
            }

            return;
        }

        _demotionTime[index] = 0.0f;
        if (distance > _promoteDistance || _tierACountAtTickStart >= _tierACapacity
            || _tierACount >= _tierACapacity)
        {
            _promotionTime[index] = 0.0f;
            return;
        }

        _promotionTime[index] += deltaSeconds;
        if (_promotionTime[index] >= PromoteHoldSeconds)
        {
            ChangeTier(ref fighter, BattlefieldTier.TierA);
            _promotionCount++;
        }
    }

    private void TickTierC(int index, ref CrowdFighter fighter, float deltaSeconds, float distance)
    {
        UpdateTierC(ref fighter, deltaSeconds, distance);
        distance = Vector3.Distance(fighter.Position, FocusPosition);
        if (distance > _despawnDistance)
        {
            SetActive(ref fighter, false);
            return;
        }

        if (!_useSiegeBands)
        {
            if (distance < ReserveDistance && _tierBCount < _tierBCapacity)
            {
                ChangeTier(ref fighter, BattlefieldTier.TierB);
            }

            return;
        }

        if (distance >= ReserveDistance)
        {
            _promotionTime[index] = 0.0f;
            return;
        }

        _promotionTime[index] += deltaSeconds;
        if (_promotionTime[index] >= PromoteHoldSeconds && _tierBCount < _tierBCapacity)
        {
            ChangeTier(ref fighter, BattlefieldTier.TierB);
        }
        else if (_tierBCount >= _tierBCapacity)
        {
            _promotionTime[index] = 0.0f;
        }
    }

    /// <summary>Requests a pooled coordinated arrow visual.</summary>
    /// <param name="source">Arrow origin.</param>
    /// <param name="destination">Arrow target.</param>
    /// <returns>True when a preallocated arrow slot was available.</returns>
    public bool TryFireArrow(Vector3 source, Vector3 destination)
    {
        ValidateVector(source, nameof(source));
        ValidateVector(destination, nameof(destination));
        for (int index = 0; index < _arrows.Length; index++)
        {
            if (_arrows[index].Active)
            {
                continue;
            }

            _arrows[index] = new CrowdArrowVisual(index, source, destination, 0.0f, true);
            return true;
        }

        return false;
    }

    /// <summary>Returns an active fighter to the fixed reserve pool.</summary>
    /// <param name="fighterId">Stable pooled fighter identifier.</param>
    /// <returns>True when an active fighter was despawned.</returns>
    public bool Despawn(int fighterId)
    {
        ValidateId(fighterId);
        CrowdFighter fighter = _fighters[fighterId];
        if (!fighter.IsActive)
        {
            return false;
        }

        SetActive(ref fighter, false);
        _fighters[fighterId] = fighter;
        Recount();
        RebuildVisuals();
        return true;
    }

    /// <summary>Activates an inactive pooled slot as a far-vista Tier C fighter.</summary>
    /// <param name="fighterId">Inactive pooled fighter identifier.</param>
    /// <param name="position">Respawn position in world metres.</param>
    /// <returns>True when a reserve slot was activated within Tier C capacity.</returns>
    public bool Reserve(int fighterId, Vector3 position)
    {
        ValidateId(fighterId);
        ValidateVector(position, nameof(position));
        CrowdFighter fighter = _fighters[fighterId];
        if (fighter.IsActive || _tierCCount >= _tierCCapacity)
        {
            return false;
        }

        SetActive(ref fighter, true);
        fighter = fighter with
        {
            Position = position,
            Heading = HeadingFor(fighterId),
        };
        _fighters[fighterId] = fighter;
        Recount();
        RebuildVisuals();
        return true;
    }

    private void ActivateInitial(int index, BattlefieldTier tier)
    {
        CrowdFighter fighter = _fighters[index];
        fighter = fighter with
        {
            Tier = tier,
            ClipPhase = tier == BattlefieldTier.TierA ? CrowdClipPhase.Combat : CrowdClipPhase.Idle,
            IsActive = true,
        };
        _fighters[index] = fighter;
        if (tier == BattlefieldTier.TierA)
        {
            _tierACount++;
        }
        else
        {
            _tierBCount++;
        }
    }

    private void UpdateTierA(ref CrowdFighter fighter, float deltaSeconds)
    {
        Vector3 toFocus = FocusPosition - fighter.Position;
        float distance = toFocus.Length();
        Vector3 direction = distance > 0.0001f ? toFocus / distance : -Vector3.UnitZ;
        fighter.Velocity = direction * MathF.Min(2.0f, distance * 0.1f);
        fighter.Position += fighter.Velocity * deltaSeconds;
        fighter.Heading = direction;
        fighter.ClipPhase = CrowdClipPhase.Combat;
        fighter.ClipFrame = AdvanceClip(fighter.Id, fighter.ClipFrame, deltaSeconds, 18);
    }

    private void UpdateTierB(
        ref CrowdFighter fighter,
        float deltaSeconds,
        int index,
        float distance
    )
    {
        Vector3 direction;
        if (distance < 14.0f)
        {
            Vector3 toFocus = FocusPosition - fighter.Position;
            direction = toFocus.LengthSquared() > 0.000001f
                ? Vector3.Normalize(toFocus)
                : -Vector3.UnitZ;
            fighter.ClipPhase = CrowdClipPhase.Combat;
            fighter.Velocity = direction * 0.8f;
            _laneTime[index] = 0.0f;
        }
        else
        {
            _laneTime[index] += deltaSeconds;
            if (_laneTime[index] >= LaneBlendSeconds)
            {
                _laneTime[index] = 0.0f;
                fighter.Lane = (fighter.Lane + 1) % LaneCount;
            }

            direction = LaneDirection(fighter.Lane);
            fighter.ClipPhase = CrowdClipPhase.LaneTransition;
            fighter.Velocity = direction * 0.65f;
        }

        fighter.Position += fighter.Velocity * deltaSeconds;
        fighter.Heading = direction;
        int frameCount = fighter.ClipPhase == CrowdClipPhase.Combat ? 24 : 12;
        fighter.ClipFrame = AdvanceClip(index, fighter.ClipFrame, deltaSeconds, frameCount);
    }

    private void UpdateTierC(ref CrowdFighter fighter, float deltaSeconds, float distance)
    {
        Vector3 direction = LaneDirection(fighter.Lane);
        fighter.Position += direction * (0.25f * deltaSeconds);
        fighter.Heading = direction;
        fighter.Velocity = direction * 0.25f;
        fighter.ClipPhase = distance > ReserveDistance ? CrowdClipPhase.Reserve : CrowdClipPhase.Idle;
        fighter.ClipFrame = fighter.ClipPhase == CrowdClipPhase.Reserve
            ? 0
            : AdvanceClip(fighter.Id, fighter.ClipFrame, deltaSeconds, 8);
    }

    private int AdvanceClip(int index, int frame, float deltaSeconds, int frameCount)
    {
        double total = _clipTime[index] + ((double)deltaSeconds * 24.0);
        double whole = Math.Floor(total);
        int advance = (int)(whole % frameCount);
        _clipTime[index] = (float)(total - whole);
        return (frame + advance) % frameCount;
    }

    private void ChangeTier(ref CrowdFighter fighter, BattlefieldTier tier)
    {
        if (!fighter.IsActive || fighter.Tier == tier)
        {
            return;
        }

        DecrementTier(fighter.Tier);
        fighter = fighter with
        {
            Tier = tier,
            ClipPhase = tier == BattlefieldTier.TierA
                ? CrowdClipPhase.Combat
                : tier == BattlefieldTier.TierB ? CrowdClipPhase.Idle : CrowdClipPhase.Reserve,
            ClipFrame = 0,
        };
        IncrementTier(tier);
        _promotionTime[fighter.Id] = 0.0f;
        _demotionTime[fighter.Id] = 0.0f;
        _clipTime[fighter.Id] = 0.0f;
    }

    private void SetActive(ref CrowdFighter fighter, bool active)
    {
        if (fighter.IsActive == active)
        {
            return;
        }

        if (active)
        {
            fighter = fighter with
            {
                Tier = BattlefieldTier.TierC,
                Velocity = Vector3.Zero,
                ClipPhase = CrowdClipPhase.Idle,
                ClipFrame = 0,
                IsActive = true,
            };
            _tierCCount++;
        }
        else
        {
            DecrementTier(fighter.Tier);
            fighter = fighter with
            {
                Tier = BattlefieldTier.TierC,
                Velocity = Vector3.Zero,
                ClipPhase = CrowdClipPhase.Reserve,
                ClipFrame = 0,
                IsActive = false,
            };
        }

        _promotionTime[fighter.Id] = 0.0f;
        _demotionTime[fighter.Id] = 0.0f;
        _clipTime[fighter.Id] = 0.0f;
        _laneTime[fighter.Id] = 0.0f;
    }

    private void UpdateArrows(float deltaSeconds)
    {
        for (int index = 0; index < _arrows.Length; index++)
        {
            CrowdArrowVisual arrow = _arrows[index];
            if (!arrow.Active)
            {
                continue;
            }

            float progress = arrow.Progress + (deltaSeconds / ArrowFlightSeconds);
            if (progress >= 1.0f)
            {
                _arrows[index] = arrow with { Active = false, Progress = 1.0f };
            }
            else
            {
                _arrows[index] = arrow with { Progress = progress };
            }
        }
    }

    private void RebuildVisuals()
    {
        _bannerCount = 0;
        for (int index = 0; index < _fighters.Length && _bannerCount < _banners.Length; index++)
        {
            CrowdFighter fighter = _fighters[index];
            if (!fighter.IsActive || fighter.Id % 12 != 0)
            {
                continue;
            }

            _banners[_bannerCount++] = new CrowdBannerVisual(
                fighter.Id,
                fighter.Position + new Vector3(0.0f, 2.2f, 0.0f),
                0.35f + ((fighter.Id % 7) * 0.1f),
                Saffron()
            );
        }
    }

    private int TierCount(BattlefieldTier tier) => tier switch
    {
        BattlefieldTier.TierA => _tierACount,
        BattlefieldTier.TierB => _tierBCount,
        BattlefieldTier.TierC => _tierCCount,
        _ => throw new ArgumentOutOfRangeException(nameof(tier)),
    };

    private int TierCapacity(BattlefieldTier tier) => tier switch
    {
        BattlefieldTier.TierA => _tierACapacity,
        BattlefieldTier.TierB => _tierBCapacity,
        BattlefieldTier.TierC => _tierCCapacity,
        _ => throw new ArgumentOutOfRangeException(nameof(tier)),
    };

    private void Recount()
    {
        _tierACount = 0;
        _tierBCount = 0;
        _tierCCount = 0;
        _reserveCount = 0;
        for (int index = 0; index < _fighters.Length; index++)
        {
            CrowdFighter fighter = _fighters[index];
            if (!fighter.IsActive)
            {
                _reserveCount++;
                continue;
            }

            switch (fighter.Tier)
            {
                case BattlefieldTier.TierA:
                    _tierACount++;
                    break;
                case BattlefieldTier.TierB:
                    _tierBCount++;
                    break;
                case BattlefieldTier.TierC:
                    _tierCCount++;
                    break;
            }
        }
    }

    private void DecrementTier(BattlefieldTier tier)
    {
        switch (tier)
        {
            case BattlefieldTier.TierA:
                _tierACount--;
                break;
            case BattlefieldTier.TierB:
                _tierBCount--;
                break;
            case BattlefieldTier.TierC:
                _tierCCount--;
                break;
        }
    }

    private void IncrementTier(BattlefieldTier tier)
    {
        switch (tier)
        {
            case BattlefieldTier.TierA:
                _tierACount++;
                break;
            case BattlefieldTier.TierB:
                _tierBCount++;
                break;
            case BattlefieldTier.TierC:
                _tierCCount++;
                break;
        }
    }

    private static Vector3 InitialPosition(int index, int initialActiveCount, int initialTierACount)
    {
        int lane = index % LaneCount;
        int rank = index / LaneCount;
        float angle = lane * (MathF.PI * 2.0f / LaneCount);
        float radius;
        if (index >= initialActiveCount)
        {
            radius = 65.0f + ((rank % 8) * 5.0f);
        }
        else if (index < initialTierACount)
        {
            radius = 5.0f + (rank * 1.5f);
        }
        else
        {
            int tierBRank = (index - initialTierACount) / LaneCount;
            radius = 20.0f + ((tierBRank % 12) * 2.5f);
        }

        return new Vector3(MathF.Cos(angle) * radius, 0.0f, MathF.Sin(angle) * radius);
    }

    private static Vector3 LaneDirection(int lane)
    {
        float angle = lane * (MathF.PI * 2.0f / LaneCount);
        return new Vector3(MathF.Cos(angle), 0.0f, MathF.Sin(angle));
    }

    private static Vector3 HeadingFor(int index) => LaneDirection(index % LaneCount);

    private static Vector4 Saffron() => new(0.85f, 0.32f, 0.04f, 1.0f);

    private static void ValidateConfiguration(CrowdConfiguration config)
    {
        if (config.TierACapacity < 0 || config.TierACapacity > TierALimit)
        {
            throw new ArgumentOutOfRangeException(nameof(config), "Tier A is capped at twenty fighters.");
        }

        if (config.TierBCapacity < TierBMinimum)
        {
            throw new ArgumentOutOfRangeException(nameof(config), "Tier B must hold at least 100 fighters.");
        }

        if (config.TierCCapacity < 0 || config.InitialTierACount < 0
            || config.InitialTierBCount < 0 || config.InitialTierACount > config.TierACapacity
            || config.InitialTierBCount > config.TierBCapacity)
        {
            throw new ArgumentOutOfRangeException(nameof(config));
        }
    }

    private void ValidateId(int fighterId)
    {
        if ((uint)fighterId >= (uint)_fighters.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(fighterId));
        }
    }

    private static void ValidateVector(Vector3 value, string name)
    {
        if (!IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
}
