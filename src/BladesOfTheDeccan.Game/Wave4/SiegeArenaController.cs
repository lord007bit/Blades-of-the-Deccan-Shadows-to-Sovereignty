namespace BladesOfTheDeccan.Game.Wave4;

using System;
using BladesOfTheDeccan.Core.Audio;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Crowd;
using BladesOfTheDeccan.Core.Input;
using BladesOfTheDeccan.Core.Squad;
using BladesOfTheDeccan.Core.Stealth;
using BladesOfTheDeccan.Game.Combat;
using BladesOfTheDeccan.Game.Rendering;
using BladesOfTheDeccan.Game.UI;
using Godot;
using NumericsVector3 = System.Numerics.Vector3;

/// <summary>Playable fixed-capacity Wave 4B siege arena built on the Wave 2 combat handoff.</summary>
public partial class SiegeArenaController : SparringCourtyardController
{
    private const int SquadUnitCount = 4;
    private const int GuardCount = 3;
    private const int SmallPreset = 120;
    private const int LargePreset = 180;

    private readonly AcousticBus _acoustics = new(rainAmbientNoise: 0.35f);
    private readonly LightRegistry _lights = new();
    private readonly GuardPerceptionAgent[] _guards = new GuardPerceptionAgent[GuardCount];
    private readonly GuardPerceptionSystem _perception;
    private readonly GuardPerceptionInput[] _perceptionInputs = new GuardPerceptionInput[GuardCount];
    private readonly MavlaUnitFrame[] _unitFrames = new MavlaUnitFrame[SquadUnitCount];
    private readonly NumericsVector3[] _tierAPositions = new NumericsVector3[SiegeCombatPool.Capacity];
    private readonly bool[] _tierAActive = new bool[SiegeCombatPool.Capacity];
    private SiegeCombatPool? _tierACombat;
    private ConcentricCrowdEngine? _crowd;
    private MavlaSquadStateMachine? _squad;
    private SiegeArenaSceneBuilder? _sceneBuilder;
    private SiegeHud? _hud;
    private F3TelemetryOverlay? _telemetry;
    private GraphicsPresetController? _graphics;
    private CombatInputController? _combatInput;
    private int _preset = SmallPreset;
    private int _lastSalvoCount;
    private float _footstepRemaining;
    private bool _initialized;
    private bool _disposed;

    /// <summary>Creates the fixed guard group used by the Wave 3 perception adapter.</summary>
    public SiegeArenaController()
    {
        for (int index = 0; index < GuardCount; index++)
        {
            _guards[index] = new GuardPerceptionAgent(
                index,
                new NumericsVector3((index - 1) * 8.0f, 0.0f, -18.0f),
                -NumericsVector3.UnitZ,
                sightRange: 24.0f
            );
        }

        _perception = new GuardPerceptionSystem(_guards);
    }

    /// <summary>Gets the shared fixed-capacity crowd simulation.</summary>
    public ConcentricCrowdEngine? Crowd => _crowd;

    /// <summary>Gets the four-unit Mavla tactical state machine.</summary>
    public MavlaSquadStateMachine? Squad => _squad;

    /// <summary>Gets the current crowd value snapshot, or a default before scene initialization.</summary>
    public CrowdSnapshot CrowdSnapshot => _crowd?.Snapshot ?? default;

    /// <summary>Gets the active stress preset size.</summary>
    public int Preset => _preset;

    /// <summary>Gets whether tier range rings and labels are visible.</summary>
    public bool TierDebugVisible => _sceneBuilder?.TierDebugRoot.Visible == true;

    /// <summary>Gets the latest F3 telemetry text for release smoke tests.</summary>
    public string TelemetryText => _telemetry?.TelemetryText ?? string.Empty;

    /// <summary>Gets managed bytes allocated by the latest arena physics callback.</summary>
    public long LastPhysicsAllocatedBytes { get; private set; }

    public override void _Ready()
    {
        Root = this;
        base._Ready();
        _combatInput = GetNode<CombatInputController>("CombatInputController");
        _crowd = new ConcentricCrowdEngine(new CrowdConfiguration(20, 100, 100, 20, 60, UseSiegeBands: true));
        _tierACombat = new SiegeCombatPool(AttackTokens);
        _squad = new MavlaSquadStateMachine(
            SquadUnitCount,
            _lights,
            _acoustics,
            AttackTokens,
            perception: _perception
        );
        _lights.SetDirectional(LightSourceKind.Moon, new NumericsVector3(-0.4f, 0.8f, -0.3f), 0.35f);
        _sceneBuilder = new SiegeArenaSceneBuilder(this);
        _sceneBuilder.Build(_crowd);
        BuildUi();
        SetEncounterMode(3);
        SetUiVisible(false);
        _initialized = true;
        ResetSiege(SmallPreset);
    }

    public override void _PhysicsProcess(double delta)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        try
        {
            PhysicsTick(delta);
        }
        finally
        {
            LastPhysicsAllocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }

    private void PhysicsTick(double delta)
    {
        long tickStart = GC.GetAllocatedBytesForCurrentThread();
        bool weaponNext = _combatInput?.CurrentState.WeaponNextPressed == true;
        bool guardNext = _combatInput?.CurrentState.StreamlinedGuardPressed == true;
        long baseStart = GC.GetAllocatedBytesForCurrentThread();
        base._PhysicsProcess(delta);
        long baseAllocated = GC.GetAllocatedBytesForCurrentThread() - baseStart;
        if (weaponNext)
        {
            _tierACombat?.SetWeaponLoadout(WeaponIndex);
        }

        if (guardNext)
        {
            _tierACombat?.SetStreamlinedGuard(PlayerSnapshot.StreamlinedGuard);
        }

        if (!_initialized || _disposed || _crowd is null || _squad is null || _sceneBuilder is null)
        {
            return;
        }

        HandleSiegeInput();
        float step = (float)delta;
        NumericsVector3 focus = Player is null
            ? NumericsVector3.Zero
            : ToNumerics(Player.GlobalPosition);
        _crowd.Tick(step, focus);
        UpdateTierACombat(step);
        UpdateSquad(step, focus);
        UpdatePerception(step, focus);
        _sceneBuilder.UpdateBanners(_crowd.Banners);
        _sceneBuilder.UpdateArrows(_crowd.Arrows);
        foreach (VatCrowdMultiMesh3D renderer in _sceneBuilder.Renderers)
        {
            renderer.SetFocusPosition(ToGodot(focus));
            renderer.RenderFrame();
        }

        UpdateTelemetry();
        long tickAllocated = GC.GetAllocatedBytesForCurrentThread() - tickStart;
        if (tickAllocated > 0)
        {
            Console.Error.WriteLine($"::error::Arena physics sections base={baseAllocated} total={tickAllocated}");
        }
    }

    public override void _ExitTree()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _initialized = false;
        DrainWorkers();
        _acoustics.Clear();
        _lights.Clear();
        _squad?.Reset();
        _sceneBuilder?.Dispose();
        _sceneBuilder = null;
        base._ExitTree();
    }

    /// <summary>Resets combat, squad, crowd, arrows, tokens, and stress presentation without node allocation.</summary>
    /// <param name="fighterCount">Requested active count, clamped to the 120–180 fixed presets.</param>
    public void ResetSiege(int fighterCount)
    {
        if (_crowd is null || _squad is null)
        {
            return;
        }

        _preset = Math.Clamp(fighterCount, SmallPreset, LargePreset);
        DrainWorkers();
        ResetEncounter();
        _crowd.Reset();
        _tierACombat?.Reset();
        _squad.Reset();
        _acoustics.Clear();
        _lastSalvoCount = 0;
        _footstepRemaining = 0.0f;
        ConfigurePreset(_preset);
        IssueOrder(MavlaCommand.HoldChokepoint);
        RefreshPresentation();
    }

    /// <summary>Selects the 120-active-fighter stress preset.</summary>
    public void SetPreset120() => ResetSiege(SmallPreset);

    /// <summary>Selects the 180-active-fighter stress preset (the fixed upper bound).</summary>
    public void SetPreset180() => ResetSiege(LargePreset);

    /// <summary>Toggles the 120 and 180 fighter presets.</summary>
    public void ToggleFighterPreset() => ResetSiege(_preset == SmallPreset ? LargePreset : SmallPreset);

    /// <summary>Toggles concentric range-ring and tier-label debug overlays.</summary>
    public void ToggleTierDebug()
    {
        if (_sceneBuilder is not null)
        {
            _sceneBuilder.SetTierDebugVisible(!_sceneBuilder.TierDebugRoot.Visible);
        }
    }

    /// <summary>Cycles the four data-driven weapon loadouts used by player and enemy duelists.</summary>
    public void SelectNextWeapon()
    {
        int next = (WeaponIndex + 1) % 4;
        SelectWeapon(next);
        _tierACombat?.SetWeaponLoadout(next);
    }

    /// <summary>Toggles the existing Streamlined Guard accessibility mode.</summary>
    public void ToggleGuard()
    {
        ToggleStreamlinedGuard();
        _tierACombat?.SetStreamlinedGuard(PlayerSnapshot.StreamlinedGuard);
    }

    /// <summary>Applies one of the retained Low–Ultra graphics presets.</summary>
    public void SetGraphicsQuality(GraphicsQuality quality) => _graphics?.SetQuality(quality);

    private void BuildUi()
    {
        _hud = new SiegeHud { Name = "SiegeHud" };
        _hud.ResetRequested = () => ResetSiege(_preset);
        _hud.Preset120Requested = SetPreset120;
        _hud.Preset180Requested = SetPreset180;
        _hud.TierDebugRequested = ToggleTierDebug;
        _hud.WeaponRequested = SelectNextWeapon;
        _hud.GuardRequested = ToggleGuard;
        AddChild(_hud);
        _telemetry = new F3TelemetryOverlay { Name = "F3TelemetryOverlay" };
        AddChild(_telemetry);
        _graphics = new GraphicsPresetController { Name = "GraphicsPresetController" };
        AddChild(_graphics);
    }

    private void HandleSiegeInput()
    {
        if (_combatInput is null)
        {
            return;
        }

        CombatInputState input = _combatInput.CurrentState;
        if (input.ResetSiegePressed)
        {
            ResetSiege(_preset);
        }
        else if (input.ToggleFighterPresetPressed)
        {
            ToggleFighterPreset();
        }
        else if (input.ToggleTierDebugPressed)
        {
            ToggleTierDebug();
        }
        else if (input.SquadHoldChokepointPressed)
        {
            IssueOrder(MavlaCommand.HoldChokepoint);
        }
        else if (input.SquadFlankAmbushPressed)
        {
            IssueOrder(MavlaCommand.FlankAmbush);
        }
        else if (input.SquadVolleyPressed)
        {
            IssueOrder(MavlaCommand.Volley);
        }
        else if (input.SquadShadowStealthPressed)
        {
            IssueOrder(MavlaCommand.ShadowStealth);
        }
    }

    private void IssueOrder(MavlaCommand command)
    {
        if (_squad is null)
        {
            return;
        }

        NumericsVector3 anchor = Player is null ? NumericsVector3.Zero : ToNumerics(Player.GlobalPosition);
        NumericsVector3 target = anchor + new NumericsVector3(0.0f, 0.0f, -24.0f);
        _squad.IssueOrder(command, anchor, -NumericsVector3.UnitZ, target);
        _lastSalvoCount = _squad.SalvoCount;
    }

    private void UpdateSquad(float delta, NumericsVector3 focus)
    {
        if (_crowd is null || _squad is null)
        {
            return;
        }

        for (int index = 0; index < SquadUnitCount; index++)
        {
            CrowdFighter fighter = _crowd.GetFighter(index);
            _unitFrames[index] = new MavlaUnitFrame(fighter.Position, NumericsVector3.UnitY, false);
        }

        _squad.Tick(delta, _unitFrames);
        if (_squad.SalvoCount > _lastSalvoCount)
        {
            int due = Math.Min(8, _squad.SalvoCount - _lastSalvoCount);
            for (int index = 0; index < due; index++)
            {
                MavlaFormationAnchor anchor = _squad.Anchors[index % SquadUnitCount];
                _crowd.TryFireArrow(anchor.Position, _squad.TargetZone);
            }

            _lastSalvoCount = _squad.SalvoCount;
        }

        _footstepRemaining -= delta;
        if (_footstepRemaining <= 0.0f)
        {
            _footstepRemaining = 0.5f;
            _acoustics.Publish(AcousticEvent.Footstep(2000, focus, 0.25f));
        }
    }

    private void UpdatePerception(float delta, NumericsVector3 focus)
    {
        float exposure = _squad?.Command == MavlaCommand.ShadowStealth ? 0.05f : 0.80f;
        for (int index = 0; index < GuardCount; index++)
        {
            _perceptionInputs[index] = new GuardPerceptionInput(index, focus, exposure, delta, true);
        }

        _squad?.UpdatePerception(_perceptionInputs);
    }

    private void ConfigurePreset(int fighterCount)
    {
        if (_crowd is null)
        {
            return;
        }

        // The custom configuration starts with 20 A and 60 B. Activate pooled C slots
        // to reach exactly 120 or 180 active fighters while keeping B in the 40–80 band.
        int initialActive = 80;
        int activateCount = fighterCount - initialActive;
        for (int index = 0; index < activateCount; index++)
        {
            int fighterId = 80 + index;
            NumericsVector3 position = BattalionPosition(fighterId);
            if (!_crowd.Activate(fighterId, BattlefieldTier.TierC, position))
            {
                throw new InvalidOperationException($"Unable to activate siege fighter {fighterId}.");
            }
        }
    }

    private static NumericsVector3 BattalionPosition(int fighterId)
    {
        float angle = fighterId * 2.399963f;
        float radius = 65.0f + ((fighterId % 8) * 7.0f);
        return new NumericsVector3(MathF.Cos(angle) * radius, 0.0f, MathF.Sin(angle) * radius);
    }

    private void UpdateTierACombat(float delta)
    {
        if (_crowd is null || _tierACombat is null)
        {
            return;
        }

        for (int index = 0; index < SiegeCombatPool.Capacity; index++)
        {
            CrowdFighter fighter = _crowd.GetFighter(index);
            _tierAPositions[index] = fighter.Position;
            _tierAActive[index] = fighter.IsActive && fighter.Tier == BattlefieldTier.TierA;
        }

        _tierACombat.Update(delta, _tierAPositions, _tierAActive);
        for (int index = 0; index < SiegeCombatPool.Capacity; index++)
        {
            if (!_tierAActive[index])
            {
                continue;
            }

            CrowdFighter fighter = _crowd.GetFighter(index);
            _crowd.SetFighterPose(index, _tierACombat.GetPosition(index), fighter.Velocity, fighter.Heading);
        }
    }

    private void DrainWorkers()
    {
        if (_sceneBuilder is null)
        {
            return;
        }

        foreach (VatCrowdMultiMesh3D renderer in _sceneBuilder.Renderers)
        {
            renderer.DrainWorker();
        }
    }

    private void RefreshPresentation()
    {
        if (_sceneBuilder is null || _crowd is null)
        {
            return;
        }

        _sceneBuilder.UpdateBanners(_crowd.Banners);
        _sceneBuilder.UpdateArrows(_crowd.Arrows);
        foreach (VatCrowdMultiMesh3D renderer in _sceneBuilder.Renderers)
        {
            renderer.RenderFrame();
        }

        UpdateTelemetry();
    }

    private void UpdateTelemetry()
    {
        if (_telemetry is null || _crowd is null || _squad is null)
        {
            return;
        }

        CrowdSnapshot snapshot = _crowd.Snapshot;
        _telemetry.TierACount = snapshot.TierACount;
        _telemetry.TierBCount = snapshot.TierBCount;
        _telemetry.TierCCount = snapshot.TierCCount;
        _telemetry.TierAPromotionCount = snapshot.TierAPromotions;
        _telemetry.TierADemotionCount = snapshot.TierADemotions;
        _hud?.UpdateState(snapshot, _squad.Snapshot, PlayerSnapshot, WeaponIndex, ActiveTokenCount);
    }

    private static NumericsVector3 ToNumerics(Vector3 value) => new(value.X, value.Y, value.Z);

    private static Vector3 ToGodot(NumericsVector3 value) => new(value.X, value.Y, value.Z);
}
