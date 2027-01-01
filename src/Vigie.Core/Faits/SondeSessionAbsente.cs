namespace Vigie.Core.Faits;

public sealed class SondeSessionAbsente : ISondeSessionControle
{
    public LectureSessionNet08 LireNet08() => new();

    public LectureSessionNet09 LireNet09() => new();
}
