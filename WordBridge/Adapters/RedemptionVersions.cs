using System;
using System.Linq;

namespace WordBridge;

// Exact build pins shared by the verified dialogue and image layouts.
// The source method names, literal digests and occurrence counts are also checked.
public sealed partial class LiteralSystem
{
    private static readonly Guid Redemption5040 = new("7d86f971-6047-4496-8df2-c707ce182935");
    private static readonly Guid Redemption5060 = new("80767a0c-425c-436c-abcc-ea97151f7a7b");

    internal static bool VerifiedRedemptionLayout(string version, Guid? build) =>
        (version == "0.8.0.5040" && build == Redemption5040) ||
        (version == "0.8.0.5060" && build == Redemption5060);

    private static Profile NewRedemptionProfile(Profile baseline, string version)
    {
        if (version is not ("0.8.0.5040" or "0.8.0.5060")) return baseline;
        bool latest = version == "0.8.0.5060";
        var sites = baseline.Methods.Select(site => site with
        {
            Token = site.Token switch
            {
                    0x06000103 => 0x06000103,
                    0x06000104 => 0x06000104,
                    0x06000105 => 0x06000105,
                    0x06006784 => latest ? 0x060067B1 : 0x060067AE,
                    0x060094B3 => latest ? 0x060094E7 : 0x060094DF,
                    0x06007216 => latest ? 0x06007244 : 0x06007241,
                    0x0600748E => latest ? 0x060074BC : 0x060074B9,
                    0x0600752F => latest ? 0x0600755C : 0x06007559,
                    0x060074AD => latest ? 0x060074DB : 0x060074D8,
                    0x06007996 => latest ? 0x060079C3 : 0x060079C0,
                    0x06008F8C => latest ? 0x06008FBA : 0x06008FB7,
                    0x06008FE3 => latest ? 0x06009011 : 0x0600900E,
                    0x06009378 => latest ? 0x060093A7 : 0x060093A4,
                    0x0600937D => latest ? 0x060093AC : 0x060093A9,
                    0x06009380 => latest ? 0x060093AF : 0x060093AC,
                    0x06009384 => latest ? 0x060093B3 : 0x060093B0,
                    0x06009388 => latest ? 0x060093B7 : 0x060093B4,
                    0x0600938C => latest ? 0x060093BB : 0x060093B8,
                    0x06009390 => latest ? 0x060093BF : 0x060093BC,
                    0x06009394 => latest ? 0x060093C3 : 0x060093C0,
                    0x06009398 => latest ? 0x060093C7 : 0x060093C4,
                    0x0600939C => latest ? 0x060093CB : 0x060093C8,
                    0x060093A0 => latest ? 0x060093CF : 0x060093CC,
                    0x060093A4 => latest ? 0x060093D3 : 0x060093D0,
                    0x060093A8 => latest ? 0x060093D7 : 0x060093D4,
                    0x060093AC => latest ? 0x060093DB : 0x060093D8,
                    0x060093B0 => latest ? 0x060093DF : 0x060093DC,
                    0x060093B4 => latest ? 0x060093E3 : 0x060093E0,
                    0x060093C4 => latest ? 0x060093F3 : 0x060093F0,
                    0x060032BF => latest ? 0x060032E9 : 0x060032E8,
                    0x060035F8 => latest ? 0x06003622 : 0x06003621,
                    0x06003D21 => latest ? 0x06003D4B : 0x06003D4A,
                    0x0600455A => latest ? 0x06004585 : 0x06004584,
                    0x060045A0 => latest ? 0x060045CB : 0x060045CA,
                    0x060045B1 => latest ? 0x060045DC : 0x060045DB,
                    0x060045C2 => latest ? 0x060045ED : 0x060045EC,
                    0x060045D1 => latest ? 0x060045FC : 0x060045FB,
                    0x06004635 => latest ? 0x06004660 : 0x0600465F,
                    0x06004653 => latest ? 0x0600467E : 0x0600467D,
                    0x0600467F => latest ? 0x060046AA : 0x060046A9,
                    0x06004695 => latest ? 0x060046C0 : 0x060046BF,
                    0x060046BB => latest ? 0x060046E6 : 0x060046E5,
                    0x060046DD => latest ? 0x06004708 : 0x06004707,
                    0x060046F8 => latest ? 0x06004723 : 0x06004722,
                    0x06004712 => latest ? 0x0600473D : 0x0600473C,
                    0x0600472F => latest ? 0x0600475A : 0x06004759,
                    0x06004740 => latest ? 0x0600476B : 0x0600476A,
                    0x06004756 => latest ? 0x06004781 : 0x06004780,
                    0x0600476F => latest ? 0x0600479A : 0x06004799,
                    0x06004784 => latest ? 0x060047AF : 0x060047AE,
                    0x060047A4 => latest ? 0x060047CF : 0x060047CE,
                    0x060047C2 => latest ? 0x060047ED : 0x060047EC,
                    0x06004803 => latest ? 0x0600482E : 0x0600482D,
                    0x06004811 => latest ? 0x0600483C : 0x0600483B,
                    0x0600481E => latest ? 0x06004849 : 0x06004848,
                    0x06008CA4 => latest ? 0x06008CD2 : 0x06008CCF,
                    _ => 0
            }
        }).Where(site => site.Token != 0);
        // The parting line goes directly to CombatText.NewText, outside ChatUI.
        var goodbye = new Target(latest ? 0x06004C44 : 0x06004C43,
            "Redemption.NPCs.Bosses.Warden.Warden_Saved", "AI", new Line[] {
                new Line("F9B005A4B4BAFEA2E5A9996341F1C9E5A672B535A79B36E3E7BB11436A3856E5", "고마워…", "ありがとう…", 1)
            });
        return baseline with
        {
            Version = version,
            Build = latest ? Redemption5060 : Redemption5040,
            Methods = sites.Append(goodbye).ToArray()
        };
    }
}
