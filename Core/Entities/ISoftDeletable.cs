namespace Core.Entities
{
    /// <summary>
    /// Entities that are deactivated rather than physically deleted. Rows are never
    /// removed, so historical reservations keep resolving their office/table/user.
    /// </summary>
    public interface ISoftDeletable
    {
        bool IsActive { get; set; }
    }
}
