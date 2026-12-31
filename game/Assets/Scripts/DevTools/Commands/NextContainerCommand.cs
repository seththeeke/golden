using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Container / Next container: <c>Container.Replace</c> with the catalog's next container after the carried one, wrapping.</summary>
    public sealed class NextContainerCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Container";

        /// <inheritdoc/>
        public string Name => "Next container";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            var containers = context.Session.Definition.Containers.Items;
            var current = context.Session.Container.Current.Id;
            var index = 0;
            for (var i = 0; i < containers.Count; i++)
            {
                if (containers[i].Id.Equals(current))
                {
                    index = i;
                    break;
                }
            }

            context.Session.Container.Replace(containers[(index + 1) % containers.Count].Id);
        }
    }
}
