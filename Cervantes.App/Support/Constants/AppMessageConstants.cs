namespace Cervantes.App.Support.Constants;

/// <summary>Messages of Cervantes's own, alongside NRS's MessageConstants.</summary>
public static class AppMessageConstants
{
    /// <summary>
    /// An item was saved. Data is its DTO. The catalog re-applies its filter and sort, which it does not
    /// do while the item is only being edited, so a row does not jump or vanish mid-edit.
    /// </summary>
    public const string ITEM_SAVED = "ItemSaved";
}

/// <summary>Where to go on a <c>NAVIGATE_TO_PAGE</c> message, and optionally a message for the page once it is showing.</summary>
public record PageNavigation(string PageName, string? Message = null, object? Data = null);
