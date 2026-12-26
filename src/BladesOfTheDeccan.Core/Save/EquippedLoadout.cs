namespace BladesOfTheDeccan.Core.Save;

/// <summary>Serializable equipped weapon and armor identifiers.</summary>
public sealed record EquippedLoadout
{
    /// <summary>Gets or initializes the equipped weapon identifier.</summary>
    public string WeaponId { get; set; } = "talwar_dhaal";

    /// <summary>Gets or initializes the equipped armor identifier.</summary>
    public string ArmorId { get; set; } = "mavla_cloth";

    /// <summary>Restores defaults for missing values in an older save.</summary>
    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(WeaponId))
        {
            WeaponId = "talwar_dhaal";
        }

        if (string.IsNullOrWhiteSpace(ArmorId))
        {
            ArmorId = "mavla_cloth";
        }
    }
}
