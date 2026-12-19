namespace Web.App.ViewModels;

/// <summary>Che cosa rappresenta una riga della conversazione mostrata.</summary>
public enum ChatEntryKind
{
    User,
    Assistant,
    Tool,
    Notice,
    Error
}
