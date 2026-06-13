namespace DVN.EOS.SharedKernel.Primitives;

public record UserId(Guid Value)
{
    public static UserId New() => new(Guid.NewGuid());
    public static UserId System => new(Guid.Parse("00000000-0000-0000-0000-000000000001"));
    public override string ToString() => Value.ToString();
}
