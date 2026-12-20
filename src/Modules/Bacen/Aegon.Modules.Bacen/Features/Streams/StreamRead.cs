namespace Aegon.Modules.Bacen.Features.Streams;

internal sealed record StreamRead(string Ispb, string PullToken, IReadOnlyList<StreamMessage> Messages)
{
    public string PullNext => $"/api/v1/out/{Ispb}/stream/{PullToken}";
}

internal sealed record StreamMessage(string ResourceId, byte[] Content);
