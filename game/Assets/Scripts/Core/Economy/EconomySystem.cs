using System;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.State;

namespace Golden.Core.Economy
{
    /// <summary>The wallet and depositing (docs/specs/07-economy-and-disposal.md section 3).</summary>
    public sealed class EconomySystem
    {
        private const double CentsPerCoin = 100;
        private const double RoundingSlack = 1e-9;

        private readonly EconomyDefinition _economy;
        private readonly GameState _state;
        private readonly ContainerSystem _container;
        private readonly IGameEvents _events;

        /// <summary>Creates the system over the state's wallet.</summary>
        public EconomySystem(GameDefinition definition, GameState state, ContainerSystem container, IGameEvents events)
        {
            _economy = definition.Economy;
            _state = state;
            _container = container;
            _events = events;
        }

        /// <summary>The coin balance.</summary>
        public decimal BalanceCoins => _state.Wallet.BalanceCoins;

        /// <summary>Empties the container and pays for its hair plus the carry (rule 3.2).</summary>
        public DepositResult Deposit()
        {
            if (!(_container.ContentsHair > 0))
            {
                _events.Publish(new DepositRejected(DepositOutcome.NOTHING_TO_DEPOSIT));
                return new DepositResult(DepositOutcome.NOTHING_TO_DEPOSIT, 0, 0);
            }

            var wallet = _state.Wallet;
            var hair = _container.Empty();
            var total = hair + wallet.CarryHair;
            var rate = _economy.HairPerCoin;
            var cents = Math.Floor((total * CentsPerCoin / rate) + RoundingSlack);
            var earned = (decimal)cents / 100m;
            wallet.CarryHair = Math.Max(0, total - (cents * rate / CentsPerCoin));
            wallet.BalanceCoins += earned;
            var lifetime = _state.Lifetime;
            lifetime.HairDeposited += hair;
            lifetime.CoinsEarned += earned;
            lifetime.Deposits++;
            _events.Publish(new HairDeposited(hair, earned, wallet.BalanceCoins));
            _events.Publish(new BalanceChanged(wallet.BalanceCoins));
            return new DepositResult(DepositOutcome.DEPOSITED, hair, earned);
        }

        /// <summary>Subtracts <paramref name="costCoins"/> when the balance covers it (rule 3.1.3).</summary>
        public bool TrySpend(decimal costCoins)
        {
            if (costCoins < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(costCoins), costCoins, "must not be negative");
            }

            var wallet = _state.Wallet;
            if (wallet.BalanceCoins < costCoins)
            {
                return false;
            }

            wallet.BalanceCoins -= costCoins;
            _state.Lifetime.CoinsSpent += costCoins;
            _events.Publish(new BalanceChanged(wallet.BalanceCoins));
            return true;
        }

        /// <summary>Adds a non-negative amount rounded down to 0.01.</summary>
        public void DevAddCoins(decimal amount) => SetBalance(BalanceCoins + Cents(amount));

        /// <summary>Sets the balance to a non-negative amount rounded down to 0.01.</summary>
        public void DevSetCoins(decimal amount) => SetBalance(Cents(amount));

        private static decimal Cents(decimal amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "must not be negative");
            }

            return Math.Floor(amount * 100) / 100;
        }

        private void SetBalance(decimal balance)
        {
            _state.Wallet.BalanceCoins = balance;
            _events.Publish(new BalanceChanged(balance));
        }
    }
}
