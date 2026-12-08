using System.ComponentModel;

namespace Cervantes.Services.Support;

/// <summary>Something with a card on a draft's canvas, which can be moved about and joined by arrows.</summary>
public interface ICanvasCard : INotifyPropertyChanged
{
    int DraftId { get; }
    string? Name { get; }

    /// <summary>The card's place on the canvas, from its top left corner.</summary>
    double Left { get; set; }
    double Top { get; set; }

    /// <summary>Never saved, so nothing can be joined to it yet.</summary>
    bool IsNew { get; }
}
