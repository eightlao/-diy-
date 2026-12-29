namespace HextechRunesrzdiy220.Tests;

/// <summary>round233 的 11 语文案基线（062 每幕篝火 / 080 虚弱+脆弱 / 180 首次使充能球满）。</summary>
internal static class Round233Expectations
{
	internal static readonly string[] Languages = ["ara", "eng", "esp", "fra", "jpn", "kor", "ptb", "rus", "spa", "tha", "zhs"];

	internal static readonly IReadOnlyDictionary<string, string> Relic062 = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["ara"] = "عند الالتقاط، احصل على [gold]مجرفة[/gold]. يمكنك الآن الحفر لاستخراج جميع الآثار. تحتوي خريطة كل فصل على [blue]1[/blue] طابق إضافي مكوّن بالكامل من مواقع الراحة.",
		["eng"] = "Upon pickup, obtain [gold]Shovel[/gold]. You can now Dig up any relic. Each Act's map gains [blue]1[/blue] additional floor made up entirely of Rest Site nodes.",
		["esp"] = "Al recogerla, obtienes [gold]Pala[/gold]. Ahora puedes excavar todas las reliquias. El mapa de cada acto tiene [blue]1[/blue] piso adicional formado solo por puntos de descanso.",
		["fra"] = "Lorsque vous obtenez cette relique, obtenez [gold]Pelle[/gold]. Vous pouvez désormais Fouiller toutes les reliques. La carte de chaque Acte compte [blue]1[/blue] étage supplémentaire composé uniquement de Sites de repos.",
		["jpn"] = "取得時、[gold]ショベル[/gold]を獲得する。発掘で、すべてのレリックが手に入るようになる。各層のマップに、休憩所だけの階が[blue]1[/blue]つ追加される。",
		["kor"] = "획득 시, [gold]삽[/gold]을 획득합니다. 이제 발굴로 모든 유물을 얻을 수 있습니다. 각 막의 지도에 휴식 장소뿐인 층이 [blue]1[/blue]개 추가됩니다.",
		["ptb"] = "Ao coletar esta relíquia, receba [gold]Pá[/gold]. Agora você pode Cavar todas as relíquias. O mapa de cada Ato tem [blue]1[/blue] andar adicional formado apenas por Locais de Descanso.",
		["rus"] = "При получении дает реликвию [gold]«Лопата»[/gold]. Теперь вы можете выкапывать все реликвии. Добавляет на карту каждого акта [blue]1[/blue] этаж, полностью занятый лагерями.",
		["spa"] = "Al recoger esta reliquia, obtén [gold]Pala[/gold]. Ahora puedes Excavar todas las reliquias. El mapa de cada Acto tiene [blue]1[/blue] piso adicional formado solo por Lugares de descanso.",
		["tha"] = "เมื่อรับมา ได้รับ[gold]พลั่ว[/gold] ตอนนี้คุณขุดเครื่องรางได้ทั้งหมด แผนที่ของแต่ละองก์มีชั้นของจุดพักเพิ่มอีก [blue]1[/blue] ชั้น",
		["zhs"] = "拾起时，获得[gold]铲子[/gold]。你现在[gold]挖掘[/gold]时能挖掘出所有遗物。每层额外增加[blue]1[/blue]层全是[gold]篝火[/gold]的节点。"
	};

	internal static readonly IReadOnlyDictionary<string, string> Relic080 = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["ara"] = "لا يمكن أن يصيبك [gold]الضَعْف[/gold] أو [gold]هشاشة[/gold] بعد الآن.",
		["eng"] = "You can no longer become [gold]Weak[/gold] or [gold]Frail[/gold].",
		["esp"] = "Ya no puedes recibir [gold]debilitamiento[/gold] ni [gold]fragilidad[/gold].",
		["fra"] = "Vous ne pouvez plus être [gold]Affaibli[/gold] ni [gold]Fragilisé[/gold].",
		["jpn"] = "[gold]脱力[/gold]と[gold]脆弱[/gold]を付与されなくなる。",
		["kor"] = "더 이상 [gold]약화[/gold]와 [gold]손상[/gold]이 부여되지 않습니다.",
		["ptb"] = "Você não pode mais receber [gold]Fraqueza[/gold] nem [gold]Frágil[/gold].",
		["rus"] = "На вас больше нельзя наложить [gold]слабость[/gold] и [gold]хрупкость[/gold].",
		["spa"] = "Ya no puedes sufrir [gold]Debilidad[/gold] ni [gold]Fragilidad[/gold].",
		["tha"] = "คุณจะไม่ได้รับ[gold]ความอ่อนแอ[/gold]และ[gold]ความบอบบาง[/gold]อีกต่อไป",
		["zhs"] = "你无法再被给予[gold]虚弱[/gold]和[gold]脆弱[/gold]。"
	};

	internal static readonly IReadOnlyDictionary<string, string> Relic180 = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["ara"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["eng"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["esp"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["fra"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["jpn"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["kor"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["ptb"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["rus"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["spa"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["tha"] = "The first time you fill your [gold]Orb slots[/gold] each turn, add an upgraded [gold]Recursion+[/gold] with [gold]Exhaust[/gold] to your hand.",
		["zhs"] = "每回合当你首次使[gold]充能球[/gold]满时，获得[blue]1[/blue]张带[gold]消耗[/gold]的[gold]递归+[/gold]。"
	};
}
