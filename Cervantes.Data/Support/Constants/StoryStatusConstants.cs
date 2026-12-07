namespace Cervantes.Data.Support.Constants;

/// <summary>Where a story has got to.</summary>
public static class StoryStatusConstants
{
    public const string STATUS_IDEA = "Idea";
    public const string STATUS_DRAFTING = "Drafting";
    public const string STATUS_REVISING = "Revising";
    public const string STATUS_COMPLETE = "Complete";
    public const string STATUS_ON_HOLD = "OnHold";

    /// <summary>
    /// Every supported code, in the order they are offered. The database CHECK constraint on Stories.Status is
    /// built from this list, so a code added here also needs a migration that widens the constraint.
    /// </summary>
    public static readonly IReadOnlyList<string> All =
    [
        STATUS_IDEA,
        STATUS_DRAFTING,
        STATUS_REVISING,
        STATUS_COMPLETE,
        STATUS_ON_HOLD
    ];
}
