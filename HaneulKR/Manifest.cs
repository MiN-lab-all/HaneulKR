using System.Collections.Generic;
namespace HaneulKR;
internal sealed record EmbeddedAsset(string Digest,long Bytes,int Chunks);
internal static class Manifest
{
    internal static readonly Dictionary<string,EmbeddedAsset> Files = new()
    {
            ["opus-vocab"] = new("7361B50C5938295CAEA7EFF8EBE5C139A876857682E62FDE73634E684CBA03B8", 937587L, 1),
            ["opus-layers"] = new("29743FF59823590D417CFB41F9365F51D7709A3F4037C3A08518464725967543", 244482872L, 30),
            ["m2m-vocab"] = new("6762102C0C4111C0BC117B266B544FAFA750D66EB97ACAB49244880094A4C5E0", 3601954L, 1),
            ["m2m-layers"] = new("AF295D86A7FD1BE9C22F451696D6B2C18F3BE9E9B035585968F8752A88CF3B74", 489323336L, 59),
    };
}
