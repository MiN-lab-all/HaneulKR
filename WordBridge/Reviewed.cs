namespace WordBridge;

// Handwritten short prompts for accessibility settings, first-run menus and storage.
// Match both key and English source to prevent changes to other mods or later revisions.
internal static class Reviewed {
    internal static string Find(string id,string lang)=>lang is not ("ko" or "ja")?null:id switch {
        "FA859EA57CEDF04EB92575E22D00A1C1B28D222F1ED63E0468D20CCA8EA88476" => lang=="ko" ? "화면 깜빡임과 강한 시각 효과에 주의하세요.\n빛에 민감하다면 플레이하기 전에 효과 설정을 확인해 주세요.\n설정 → 모드 설정 → Calamity: Wrath of the Gods → 기본 설정에서\n광과민성 모드와 화면 효과 강도를 조절할 수 있습니다.\n확인 후 ‘설정 안내 표시’를 끄면 이 안내가 다시 나타나지 않습니다." : "画面の点滅や強い視覚効果にご注意ください。\n光に敏感な方はプレイ前に必ず設定をご確認ください。\n設定 → Mod設定 → Calamity: Wrath of the Gods → 基本設定で\n光過敏対策モードや画面効果の強さを調整できます。\n確認後に「設定案内を表示」をオフにすると、この案内を非表示にできます。",
        "0907DA94775C36179746CA7B8B9B4FDF57AA6E6EE5D606C493CD09B91FBB92FB" => lang=="ko" ? "기본 설정" : "基本設定",
        "999EAE11E181F13214C63683BC94F1ABDB14956B367D5784EF4AA3602C2D0CA9" => lang=="ko" ? "설정 안내 표시" : "設定案内を表示",
        "DE1D71197275E8586AD2167005AD7DD7219B97ED560BA36466536D5E13BCA475" => lang=="ko" ? "화면 효과 설정을 확인하라는 안내를 표시합니다." : "画面効果の設定を確認するよう案内を表示します。",
        "D371D6355C9FCF8FB23A192C3A5F08EC820701545C05B3807EF4601FD5ACA361" => lang=="ko" ? "광과민성 모드" : "光過敏対策モード",
        "E95E772E49C172886BA26BD467ACA83D458E51513F7BE8B4385382CF6D25BC9C" => lang=="ko" ? "갑작스러운 화면 점멸 효과를 조절합니다. 함께 변경되는 관련 설정은 개별 조정할 수 있습니다." : "急な点滅を伴う効果を切り替えます。連動して変更される設定は個別に調整できます。",
        "FEFF4AC4E2FB752665C114395B58FDDD9C7EEBF6A0139607DA9B17BBD5FC6190" => lang=="ko" ? "화면 깨짐 효과" : "画面が砕ける演出",
        "9F3B8DA86EA8607899DED8523FBDBF598D75C33BA1FE05FFBB2404545A14D6D5" => lang=="ko" ? "화면이 깨지는 연출을 켜거나 끕니다. 눈이 피로하면 꺼 주세요." : "画面が砕ける演出を切り替えます。目に負担を感じる場合はオフにしてください。",
        "52109F1456FE6552ED2B543D4D26F11783CEEFB94713C7E180AEC4A5C179635E" => lang=="ko" ? "화면 효과 강도" : "画面効果の強さ",
        "0F31EF30987E3E28C27C1E30C1C4D840CE75F224DEABCDDF2009E123C55448EE" => lang=="ko" ? "흐림, 색수차 등의 화면 효과 강도를 조절합니다." : "ぼかしや色収差などの画面効果の強さを調整します。",
        "ED7834D042C3A72969BD97F8B031D86CD0A60E9A0C5A9A5D3F7343703FC6DDFB" => lang=="ko" ? "DragonLens에 오신 것을 환영합니다!" : "DragonLens へようこそ！",
        "1F1497B2E282D4B54940C8DF1F741332D02B9A49CA6A3C8C4F0138E0828FAD31" => lang=="ko" ? "사용할 화면 배치를 선택하세요" : "レイアウトを選んでください",
        "BA99677FBFCC8759EAABB4F8A1A641F6ED7DDEB6D12CFA36B3927FD04CEDD8A2" => lang=="ko" ? "{0} 선택 완료! 렌치 모양 도구로 배치를 바꾸거나 다른 프리셋을 불러올 수 있습니다." : "{0} を選択しました。レンチのアイコンで配置の変更や別のプリセットの読み込みができます。",
        "0C1EC2EE62C7F7F3996CB2BD32B01C75B3AE81D8A43FD570B3B73331F728A826" => lang=="ko" ? "기본형" : "シンプル",
        "0FC4B80B5C63A4FE4A1EFC0E74A00F9DE5B1DDB2C8B396E51F0D768A9B1C70FB" => lang=="ko" ? "고급형" : "詳細",
        "1AF0E8EAA8C6F8A1717B656932AF6BC6564440B6027C20AE434E2AFC2C08529C" => lang=="ko" ? "HEROs Mod 스타일" : "HEROs Mod 風",
        "42D918030B787F84B6B600725928AB5AF13361CBD9406BB1C3A9CB8934D0F093" => lang=="ko" ? "Cheatsheet 스타일" : "Cheatsheet 風",
        "BF486766C0E775C30A221592492D71D2E7E2866A136F99275F967344509E5613" => lang=="ko" ? "저장소 제작 단말기" : "保管庫のクラフト端末",
        "1BFAEE700003762BD95DE67168B31473992E00D903B7ACFD68EDCE352C46292A" => lang=="ko" ? "저장소에 있는 아이템으로 제작할 수 있습니다" : "保管庫内のアイテムを使ってクラフトできます",
        "75683B38FE50852CE96A7857DA0C890D0DDC287D3D96F08D491B2C890548F2F4" => lang=="ko" ? "저장소 심장" : "保管庫の心臓",
        "A55D4A43D5255CF9A1BC45871620799C2192C3D3C39CA25AC1569FD2F6D11514" => lang=="ko" ? "정렬" : "並べ替え",
        "4D26FD4A21D6CE42D5206A1C8016BFB00148B709A5DC1A1BDA647585B587C071" => lang=="ko" ? "필터" : "絞り込み",
        "31FF5A8840884B78065845C9AF688859E61EB64069A4C56174A8AD53204A432C" => lang=="ko" ? "제작" : "クラフト",
        "7373B476EDC451961C2FF3A7AAB13485A2713EC2AEC791CD1E47BB2C99B6276D" => lang=="ko" ? "저장소" : "保管庫",
        "22730B692E214C4D0B386F410DD26206305EAF24280C9EAA82D2496F86869FD3" => lang=="ko" ? "시머 변환" : "シマー変換",
        "838CC74F3105ADA367319B5FA301B6F6C74042282C60C5532156FD112EE719A2" => lang=="ko" ? "조작" : "操作",
        "1606216285DAB19C722F5B875429A2990973D95061C2643CFCA3392773AEB629" => lang=="ko" ? "모듈" : "モジュール",
        "D32F39DC5A64713002C28118B3119B8F53E8F18A70058E9327FBEF81288A38F2" => lang=="ko" ? "기록" : "履歴",
        "A7B654EB2E8D60D334D24D1035AA3838FED849FE08AEF2C6F72576758E332E25" => lang=="ko" ? "보안 네트워크" : "セキュリティネットワーク",
        _=>null
    };
}
