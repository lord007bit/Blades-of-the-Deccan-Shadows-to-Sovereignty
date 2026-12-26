namespace BladesOfTheDeccan.Game.Rendering;

using System;
using BladesOfTheDeccan.Core.Crowd;
using Godot;
using NumericsVector3 = System.Numerics.Vector3;
using NumericsVector4 = System.Numerics.Vector4;

/// <summary>
/// Preallocated GPU-instanced VAT crowd presentation. Worker tasks perform only
/// pure array/math work; all Godot objects and buffer uploads stay on the main thread.
/// </summary>
public partial class VatCrowdMultiMesh3D : MultiMeshInstance3D
{
    private const int DefaultPoolCapacity = 180;
    private const int MaxPoolCapacity = 256;
    private const int FloatsPerInstance = 20;
    private const int TransformFloats = 12;
    private const int TintOffset = TransformFloats;
    private const int CustomDataOffset = TransformFloats + 4;

    private int _poolCapacity = DefaultPoolCapacity;
    private CrowdFighter[] _workerFighters = Array.Empty<CrowdFighter>();
    private int[] _renderIds = Array.Empty<int>();
    private int[] _renderSlots = Array.Empty<int>();
    private int[] _tierBIds = Array.Empty<int>();
    private float[] _workerBuffer = Array.Empty<float>();
    private float[] _renderBuffer = Array.Empty<float>();

    private ConcentricCrowdEngine? _engine;
    private MultiMesh? _multiMesh;
    private Mesh? _mesh;
    private ShaderMaterial? _material;
    private Callable _workerCallable;
    private NumericsVector3 _focusPosition = NumericsVector3.Zero;
    private long _taskId = -1;
    private int _activeCount;
    private int _tierBCount;
    private int _visibleCount;
    private bool _ownsMesh;
    private bool _ownsMaterial;
    private bool _disposed;

    /// <summary>Optional VAT-ready mesh supplied by the scene or asset adapter.</summary>
    [Export]
    public Mesh? SourceMesh { get; set; }

    /// <summary>Optional VAT shader supplied by the scene or asset adapter.</summary>
    [Export]
    public Shader? VatShader { get; set; }

    /// <summary>Optional VAT atlas texture; the shader can also use its default sampler.</summary>
    [Export]
    public Texture2D? VatTexture { get; set; }

    /// <summary>Gets or sets the archetype filter; negative values include every archetype.</summary>
    public int Archetype { get; set; } = -1;

    /// <summary>Gets or sets the battlefield-tier bitmask; seven includes all three tiers.</summary>
    public int TierMask { get; set; } = 7;

    /// <summary>Gets or sets whether this instance ticks its owned or shared Core engine.</summary>
    public bool SimulationEnabled { get; set; } = true;

    /// <summary>Gets or sets whether this instance disposes a caller-supplied source mesh.</summary>
    public bool OwnSourceMesh { get; set; }

    /// <summary>Gets or sets the fixed pool size before the node enters the scene tree.</summary>
    [Export]
    public int PoolSize { get; set; } = DefaultPoolCapacity;

    /// <summary>Gets the fixed pooled capacity; it never grows during combat.</summary>
    public int Capacity => _poolCapacity;

    /// <summary>Gets the fixed managed bulk-buffer capacity in floats.</summary>
    public int BufferCapacity => _renderBuffer.Length;

    /// <summary>Gets the number of instances submitted for drawing.</summary>
    public int VisibleFighterCount => _visibleCount;

    /// <summary>Gets whether a Tier B worker group is still running.</summary>
    public bool IsWorkerBusy => _taskId >= 0;

    /// <summary>Gets managed bytes allocated by the latest physics callback on this thread.</summary>
    public long LastPhysicsAllocatedBytes { get; private set; }

    /// <summary>Gets the current Core crowd snapshot for diagnostics and tests.</summary>
    public CrowdSnapshot CrowdSnapshot => _engine?.Snapshot ?? default;

    /// <summary>Sets the world-space focus used by concentric tier decisions.</summary>
    /// <param name="position">Focus position in world metres.</param>
    public void SetFocusPosition(Vector3 position)
    {
        _focusPosition = new NumericsVector3(position.X, position.Y, position.Z);
    }

    /// <summary>Replaces the shared Core engine without replacing any Godot nodes.</summary>
    /// <param name="engine">New fixed-capacity crowd engine.</param>
    public void SetEngine(ConcentricCrowdEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        DrainWorker();
        _engine = engine;
        if (_multiMesh is not null && GodotObject.IsInstanceValid(_multiMesh))
        {
            CaptureState();
            WriteAllInstances(_renderBuffer);
            CommitBuffer();
        }
    }

    /// <summary>Assigns the VAT atlas on the main thread.</summary>
    /// <param name="texture">VAT atlas texture, or null to clear the parameter.</param>
    public void SetVatTexture(Texture2D? texture)
    {
        VatTexture = texture;
        if (_material is not null && GodotObject.IsInstanceValid(_material))
        {
            if (texture is null)
            {
                _material.SetShaderParameter("vat_texture", default(Variant));
            }
            else
            {
                _material.SetShaderParameter("vat_texture", texture);
            }
        }
    }

    /// <inheritdoc/>
    public override void _Ready()
    {
        if (PoolSize < 1 || PoolSize > MaxPoolCapacity)
        {
            throw new InvalidOperationException("VAT pool size must be between 1 and 256.");
        }

        _poolCapacity = PoolSize;
        AllocateBuffers();
        _engine ??= new ConcentricCrowdEngine();
        _workerCallable = Callable.From<int>(ProcessTierBInstance);
        _mesh = SourceMesh ?? new BoxMesh { Size = new Vector3(0.45f, 1.70f, 0.35f) };
        _ownsMesh = SourceMesh is null || OwnSourceMesh;
        Shader? shader = VatShader ?? GD.Load<Shader>("res://shaders/vat_crowd.gdshader");
        _material = new ShaderMaterial { Shader = shader };
        _ownsMaterial = true;
        Texture2D? initialTexture = VatTexture;
        if (initialTexture is not null)
        {
            _material.SetShaderParameter("vat_texture", initialTexture);
        }

        _multiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = true,
            Mesh = _mesh,
            InstanceCount = _poolCapacity,
            VisibleInstanceCount = 0,
            CustomAabb = new Aabb(
                new Vector3(-200.0f, -20.0f, -200.0f),
                new Vector3(400.0f, 120.0f, 400.0f)
            ),
        };
        Multimesh = _multiMesh;
        MaterialOverride = _material;
        CaptureState();
        WriteAllInstances(_renderBuffer);
        CommitBuffer();
    }

    /// <inheritdoc/>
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

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        _disposed = true;
        DrainWorker();

        if (GodotObject.IsInstanceValid(this))
        {
            MaterialOverride = null!;
            Multimesh = null!;
        }

        DisposeIfValid(_multiMesh);
        if (_ownsMaterial)
        {
            DisposeIfValid(_material);
        }

        if (_ownsMesh)
        {
            DisposeIfValid(_mesh);
        }

        _multiMesh = null;
        _material = null;
        _mesh = null;
        _engine = null;
        Array.Clear(_workerFighters);
        Array.Clear(_renderIds);
        Array.Clear(_renderSlots);
        Array.Clear(_tierBIds);
        Array.Clear(_workerBuffer);
        Array.Clear(_renderBuffer);
    }

    private void PhysicsTick(double delta)
    {
        if (_disposed || _engine is null || !GodotObject.IsInstanceValid(_multiMesh))
        {
            return;
        }

        if (SimulationEnabled)
        {
            _engine.Tick((float)delta, _focusPosition);
        }

        RenderFrame();
    }

    /// <summary>Captures shared state and submits one fixed VAT buffer batch.</summary>
    public void RenderFrame()
    {
        if (_disposed || _engine is null || !GodotObject.IsInstanceValid(_multiMesh))
        {
            return;
        }

        if (_taskId >= 0)
        {
            if (!WorkerThreadPool.IsGroupTaskCompleted(_taskId))
            {
                return;
            }

            WorkerThreadPool.WaitForGroupTaskCompletion(_taskId);
            _taskId = -1;
            CompleteWorkerBatch();
        }

        CaptureState();
        if (_tierBCount > 0)
        {
            _taskId = WorkerThreadPool.AddGroupTask(
                _workerCallable,
                _tierBCount,
                1,
                false,
                "VatCrowd Tier B"
            );
            if (_taskId >= 0)
            {
                return;
            }
        }

        // A zero-tier-B crowd, or a rejected worker task, uses the same fixed buffer.
        WriteAllInstances(_renderBuffer);
        CommitBuffer();
    }

    /// <summary>Waits for the current render worker without allocating scene nodes.</summary>
    public void DrainWorker()
    {
        if (_taskId < 0)
        {
            return;
        }

        WorkerThreadPool.WaitForGroupTaskCompletion(_taskId);
        _taskId = -1;
        if (!_disposed && _multiMesh is not null && GodotObject.IsInstanceValid(_multiMesh))
        {
            CompleteWorkerBatch();
        }
    }

    private void AllocateBuffers()
    {
        _workerFighters = new CrowdFighter[_poolCapacity];
        _renderIds = new int[_poolCapacity];
        _renderSlots = new int[_poolCapacity];
        _tierBIds = new int[_poolCapacity];
        _workerBuffer = new float[_poolCapacity * FloatsPerInstance];
        _renderBuffer = new float[_poolCapacity * FloatsPerInstance];
    }

    private void CaptureState()
    {
        if (_engine is null)
        {
            return;
        }

        _activeCount = 0;
        _tierBCount = 0;
        Array.Clear(_renderSlots);
        for (int index = 0; index < _renderSlots.Length; index++)
        {
            _renderSlots[index] = -1;
        }

        ReadOnlySpan<CrowdFighter> fighters = _engine.Fighters;
        int captureCount = Math.Min(fighters.Length, _poolCapacity);
        for (int index = 0; index < captureCount; index++)
        {
            CrowdFighter fighter = fighters[index];
            _workerFighters[index] = fighter;
            if (!fighter.IsActive || !TierIncluded(fighter.Tier) || !ArchetypeIncluded(fighter.Id))
            {
                continue;
            }

            _renderSlots[index] = _activeCount;
            _renderIds[_activeCount] = index;
            _activeCount++;
            if (fighter.Tier == BattlefieldTier.TierB)
            {
                _tierBIds[_tierBCount++] = index;
            }
        }

        _visibleCount = _activeCount;
    }

    private bool TierIncluded(BattlefieldTier tier) => (TierMask & (1 << (int)tier)) != 0;

    private bool ArchetypeIncluded(int fighterId) =>
        Archetype < 0 || (Archetype < 4 && fighterId % 4 == Archetype);

    private void CompleteWorkerBatch()
    {
        Array.Copy(_workerBuffer, _renderBuffer, _renderBuffer.Length);
        for (int renderIndex = 0; renderIndex < _activeCount; renderIndex++)
        {
            int fighterId = _renderIds[renderIndex];
            CrowdFighter fighter = _workerFighters[fighterId];
            if (fighter.Tier != BattlefieldTier.TierB)
            {
                WriteInstance(_renderBuffer, renderIndex, fighter);
            }
        }

        CommitBuffer();
    }

    private void WriteAllInstances(float[] buffer)
    {
        for (int renderIndex = 0; renderIndex < _activeCount; renderIndex++)
        {
            int fighterId = _renderIds[renderIndex];
            WriteInstance(buffer, renderIndex, _workerFighters[fighterId]);
        }
    }

    private void CommitBuffer()
    {
        if (_multiMesh is null || !GodotObject.IsInstanceValid(_multiMesh))
        {
            return;
        }

        _multiMesh.VisibleInstanceCount = _visibleCount;
        _multiMesh.Buffer = _renderBuffer;
    }

    // This method is called by WorkerThreadPool. Do not add Godot/SceneTree calls here.
    private void ProcessTierBInstance(int workerIndex)
    {
        if ((uint)workerIndex >= (uint)_tierBCount)
        {
            return;
        }

        int fighterId = _tierBIds[workerIndex];
        int renderIndex = _renderSlots[fighterId];
        if (renderIndex >= 0)
        {
            WriteInstance(_workerBuffer, renderIndex, _workerFighters[fighterId]);
        }
    }

    private static void WriteInstance(float[] buffer, int renderIndex, CrowdFighter fighter)
    {
        NumericsVector3 heading = fighter.Heading;
        if (heading.LengthSquared() <= 0.000001f)
        {
            heading = -NumericsVector3.UnitZ;
        }
        else
        {
            heading = NumericsVector3.Normalize(heading);
        }

        NumericsVector3 right = NumericsVector3.Cross(NumericsVector3.UnitY, heading);
        right = right.LengthSquared() <= 0.000001f
            ? NumericsVector3.UnitX
            : NumericsVector3.Normalize(right);
        NumericsVector3 up = NumericsVector3.UnitY;
        NumericsVector3 backward = -heading;
        int offset = renderIndex * FloatsPerInstance;
        WriteBasis(buffer, offset, right, up, backward);
        NumericsVector3 position = fighter.Position;
        buffer[offset + 3] = position.X;
        buffer[offset + 7] = position.Y;
        buffer[offset + 11] = position.Z;

        NumericsVector4 tint = fighter.Tint;
        buffer[offset + TintOffset] = tint.X;
        buffer[offset + TintOffset + 1] = tint.Y;
        buffer[offset + TintOffset + 2] = tint.Z;
        buffer[offset + TintOffset + 3] = tint.W;
        buffer[offset + CustomDataOffset] = (float)fighter.ClipPhase;
        buffer[offset + CustomDataOffset + 1] = fighter.ClipFrame;
        buffer[offset + CustomDataOffset + 2] = FrameCount(fighter.ClipPhase);
        buffer[offset + CustomDataOffset + 3] = (float)fighter.Tier;
    }

    private static void WriteBasis(
        float[] buffer,
        int offset,
        NumericsVector3 x,
        NumericsVector3 y,
        NumericsVector3 z
    )
    {
        buffer[offset] = x.X;
        buffer[offset + 4] = x.Y;
        buffer[offset + 8] = x.Z;
        buffer[offset + 1] = y.X;
        buffer[offset + 5] = y.Y;
        buffer[offset + 9] = y.Z;
        buffer[offset + 2] = z.X;
        buffer[offset + 6] = z.Y;
        buffer[offset + 10] = z.Z;
    }

    private static int FrameCount(CrowdClipPhase phase) => phase switch
    {
        CrowdClipPhase.Idle => 8,
        CrowdClipPhase.Combat => 24,
        CrowdClipPhase.LaneTransition => 12,
        CrowdClipPhase.Reserve => 1,
        _ => 1,
    };

    private static void DisposeIfValid(GodotObject? resource)
    {
        if (resource is not null && GodotObject.IsInstanceValid(resource))
        {
            resource.Dispose();
        }
    }
}
