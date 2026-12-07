namespace Cervantes.App.Support.Models;

/// <summary>A stored code with a readable label, for pickers bound by SelectedValue.</summary>
public record CodeOption(string Code, string Label)
{
    public override string ToString() => Label;
}
