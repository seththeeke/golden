namespace Golden.DevTools.Panel
{
    /// <summary>One button of the developer panel (docs/specs/10-hud-and-devtools.md rule 3.3).</summary>
    public interface IDevCommand
    {
        /// <summary>The section the button sits in.</summary>
        string Group { get; }

        /// <summary>The button's text.</summary>
        string Name { get; }

        /// <summary>Runs the command; it changes state only through simulation systems and their <c>Dev</c> entry points (rule 3.3.5).</summary>
        void Execute(DevContext context);
    }
}
