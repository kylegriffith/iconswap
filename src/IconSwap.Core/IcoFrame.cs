namespace IconSwap.Core;

/// <summary>One size of an icon: a square PNG image.</summary>
public sealed record IcoFrame(int Size, byte[] Png);
