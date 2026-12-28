namespace Models
{
    public sealed record ClientOption(Guid Id, string FullName);

    public sealed record ClientSummary(Guid Id, string FirstName, string LastName,
        Guid PayerId, string PayerName) : ISummary
    {
        public string Name => Helper.GetFullName(FirstName, LastName);
    }

    public sealed class Client
    {
        public Guid Id { get; set; }  = Guid.NewGuid();

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        public string FullName => Helper.GetFullName(FirstName, LastName);

        public Guid PayerId { get; set; }
        public Payer Payer { get; set; } = null!;

        public ICollection<Specification> Specifications { get; set; } = [];
        public ICollection<Session> Sessions { get; set; } = [];

        
    }
}
