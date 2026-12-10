using System.ComponentModel;

namespace Cervantes.Services.Support;

/// <summary>Something with a card on a draft's canvas, which can be moved about and joined by arrows.</summary>
public interface ICanvasCard : INotifyPropertyChanged
{
    /// <summary>The size of a card that is not showing anything longer than it has room for.</summary>
    const double MIN_WIDTH = 180;
    const double MIN_HEIGHT = 56;

    int DraftId { get; }
    string? Name { get; }

    /// <summary>The card's place on the canvas, from its top left corner.</summary>
    double Left { get; set; }
    double Top { get; set; }

    /// <summary>
    /// The card's size as it is laid out. A card grows to show its whole name, so this is as it was last shown: the
    /// smallest a card goes until then.
    /// </summary>
    double Width { get; set; }
    double Height { get; set; }

    /// <summary>Never saved, so nothing can be joined to it yet.</summary>
    bool IsNew { get; }
}
