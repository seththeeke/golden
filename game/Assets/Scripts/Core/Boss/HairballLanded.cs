using Golden.Core.Ids;

namespace Golden.Core.Boss
{
    /// <summary>A hairball landed and made a mound (rule 3.7.4).</summary>
    /// <param name="Id">The hairball's id.</param>
    /// <param name="Mound">The mound it made.</param>
    public sealed record HairballLanded(int Id, ZoneId Mound);
}
