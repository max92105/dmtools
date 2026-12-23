using DMTools.Domain.Monsters.Text;

namespace DMTools.Domain.Tests.Monsters;

public sealed class DamageTypeTextTests
{
    [Fact]
    public void A_combined_damage_type_is_read_whole_not_as_its_parts() =>
        Assert.Equal(
            ["Bludgeoning, Piercing, and Slashing from Nonmagical Attacks", "Fire"],
            DamageTypeText.Parse("Fire; Bludgeoning, Piercing, and Slashing from Nonmagical Attacks"));

    [Fact]
    public void Known_types_are_found_whatever_their_case() =>
        Assert.Equal(["Cold", "Poison"], DamageTypeText.Parse("poison, cold").Order(StringComparer.Ordinal));

    [Fact]
    public void Words_that_are_not_known_types_become_custom_types() =>
        Assert.Equal(["Fire", "Psionic"], DamageTypeText.Parse("Fire, Psionic"));
}
