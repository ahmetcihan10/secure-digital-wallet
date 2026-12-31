namespace DigitalWallet.Infrastructure.Persistence.Configurations;

internal static class ColumnTypes
{
    public const string Money = "numeric(18,4)";
    public const string Score = "numeric(5,4)";
    public const string TimestampTz = "timestamp with time zone";
    public const string Uuid = "uuid";
    public const string Jsonb = "jsonb";
    public const string Text = "text";

    public const int EnumMaxLength = 32;
    public const int CurrencyCodeLength = 3;
    public const int CorrelationIdMaxLength = 64;
}
