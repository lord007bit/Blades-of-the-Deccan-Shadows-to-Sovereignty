namespace BladesOfTheDeccan.Game.Tests;

using System;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Game.Data;
using Chickensoft.GoDotTest;
using Godot;

public sealed class DataContractSmokeTest : TestClass
{
    public DataContractSmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void AttackResourceMapsToCoreContract()
    {
        var resource = new AttackMoveData
        {
            Id = "test_overhead",
            Direction = "overhead",
        };

        AttackMoveContract contract = DataResourceMapper.ToContract(resource);
        if (contract.Direction != CombatDirection.Overhead)
        {
            throw new InvalidOperationException(
                $"Attack direction mapping failed in {TestScene.Name}."
            );
        }
    }

    [Test]
    public void MissionResourcesCoverAllTenChapters()
    {
        string testSceneName = TestScene.Name;
        string[] paths =
        {
            "res://Data/Resources/mission_ch01_torna_rajgad.tres",
            "res://Data/Resources/mission_ch02_javali.tres",
            "res://Data/Resources/mission_ch03_pratapgad.tres",
            "res://Data/Resources/mission_ch04_panhala.tres",
            "res://Data/Resources/mission_ch05_lal_mahal.tres",
            "res://Data/Resources/mission_ch06_surat.tres",
            "res://Data/Resources/mission_ch07_sinhagad.tres",
            "res://Data/Resources/mission_ch08_salher.tres",
            "res://Data/Resources/mission_ch09_raigad.tres",
            "res://Data/Resources/mission_ch10_vellore.tres",
        };

        for (int index = 0; index < paths.Length; index++)
        {
            string path = paths[index];
            if (!ResourceLoader.Exists(path))
            {
                throw new InvalidOperationException(
                    $"Missing mission resource {path} in {testSceneName}."
                );
            }

            MissionManifest? manifest = GD.Load<MissionManifest>(path);
            if (manifest is null || manifest.ChapterNumber != index + 1)
            {
                throw new InvalidOperationException(
                    $"Invalid mission resource {path} in {testSceneName}."
                );
            }
        }
    }
}
