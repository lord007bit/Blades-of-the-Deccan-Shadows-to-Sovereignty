namespace BladesOfTheDeccan.Game.Tests;

using System;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Game.Data;
using Chickensoft.GoDotTest;
using Godot;

public sealed class CombatDataSmokeTest : TestClass
{
    public CombatDataSmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void RequestedWeaponResourcesMapToCoreContracts()
    {
        string testSceneName = TestScene.Name;
        string[] paths =
        {
            "res://Data/Resources/weapon_talwar_dhaal.tres",
            "res://Data/Resources/weapon_dandpatta.tres",
            "res://Data/Resources/weapon_firangi.tres",
            "res://Data/Resources/weapon_khanda.tres",
        };
        string[] ids = { "talwar_dhaal", "dandpatta", "firangi", "khanda" };
        for (int index = 0; index < paths.Length; index++)
        {
            WeaponData? resource = GD.Load<WeaponData>(paths[index]);
            if (resource is null)
            {
                throw new InvalidOperationException($"Missing weapon resource {paths[index]} in {testSceneName}.");
            }

            WeaponContract contract = DataResourceMapper.ToContract(resource);
            if (!string.Equals(contract.Id, ids[index], StringComparison.Ordinal)
                || contract.BlockStability <= 0.0f
                || contract.ParryWindowSeconds <= 0.0f)
            {
                throw new InvalidOperationException($"Invalid weapon contract {contract.Id}.");
            }
        }
    }

    [Test]
    public void EveryWeaponHasFourAttackAndFourGuardResources()
    {
        string[] weapons = { "talwar_dhaal", "dandpatta", "firangi", "khanda" };
        string[] directions = { "left", "right", "overhead", "thrust" };
        foreach (string weapon in weapons)
        {
            foreach (string direction in directions)
            {
                AttackMoveContract attack = LoadMove($"attack_{weapon}_{direction}.tres");
                AttackMoveContract guard = LoadMove($"block_{weapon}_{direction}.tres");
                CombatDirection expected = Enum.Parse<CombatDirection>(direction, true);
                if (attack.Direction != expected || attack.IsBlock || guard.Direction != expected || !guard.IsBlock)
                {
                    throw new InvalidOperationException($"Direction/move-kind mismatch for {weapon} {direction}.");
                }
            }
        }
    }

    private AttackMoveContract LoadMove(string filename)
    {
        string path = $"res://Data/Resources/{filename}";
        AttackMoveData? resource = GD.Load<AttackMoveData>(path);
        if (resource is null)
        {
            throw new InvalidOperationException($"Missing move resource {path} in {TestScene.Name}.");
        }

        return DataResourceMapper.ToContract(resource);
    }
}
