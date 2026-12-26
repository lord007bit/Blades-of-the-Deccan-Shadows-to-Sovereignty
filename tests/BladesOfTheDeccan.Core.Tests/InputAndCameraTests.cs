namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Camera;
using BladesOfTheDeccan.Core.Input;
using Xunit;

public sealed class InputAndCameraTests
{
    [Fact]
    public void DefaultBindingsCoverKeyboardMouseAndRemappableGamepad()
    {
        InputBinding[] bindings = CombatInputBindings.CreateDefaults();

        Assert.Contains(bindings, binding => binding.Device == InputDevice.KeyboardMouse);
        Assert.Contains(bindings, binding => binding.Device == InputDevice.Gamepad);
        Assert.Contains(bindings, binding => binding.Kind == InputBindingKind.MouseButton);
        Assert.Contains(bindings, binding => binding.Kind == InputBindingKind.GamepadAxis);
        foreach (CombatInputAction action in Enum.GetValues<CombatInputAction>())
        {
            Assert.Contains(bindings, binding => binding.Action == action);
        }

        InputBinding remapped = InputBinding.Button(CombatInputAction.AttackLeft, 5);
        Assert.Equal(CombatInputAction.AttackLeft, remapped.Action);
        Assert.Equal(5, remapped.Code);
        Assert.Equal(InputBindingKind.GamepadButton, remapped.Kind);
    }

    [Fact]
    public void DefaultKeyboardBindingsDoNotCollide()
    {
        InputBinding[] bindings = CombatInputBindings.CreateDefaults();
        for (int first = 0; first < bindings.Length; first++)
        {
            if (bindings[first].Device != InputDevice.KeyboardMouse
                || bindings[first].Kind != InputBindingKind.Key)
            {
                continue;
            }

            for (int second = first + 1; second < bindings.Length; second++)
            {
                Assert.True(
                    bindings[second].Device != InputDevice.KeyboardMouse
                    || bindings[second].Kind != InputBindingKind.Key
                    || bindings[first].Code != bindings[second].Code,
                    $"Duplicate keyboard binding for code {bindings[first].Code}."
                );
            }
        }
    }

    [Fact]
    public void CameraOrbitClampsPitchAndHonorsDistanceScale()
    {
        var rig = new CombatCameraRig(distance: 4.0f, height: 1.0f);
        rig.SetDistanceScale(0.5f);
        CombatCameraPose pose = rig.Update(new CombatCameraInput(
            new Vector2(0.0f, 100.0f),
            Vector3.Zero,
            Vector3.Zero,
            false,
            false,
            1.0f / 60.0f,
            0.01f
        ));

        Assert.True(rig.PitchRadians <= 1.15f);
        Assert.True((pose.Position - new Vector3(0.0f, 1.0f, 0.0f)).Length() <= 2.01f);
        Assert.True(pose.Forward.Length() > 0.99f);
    }

    [Fact]
    public void LockOnFramesTargetAndDropsInvalidTarget()
    {
        var rig = new CombatCameraRig(distance: 4.0f, height: 1.0f);
        CombatCameraInput input = new(
            Vector2.Zero,
            Vector3.Zero,
            new Vector3(0.0f, 1.0f, -3.0f),
            true,
            true,
            0.25f,
            0.01f
        );

        CombatCameraPose locked = rig.Update(input);
        Assert.True(rig.IsLockedOn);
        Assert.True(locked.Forward.Z < 0.0f);

        CombatCameraPose unlocked = rig.Update(input with
        {
            LookDelta = Vector2.UnitX,
            HasTarget = false,
            ToggleLockOn = false,
        });
        Assert.False(rig.IsLockedOn);
        Assert.NotEqual(locked.Position, unlocked.Position);
    }

    [Fact]
    public void CameraRejectsInvalidTimeAndSensitivity()
    {
        var rig = new CombatCameraRig();
        CombatCameraInput input = new(
            Vector2.Zero,
            Vector3.Zero,
            Vector3.Zero,
            false,
            false,
            -1.0f,
            0.01f
        );
        Assert.Throws<ArgumentOutOfRangeException>(() => rig.Update(input));
        Assert.Throws<ArgumentOutOfRangeException>(() => rig.Update(input with { DeltaSeconds = 0.1f, Sensitivity = -1.0f }));
    }
}
