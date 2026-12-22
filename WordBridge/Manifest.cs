using System.Collections.Generic;
namespace WordBridge;
internal sealed record EmbeddedAsset(string Digest,long Bytes,int Chunks);
internal static class Manifest
{
    internal static readonly Dictionary<string,EmbeddedAsset> Files = new()
    {
            ["opus-vocab"] = new("7361B50C5938295CAEA7EFF8EBE5C139A876857682E62FDE73634E684CBA03B8", 937587L, 1),
            ["opus-layers"] = new("16A0F7A0544E42EB9AF70D6432EA58EB524B6CE9F8A7E70B93A4A5B2C379F560", 216860780L, 26),
            ["m2m-vocab"] = new("6762102C0C4111C0BC117B266B544FAFA750D66EB97ACAB49244880094A4C5E0", 3601954L, 1),
            ["m2m-layers"] = new("AF295D86A7FD1BE9C22F451696D6B2C18F3BE9E9B035585968F8752A88CF3B74", 489323336L, 59),
    };
}
