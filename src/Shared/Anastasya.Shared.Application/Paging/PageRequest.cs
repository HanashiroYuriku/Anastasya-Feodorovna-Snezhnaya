namespace Anastasya.Shared.Application.Paging;

// Out-of-range values are moved to the nearest allowed one instead of being rejected
public sealed record PageRequest
{
    public const int DefaultSize = 20;
    public const int MaxSize = 100;
    private const int MaxNumber = 1_000_000;

    public PageRequest(int? number, int? size)
    {
        Number = Math.Clamp(number ?? 1, 1, MaxNumber);
        Size = Math.Clamp(size ?? DefaultSize, 1, MaxSize);
    }

    public int Number { get; }
    public int Size { get; }
    public int Skip => (Number - 1) * Size;
}
