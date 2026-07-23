namespace Core.Entities
{
    /// <summary>
    /// Contract for persisted domain entities. Every table in this application uses
    /// a single integer surrogate key, which lets the generic repository and the
    /// generic manager resolve entities by id without per-entity code.
    /// </summary>
    public interface IEntity
    {
        int Id { get; set; }
    }
}
