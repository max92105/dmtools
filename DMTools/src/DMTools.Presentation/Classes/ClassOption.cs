using DMTools.Domain.Classes;

namespace DMTools.Presentation.Classes;

/// <summary>A class a subclass can belong to, in the editor's choice: "Barbarian (PHB)".</summary>
public sealed record ClassOption(Guid Id, string Label)
{
    public static ClassOption Of(CharacterClass characterClass)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        return new ClassOption(characterClass.Id, $"{characterClass.Name} ({characterClass.Source})");
    }

    public override string ToString() => Label;
}
