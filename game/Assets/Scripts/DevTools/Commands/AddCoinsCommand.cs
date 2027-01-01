using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Economy / Add coins: <c>Economy.DevAddCoins(amount)</c>.</summary>
    public sealed class AddCoinsCommand : IDevCommand
    {
        private readonly decimal _amount;

        /// <summary>Adds <paramref name="amount"/> under the button text <paramref name="name"/>.</summary>
        public AddCoinsCommand(decimal amount, string name)
        {
            _amount = amount;
            Name = name;
        }

        /// <inheritdoc/>
        public string Group => "Economy";

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Economy.DevAddCoins(_amount);
    }
}
