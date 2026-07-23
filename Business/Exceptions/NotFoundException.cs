namespace Business.Exceptions
{
    public sealed class NotFoundException : BusinessException
    {
        public NotFoundException(string entityName, int id)
            : base($"{entityName} with id {id} was not found.")
        {
            EntityName = entityName;
            Id = id;
            MessageKey = "Error_NotFound";
        }

        public string EntityName { get; }

        public int Id { get; }
    }
}
