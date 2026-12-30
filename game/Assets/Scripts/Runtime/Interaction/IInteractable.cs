namespace Golden.Runtime.Interaction
{
    /// <summary>Something the player operates by looking at it and pressing E (docs/specs/03-interaction.md).</summary>
    public interface IInteractable
    {
        /// <summary>What pressing E does, shown under the crosshair after <c>E  </c>.</summary>
        string Prompt { get; }

        /// <summary>True when <see cref="Interact"/> may run now; otherwise <paramref name="reason"/> says why not.</summary>
        bool CanInteract(out string reason);

        /// <summary>Performs the action through simulation methods; never changes game state directly.</summary>
        void Interact();
    }
}
