using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>
/// A row of the monster editor for one part of the stat block (an armor class, a speed, an action...). It keeps the
/// part it was loaded from: the part it saves is a copy of it with the row's fields, so fields the row does not show
/// are kept.
/// </summary>
public abstract class PartRow<TPart> : ObservableObject
    where TPart : class, IMonsterPart
{
    private readonly TPart _loaded;

    protected PartRow(TPart loaded) => _loaded = loaded;

    /// <summary>The part to save, in its place in the list.</summary>
    public TPart ToPart(Guid monsterId, int sortOrder)
    {
        TPart part = Copies.Of(_loaded);
        part.MonsterId = monsterId;
        if (part is IOrdered ordered)
        {
            ordered.SortOrder = sortOrder;
        }

        WriteTo(part);
        return part;
    }

    /// <summary>Writes the row's fields on the part.</summary>
    protected abstract void WriteTo(TPart part);
}
