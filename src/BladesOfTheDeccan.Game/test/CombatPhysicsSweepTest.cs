namespace BladesOfTheDeccan.Game.Tests;

using System;
using BladesOfTheDeccan.Core.Input;
using BladesOfTheDeccan.Game.Combat;
using Chickensoft.GoDotTest;
using Godot;

public sealed class CombatPhysicsSweepTest : TestClass
{
    public CombatPhysicsSweepTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void RepeatedCombatSweepsDoNotAllocateManagedMemory()
    {
        var host = new Node3D();
        TestScene.AddChild(host);
        var sweep = new CombatPhysicsSweep();
        try
        {
            PhysicsDirectSpaceState3D space = host.GetWorld3D().DirectSpaceState;
            _ = sweep.Query(space, Vector3.Zero, 0.35f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int iteration = 0; iteration < 32; iteration++)
            {
                _ = sweep.Query(space, Vector3.Zero, 0.35f);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (allocated != 0)
            {
                throw new InvalidOperationException(
                    $"Combat sweep allocated {allocated} bytes over 32 reusable queries."
                );
            }
        }
        finally
        {
            sweep.Dispose();
            host.Free();
        }
    }

    [Test]
    public void RemappingGamepadPreservesKeyboardAndMouseBindings()
    {
        string testSceneName = TestScene.Name;
        CombatInputMap.Reset();
        try
        {
            CombatInputMap.Remap(InputBinding.Button(CombatInputAction.AttackLeft, 5));
            bool keyboard = false;
            bool mouse = false;
            bool remapped = false;
            foreach (InputBinding binding in CombatInputMap.CurrentBindings)
            {
                if (binding.Action != CombatInputAction.AttackLeft)
                {
                    continue;
                }

                keyboard |= binding.Kind == InputBindingKind.Key;
                mouse |= binding.Kind == InputBindingKind.MouseButton;
                remapped |= binding.Kind == InputBindingKind.GamepadButton && binding.Code == 5;
            }

            if (!keyboard || !mouse || !remapped)
            {
                throw new InvalidOperationException($"Gamepad remap discarded another input device in {testSceneName}.");
            }
        }
        finally
        {
            CombatInputMap.Reset();
        }
    }
}
