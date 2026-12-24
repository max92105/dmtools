namespace DMTools.Presentation.Configuration;

/// <summary>How a line of the system check stands.</summary>
public enum CheckStatus
{
    Fine,

    /// <summary>Something does not work, or will not: the line says what to do.</summary>
    Warning,
}
