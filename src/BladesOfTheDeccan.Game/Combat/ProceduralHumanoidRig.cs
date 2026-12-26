namespace BladesOfTheDeccan.Game.Combat;

using System;
using BladesOfTheDeccan.Core.Combat;
using Godot;

/// <summary>Procedural blockout humanoid with Godot animation, IK, and slash-trail nodes.</summary>
public partial class ProceduralHumanoidRig : Node3D
{
    private Node3D? _visual;
    private Node3D? _weaponTip;
    private MeshInstance3D? _weaponMesh;
    private AnimationPlayer? _animationPlayer;
    private AnimationTree? _animationTree;
    private AnimationNodeStateMachinePlayback? _playback;
    private Node3D? _trail;
    private StringName _idleState;
    private StringName _slashState;
    private StringName _emittingProperty;
    private bool _playbackCaptured;
    private bool _attackVisualActive;
    private bool _trailEmitting;

    /// <summary>Gets or sets the blockout tint before the rig enters the scene tree.</summary>
    public Color Tint { get; set; } = new(0.55f, 0.58f, 0.65f);

    /// <summary>Gets the skeleton used by the native two-bone IK modifier.</summary>
    public Skeleton3D? Skeleton { get; private set; }

    /// <summary>Gets the linked animation tree for scene smoke tests.</summary>
    public AnimationTree? AnimationTree => _animationTree;

    /// <summary>Gets the native trail node, if Godot 4.8 provides it.</summary>
    public Node3D? Trail => _trail;

    /// <summary>Gets the weapon socket marker.</summary>
    public Node3D? WeaponTip => _weaponTip;

    public override void _Ready()
    {
        _idleState = "idle";
        _slashState = "slash";
        _emittingProperty = "emitting";
        BuildVisual();
        BuildSkeleton();
        BuildAnimation();
        BuildTrail();
        CapturePlayback();
    }

    public override void _ExitTree()
    {
        _idleState.Dispose();
        _slashState.Dispose();
        _emittingProperty.Dispose();
        _playback = null;
        base._ExitTree();
    }

    public override void _Process(double delta)
    {
        _ = delta;
        if (_weaponTip is not null && _trail is not null && GodotObject.IsInstanceValid(_weaponTip))
        {
            _trail.GlobalPosition = _weaponTip.GlobalPosition;
        }
    }

    /// <summary>Synchronizes procedural attack poses and native trail emission.</summary>
    public void SetAttackVisual(CombatSnapshot snapshot, bool hasMove)
    {
        bool attacking = hasMove && (snapshot.Phase is CombatPhase.Windup
            or CombatPhase.Active or CombatPhase.Hitstop);
        if (attacking != _attackVisualActive)
        {
            _attackVisualActive = attacking;
            Travel(attacking ? _slashState : _idleState);
        }

        bool emitting = hasMove && (snapshot.Phase is CombatPhase.Windup or CombatPhase.Active);
        if (emitting != _trailEmitting)
        {
            _trailEmitting = emitting;
            _trail?.Set(_emittingProperty, emitting);
        }
    }

    /// <summary>Returns the blockout to its idle pose and clears its trail.</summary>
    public void ResetPose()
    {
        _attackVisualActive = false;
        _trailEmitting = false;
        _trail?.Set("emitting", false);
        _trail?.Call("clear");
        Travel(_idleState);
    }

    private void BuildVisual()
    {
        _visual = new Node3D { Name = "VisualPivot" };
        AddChild(_visual);
        AddMesh("Torso", new BoxMesh { Size = new Vector3(0.65f, 0.75f, 0.35f) }, new Vector3(0.0f, 1.20f, 0.0f), _visual);
        AddMesh("Head", new SphereMesh { Radius = 0.22f, Height = 0.44f }, new Vector3(0.0f, 1.78f, 0.0f), _visual);
        Node3D leftArm = NewPivot("LeftArm", new Vector3(-0.45f, 1.52f, 0.0f), _visual);
        Node3D rightArm = NewPivot("RightArm", new Vector3(0.45f, 1.52f, 0.0f), _visual);
        AddMesh("LeftUpperArm", new BoxMesh { Size = new Vector3(0.16f, 0.55f, 0.16f) }, new Vector3(0.0f, -0.25f, 0.0f), leftArm);
        AddMesh("RightUpperArm", new BoxMesh { Size = new Vector3(0.16f, 0.55f, 0.16f) }, new Vector3(0.0f, -0.25f, 0.0f), rightArm);
        Node3D leftLeg = NewPivot("LeftLeg", new Vector3(-0.18f, 0.82f, 0.0f), _visual);
        Node3D rightLeg = NewPivot("RightLeg", new Vector3(0.18f, 0.82f, 0.0f), _visual);
        AddMesh("LeftLegMesh", new BoxMesh { Size = new Vector3(0.20f, 0.75f, 0.20f) }, new Vector3(0.0f, -0.35f, 0.0f), leftLeg);
        AddMesh("RightLegMesh", new BoxMesh { Size = new Vector3(0.20f, 0.75f, 0.20f) }, new Vector3(0.0f, -0.35f, 0.0f), rightLeg);
    }

    private void AddMesh(string name, Mesh mesh, Vector3 position, Node3D parent)
    {
        parent.AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = mesh,
            Position = position,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = Tint },
        });
    }

    private static Node3D NewPivot(string name, Vector3 position, Node3D parent)
    {
        var pivot = new Node3D { Name = name, Position = position };
        parent.AddChild(pivot);
        return pivot;
    }

    private void BuildSkeleton()
    {
        Skeleton = new Skeleton3D { Name = "Skeleton" };
        AddChild(Skeleton);
        int root = Skeleton.AddBone("root");
        int upper = Skeleton.AddBone("upper_arm.R");
        int lower = Skeleton.AddBone("lower_arm.R");
        int hand = Skeleton.AddBone("hand.R");
        Skeleton.SetBoneParent(upper, root);
        Skeleton.SetBoneParent(lower, upper);
        Skeleton.SetBoneParent(hand, lower);
        Skeleton.SetBoneRest(root, Rest(Vector3.Zero));
        Skeleton.SetBoneRest(upper, Rest(new Vector3(0.45f, 1.52f, 0.0f)));
        Skeleton.SetBoneRest(lower, Rest(new Vector3(0.0f, -0.42f, 0.0f)));
        Skeleton.SetBoneRest(hand, Rest(new Vector3(0.0f, -0.42f, 0.0f)));
        var attachment = new BoneAttachment3D { Name = "WeaponSocket", BoneName = "hand.R" };
        Skeleton.AddChild(attachment);
        _weaponMesh = new MeshInstance3D
        {
            Name = "WeaponMesh",
            Mesh = new BoxMesh { Size = new Vector3(0.06f, 0.90f, 0.06f) },
            Position = new Vector3(0.0f, -0.45f, 0.0f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = Tint.Lightened(0.35f) },
        };
        attachment.AddChild(_weaponMesh);
        _weaponTip = new Marker3D { Name = "WeaponTip", Position = new Vector3(0.0f, -0.90f, 0.0f) };
        attachment.AddChild(_weaponTip);
        var pole = new Marker3D { Name = "IKPoleTarget", Position = new Vector3(1.2f, 1.2f, 0.5f) };
        AddChild(pole);
        BuildIk(pole);
    }

    private static Transform3D Rest(Vector3 origin) => new(Basis.Identity, origin);

    private void BuildIk(Marker3D pole)
    {
        if (Skeleton is null || _weaponTip is null)
        {
            throw new InvalidOperationException("IK requires a skeleton and weapon tip.");
        }

        Node? ik = ClassDB.Instantiate("TwoBoneIK3D").AsGodotObject() as Node;
        if (ik is null)
        {
            throw new InvalidOperationException("Godot 4.8 TwoBoneIK3D is unavailable.");
        }

        ik.Name = "TwoBoneIK";
        Skeleton.AddChild(ik);
        ik.Set("setting_count", 1);
        ik.Call("set_root_bone_name", 0, "upper_arm.R");
        ik.Call("set_middle_bone_name", 0, "lower_arm.R");
        ik.Call("set_end_bone_name", 0, "hand.R");
        ik.Call("set_pole_direction_vector", 0, Vector3.Right);
        ik.Call("set_target_node", 0, _weaponTip.GetPath());
        ik.Call("set_pole_node", 0, pole.GetPath());
        ik.Set("active", true);
        ik.Set("influence", 1.0f);
    }

    private void BuildAnimation()
    {
        _animationPlayer = new AnimationPlayer { Name = "AnimationPlayer" };
        AddChild(_animationPlayer);
        var library = new AnimationLibrary();
        library.AddAnimation("idle", BuildIdleAnimation());
        library.AddAnimation("slash", BuildSlashAnimation());
        _animationPlayer.AddAnimationLibrary(string.Empty, library);
        var states = new AnimationNodeStateMachine();
        states.AddNode("idle", new AnimationNodeAnimation { Animation = "idle" });
        states.AddNode("slash", new AnimationNodeAnimation { Animation = "slash" });
        states.AddTransition("idle", "slash", new AnimationNodeStateMachineTransition());
        states.AddTransition("slash", "idle", new AnimationNodeStateMachineTransition());
        _animationTree = new AnimationTree
        {
            Name = "AnimationTree",
            TreeRoot = states,
            AnimPlayer = _animationPlayer.GetPath(),
            Active = true,
            Deterministic = true,
        };
        AddChild(_animationTree);
    }

    private static Animation BuildIdleAnimation()
    {
        // Native LOOP_LINEAR = 1; generated enum identifiers vary between GodotSharp builds.
        var animation = new Animation { Length = 1.0f, LoopMode = (Animation.LoopModeEnum)1 };
        AddRotationTrack(animation, "VisualPivot/RightArm:rotation", 0.0f, 0.10f);
        AddRotationTrack(animation, "VisualPivot/LeftArm:rotation", 0.0f, -0.10f);
        return animation;
    }

    private Animation BuildSlashAnimation()
    {
        // Native LOOP_NONE = 0.
        var animation = new Animation { Length = 0.45f, LoopMode = (Animation.LoopModeEnum)0 };
        AddRotationTrack(animation, "VisualPivot/RightArm:rotation", -0.85f, 0.75f);
        AddRotationTrack(animation, "VisualPivot/LeftArm:rotation", 0.20f, -0.35f);
        if (_weaponMesh is not null)
        {
            AddRotationTrack(animation, "Skeleton/WeaponSocket/WeaponMesh:rotation", -0.65f, 0.85f);
        }

        return animation;
    }

    private static void AddRotationTrack(Animation animation, string path, float start, float end)
    {
        int track = animation.AddTrack(Animation.TrackType.Rotation3D);
        animation.TrackSetPath(track, path);
        animation.TrackInsertKey(track, 0.0f, Quaternion.FromEuler(new Vector3(start, 0.0f, 0.0f)));
        animation.TrackInsertKey(track, animation.Length, Quaternion.FromEuler(new Vector3(end, 0.0f, 0.0f)));
    }

    private void BuildTrail()
    {
        _trail = ClassDB.Instantiate("Trail3D").AsGodotObject() as Node3D;
        if (_trail is null)
        {
            throw new InvalidOperationException("Godot 4.8 Trail3D is unavailable.");
        }

        _trail.Name = "SlashTrail";
        AddChild(_trail);
        _trail.Set("emitting", false);
        _trail.Set("width", 0.075f);
        _trail.Set("lifetime", 0.18f);
        _trail.Set("min_section_length", 0.01f);
        _trail.Set("color", new Color(0.80f, 0.90f, 1.0f, 0.85f));
    }

    private void CapturePlayback()
    {
        if (_animationTree is null)
        {
            return;
        }

        _playback = _animationTree.Get("parameters/playback").AsGodotObject()
            as AnimationNodeStateMachinePlayback;
        _playbackCaptured = _playback is not null;
    }

    private void Travel(StringName state)
    {
        if (_animationTree is null)
        {
            return;
        }

        if (!_playbackCaptured)
        {
            CapturePlayback();
        }

        _playback?.Travel(state);
    }
}
