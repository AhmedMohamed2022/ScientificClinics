namespace ScientificClinics.Application.AgoraTokens
{
    public interface IAgoraTokenService
    {
        bool IsConfigured { get; }
        string AppId { get; }

        /// <summary>A publisher token for one channel and uid that stops working after the given number of seconds.</summary>
        string BuildToken(string channel, uint uid, uint seconds);
    }
}
